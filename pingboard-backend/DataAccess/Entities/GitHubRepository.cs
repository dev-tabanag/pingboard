using System.ComponentModel.DataAnnotations;

namespace DataAccess.Entities
{
    public class GitHubRepository
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid WorkspaceId { get; set; }

        [Required]
        [MaxLength(100)]
        public string? Owner { get; set; }

        [Required]
        [MaxLength(100)]
        public string? Name { get; set; }

        [Required]
        [MaxLength(255)]
        public string? TrackedBranch { get; set; } = "main";

        // Stored encrypted. Never save or log the plain-text secret.
        [Required]
        public string? WebhookSecret { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        public Workspace? Workspace { get; set; }
        public ICollection<UptimeMonitor> Monitors { get; set; } = new List<UptimeMonitor>();
        public ICollection<Deploy> Deploys { get; set; } = new List<Deploy>();
    }
}
