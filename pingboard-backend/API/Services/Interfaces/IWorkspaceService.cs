using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    public interface IWorkspaceService
    {
        // The workspaces the user belongs to.
        Task<List<WorkspaceResponseModel>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);

        // NotFound if the user is not a member.
        Task<ServiceResult<WorkspaceResponseModel>> GetByIdAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        // Creates a workspace on the Free plan and makes the user its Owner.
        Task<ServiceResult<WorkspaceResponseModel>> CreateAsync(Guid userId, CreateWorkspaceRequestModel request, CancellationToken cancellationToken = default);

        // Owner or Admin only.
        Task<ServiceResult<WorkspaceResponseModel>> UpdateAsync(Guid userId, Guid workspaceId, UpdateWorkspaceRequestModel request, CancellationToken cancellationToken = default);

        // Owner only. Deletes everything the workspace owns.
        Task<ServiceResult> DeleteAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);
    }
}
