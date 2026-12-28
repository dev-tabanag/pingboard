namespace API.Models
{
    public class AlertChannelResponseModel
    {
        public Guid Id { get; set; }

        // "Email", "Webhook" or "Discord".
        public string Type { get; set; } = string.Empty;

        // The email address. For a webhook or Discord channel only the host is shown: the full URL holds a secret.
        public string Target { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        // The last time an alert was sent to this channel, and whether it worked. Both null if none was tried yet.
        public DateTime? LastAlertAt { get; set; }

        public bool? LastAlertSucceeded { get; set; }
    }
}
