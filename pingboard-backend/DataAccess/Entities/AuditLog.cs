using System.ComponentModel.DataAnnotations;

namespace DataAccess.Entities
{
    public class AuditLog
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        // Null for actions that belong to no workspace (e.g. a platform admin suspending a user).
        public Guid? WorkspaceId { get; set; }

        public Guid? UserId { get; set; }

        [Required]
        [MaxLength(100)]
        public string? Action { get; set; }

        [Required]
        [MaxLength(100)]
        public string? EntityType { get; set; }

        public Guid? EntityId { get; set; }

        // JSON describing the change, stored as jsonb.
        [Required]
        public string? Details { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        public Workspace? Workspace { get; set; }
        public User? User { get; set; }
    }
}
