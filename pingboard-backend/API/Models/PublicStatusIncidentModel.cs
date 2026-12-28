namespace API.Models
{
    public class PublicStatusIncidentModel
    {
        // The name the monitor has on this page.
        public string MonitorName { get; set; } = string.Empty;

        public DateTime StartedAt { get; set; }

        // Null while ongoing.
        public DateTime? ResolvedAt { get; set; }

        // So far, if ongoing.
        public long DurationSeconds { get; set; }
    }
}
