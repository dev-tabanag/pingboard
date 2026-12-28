using System.ComponentModel.DataAnnotations;

namespace DataAccess.Entities
{
    // A payment record shown on the Billing page. Only demo billing writes these (Stripe keeps its own invoices).
    public class Invoice
    {
        [Required]
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid WorkspaceId { get; set; }

        // Shown to the customer, for example DEMO-3F9A1C2B.
        [Required]
        [MaxLength(40)]
        public string? Number { get; set; }

        [Required]
        [MaxLength(100)]
        public string? PlanName { get; set; }

        public decimal Amount { get; set; }

        [Required]
        [MaxLength(3)]
        public string Currency { get; set; } = "USD";

        public bool IsDemo { get; set; }

        [Required]
        public DateTime IssuedAt { get; set; }

        [Required]
        public DateTime PeriodStart { get; set; }

        [Required]
        public DateTime PeriodEnd { get; set; }

        public Workspace? Workspace { get; set; }
    }
}
