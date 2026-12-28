using API.Utilities;

namespace API.Services.Interfaces
{
    // Handles the events Stripe sends about subscriptions, so a workspace's plan follows what was paid for.
    public interface IStripeWebhookService
    {
        Task<ServiceResult<string>> HandleAsync(string? signature, byte[] body, CancellationToken cancellationToken = default);
    }
}
