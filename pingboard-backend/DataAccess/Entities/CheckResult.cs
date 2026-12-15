using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DataAccess.Enums;

namespace DataAccess.Entities
{
    public class CheckResult
    {
        [Required]
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        [Required]
        public Guid MonitorId { get; set; }

        [Required]
        public DateTime CheckedAt { get; set; }

        public bool IsUp { get; set; }

        public int? StatusCode { get; set; }

        public int? ResponseTimeMs { get; set; }

        [Required]
        public CheckErrorType ErrorType { get; set; }

        public string? ErrorMessage { get; set; }

        public UptimeMonitor? Monitor { get; set; }
    }
}
