using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    public class MaintenanceWindowModel
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        // Null = every monitor.
        public Guid? MonitorId { get; set; }

        public string? MonitorName { get; set; }

        public DateTime StartsAt { get; set; }

        public DateTime EndsAt { get; set; }

        // Upcoming, Active or Finished.
        public string Status { get; set; } = string.Empty;
    }

    public class CreateMaintenanceWindowRequestModel
    {
        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        // Leave out for every monitor of the workspace.
        public Guid? MonitorId { get; set; }

        [Required]
        public DateTime? StartsAt { get; set; }

        [Required]
        public DateTime? EndsAt { get; set; }
    }
}
