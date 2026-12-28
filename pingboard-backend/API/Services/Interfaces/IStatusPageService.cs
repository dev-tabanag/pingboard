using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // Managing a workspace's status pages. Members can look, Owners and Admins can change.
    public interface IStatusPageService
    {
        Task<ServiceResult<List<StatusPageResponseModel>>> GetAllAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        Task<ServiceResult<StatusPageResponseModel>> CreateAsync(Guid userId, Guid workspaceId, StatusPageRequestModel request, CancellationToken cancellationToken = default);

        Task<ServiceResult<StatusPageResponseModel>> UpdateAsync(Guid userId, Guid workspaceId, Guid statusPageId, StatusPageRequestModel request, CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteAsync(Guid userId, Guid workspaceId, Guid statusPageId, CancellationToken cancellationToken = default);

        // What visitors would see, also while the page is private.
        Task<ServiceResult<PublicStatusPageModel>> PreviewAsync(Guid userId, Guid workspaceId, Guid statusPageId, CancellationToken cancellationToken = default);
    }
}
