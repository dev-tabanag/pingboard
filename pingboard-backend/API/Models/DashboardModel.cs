namespace API.Models
{
    // Everything the workspace dashboard shows, in one call.
    public class DashboardModel
    {
        public DashboardCountsModel Monitors { get; set; } = new();

        // Average of the monitors' uptime (each monitor counts the same, however often it is checked). Null when no
        // monitor has checks in the window.
        public double? Uptime24h { get; set; }

        public double? Uptime30d { get; set; }

        // Average over all successful checks of the last 24 hours.
        public int? AverageResponseTimeMs24h { get; set; }

        public int OngoingIncidentCount { get; set; }

        // Incidents that started in the last 30 days.
        public int IncidentsLast30Days { get; set; }

        // The newest ongoing incidents, at most 5. The incidents list has the rest.
        public List<IncidentResponseModel> OngoingIncidents { get; set; } = [];

        // Oldest monitor first.
        public List<DashboardMonitorModel> MonitorList { get; set; } = [];
    }
}
