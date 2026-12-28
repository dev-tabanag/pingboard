using System.Text.Json.Serialization;
using DataAccess.Enums;

namespace API.Models
{
    public class BillingResponseModel
    {
        // False while no Stripe key is set: the page then explains that billing is off.
        public bool IsConfigured { get; set; }

        // True when billing is the built-in demo (a fake checkout, nothing is charged).
        public bool IsDemo { get; set; }

        public Guid CurrentPlanId { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SubscriptionStatus SubscriptionStatus { get; set; }

        public DateTime? CurrentPeriodEnd { get; set; }

        // True once the workspace has a Stripe customer, so the billing portal can be opened.
        public bool HasCustomer { get; set; }

        // True when only the owner can change the plan (the viewer is an admin).
        public bool IsOwner { get; set; }

        public List<BillingPlanModel> Plans { get; set; } = [];
    }
}
