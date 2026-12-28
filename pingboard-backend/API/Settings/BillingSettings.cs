namespace API.Settings
{
    // Bound from the "Billing" section. Demo mode gives the whole Billing flow without a payment provider: a fake
    // checkout that switches the plan, clearly labelled TEST. It is only on when it is set to true AND Stripe is not
    // configured, so a real server with Stripe keys can never hand out paid plans for free.
    public class BillingSettings
    {
        public const string SectionName = "Billing";

        public bool DemoMode { get; set; }
    }
}
