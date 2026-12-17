using System.Text.Json.Serialization;
using DataAccess.Entities;
using DataAccess.Enums;

namespace API.Models
{
    public class WorkspaceResponseModel
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        // The signed-in user's role in this workspace.
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public WorkspaceRole Role { get; set; }

        public string PlanName { get; set; } = string.Empty;

        // The plan's limits that the UI needs to explain what is allowed.
        public int MaxMonitors { get; set; }

        public int MinIntervalSeconds { get; set; }

        public DateTime CreatedAt { get; set; }

        // Maps a membership (with its Workspace and Plan loaded) to the model that is safe to return.
        // `minIntervalSeconds` is the effective minimum (see PlanLimitSettings.GetMinIntervalSeconds).
        public static WorkspaceResponseModel FromMembership(WorkspaceMember member, int minIntervalSeconds)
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
