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

        public List<AdminPlanCountModel> WorkspacesByPlan { get; set; } = [];
    }

    public class AdminPlanCountModel
    {
        public string PlanName { get; set; } = string.Empty;

        public int Count { get; set; }
    }
}
