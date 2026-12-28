using System.Text.Json.Serialization;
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

        public int MaxStatusPages { get; set; }

        public bool GitHubIntegration { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
