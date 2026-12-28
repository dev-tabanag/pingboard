using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    // One monitor on a status page, both when saving and when reading.
    public class StatusPageMonitorModel
    {
        public Guid MonitorId { get; set; }

        // Shown on the page instead of the monitor's own name. Empty = use the monitor's name.
        [StringLength(200)]
        public string? DisplayName { get; set; }
    }
}
