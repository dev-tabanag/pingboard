using System.ComponentModel.DataAnnotations;

namespace DataAccess.Entities
{
    // Composite primary key (MonitorId + Date) is configured in MonitorDailyStatConfiguration.
    // Rolled up from CheckResults once a day; used for 90-day uptime and long-range charts.
    public class MonitorDailyStat
    {
        [Required]
        public Guid MonitorId { get; set; }

        [Required]
        public DateOnly Date { get; set; }

        public int TotalChecks { get; set; }

        public int UpChecks { get; set; }

        public double AvgResponseTimeMs { get; set; }

        public int MaxResponseTimeMs { get; set; }

        public UptimeMonitor? Monitor { get; set; }
    }
}
