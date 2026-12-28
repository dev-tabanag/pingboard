using System.ComponentModel.DataAnnotations;

namespace DataAccess.Entities
{
    // A planned period in which failing checks don't count: no incident is opened and no alert is sent.
    public class MaintenanceWindow
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid WorkspaceId { get; set; }

        // Null = every monitor of the workspace.
        public Guid? MonitorId { get; set; }

        [Required]
        [MaxLength(200)]
        public string? Name { get; set; }

        [Required]
        public DateTime StartsAt { get; set; }

        [Required]
        public DateTime EndsAt { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        public Workspace? Workspace { get; set; }
        public UptimeMonitor? Monitor { get; set; }
    }
}
