using System.ComponentModel.DataAnnotations;

namespace DataAccess.Entities
{
    public class StatusPage
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid WorkspaceId { get; set; }

        [Required]
        [MaxLength(100)]
        public string? Slug { get; set; }

        [Required]
        [MaxLength(200)]
        public string? Title { get; set; }

        public bool IsPublic { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        public Workspace? Workspace { get; set; }
        public ICollection<StatusPageMonitor> StatusPageMonitors { get; set; } = new List<StatusPageMonitor>();
    }
}
