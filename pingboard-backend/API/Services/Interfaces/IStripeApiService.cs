using API.Utilities;

namespace API.Services.Interfaces
{
    // The two Stripe calls PingBoard makes. Each returns the address to send the user to.
    public interface IStripeApiService
    {
        Task<ServiceResult<string>> CreateCheckoutSessionAsync(string priceId, Guid workspaceId, string? customerId, string successUrl, string cancelUrl, CancellationToken cancellationToken = default);

        Task<ServiceResult<string>> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken cancellationToken = default);
    }
}
