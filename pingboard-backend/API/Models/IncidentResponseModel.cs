using System.Text.Json.Serialization;
using DataAccess.Enums;

namespace API.Models
{
    public class IncidentResponseModel
    {
        public Guid Id { get; set; }

        public Guid MonitorId { get; set; }

        public string MonitorName { get; set; } = string.Empty;

        public string MonitorUrl { get; set; } = string.Empty;

        public DateTime StartedAt { get; set; }

        // Null while the incident is ongoing.
        public DateTime? ResolvedAt { get; set; }

        public bool IsOngoing { get; set; }

        // How long the incident lasted, or has lasted so far if it is ongoing.
        public long DurationSeconds { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CheckErrorType ErrorType { get; set; }

        public string? ErrorMessage { get; set; }

        // Null until GitHub deploys are connected (a later step) or when no deploy came shortly before the outage.
        public SuspectedDeployModel? SuspectedDeploy { get; set; }
    }
}
