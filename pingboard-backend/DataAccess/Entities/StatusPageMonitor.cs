using System.ComponentModel.DataAnnotations;

namespace DataAccess.Entities
{
    // Composite primary key (StatusPageId + MonitorId) is configured in StatusPageMonitorConfiguration.
    public class StatusPageMonitor
    {
        [Required]
        public Guid StatusPageId { get; set; }

        [Required]
        public Guid MonitorId { get; set; }

        // Overrides the monitor's own name on the public page when set.
        [MaxLength(200)]
        public string? DisplayName { get; set; }

        public int SortOrder { get; set; }

        public StatusPage? StatusPage { get; set; }
        public UptimeMonitor? Monitor { get; set; }
    }
}
