namespace API.Models
{
    public class AdminPlanModel
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public decimal PriceMonthly { get; set; }

        public int MaxMonitors { get; set; }

        public int MinIntervalSeconds { get; set; }

        public int MaxMembers { get; set; }

        public int MaxStatusPages { get; set; }

        public bool GitHubIntegration { get; set; }

        public int CheckRetentionDays { get; set; }

        public int WorkspaceCount { get; set; }
    }
}
