using API.Models;
using DataAccess.Entities;

namespace API.Utilities
{
    // Used by both the workspaces and the invitations services (accepting an invitation returns the workspace).
    public static class WorkspaceMapper
    {
        // Maps a membership (with its Workspace and Plan loaded) to the model that is safe to return.
        // `minIntervalSeconds` is the effective minimum (see PlanLimitSettings.GetMinIntervalSeconds).
        public static WorkspaceResponseModel ToResponse(WorkspaceMember member, int minIntervalSeconds)
        {
            var workspace = member.Workspace!;

            return new WorkspaceResponseModel
            {
                Id = workspace.Id,
                Name = workspace.Name!,
                Role = member.Role,
                PlanName = workspace.Plan!.Name!,
                MaxMonitors = workspace.Plan.MaxMonitors,
                MinIntervalSeconds = minIntervalSeconds,
                CreatedAt = workspace.CreatedAt
            };
        }
    }
}
