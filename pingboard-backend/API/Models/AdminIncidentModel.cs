namespace API.Models
{
    // An incident of any workspace, for the admin's view of what is going wrong across the application.
    public class AdminIncidentModel
    {
        public Guid Id { get; set; }

        public string MonitorName { get; set; } = string.Empty;

        public string MonitorUrl { get; set; } = string.Empty;

        public Guid WorkspaceId { get; set; }

        public string WorkspaceName { get; set; } = string.Empty;

        public DateTime StartedAt { get; set; }

        // Null while the incident is ongoing.
        public DateTime? ResolvedAt { get; set; }

        public string ErrorType { get; set; } = string.Empty;

        public string? ErrorMessage { get; set; }
    }
}
