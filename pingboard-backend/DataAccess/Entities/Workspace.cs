using System.ComponentModel.DataAnnotations;
using DataAccess.Enums;

namespace DataAccess.Entities
{
    public class Workspace
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string? Name { get; set; }

        [Required]
        public Guid PlanId { get; set; }

        [MaxLength(100)]
        public string? StripeCustomerId { get; set; }

        [MaxLength(100)]
        public string? StripeSubscriptionId { get; set; }

        [Required]
        public SubscriptionStatus SubscriptionStatus { get; set; }

        public DateTime? CurrentPeriodEnd { get; set; }

        // When the free trial ends. Stays set afterwards, so a workspace can only have one trial.
        public DateTime? TrialEndsAt { get; set; }

        // Quiet hours: alerts that come up between these two times of day wait until the end. Minutes after midnight in
        // the workspace's own time (UTC plus QuietHoursUtcOffsetMinutes). Null means no quiet hours.
        public int? QuietHoursStartMinute { get; set; }

        public int? QuietHoursEndMinute { get; set; }

        public int QuietHoursUtcOffsetMinutes { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        public Plan? Plan { get; set; }
        public ICollection<WorkspaceMember> Members { get; set; } = new List<WorkspaceMember>();
        public ICollection<Invitation> Invitations { get; set; } = new List<Invitation>();
        public ICollection<UptimeMonitor> Monitors { get; set; } = new List<UptimeMonitor>();
        public ICollection<GitHubRepository> GitHubRepositories { get; set; } = new List<GitHubRepository>();
        public ICollection<AlertChannel> AlertChannels { get; set; } = new List<AlertChannel>();
        public ICollection<StatusPage> StatusPages { get; set; } = new List<StatusPage>();
        public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
        public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
        public ICollection<MaintenanceWindow> MaintenanceWindows { get; set; } = new List<MaintenanceWindow>();
    }
}
