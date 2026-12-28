namespace API.Models
{
    public class BillingPlanModel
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

        public bool IsCurrent { get; set; }

        // True when this paid plan has a Stripe price set up.
        public bool CanSubscribe { get; set; }
    }
}
