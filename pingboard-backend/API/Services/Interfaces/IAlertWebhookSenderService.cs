namespace API.Services.Interfaces
{
    // Posts a JSON body to a webhook or Discord URL chosen by a workspace member. Internal addresses are refused.
    public interface IAlertWebhookSenderService
    {
        // Returns null when the receiver accepted it (2xx), otherwise a short reason.
        Task<string?> PostJsonAsync(Uri url, string json, CancellationToken cancellationToken = default);
    }
}
