using System.ComponentModel.DataAnnotations;
using DataAccess.Enums;

namespace DataAccess.Entities
{
    public class Invitation
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid WorkspaceId { get; set; }

        [Required]
        [MaxLength(320)]
        public string? Email { get; set; }

        [Required]
        public WorkspaceRole Role { get; set; }

        [Required]
        [MaxLength(128)]
        public string? TokenHash { get; set; }

        [Required]
        public Guid InvitedByUserId { get; set; }

        [Required]
        public DateTime ExpiresAt { get; set; }

        public DateTime? AcceptedAt { get; set; }

        public Workspace? Workspace { get; set; }
        public User? InvitedByUser { get; set; }
    }
}
