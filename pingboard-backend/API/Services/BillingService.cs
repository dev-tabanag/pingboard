using API.Models;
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
    public class BillingService : IBillingService
    {
        private static readonly ServiceError NotConfigured = ServiceError.BadRequest("Billing is not set up on this server.");

        private readonly ApplicationDbContext _context;
        private readonly IWorkspaceAccessService _accessService;
        private readonly IStripeApiService _stripe;
        private readonly StripeSettings _settings;
        private readonly BillingSettings _billing;
        private readonly TimeProvider _timeProvider;
        private readonly FrontendSettings _frontend;

        public BillingService(
            ApplicationDbContext context,
            IWorkspaceAccessService accessService,
            IStripeApiService stripe,
            IOptions<StripeSettings> settings,
            IOptions<BillingSettings> billing,
            TimeProvider timeProvider,
            IOptions<FrontendSettings> frontend)
        {
            _context = context;
            _accessService = accessService;
            _stripe = stripe;
            _settings = settings.Value;
            _billing = billing.Value;
            _timeProvider = timeProvider;
            _frontend = frontend.Value;
        }

        public async Task<ServiceResult<BillingResponseModel>> GetAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<BillingResponseModel>.Fail(access.Error!);
            }

            var workspace = access.Value!.Workspace!;
            var plans = await _context.Plans.AsNoTracking().OrderBy(p => p.PriceMonthly).ToListAsync(cancellationToken);

            return ServiceResult<BillingResponseModel>.Ok(new BillingResponseModel
            {
                IsConfigured = _settings.IsConfigured || IsDemo,
                IsDemo = IsDemo,
                CurrentPlanId = workspace.PlanId,
                SubscriptionStatus = workspace.SubscriptionStatus,
                CurrentPeriodEnd = workspace.CurrentPeriodEnd,
                HasCustomer = workspace.StripeCustomerId is not null,
                IsOwner = access.Value.Role == WorkspaceRole.Owner,
                TrialEndsAt = workspace.SubscriptionStatus == SubscriptionStatus.Trialing ? workspace.TrialEndsAt : null,
                CanStartTrial = IsDemo && workspace.TrialEndsAt is null && workspace.PlanId == PlanIds.Free && workspace.StripeSubscriptionId is null,
                TrialDays = TrialDays,
                Plans = plans.Select(p => new BillingPlanModel
                {
                    Id = p.Id,
                    Name = p.Name!,
                    PriceMonthly = p.PriceMonthly,
                    MaxMonitors = p.MaxMonitors,
                    MinIntervalSeconds = p.MinIntervalSeconds,
                    MaxMembers = p.MaxMembers,
                    MaxStatusPages = p.MaxStatusPages,
                    GitHubIntegration = p.GitHubIntegration,
                    CheckRetentionDays = p.CheckRetentionDays,
                    IsCurrent = p.Id == workspace.PlanId,
                    CanSubscribe = IsDemo ? p.PriceMonthly > 0 : _settings.IsConfigured && PriceFor(p.Id) is not null
                }).ToList()
            });
        }

        public async Task<ServiceResult<BillingLinkResponseModel>> CreateCheckoutAsync(Guid userId, Guid workspaceId, Guid planId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Owner, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<BillingLinkResponseModel>.Fail(access.Error!);
            }

            if (!_settings.IsConfigured)
            {
                return ServiceResult<BillingLinkResponseModel>.Fail(NotConfigured);
            }

            var priceId = PriceFor(planId);
            if (priceId is null)
            {
                return ServiceResult<BillingLinkResponseModel>.Fail(ServiceError.BadRequest("That plan can't be bought."));
            }

            var workspace = access.Value!.Workspace!;
            var hasSubscription = workspace.StripeSubscriptionId is not null
                && workspace.SubscriptionStatus is SubscriptionStatus.Active or SubscriptionStatus.Trialing or SubscriptionStatus.PastDue;
            if (hasSubscription)
            {
                return ServiceResult<BillingLinkResponseModel>.Fail(ServiceError.Conflict(
                    "This workspace already has a subscription. Use Manage billing to change or cancel it."));
            }

            var result = await _stripe.CreateCheckoutSessionAsync(
                priceId, workspaceId, workspace.StripeCustomerId, ReturnUrl("success"), ReturnUrl("cancelled"), cancellationToken);

            return ToLink(result);
        }

        public async Task<ServiceResult<BillingLinkResponseModel>> CreatePortalAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Owner, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<BillingLinkResponseModel>.Fail(access.Error!);
            }

            if (!_settings.IsConfigured)
            {
                return ServiceResult<BillingLinkResponseModel>.Fail(NotConfigured);
            }

            var customerId = access.Value!.Workspace!.StripeCustomerId;
            if (customerId is null)
            {
                return ServiceResult<BillingLinkResponseModel>.Fail(ServiceError.Conflict("This workspace has no subscription yet."));
            }

            return ToLink(await _stripe.CreatePortalSessionAsync(customerId, ReturnUrl(null), cancellationToken));
        }

        // Demo billing is on only without Stripe keys, so a real server can never hand out plans for free.
        private bool IsDemo => _billing.DemoMode && !_settings.IsConfigured;

        public const int TrialDays = 14;

        private static bool IsDemoSubscriptionId(string? id) => id is not null && id.StartsWith("demo_", StringComparison.Ordinal);

        public async Task<ServiceResult<BillingResponseModel>> DemoSubscribeAsync(Guid userId, Guid workspaceId, Guid planId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Owner, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<BillingResponseModel>.Fail(access.Error!);
            }

            if (!IsDemo)
            {
                return ServiceResult<BillingResponseModel>.Fail(ServiceError.BadRequest("Demo billing is not switched on."));
            }

            var workspace = access.Value!.Workspace!;
            if (workspace.StripeSubscriptionId is not null && !IsDemoSubscriptionId(workspace.StripeSubscriptionId))
            {
                return ServiceResult<BillingResponseModel>.Fail(ServiceError.Conflict("This workspace has a real subscription."));
            }

            var plan = await _context.Plans.FirstOrDefaultAsync(p => p.Id == planId && p.PriceMonthly > 0, cancellationToken);
            if (plan is null)
            {
                return ServiceResult<BillingResponseModel>.Fail(ServiceError.BadRequest("That plan can't be bought."));
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var from = workspace.Plan!.Name;
            workspace.PlanId = plan.Id;
            workspace.SubscriptionStatus = SubscriptionStatus.Active;
            workspace.StripeCustomerId ??= $"demo_cus_{workspace.Id:N}";
            workspace.StripeSubscriptionId ??= $"demo_sub_{Guid.NewGuid():N}";
            workspace.CurrentPeriodEnd = now.AddDays(30);

            _context.Invoices.Add(new Invoice
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspace.Id,
                Number = $"DEMO-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
                PlanName = plan.Name,
                Amount = plan.PriceMonthly,
                Currency = "USD",
                IsDemo = true,
                IssuedAt = now,
                PeriodStart = now,
                PeriodEnd = now.AddDays(30)
            });

            _context.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspace.Id,
                UserId = userId,
                Action = "billing.demo_subscribed",
                EntityType = "Workspace",
                EntityId = workspace.Id,
                Details = System.Text.Json.JsonSerializer.Serialize(new { from, to = plan.Name }),
                CreatedAt = now
            });
            await _context.SaveChangesAsync(cancellationToken);

            return await GetAsync(userId, workspaceId, cancellationToken);
        }

        public async Task<ServiceResult<List<InvoiceModel>>> GetInvoicesAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<List<InvoiceModel>>.Fail(access.Error!);
            }

            var invoices = await _context.Invoices.AsNoTracking()
                .Where(i => i.WorkspaceId == workspaceId)
                .OrderByDescending(i => i.IssuedAt)
                .Take(100)
                .Select(i => new InvoiceModel
                {
                    Id = i.Id,
                    Number = i.Number!,
                    PlanName = i.PlanName!,
                    Amount = i.Amount,
                    Currency = i.Currency,
                    IsDemo = i.IsDemo,
                    IssuedAt = i.IssuedAt,
                    PeriodStart = i.PeriodStart,
                    PeriodEnd = i.PeriodEnd
                })
                .ToListAsync(cancellationToken);

            return ServiceResult<List<InvoiceModel>>.Ok(invoices);
        }

        public async Task<ServiceResult<BillingResponseModel>> DemoStartTrialAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Owner, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<BillingResponseModel>.Fail(access.Error!);
            }

            if (!IsDemo)
            {
                return ServiceResult<BillingResponseModel>.Fail(ServiceError.BadRequest("Demo billing is not switched on."));
            }

            var workspace = access.Value!.Workspace!;
            if (workspace.TrialEndsAt is not null)
            {
                return ServiceResult<BillingResponseModel>.Fail(ServiceError.Conflict("This workspace has already used its free trial."));
            }

            if (workspace.PlanId != PlanIds.Free || workspace.StripeSubscriptionId is not null)
            {
                return ServiceResult<BillingResponseModel>.Fail(ServiceError.Conflict("A free trial is only for workspaces on the Free plan."));
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            workspace.PlanId = PlanIds.Pro;
            workspace.SubscriptionStatus = SubscriptionStatus.Trialing;
            workspace.TrialEndsAt = now.AddDays(TrialDays);

            _context.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspace.Id,
                UserId = userId,
                Action = "billing.trial_started",
                EntityType = "Workspace",
                EntityId = workspace.Id,
                Details = System.Text.Json.JsonSerializer.Serialize(new { plan = "Pro", days = TrialDays }),
                CreatedAt = now
            });
            await _context.SaveChangesAsync(cancellationToken);

            return await GetAsync(userId, workspaceId, cancellationToken);
        }

        public async Task<ServiceResult<BillingResponseModel>> DemoCancelAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Owner, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<BillingResponseModel>.Fail(access.Error!);
            }

            if (!IsDemo)
            {
                return ServiceResult<BillingResponseModel>.Fail(ServiceError.BadRequest("Demo billing is not switched on."));
            }

            var workspace = access.Value!.Workspace!;
            var isTrial = workspace.SubscriptionStatus == SubscriptionStatus.Trialing;
            if (!isTrial && !IsDemoSubscriptionId(workspace.StripeSubscriptionId))
            {
                return ServiceResult<BillingResponseModel>.Fail(ServiceError.Conflict("This workspace has no demo subscription or trial."));
            }

            var from = workspace.Plan!.Name;
            workspace.PlanId = PlanIds.Free;
            workspace.SubscriptionStatus = isTrial ? SubscriptionStatus.None : SubscriptionStatus.Canceled;
            workspace.StripeSubscriptionId = null;
            workspace.StripeCustomerId = null;
            workspace.CurrentPeriodEnd = null;

            _context.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspace.Id,
                UserId = userId,
                Action = "billing.demo_canceled",
                EntityType = "Workspace",
                EntityId = workspace.Id,
                Details = System.Text.Json.JsonSerializer.Serialize(new { from, to = "Free" }),
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
            });
            await _context.SaveChangesAsync(cancellationToken);

            return await GetAsync(userId, workspaceId, cancellationToken);
        }

        // The Stripe price of a paid plan, or null for Free and unset prices.
        private string? PriceFor(Guid planId)
        {
            var price = planId == PlanIds.Pro ? _settings.ProPriceId
                : planId == PlanIds.Business ? _settings.BusinessPriceId
                : null;
            return string.IsNullOrWhiteSpace(price) ? null : price;
        }

        private string ReturnUrl(string? checkout) =>
            $"{_frontend.BaseUrl.TrimEnd('/')}/billing" + (checkout is null ? "" : $"?checkout={checkout}");

        private static ServiceResult<BillingLinkResponseModel> ToLink(ServiceResult<string> result) =>
            result.IsSuccess
                ? ServiceResult<BillingLinkResponseModel>.Ok(new BillingLinkResponseModel { Url = result.Value! })
                : ServiceResult<BillingLinkResponseModel>.Fail(result.Error!);
    }
}
