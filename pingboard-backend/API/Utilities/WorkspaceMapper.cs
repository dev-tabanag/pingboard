using API.Models;
using API.Settings;
using DataAccess.Entities;

namespace API.Utilities
{
    // Used by both the workspaces and the invitations services (accepting an invitation returns the workspace).
    public static class WorkspaceMapper
    {
        // Maps a membership (with its Workspace and Plan loaded) to the model that is safe to return.
        // The limits come from `limits`, which knows which ones are switched off in development.
        public static WorkspaceResponseModel ToResponse(WorkspaceMember member, PlanLimitSettings limits)
        {
            var workspace = member.Workspace!;

            return new WorkspaceResponseModel
            {
                Id = workspace.Id,
                Name = workspace.Name!,
                Role = member.Role,
                PlanName = workspace.Plan!.Name!,
                MaxMonitors = workspace.Plan.MaxMonitors,
                MinIntervalSeconds = limits.GetMinIntervalSeconds(workspace.Plan),
                MaxStatusPages = workspace.Plan.MaxStatusPages,
                GitHubIntegration = limits.AllowsGitHub(workspace.Plan),
                CreatedAt = workspace.CreatedAt
            };
        }
    }
}
