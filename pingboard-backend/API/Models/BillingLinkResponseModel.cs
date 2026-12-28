namespace API.Models
{
    public class BillingLinkResponseModel
    {
        // A Stripe page to send the browser to.
        public string Url { get; set; } = string.Empty;
    }
}
