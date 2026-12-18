namespace API.Models
{
    public class AlertChannelResponseModel
    {
        public Guid Id { get; set; }

        public string Email { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        // The last time an alert was sent to this address, and whether it worked. Both null if none was tried yet.
        public DateTime? LastAlertAt { get; set; }

        public bool? LastAlertSucceeded { get; set; }
    }
}
