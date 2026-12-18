using System.ComponentModel.DataAnnotations;
using DataAccess.Enums;

namespace DataAccess.Entities
{
    // One alert for one channel. It is saved together with the incident as "waiting to be sent", and the alert worker
    // fills in how sending it went.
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

        // How many times sending has been tried.
        public int Attempts { get; set; }

        // When to try (again). Null once there is nothing left to do: sent, given up or skipped.
        public DateTime? NextAttemptAt { get; set; }

        // The last time sending was tried. Null while it has not been tried yet.
        public DateTime? SentAt { get; set; }

        public Incident? Incident { get; set; }
        public AlertChannel? AlertChannel { get; set; }
    }
}
