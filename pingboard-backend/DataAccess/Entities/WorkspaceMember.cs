using System.ComponentModel.DataAnnotations;
using DataAccess.Enums;

namespace DataAccess.Entities
{
    // Composite primary key (WorkspaceId + UserId) is configured in WorkspaceMemberConfiguration.
    public class WorkspaceMember
    {
        [Required]
        public Guid WorkspaceId { get; set; }

        [Required]
        public Guid UserId { get; set; }

        [Required]
        public WorkspaceRole Role { get; set; }

        [Required]
        public DateTime JoinedAt { get; set; }

        public Workspace? Workspace { get; set; }
        public User? User { get; set; }
    }
}
