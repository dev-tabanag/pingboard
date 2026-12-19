using API.Utilities;

namespace API.Services.Interfaces
{
    public interface IGitHubWebhookService
    {
        // Verifies and processes one webhook call for a connected repository. The result says what was done, which
        // GitHub shows next to the delivery.
        Task<ServiceResult<string>> HandleAsync(Guid repositoryId, string? eventName, string? deliveryId, string? signature, string? contentType, byte[] body, CancellationToken cancellationToken = default);
    }
}
