namespace API.Models
{
    public class GitHubRepositoryResponseModel
    {
        public Guid Id { get; set; }

        public string Owner { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string TrackedBranch { get; set; } = string.Empty;

        // The monitors whose outages are compared with this repository's deploys.
        public List<Guid> MonitorIds { get; set; } = [];

        // When GitHub last called successfully. Null means the webhook has not been set up yet.
        public DateTime? LastDeliveryAt { get; set; }

        public DateTime? LastDeployAt { get; set; }

        // The address to enter in GitHub. Only filled in for Owners and Admins.
        public string? WebhookUrl { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
