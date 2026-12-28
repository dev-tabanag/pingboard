using System.ComponentModel.DataAnnotations;
using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using DataAccess;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    public class AlertChannelService : IAlertChannelService
    {
        // Alerts can go to any address, so the list is kept short to stop it being used to send mail in bulk.
        private const int MaxChannelsPerWorkspace = 10;

        private static readonly ServiceError ChannelNotFound = ServiceError.NotFound("Alert address not found.");
        private static readonly ServiceError AlreadyListed = ServiceError.Conflict("This channel is already on the alert list.");

        private readonly ApplicationDbContext _context;
        private readonly IWorkspaceAccessService _accessService;
        private readonly IAlertWebhookSenderService _webhookSender;
        private readonly IHostEnvironment _environment;

        public AlertChannelService(ApplicationDbContext context, IWorkspaceAccessService accessService, IAlertWebhookSenderService webhookSender, IHostEnvironment environment)
        {
            _context = context;
            _accessService = accessService;
            _webhookSender = webhookSender;
            _environment = environment;
        }

        public async Task<ServiceResult<List<AlertChannelResponseModel>>> GetAllAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<List<AlertChannelResponseModel>>.Fail(access.Error!);
            }

            var channels = await _context.AlertChannels
                .AsNoTracking()
                .Where(c => c.WorkspaceId == workspaceId)
                .OrderBy(c => c.Type).ThenBy(c => c.Target)
                .Select(c => new
                {
                    Channel = c,
                    LastAlert = c.AlertLogs.Where(l => l.SentAt != null).OrderByDescending(l => l.SentAt).FirstOrDefault()
                })
                .ToListAsync(cancellationToken);

            return ServiceResult<List<AlertChannelResponseModel>>.Ok(
                channels.Select(c => ToResponse(c.Channel, c.LastAlert)).ToList());
        }

        public async Task<ServiceResult<AlertChannelResponseModel>> CreateAsync(Guid userId, Guid workspaceId, CreateAlertChannelRequestModel request, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<AlertChannelResponseModel>.Fail(access.Error!);
            }

            var type = AlertChannelType.Email;
            if (!string.IsNullOrWhiteSpace(request.Type) && !Enum.TryParse(request.Type, ignoreCase: true, out type))
            {
                return ServiceResult<AlertChannelResponseModel>.Fail(ServiceError.BadRequest("The type must be Email, Webhook, Discord or Slack."));
            }

            var targetResult = NormalizeTarget(type, request.Target);
            if (!targetResult.IsSuccess)
            {
                return ServiceResult<AlertChannelResponseModel>.Fail(targetResult.Error!);
            }
            var target = targetResult.Value!;

            var existing = await _context.AlertChannels
                .Where(c => c.WorkspaceId == workspaceId)
                .Select(c => new { c.Type, c.Target })
                .ToListAsync(cancellationToken);

            if (existing.Any(c => c.Type == type && c.Target == target))
            {
                return ServiceResult<AlertChannelResponseModel>.Fail(AlreadyListed);
            }

            if (existing.Count >= MaxChannelsPerWorkspace)
            {
                return ServiceResult<AlertChannelResponseModel>.Fail(ServiceError.Conflict(
                    $"A workspace can have up to {MaxChannelsPerWorkspace} alert channels. Remove one first."));
            }

            var channel = new AlertChannel
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspaceId,
                Type = type,
                Target = target,
                IsActive = true
            };
            _context.AlertChannels.Add(channel);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // The same address was added at the same moment (the unique index).
                return ServiceResult<AlertChannelResponseModel>.Fail(AlreadyListed);
            }

            return ServiceResult<AlertChannelResponseModel>.Ok(ToResponse(channel, null));
        }

        public async Task<ServiceResult<AlertChannelResponseModel>> SetActiveAsync(Guid userId, Guid workspaceId, Guid channelId, bool isActive, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<AlertChannelResponseModel>.Fail(access.Error!);
            }

            var channel = await FindAsync(workspaceId, channelId, cancellationToken);
            if (channel is null)
            {
                return ServiceResult<AlertChannelResponseModel>.Fail(ChannelNotFound);
            }

            channel.IsActive = isActive;
            await _context.SaveChangesAsync(cancellationToken);

            var lastAlert = await _context.AlertLogs
                .AsNoTracking()
                .Where(l => l.AlertChannelId == channelId && l.SentAt != null)
                .OrderByDescending(l => l.SentAt)
                .FirstOrDefaultAsync(cancellationToken);

            return ServiceResult<AlertChannelResponseModel>.Ok(ToResponse(channel, lastAlert));
        }

        public async Task<ServiceResult> DeleteAsync(Guid userId, Guid workspaceId, Guid channelId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult.Fail(access.Error!);
            }

            var channel = await FindAsync(workspaceId, channelId, cancellationToken);
            if (channel is null)
            {
                return ServiceResult.Fail(ChannelNotFound);
            }

            _context.AlertChannels.Remove(channel);
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }

        // Filtering by workspace means another workspace's channel is simply "not found".
        private Task<AlertChannel?> FindAsync(Guid workspaceId, Guid channelId, CancellationToken cancellationToken) =>
            _context.AlertChannels.FirstOrDefaultAsync(c => c.Id == channelId && c.WorkspaceId == workspaceId, cancellationToken);

        // Test sends a message so the person can see it arrive. Email is not tested this way.
        public async Task<ServiceResult> TestAsync(Guid userId, Guid workspaceId, Guid channelId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult.Fail(access.Error!);
            }

            var channel = await FindAsync(workspaceId, channelId, cancellationToken);
            if (channel is null)
            {
                return ServiceResult.Fail(ChannelNotFound);
            }

            if (channel.Type == AlertChannelType.Email)
            {
                return ServiceResult.Fail(ServiceError.BadRequest("Only webhook, Discord and Slack channels can be tested."));
            }

            if (MonitorInputValidator.ValidateUrl(channel.Target!, _environment.IsDevelopment(), out var url) is not null)
            {
                return ServiceResult.Fail(ServiceError.BadRequest("That address is not allowed."));
            }

            var workspaceName = await _context.Workspaces
                .Where(w => w.Id == workspaceId)
                .Select(w => w.Name ?? "")
                .FirstAsync(cancellationToken);

            var json = channel.Type switch
            {
                AlertChannelType.Discord => AlertPayloadBuilder.BuildTestDiscordJson(workspaceName),
                AlertChannelType.Slack => AlertPayloadBuilder.BuildTestSlackJson(workspaceName),
                _ => AlertPayloadBuilder.BuildTestWebhookJson(workspaceName)
            };

            var failure = await _webhookSender.PostJsonAsync(url!, json, cancellationToken);
            return failure is null
                ? ServiceResult.Ok()
                : ServiceResult.Fail(ServiceError.BadRequest($"The test failed: {failure}"));
        }

        public async Task<ServiceResult<QuietHoursModel>> GetQuietHoursAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<QuietHoursModel>.Fail(access.Error!);
            }

            return ServiceResult<QuietHoursModel>.Ok(ToQuietHours(access.Value!.Workspace!));
        }

        public async Task<ServiceResult<QuietHoursModel>> SetQuietHoursAsync(Guid userId, Guid workspaceId, QuietHoursModel request, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<QuietHoursModel>.Fail(access.Error!);
            }

            if (request.Enabled && request.StartMinute == request.EndMinute)
            {
                return ServiceResult<QuietHoursModel>.Fail(ServiceError.BadRequest("Quiet hours need a start and an end that are different."));
            }

            var workspace = access.Value!.Workspace!;
            workspace.QuietHoursStartMinute = request.Enabled ? request.StartMinute : null;
            workspace.QuietHoursEndMinute = request.Enabled ? request.EndMinute : null;
            workspace.QuietHoursUtcOffsetMinutes = request.UtcOffsetMinutes;
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<QuietHoursModel>.Ok(ToQuietHours(workspace));
        }

        private static QuietHoursModel ToQuietHours(Workspace workspace) => new()
        {
            Enabled = workspace.QuietHoursStartMinute is not null && workspace.QuietHoursEndMinute is not null,
            StartMinute = workspace.QuietHoursStartMinute ?? 22 * 60,
            EndMinute = workspace.QuietHoursEndMinute ?? 7 * 60,
            UtcOffsetMinutes = workspace.QuietHoursUtcOffsetMinutes
        };

        private ServiceResult<string> NormalizeTarget(AlertChannelType type, string raw)
        {
            var target = raw.Trim();

            if (type == AlertChannelType.Email)
            {
                return new EmailAddressAttribute().IsValid(target) && target.Length <= 320
                    ? ServiceResult<string>.Ok(EmailNormalizer.Normalize(target))
                    : ServiceResult<string>.Fail(ServiceError.BadRequest("Enter a valid email address."));
            }

            var error = MonitorInputValidator.ValidateUrl(target, _environment.IsDevelopment(), out var uri);
            if (error is not null)
            {
                return ServiceResult<string>.Fail(ServiceError.BadRequest(error));
            }

            if (type == AlertChannelType.Discord)
            {
                var host = uri!.Host.ToLowerInvariant();
                var isDiscordHost = host is "discord.com" or "discordapp.com" || host.EndsWith(".discord.com") || host.EndsWith(".discordapp.com");
                if (uri.Scheme != Uri.UriSchemeHttps || !isDiscordHost || !uri.AbsolutePath.StartsWith("/api/webhooks/", StringComparison.Ordinal))
                {
                    return ServiceResult<string>.Fail(ServiceError.BadRequest(
                        "Enter a Discord webhook URL, like https://discord.com/api/webhooks/..."));
                }
            }
            else if (type == AlertChannelType.Slack)
            {
                var isSlackHost = uri!.Host.Equals("hooks.slack.com", StringComparison.OrdinalIgnoreCase);
                if (uri.Scheme != Uri.UriSchemeHttps || !isSlackHost || !uri.AbsolutePath.StartsWith("/services/", StringComparison.Ordinal))
                {
                    return ServiceResult<string>.Fail(ServiceError.BadRequest(
                        "Enter a Slack incoming webhook URL, like https://hooks.slack.com/services/..."));
                }
            }
            else if (uri!.Scheme != Uri.UriSchemeHttps && !_environment.IsDevelopment())
            {
                return ServiceResult<string>.Fail(ServiceError.BadRequest("A webhook URL must start with https://."));
            }

            return ServiceResult<string>.Ok(uri.ToString());
        }

        private static AlertChannelResponseModel ToResponse(AlertChannel channel, AlertLog? lastAlert)
        {
            return new AlertChannelResponseModel
            {
                Id = channel.Id,
                Type = channel.Type.ToString(),
                Target = channel.Type == AlertChannelType.Email ? channel.Target! : Masked(channel.Target!),
                IsActive = channel.IsActive,
                LastAlertAt = lastAlert?.SentAt,
                LastAlertSucceeded = lastAlert?.Success
            };
        }

        // The path of a Discord or webhook URL is a secret, so only the host is ever returned.
        private static string Masked(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri) ? $"{uri.Host}/…" : "…";
    }
}
