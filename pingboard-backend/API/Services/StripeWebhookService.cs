using System.Text.Json;
using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using DataAccess;
using DataAccess.Constants;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace API.Services
{
    public class StripeWebhookService : IStripeWebhookService
    {
        private readonly ApplicationDbContext _context;
        private readonly StripeSettings _settings;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<StripeWebhookService> _logger;

        public StripeWebhookService(ApplicationDbContext context, IOptions<StripeSettings> settings, TimeProvider timeProvider, ILogger<StripeWebhookService> logger)
        {
            _context = context;
            _settings = settings.Value;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<ServiceResult<string>> HandleAsync(string? signature, byte[] body, CancellationToken cancellationToken = default)
        {
            // Nothing in the body is read before the signature has been checked.
            if (!StripeSignature.IsValid(body, _settings.WebhookSecret, signature, _timeProvider.GetUtcNow()))
            {
                return ServiceResult<string>.Fail(ServiceError.Unauthorized("The signature does not match."));
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(body);
            }
            catch (JsonException)
            {
                return ServiceResult<string>.Fail(ServiceError.BadRequest("The payload is not valid JSON."));
            }

            using (document)
            {
                var root = document.RootElement;
                var eventId = Str(root, "id");
                var type = Str(root, "type");
                if (eventId is null || type is null || eventId.Length > 100 || !root.TryGetProperty("data", out var data) || !data.TryGetProperty("object", out var obj))
                {
                    return ServiceResult<string>.Fail(ServiceError.BadRequest("Not a Stripe event."));
                }

                if (await IsProcessedAsync(eventId, cancellationToken))
                {
                    return ServiceResult<string>.Ok("Already processed.");
                }

                var outcome = type switch
                {
                    "checkout.session.completed" => await HandleCheckoutCompletedAsync(obj, cancellationToken),
                    "customer.subscription.created" or "customer.subscription.updated" or "customer.subscription.deleted"
                        => await HandleSubscriptionAsync(obj, deleted: type.EndsWith(".deleted"), cancellationToken),
                    _ => $"Ignored: {type} events are not used."
                };

                // Saved together with the plan change, so an event is marked as handled only if its work was stored.
                _context.ProcessedWebhookEvents.Add(new ProcessedWebhookEvent
                {
                    Id = Guid.NewGuid(),
                    Provider = WebhookProvider.Stripe,
                    EventId = eventId,
                    ProcessedAt = _timeProvider.GetUtcNow().UtcDateTime
                });

                try
                {
                    await _context.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateException)
                {
                    // The same event arrived twice at the same moment.
                    _context.ChangeTracker.Clear();
                    if (!await IsProcessedAsync(eventId, cancellationToken))
                    {
                        throw;
                    }

                    return ServiceResult<string>.Ok("Already processed.");
                }

                return ServiceResult<string>.Ok(outcome);
            }
        }

        // The user paid: remember who the Stripe customer and subscription are. The plan itself is set by the
        // subscription events, which carry the price.
        private async Task<string> HandleCheckoutCompletedAsync(JsonElement session, CancellationToken cancellationToken)
        {
            if (Str(session, "mode") != "subscription" || !Guid.TryParse(Str(session, "client_reference_id"), out var workspaceId))
            {
                return "Ignored: not a PingBoard subscription.";
            }

            var workspace = await _context.Workspaces.FirstOrDefaultAsync(w => w.Id == workspaceId, cancellationToken);
            if (workspace is null)
            {
                return "Ignored: unknown workspace.";
            }

            workspace.StripeCustomerId = Str(session, "customer") ?? workspace.StripeCustomerId;
            workspace.StripeSubscriptionId ??= Str(session, "subscription");
            return "Subscription linked.";
        }

        private async Task<string> HandleSubscriptionAsync(JsonElement subscription, bool deleted, CancellationToken cancellationToken)
        {
            var subscriptionId = Str(subscription, "id");
            var customerId = Str(subscription, "customer");
            if (subscriptionId is null)
            {
                return "Ignored: no subscription id.";
            }

            var workspace = await FindWorkspaceAsync(subscription, subscriptionId, customerId, cancellationToken);
            if (workspace is null)
            {
                return "Ignored: unknown workspace.";
            }

            // An old subscription ending (or changing) must not touch the workspace's current one.
            if (workspace.StripeSubscriptionId is not null && workspace.StripeSubscriptionId != subscriptionId)
            {
                return "Ignored: not the current subscription.";
            }

            var status = deleted ? SubscriptionStatus.Canceled : MapStatus(Str(subscription, "status"));
            workspace.StripeCustomerId = customerId ?? workspace.StripeCustomerId;

            if (status is SubscriptionStatus.Canceled)
            {
                // A late event for a subscription that is already gone changes nothing.
                if (workspace.StripeSubscriptionId is null && workspace.SubscriptionStatus == SubscriptionStatus.Canceled)
                {
                    return "Ignored: already canceled.";
                }

                workspace.PlanId = PlanIds.Free;
                workspace.StripeSubscriptionId = null;
                workspace.SubscriptionStatus = SubscriptionStatus.Canceled;
                workspace.CurrentPeriodEnd = null;
                return "Subscription ended: back on the Free plan.";
            }

            // A late "updated" for a subscription that has already been ended must not bring it back.
            if (workspace.StripeSubscriptionId is null && workspace.SubscriptionStatus == SubscriptionStatus.Canceled)
            {
                return "Ignored: subscription was already ended.";
            }

            workspace.StripeSubscriptionId = subscriptionId;
            workspace.SubscriptionStatus = status;
            workspace.CurrentPeriodEnd = PeriodEnd(subscription) ?? workspace.CurrentPeriodEnd;

            // Paid, trialing and past-due (a grace period while Stripe retries the card) keep the paid plan.
            if (status is SubscriptionStatus.Active or SubscriptionStatus.Trialing or SubscriptionStatus.PastDue)
            {
                var planId = PlanForPrice(PriceId(subscription));
                if (planId is null)
                {
                    _logger.LogWarning("Stripe subscription {SubscriptionId} uses a price that matches no plan.", subscriptionId);
                }
                else
                {
                    workspace.PlanId = planId.Value;
                }
            }

            return "Subscription updated.";
        }

        private async Task<Workspace?> FindWorkspaceAsync(JsonElement subscription, string subscriptionId, string? customerId, CancellationToken cancellationToken)
        {
            if (subscription.TryGetProperty("metadata", out var metadata) && Guid.TryParse(Str(metadata, "workspace_id"), out var workspaceId))
            {
                var byMetadata = await _context.Workspaces.FirstOrDefaultAsync(w => w.Id == workspaceId, cancellationToken);
                if (byMetadata is not null)
                {
                    return byMetadata;
                }
            }

            return await _context.Workspaces.FirstOrDefaultAsync(
                w => w.StripeSubscriptionId == subscriptionId || (customerId != null && w.StripeCustomerId == customerId), cancellationToken);
        }

        private Guid? PlanForPrice(string? priceId)
        {
            if (string.IsNullOrEmpty(priceId))
            {
                return null;
            }

            if (priceId == _settings.ProPriceId)
            {
                return PlanIds.Pro;
            }

            return priceId == _settings.BusinessPriceId ? PlanIds.Business : null;
        }

        private static SubscriptionStatus MapStatus(string? status) => status switch
        {
            "active" => SubscriptionStatus.Active,
            "trialing" => SubscriptionStatus.Trialing,
            "past_due" or "unpaid" or "paused" => SubscriptionStatus.PastDue,
            "canceled" or "incomplete_expired" => SubscriptionStatus.Canceled,
            _ => SubscriptionStatus.Incomplete
        };

        private static string? PriceId(JsonElement subscription) =>
            FirstItem(subscription) is { } item && item.TryGetProperty("price", out var price) ? Str(price, "id") : null;

        // Newer Stripe versions put the period on the item, older ones on the subscription.
        private static DateTime? PeriodEnd(JsonElement subscription)
        {
            var seconds = Long(subscription, "current_period_end") ?? (FirstItem(subscription) is { } item ? Long(item, "current_period_end") : null);
            return seconds is null ? null : DateTimeOffset.FromUnixTimeSeconds(seconds.Value).UtcDateTime;
        }

        private static JsonElement? FirstItem(JsonElement subscription) =>
            subscription.TryGetProperty("items", out var items) && items.TryGetProperty("data", out var data)
                && data.ValueKind == JsonValueKind.Array && data.GetArrayLength() > 0
                ? data[0]
                : null;

        private static string? Str(JsonElement element, string name) =>
            element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;

        private static long? Long(JsonElement element, string name) =>
            element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number)
                ? number
                : null;

        private Task<bool> IsProcessedAsync(string eventId, CancellationToken cancellationToken) =>
            _context.ProcessedWebhookEvents.AnyAsync(e => e.Provider == WebhookProvider.Stripe && e.EventId == eventId, cancellationToken);
    }
}
