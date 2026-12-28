using API.EmailTemplates;
using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using DataAccess;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace API.Services
{
    public class AlertDeliveryService : IAlertDeliveryService
    {
        // While an alert is being sent nobody else picks it up. Longer than sending an email can take.
        private const int LeaseSeconds = 120;

        private readonly ApplicationDbContext _context;
        private readonly IEmailSenderService _emailSender;
        private readonly IAlertWebhookSenderService _webhookSender;
        private readonly IHostEnvironment _environment;
        private readonly TimeProvider _timeProvider;
        private readonly AlertWorkerSettings _settings;
        private readonly FrontendSettings _frontendSettings;

        public AlertDeliveryService(
            ApplicationDbContext context,
            IEmailSenderService emailSender,
            IAlertWebhookSenderService webhookSender,
            IHostEnvironment environment,
            TimeProvider timeProvider,
            IOptions<AlertWorkerSettings> settings,
            IOptions<FrontendSettings> frontendSettings)
        {
            _context = context;
            _emailSender = emailSender;
            _webhookSender = webhookSender;
            _environment = environment;
            _timeProvider = timeProvider;
            _settings = settings.Value;
            _frontendSettings = frontendSettings.Value;
        }

        public async Task<bool> SendNextAsync(CancellationToken cancellationToken = default)
        {
            var alert = await ClaimAsync(cancellationToken);
            if (alert is null)
            {
                return false;
            }

            var details = await _context.AlertLogs
                .AsNoTracking()
                .Where(l => l.Id == alert.Id)
                .Select(l => new
                {
                    l.AlertChannel!.IsActive,
                    ChannelType = l.AlertChannel.Type,
                    l.AlertChannel.Target,
                    l.AlertChannel.WorkspaceId,
                    WorkspaceName = l.AlertChannel.Workspace!.Name,
                    MonitorName = l.Incident!.Monitor!.Name,
                    MonitorUrl = l.Incident.Monitor.Url,
                    l.Incident.ErrorType,
                    l.Incident.ErrorMessage,
                    l.Incident.StartedAt,
                    l.Incident.ResolvedAt,
                    DeploySha = l.Incident.SuspectedDeploy!.CommitSha,
                    DeployMessage = l.Incident.SuspectedDeploy.CommitMessage,
                    DeployAuthor = l.Incident.SuspectedDeploy.AuthorName
                })
                .FirstOrDefaultAsync(cancellationToken);

            // Removed from the list (or the monitor deleted) since it was claimed: the row is gone too.
            if (details is null)
            {
                return true;
            }

            if (!details.IsActive)
            {
                await RecordAsync(alert, success: false, "Not sent: the channel was turned off.", retry: false);
                return true;
            }

            // Quiet hours can hold an alert back for hours. By then "it is down" may be false, and a recovery without a
            // delivered "down" would make no sense, so neither is sent.
            if (alert.Event == AlertEvent.Down && details.ResolvedAt is not null)
            {
                await RecordAsync(alert, success: false, "Not sent: the incident had already resolved.", retry: false);
                return true;
            }

            if (alert.Event == AlertEvent.Recovered
                && !await _context.AlertLogs.AnyAsync(l => l.IncidentId == alert.IncidentId && l.AlertChannelId == alert.AlertChannelId && l.Event == AlertEvent.Down && l.Success, cancellationToken))
            {
                await RecordAsync(alert, success: false, "Not sent: the down alert was never delivered.", retry: false);
                return true;
            }

            var incidentUrl = $"{_frontendSettings.BaseUrl.TrimEnd('/')}/incidents/{alert.IncidentId}?workspace={details.WorkspaceId}";
            var likelyCause = details.DeploySha is null
                ? null
                : $"{details.DeploySha[..7]} \"{details.DeployMessage}\" by {details.DeployAuthor}";
            var error = details.ErrorMessage ?? details.ErrorType.ToString();

            if (details.ChannelType != AlertChannelType.Email)
            {
                return await SendToWebhookAsync(alert, details.ChannelType, details.Target!, new AlertPayload(
                    alert.Event, details.WorkspaceName!, details.MonitorName!, details.MonitorUrl!, error,
                    details.StartedAt, alert.Event == AlertEvent.Recovered ? details.ResolvedAt : null,
                    incidentUrl, likelyCause), cancellationToken);
            }

            var message = MonitorAlertEmailTemplate.Create(details.Target!, new MonitorAlert(
                details.WorkspaceName!,
                details.MonitorName!,
                details.MonitorUrl!,
                error,
                details.StartedAt,
                alert.Event == AlertEvent.Recovered ? details.ResolvedAt : null,
                incidentUrl,
                likelyCause));

            var sent = await _emailSender.SendAsync(message, cancellationToken);

            await RecordAsync(alert, sent, sent ? null : "The email could not be sent. See the API log.", retry: !sent);
            return true;
        }

        private async Task<bool> SendToWebhookAsync(AlertLog alert, AlertChannelType type, string target, AlertPayload payload, CancellationToken cancellationToken)
        {
            // The address was checked when it was added, and again here in case the rules changed since.
            if (MonitorInputValidator.ValidateUrl(target, _environment.IsDevelopment(), out var url) is not null)
            {
                await RecordAsync(alert, success: false, "Not sent: the address is not allowed.", retry: false);
                return true;
            }

            var json = type switch
            {
                AlertChannelType.Discord => AlertPayloadBuilder.BuildDiscordJson(payload),
                AlertChannelType.Slack => AlertPayloadBuilder.BuildSlackJson(payload),
                _ => AlertPayloadBuilder.BuildWebhookJson(payload)
            };

            var failure = await _webhookSender.PostJsonAsync(url!, json, cancellationToken);

            await RecordAsync(alert, failure is null, failure, retry: failure is not null);
            return true;
        }

        // Takes one due alert. FOR UPDATE SKIP LOCKED: several API instances never send the same one.
        private async Task<AlertLog?> ClaimAsync(CancellationToken cancellationToken)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            // "Recovered" waits for as long as the "down" email to the same address is still waiting.
            var due = await _context.AlertLogs
                .FromSql($"""
                    SELECT * FROM "AlertLogs" AS alert
                    WHERE alert."NextAttemptAt" <= {now}
                      AND NOT (alert."Event" = 'Recovered' AND EXISTS (
                            SELECT 1 FROM "AlertLogs" AS down
                            WHERE down."IncidentId" = alert."IncidentId" AND down."AlertChannelId" = alert."AlertChannelId"
                              AND down."Event" = 'Down' AND down."NextAttemptAt" IS NOT NULL))
                    ORDER BY alert."NextAttemptAt"
                    LIMIT 1
                    FOR UPDATE SKIP LOCKED
                    """)
                .ToListAsync(cancellationToken);

            var alert = due.FirstOrDefault();
            if (alert is null)
            {
                return null;
            }

            // Counted before sending, so an alert that crashes the app can't be retried for ever.
            alert.Attempts++;
            alert.NextAttemptAt = now.AddSeconds(LeaseSeconds);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return alert;
        }

        // Saved even while the app is stopping, so a sent email is not sent again. A direct UPDATE: if the row was
        // deleted meanwhile, it simply changes nothing.
        private async Task RecordAsync(AlertLog alert, bool success, string? error, bool retry)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            DateTime? nextAttemptAt = retry && alert.Attempts < _settings.MaxAttempts
                ? now.AddSeconds(_settings.RetryDelaySeconds * Math.Pow(2, alert.Attempts - 1))
                : null;

            await _context.AlertLogs
                .Where(l => l.Id == alert.Id)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(l => l.Success, success)
                    .SetProperty(l => l.Error, error)
                    .SetProperty(l => l.SentAt, now)
                    .SetProperty(l => l.NextAttemptAt, nextAttemptAt), CancellationToken.None);
        }
    }
}
