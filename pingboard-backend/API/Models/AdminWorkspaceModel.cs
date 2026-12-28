namespace API.Models
{
    public class AdminWorkspaceModel
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public Guid PlanId { get; set; }

        public string PlanName { get; set; } = string.Empty;

        public string SubscriptionStatus { get; set; } = string.Empty;

        // True when Stripe manages the plan, so it can't be changed by hand here.
        public bool HasSubscription { get; set; }

        // True when the subscription comes from the built-in demo billing, not from Stripe.
        public bool IsDemoSubscription { get; set; }

        public string? OwnerEmail { get; set; }

        public int MemberCount { get; set; }

        public int MonitorCount { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
