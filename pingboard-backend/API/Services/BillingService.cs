using API.Models;
using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using DataAccess;
using DataAccess.Constants;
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
        private readonly FrontendSettings _frontend;

        public BillingService(
            ApplicationDbContext context,
            IWorkspaceAccessService accessService,
            IStripeApiService stripe,
            IOptions<StripeSettings> settings,
            IOptions<FrontendSettings> frontend)
        {
            _context = context;
            _accessService = accessService;
            _stripe = stripe;
            _settings = settings.Value;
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
                IsConfigured = _settings.IsConfigured,
                CurrentPlanId = workspace.PlanId,
                SubscriptionStatus = workspace.SubscriptionStatus,
                CurrentPeriodEnd = workspace.CurrentPeriodEnd,
                HasCustomer = workspace.StripeCustomerId is not null,
                IsOwner = access.Value.Role == WorkspaceRole.Owner,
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
                    CanSubscribe = _settings.IsConfigured && PriceFor(p.Id) is not null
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
