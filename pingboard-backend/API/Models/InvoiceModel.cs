namespace API.Models
{
    public class InvoiceModel
    {
        public Guid Id { get; set; }

        public string Number { get; set; } = string.Empty;

        public string PlanName { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public string Currency { get; set; } = "USD";

        public bool IsDemo { get; set; }

        public DateTime IssuedAt { get; set; }

        public DateTime PeriodStart { get; set; }

        public DateTime PeriodEnd { get; set; }
    }
}
