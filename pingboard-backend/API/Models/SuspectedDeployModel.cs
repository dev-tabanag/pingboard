using System.Text.Json.Serialization;
using DataAccess.Enums;

namespace API.Models
{
    // The deploy an incident is linked to, just enough to show "went down 3 minutes after commit a1b2c3d by Angel".
    public class SuspectedDeployModel
    {
        public Guid Id { get; set; }

        public string CommitSha { get; set; } = string.Empty;

        public string CommitMessage { get; set; } = string.Empty;

        public string AuthorName { get; set; } = string.Empty;

        public string Branch { get; set; } = string.Empty;

        public string CommitUrl { get; set; } = string.Empty;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public DeploySource Source { get; set; }

        public DateTime DeployedAt { get; set; }
    }
}
