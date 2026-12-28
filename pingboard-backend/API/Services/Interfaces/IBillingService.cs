using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // Plans and subscription of one workspace. Owners and Admins can look; only the Owner can change the plan.
    public interface IBillingService
    {
        Task<ServiceResult<BillingResponseModel>> GetAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        Task<ServiceResult<BillingLinkResponseModel>> CreateCheckoutAsync(Guid userId, Guid workspaceId, Guid planId, CancellationToken cancellationToken = default);

        // Demo billing only: moves the workspace to a paid plan (or between paid plans) without a payment.
        Task<ServiceResult<BillingResponseModel>> DemoSubscribeAsync(Guid userId, Guid workspaceId, Guid planId, CancellationToken cancellationToken = default);

        // Demo billing only: the workspace's payment records, newest first.
        Task<ServiceResult<List<InvoiceModel>>> GetInvoicesAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        // Demo billing only: a free trial of Pro, once per workspace, from the Free plan.
        Task<ServiceResult<BillingResponseModel>> DemoStartTrialAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        // Demo billing only: ends the demo subscription and goes back to the Free plan.
        Task<ServiceResult<BillingResponseModel>> DemoCancelAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        Task<ServiceResult<BillingLinkResponseModel>> CreatePortalAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);
    }
}
