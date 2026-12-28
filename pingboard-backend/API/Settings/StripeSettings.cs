namespace API.Settings
{
    // Bound from the "Stripe" section. Billing is switched off while SecretKey is empty. Keep the keys in
    // user-secrets or Stripe__* environment variables, never in a file in the repo.
    public class StripeSettings
    {
        public const string SectionName = "Stripe";

        // Test-mode secret key (sk_test_...).
        public string SecretKey { get; set; } = string.Empty;

        // Signing secret of the webhook endpoint (whsec_...).
        public string WebhookSecret { get; set; } = string.Empty;

        // The recurring Stripe price of each paid plan (price_...).
        public string ProPriceId { get; set; } = string.Empty;

        public string BusinessPriceId { get; set; } = string.Empty;

        public string ApiBaseUrl { get; set; } = "https://api.stripe.com";

        public bool IsConfigured => !string.IsNullOrWhiteSpace(SecretKey);
    }
}
