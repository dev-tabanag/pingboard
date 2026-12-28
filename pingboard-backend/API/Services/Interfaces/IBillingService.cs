using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // Plans and subscription of one workspace. Owners and Admins can look; only the Owner can change the plan.
    public interface IBillingService
    {
        Task<ServiceResult<BillingResponseModel>> GetAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        Task<ServiceResult<BillingLinkResponseModel>> CreateCheckoutAsync(Guid userId, Guid workspaceId, Guid planId, CancellationToken cancellationToken = default);

        Task<ServiceResult<BillingLinkResponseModel>> CreatePortalAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);
    }
}
