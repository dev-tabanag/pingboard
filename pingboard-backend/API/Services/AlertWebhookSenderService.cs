using System.Net;
using System.Net.Sockets;
using System.Text;
using API.Services.Interfaces;
using API.Utilities;

namespace API.Services
{
    public class AlertWebhookSenderService : IAlertWebhookSenderService, IDisposable
    {
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

        private readonly ILogger<AlertWebhookSenderService> _logger;
        private readonly bool _allowInternalAddresses;
        private readonly HttpClient _client;

        public AlertWebhookSenderService(IHostEnvironment environment, ILogger<AlertWebhookSenderService> logger)
        {
            _logger = logger;
            _allowInternalAddresses = environment.IsDevelopment();

            var handler = new SocketsHttpHandler
            {
                // A redirect could point at an internal address, so none is followed.
                AllowAutoRedirect = false,
                UseCookies = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                ConnectTimeout = TimeSpan.FromSeconds(10),
                ConnectCallback = ConnectAsync
            };
            _client = new HttpClient(handler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
        }

        public async Task<string?> PostJsonAsync(Uri url, string json, CancellationToken cancellationToken = default)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(RequestTimeout);

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };
                request.Headers.UserAgent.ParseAdd("PingBoard-Alerts/1.0");

                using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                return response.IsSuccessStatusCode ? null : $"The receiver answered {(int)response.StatusCode}.";
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                return "The receiver did not answer within 10 seconds.";
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Posting an alert to {Host} failed.", url.Host);
                return exception.GetBaseException() is BlockedAddressException
                    ? "The address points to a private or internal network."
                    : "The receiver could not be reached.";
            }
        }

        // Resolves the name, refuses internal addresses, then connects to that exact address (no DNS rebinding).
        private async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
        {
            var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, cancellationToken);
            var allowed = _allowInternalAddresses
                ? addresses
                : addresses.Where(address => !MonitorInputValidator.IsInternalAddress(address)).ToArray();

            if (allowed.Length == 0)
            {
                throw new BlockedAddressException();
            }

            Exception? lastError = null;
            foreach (var address in allowed.OrderBy(a => a.AddressFamily == AddressFamily.InterNetwork ? 0 : 1))
            {
                var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                try
                {
                    await socket.ConnectAsync(new IPEndPoint(address, context.DnsEndPoint.Port), cancellationToken);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch (Exception exception)
                {
                    socket.Dispose();
                    lastError = exception;
                }
            }

            throw lastError ?? new BlockedAddressException();
        }

        public void Dispose() => _client.Dispose();

        private sealed class BlockedAddressException : Exception;
    }
}
