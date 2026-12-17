using System.Text.Json.Serialization;

namespace API.Models
{
    // A monitor's statistics over one range: the numbers, the response-time chart and the daily uptime strip.
    public class MonitorStatsModel
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public MonitorStatsRangeModel Range { get; set; }

        // The window the numbers cover, in UTC.
        public DateTime From { get; set; }

        public DateTime To { get; set; }

        // Share of checks that were up, 0-100. Null when there are no checks in the range.
        public double? UptimePercent { get; set; }

        public int TotalChecks { get; set; }

        public int FailedChecks { get; set; }

        // Over the successful checks. Null when there are none.
        public int? AverageResponseTimeMs { get; set; }

        public int? MaxResponseTimeMs { get; set; }

        // 95% of successful checks were faster than this. Only for Last24Hours and Last7Days (needs the raw checks,
        // which the daily statistics don't keep), null for the longer ranges.
        public int? P95ResponseTimeMs { get; set; }

        // Incidents that overlap the range, and how long the monitor was down because of them (ongoing ones count up to now).
        public int IncidentCount { get; set; }

        public long DowntimeSeconds { get; set; }

        // Oldest first. Hourly for Last24Hours, every 6 hours for Last7Days, daily for the longer ranges.
        public List<ResponseTimePointModel> ResponseTimes { get; set; } = [];

        // Oldest first, one per day, ending with today: the last 30 days (90 for Last90Days), whatever the range.
        public List<DailyUptimeModel> DailyUptime { get; set; } = [];
    }
}
