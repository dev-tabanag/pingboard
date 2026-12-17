namespace API.Utilities
{
    // The rows that the statistics SQL returns. Plain data holders that EF fills from the column names.
    // SumMs/CountMs are the response times of the successful checks (so an average is SumMs / CountMs).

    // One hour of one monitor's checks.
    internal sealed class HourlyStatRow
    {
        public DateTime Bucket { get; set; }
        public int Total { get; set; }
        public int UpChecks { get; set; }
        public long SumMs { get; set; }
        public int CountMs { get; set; }
        public int MaxMs { get; set; }
    }

    // One UTC day of one monitor's checks.
    internal sealed class DailyStatRow
    {
        public Guid MonitorId { get; set; }
        public DateOnly Date { get; set; }
        public int Total { get; set; }
        public int UpChecks { get; set; }
        public long SumMs { get; set; }
        public int CountMs { get; set; }
        public int MaxMs { get; set; }
    }

    // All of one monitor's checks in a window.
    internal sealed class MonitorWindowRow
    {
        public Guid MonitorId { get; set; }
        public int Total { get; set; }
        public int UpChecks { get; set; }
        public long SumMs { get; set; }
        public int CountMs { get; set; }
    }
}
