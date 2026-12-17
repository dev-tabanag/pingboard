using API.Models;
using API.Utilities;
using DataAccess.Enums;

namespace API.Services.Interfaces
{
    public interface IWorkspaceMemberService
    {
        // Every member of the workspace. Any member can see the list.
        Task<ServiceResult<List<WorkspaceMemberResponseModel>>> GetAllAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        // Owner only. The new role must be Admin or Member, and the Owner's own role cannot be changed.
        Task<ServiceResult<WorkspaceMemberResponseModel>> UpdateRoleAsync(Guid userId, Guid workspaceId, Guid memberUserId, WorkspaceRole role, CancellationToken cancellationToken = default);

        // Removes a member. Anyone except the Owner can leave (memberUserId = themselves). Admins and Owners can remove
        // Members, and only the Owner can remove an Admin. The Owner can never be removed.
        Task<ServiceResult> RemoveAsync(Guid userId, Guid workspaceId, Guid memberUserId, CancellationToken cancellationToken = default);
    }
}
