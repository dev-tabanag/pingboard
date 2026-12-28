using System.Net.Http.Headers;
using System.Text.Json;
using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using Microsoft.Extensions.Options;

namespace API.Services
{
    public class StripeApiService : IStripeApiService
    {
        private readonly HttpClient _client;
        private readonly StripeSettings _settings;
        private readonly ILogger<StripeApiService> _logger;

        public StripeApiService(HttpClient client, IOptions<StripeSettings> settings, ILogger<StripeApiService> logger)
        {
            _settings = settings.Value;
            _logger = logger;
            _client = client;
            _client.BaseAddress = new Uri(_settings.ApiBaseUrl.TrimEnd('/') + "/");
            _client.Timeout = TimeSpan.FromSeconds(20);
        }

        public Task<ServiceResult<string>> CreateCheckoutSessionAsync(string priceId, Guid workspaceId, string? customerId, string successUrl, string cancelUrl, CancellationToken cancellationToken = default)
        {
            var form = new List<KeyValuePair<string, string>>
            {
                new("mode", "subscription"),
                new("line_items[0][price]", priceId),
                new("line_items[0][quantity]", "1"),
                new("client_reference_id", workspaceId.ToString()),
                // The subscription carries the workspace id, so its later events can be matched to the workspace.
                new("subscription_data[metadata][workspace_id]", workspaceId.ToString()),
                new("success_url", successUrl),
                new("cancel_url", cancelUrl)
            };
            if (customerId is not null)
            {
                form.Add(new("customer", customerId));
            }

            return PostAsync("v1/checkout/sessions", form, cancellationToken);
        }

        public Task<ServiceResult<string>> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken cancellationToken = default) =>
            PostAsync("v1/billing_portal/sessions",
            [
                new("customer", customerId),
                new("return_url", returnUrl)
            ], cancellationToken);

        private async Task<ServiceResult<string>> PostAsync(string path, List<KeyValuePair<string, string>> form, CancellationToken cancellationToken)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new FormUrlEncodedContent(form) };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.SecretKey);

                using var response = await _client.SendAsync(request, cancellationToken);
                var text = await response.Content.ReadAsStringAsync(cancellationToken);

                using var json = JsonDocument.Parse(text);
                if (response.IsSuccessStatusCode && json.RootElement.TryGetProperty("url", out var url) && url.GetString() is { Length: > 0 } address)
                {
                    return ServiceResult<string>.Ok(address);
                }

                var message = json.RootElement.TryGetProperty("error", out var error) && error.TryGetProperty("message", out var m)
                    ? m.GetString()
                    : null;
                _logger.LogWarning("Stripe {Path} answered {Status}: {Message}", path, (int)response.StatusCode, message);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
            {
                _logger.LogWarning(exception, "Calling Stripe {Path} failed.", path);
            }

            return ServiceResult<string>.Fail(ServiceError.BadRequest("Billing is not available right now. Try again in a moment."));
        }
    }
}
