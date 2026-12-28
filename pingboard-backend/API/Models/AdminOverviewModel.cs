namespace API.Models
{
    public class AdminOverviewModel
    {
        public int Users { get; set; }

        public int UsersLast7Days { get; set; }

        public int Workspaces { get; set; }

        public int PaidWorkspaces { get; set; }

        public int Monitors { get; set; }

        public int ActiveMonitors { get; set; }

        public int OngoingIncidents { get; set; }

        public int IncidentsLast24Hours { get; set; }

        public int SuspendedUsers { get; set; }

        // People who signed in or refreshed a session in the last 7 days.
        public int ActiveUsersLast7Days { get; set; }

        // The last 30 days, one entry per day (zero days included).
        public List<AdminDayCountModel> SignupsByDay { get; set; } = [];

        public List<AdminDayCountModel> IncidentsByDay { get; set; } = [];

        // The last 14 days of checks across all monitors.
        public List<AdminDayChecksModel> ChecksByDay { get; set; } = [];

        public List<AdminUserModel> RecentUsers { get; set; } = [];

        public List<AdminIncidentModel> RecentIncidents { get; set; } = [];

        public List<AdminPlanCountModel> WorkspacesByPlan { get; set; } = [];
    }

    public class AdminPlanCountModel
    {
        public string PlanName { get; set; } = string.Empty;

        public int Count { get; set; }
    }
}
