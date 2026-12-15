using System.ComponentModel.DataAnnotations;
using DataAccess.Enums;

namespace DataAccess.Entities
{
    public class AlertChannel
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid WorkspaceId { get; set; }

        [Required]
        public AlertChannelType Type { get; set; }

        // Email address, webhook URL, or Discord webhook URL depending on Type.
        [Required]
        [MaxLength(2048)]
        public string? Target { get; set; }

        public bool IsActive { get; set; }

        public Workspace? Workspace { get; set; }
        public ICollection<AlertLog> AlertLogs { get; set; } = new List<AlertLog>();
    }
}
