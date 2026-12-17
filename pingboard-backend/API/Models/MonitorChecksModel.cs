namespace API.Models
{
    // What the monitor detail page shows: a summary of the last 24 hours and the most recent checks.
    public class MonitorChecksModel
    {
        // Share of checks that were up in the last 24 hours, 0-100. Null when there are none.
        public double? Uptime24h { get; set; }

        public int? AverageResponseTimeMs24h { get; set; }

        public int Checks24h { get; set; }

        // Average response time per hour for the last 24 hours, oldest first. Null for an hour with no successful check.
        public List<int?> HourlyResponseTimesMs { get; set; } = [];

        // Newest first.
        public List<CheckResultModel> Recent { get; set; } = [];
    }
}
