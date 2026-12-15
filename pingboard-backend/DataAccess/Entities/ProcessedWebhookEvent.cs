using System.ComponentModel.DataAnnotations;
using DataAccess.Enums;

namespace DataAccess.Entities
{
    // Remembers webhook deliveries we already handled so a retried webhook is never processed twice.
    public class ProcessedWebhookEvent
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        public WebhookProvider Provider { get; set; }

        // GitHub delivery ID (X-GitHub-Delivery) or Stripe event ID.
        [Required]
        [MaxLength(200)]
        public string? EventId { get; set; }

        [Required]
        public DateTime ProcessedAt { get; set; }
    }
}
