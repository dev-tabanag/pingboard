namespace API.Models
{
    // One bar of the uptime strip: one UTC day.
    public class DailyUptimeModel
    {
        public DateOnly Date { get; set; }

        // Share of checks that were up that day, 0-100. Null when the monitor had no checks (paused, or not created yet).
        public double? UptimePercent { get; set; }

        public int TotalChecks { get; set; }
    }
}
