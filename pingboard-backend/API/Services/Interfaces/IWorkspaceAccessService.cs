using API.Utilities;
using DataAccess.Entities;
using DataAccess.Enums;

namespace API.Services.Interfaces
{
    // The membership check. Every service that touches workspace-owned data (monitors, incidents, ...)
    // calls this first, so a user can never reach another workspace's data.
    public interface IWorkspaceAccessService
    {
        // Returns the user's membership (with Workspace and Plan loaded) if they belong to the workspace
        // and have at least the minimum role.
        // - Not a member (or no such workspace): NotFound, so the API never reveals which workspaces exist.
        // - Member with too low a role: Forbidden.
        Task<ServiceResult<WorkspaceMember>> GetMembershipAsync(
            Guid userId,
            Guid workspaceId,
            WorkspaceRole minimumRole = WorkspaceRole.Member,
            CancellationToken cancellationToken = default);
    }
}
