using System.ComponentModel.DataAnnotations;
using DataAccess.Enums;

namespace DataAccess.Entities
{
    public class AlertLog
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid IncidentId { get; set; }

        [Required]
        public Guid AlertChannelId { get; set; }

        [Required]
        public AlertEvent Event { get; set; }

        public bool Success { get; set; }

        public string? Error { get; set; }

        [Required]
        public DateTime SentAt { get; set; }

        public Incident? Incident { get; set; }
        public AlertChannel? AlertChannel { get; set; }
    }
}
