using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Text.Json;
using API.Services.Interfaces;
using API.Utilities;
using DataAccess.Entities;
using DataAccess.Enums;

namespace API.Services
{
    public class MonitorCheckerService : IMonitorCheckerService, IDisposable
    {
        private const int MaxRedirects = 5;
        private const int MaxMessageLength = 300;
        private static readonly TimeSpan PerAddressConnectTimeout = TimeSpan.FromSeconds(5);

        private readonly ILogger<MonitorCheckerService> _logger;
        private readonly bool _allowInternalAddresses;

        // The redirect setting is per client, so there is one client for each choice. Both are shared and reused.
        private readonly HttpClient _followingClient;
        private readonly HttpClient _nonFollowingClient;

        public MonitorCheckerService(IHostEnvironment environment, ILogger<MonitorCheckerService> logger)
        {
            _logger = logger;

            // Development may monitor apps on your own machine; everywhere else internal addresses are refused.
            _allowInternalAddresses = environment.IsDevelopment();

            _followingClient = CreateClient(followRedirects: true);
            _nonFollowingClient = CreateClient(followRedirects: false);
        }

        public async Task<CheckOutcome> CheckAsync(UptimeMonitor monitor, CancellationToken cancellationToken)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(monitor.TimeoutSeconds));

            var stopwatch = Stopwatch.StartNew();

            try
            {
                using var request = BuildRequest(monitor);
                var client = monitor.FollowRedirects ? _followingClient : _nonFollowingClient;

                // Only the headers are needed to know the status, so the body is not downloaded.
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                var elapsedMs = (int)stopwatch.ElapsedMilliseconds;
                var statusCode = (int)response.StatusCode;

                if (statusCode == monitor.ExpectedStatusCode)
                {
                    return new CheckOutcome(true, statusCode, elapsedMs, CheckErrorType.None, null);
                }

                return new CheckOutcome(false, statusCode, elapsedMs, CheckErrorType.UnexpectedStatus,
                    $"Expected status {monitor.ExpectedStatusCode} but got {statusCode}.");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // The app is shutting down: this is not a failed check, so do not record it.
                throw;
            }
            catch (OperationCanceledException)
            {
                return new CheckOutcome(false, null, null, CheckErrorType.Timeout,
                    $"No response within {monitor.TimeoutSeconds} seconds.");
            }
            catch (Exception exception)
            {
                return Classify(exception, monitor);
            }
        }

        private HttpClient CreateClient(bool followRedirects)
        {
            var handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = followRedirects,
                MaxAutomaticRedirections = MaxRedirects,
                UseCookies = false,
                AutomaticDecompression = DecompressionMethods.All,
                // Pooled connections are dropped now and then, so a changed DNS answer is picked up and checked again.
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                ConnectTimeout = TimeSpan.FromSeconds(60),
                ConnectCallback = ConnectAsync,
                // Certificates are validated normally: a bad or expired certificate is a failed check.
                SslOptions = new SslClientAuthenticationOptions()
            };

            // Each request sets its own timeout, so the client itself never times out.
            return new HttpClient(handler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
        }

        // Opens every connection, including the ones for redirects. The name is resolved here and the address is
        // checked, then the socket connects to that exact address, so a public name that points at a private
        // address (DNS rebinding) is refused.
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

            // IPv4 first: a host without working IPv6 would otherwise hang on a site's first (IPv6) address. Each address
            // gets a few seconds at most, so one dead address cannot use up the whole timeout.
            Exception? lastError = null;
            foreach (var address in allowed.OrderBy(a => a.AddressFamily == AddressFamily.InterNetwork ? 0 : 1))
            {
                using var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                attempt.CancelAfter(PerAddressConnectTimeout);

                var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                try
                {
                    await socket.ConnectAsync(new IPEndPoint(address, context.DnsEndPoint.Port), attempt.Token);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch (Exception exception)
                {
                    socket.Dispose();
                    cancellationToken.ThrowIfCancellationRequested();
                    lastError = exception;
                }
            }

            throw lastError!;
        }

        private static HttpRequestMessage BuildRequest(UptimeMonitor monitor)
        {
            var method = monitor.Method switch
            {
                MonitorHttpMethod.Head => HttpMethod.Head,
                MonitorHttpMethod.Post => HttpMethod.Post,
                _ => HttpMethod.Get
            };

            var request = new HttpRequestMessage(method, monitor.Url);
            request.Headers.UserAgent.ParseAdd("PingBoard-Monitor/1.0");

            if (monitor.Method == MonitorHttpMethod.Post && !string.IsNullOrEmpty(monitor.RequestBody))
            {
                request.Content = new StringContent(monitor.RequestBody, Encoding.UTF8);
            }

            if (!string.IsNullOrEmpty(monitor.RequestHeaders))
            {
                var headers = JsonSerializer.Deserialize<Dictionary<string, string>>(monitor.RequestHeaders) ?? [];
                foreach (var (name, value) in headers)
                {
                    if (name.Equals("User-Agent", StringComparison.OrdinalIgnoreCase))
                    {
                        request.Headers.UserAgent.Clear();
                    }

                    // Content-* headers belong to the body; everything else goes on the request.
                    if (request.Content is not null && name.StartsWith("Content-", StringComparison.OrdinalIgnoreCase))
                    {
                        request.Content.Headers.Remove(name);
                        request.Content.Headers.TryAddWithoutValidation(name, value);
                    }
                    else
                    {
                        request.Headers.Remove(name);
                        request.Headers.TryAddWithoutValidation(name, value);
                    }
                }
            }

            return request;
        }

        // Turns an exception from the HTTP stack into an error type and a short message for the dashboard.
        private CheckOutcome Classify(Exception exception, UptimeMonitor monitor)
        {
            for (var inner = exception; inner is not null; inner = inner.InnerException)
            {
                switch (inner)
                {
                    case BlockedAddressException:
                        return Failed(CheckErrorType.Blocked, "The address resolves to a private or internal network, so it was not checked.");

                    case SocketException { SocketErrorCode: SocketError.HostNotFound or SocketError.NoData or SocketError.TryAgain }:
                        return Failed(CheckErrorType.Dns, "The domain name could not be found.");

                    case SocketException { SocketErrorCode: SocketError.ConnectionRefused }:
                        return Failed(CheckErrorType.ConnectionRefused, "The server refused the connection.");

                    case AuthenticationException:
                        return Failed(CheckErrorType.Ssl, $"TLS/SSL problem: {Truncate(inner.Message)}");
                }
            }

            if (exception is HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError })
            {
                return Failed(CheckErrorType.Dns, "The domain name could not be found.");
            }

            if (exception is HttpRequestException { HttpRequestError: HttpRequestError.SecureConnectionError })
            {
                return Failed(CheckErrorType.Ssl, "Could not set up a secure (TLS/SSL) connection.");
            }

            _logger.LogWarning(exception, "Check of monitor {MonitorId} failed with an unclassified error.", monitor.Id);
            return Failed(CheckErrorType.Other, Truncate(exception.GetBaseException().Message));

            static CheckOutcome Failed(CheckErrorType type, string message) => new(false, null, null, type, message);
        }

        private static string Truncate(string text) =>
            text.Length <= MaxMessageLength ? text : text[..MaxMessageLength];

        public void Dispose()
        {
            _followingClient.Dispose();
            _nonFollowingClient.Dispose();
        }

        // Thrown from the connect callback when every address of a name is private or internal.
        private sealed class BlockedAddressException : Exception;
    }
}
