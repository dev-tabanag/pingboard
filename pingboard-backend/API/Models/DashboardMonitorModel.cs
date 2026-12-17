using System.Text.Json.Serialization;
using DataAccess.Enums;

namespace API.Models
{
    // One monitor's row on the dashboard.
    public class DashboardMonitorModel
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Url { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public MonitorStatus CurrentStatus { get; set; }

        public DateTime? LastCheckedAt { get; set; }

        public bool HasOngoingIncident { get; set; }

        // Null when the monitor has no checks in the window.
        public double? Uptime24h { get; set; }

        public double? Uptime30d { get; set; }

        public int? AverageResponseTimeMs24h { get; set; }
    }
}
