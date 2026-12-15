using System.ComponentModel.DataAnnotations;
using DataAccess.Enums;

namespace DataAccess.Entities
{
    public class Incident
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid MonitorId { get; set; }

        public Guid? SuspectedDeployId { get; set; }

        [Required]
        public DateTime StartedAt { get; set; }

        // null means the incident is still ongoing.
        public DateTime? ResolvedAt { get; set; }

        [Required]
        public CheckErrorType ErrorType { get; set; }

        public string? ErrorMessage { get; set; }

        public UptimeMonitor? Monitor { get; set; }
        public Deploy? SuspectedDeploy { get; set; }
        public ICollection<AlertLog> AlertLogs { get; set; } = new List<AlertLog>();
    }
}
