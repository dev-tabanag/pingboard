using System.ComponentModel.DataAnnotations;
using DataAccess.Enums;

namespace DataAccess.Entities
{
    // Stored in the "Monitors" table. Not named "Monitor" because that clashes with System.Threading.Monitor.
    public class UptimeMonitor
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid WorkspaceId { get; set; }

        public Guid? GitHubRepositoryId { get; set; }

        [Required]
        [MaxLength(200)]
        public string? Name { get; set; }

        [Required]
        [MaxLength(2048)]
        public string? Url { get; set; }

        [Required]
        public MonitorHttpMethod Method { get; set; }

        // JSON object of header name/value pairs, stored as jsonb.
        public string? RequestHeaders { get; set; }

        public string? RequestBody { get; set; }

        public bool FollowRedirects { get; set; } = true;

        public int ExpectedStatusCode { get; set; }

        // When set, the page must contain this text (case-insensitive) for the check to pass.
        [MaxLength(200)]
        public string? ExpectedKeyword { get; set; }

        // When set (https only), the check fails once the SSL certificate expires within this many days.
        public int? SslExpiryWarnDays { get; set; }

        // What the last certificate probe found, and when. The certificate is probed every few hours, not on every check.
        public DateTime? SslExpiresAt { get; set; }

        public DateTime? SslCheckedAt { get; set; }

        public int IntervalSeconds { get; set; }

        public int TimeoutSeconds { get; set; }

        public bool IsActive { get; set; }

        [Required]
        public MonitorStatus CurrentStatus { get; set; }

        public int ConsecutiveFailures { get; set; }

        public DateTime? LastCheckedAt { get; set; }

        [Required]
        public DateTime NextCheckAt { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        public Workspace? Workspace { get; set; }
        public GitHubRepository? GitHubRepository { get; set; }
        public ICollection<CheckResult> CheckResults { get; set; } = new List<CheckResult>();
        public ICollection<MonitorDailyStat> DailyStats { get; set; } = new List<MonitorDailyStat>();
        public ICollection<Incident> Incidents { get; set; } = new List<Incident>();
        public ICollection<StatusPageMonitor> StatusPageMonitors { get; set; } = new List<StatusPageMonitor>();
    }
}
