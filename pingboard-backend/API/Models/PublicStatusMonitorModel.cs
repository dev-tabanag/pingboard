using System.Text.Json.Serialization;

namespace API.Models
{
    public class PublicStatusMonitorModel
    {
        public string Name { get; set; } = string.Empty;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public PublicMonitorStatusModel Status { get; set; }

        // Over the last 90 days (UTC, today included). Null without checks.
        public double? UptimePercent90d { get; set; }

        // One entry per day for those 90 days, oldest first.
        public List<DailyUptimeModel> DailyUptime { get; set; } = [];
    }
}
