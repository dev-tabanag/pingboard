using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace API.Utilities
{
    // Checks what a person typed into a monitor before it is saved. Returns an error message, or null when it is fine.
    // The URL rules protect against SSRF: once the worker exists, this server will request the URL, so it must never be
    // pointed at the server's own network. (The worker has to check the resolved IP again when it connects, because a
    // public name can resolve to a private address.)
    public static partial class MonitorInputValidator
    {
        private const int MaxHeaders = 20;
        private const int MaxHeaderValueLength = 1000;

        // Headers the HTTP client sets itself; letting people override them breaks requests or smuggles them.
        private static readonly HashSet<string> ForbiddenHeaders = new(StringComparer.OrdinalIgnoreCase)
        {
            "Host", "Content-Length", "Transfer-Encoding", "Connection", "Upgrade"
        };

        private static readonly string[] InternalSuffixes =
            [".localhost", ".local", ".internal", ".localdomain", ".lan", ".home.arpa", ".intranet"];

        [GeneratedRegex("^[A-Za-z0-9!#$%&'*+.^_`|~-]+$")]
        private static partial Regex HeaderNameRegex();

        // `allowInternal` is true only in Development, so you can monitor apps running on your own machine.
        public static string? ValidateUrl(string url, bool allowInternal, out Uri? parsed)
        {
            parsed = null;

            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
            {
                return "Enter a full URL, for example https://example.com.";
            }

            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            {
                return "Only http and https URLs can be monitored.";
            }

            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                return "The URL can't contain a username or password. Use a request header instead.";
            }

            if (!allowInternal && IsInternalHost(uri))
            {
                return "That address points to a private or internal network. Use a public URL.";
            }

            parsed = uri;
            return null;
        }

        public static string? ValidateHeaders(Dictionary<string, string>? headers)
        {
            if (headers is null)
            {
                return null;
            }

            if (headers.Count > MaxHeaders)
            {
                return $"A monitor can have at most {MaxHeaders} request headers.";
            }

            foreach (var (name, value) in headers)
            {
                if (!HeaderNameRegex().IsMatch(name) || name.Length > 100)
                {
                    return $"\"{name}\" is not a valid header name.";
                }

                if (ForbiddenHeaders.Contains(name))
                {
                    return $"The {name} header can't be set.";
                }

                if (value is null || value.Length > MaxHeaderValueLength || value.Any(c => c is '\r' or '\n' or '\0'))
                {
                    return $"The value of the {name} header is not valid.";
                }
            }

            return null;
        }

        private static bool IsInternalHost(Uri uri)
        {
            var host = uri.DnsSafeHost.TrimEnd('.').ToLowerInvariant();

            // An IP address written in any form (the Uri class normalizes 2130706433 and 0x7f.1 to 127.0.0.1).
            if (IPAddress.TryParse(host, out var ip))
            {
                return IsInternalAddress(ip);
            }

            // A name with no dot ("intranet", "metadata") only resolves inside a private network.
            if (!host.Contains('.'))
            {
                return true;
            }

            return host == "localhost" || InternalSuffixes.Any(host.EndsWith);
        }

        // Also used by the worker on the resolved address of every connection it opens.
        public static bool IsInternalAddress(IPAddress ip)
        {
            if (ip.IsIPv4MappedToIPv6)
            {
                ip = ip.MapToIPv4();
            }

            if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any))
            {
                return true;
            }

            var bytes = ip.GetAddressBytes();

            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                return bytes[0] == 0                                          // 0.0.0.0/8
                    || bytes[0] == 10                                         // 10.0.0.0/8
                    || (bytes[0] == 100 && bytes[1] is >= 64 and <= 127)      // 100.64.0.0/10 carrier-grade NAT
                    || (bytes[0] == 169 && bytes[1] == 254)                   // link-local, incl. cloud metadata 169.254.169.254
                    || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)       // 172.16.0.0/12
                    || (bytes[0] == 192 && bytes[1] == 0 && bytes[2] == 0)    // 192.0.0.0/24
                    || (bytes[0] == 192 && bytes[1] == 168)                   // 192.168.0.0/16
                    || (bytes[0] == 198 && bytes[1] is 18 or 19)              // 198.18.0.0/15 benchmarking
                    || bytes[0] >= 224;                                       // multicast and reserved
            }

            return ip.IsIPv6LinkLocal
                || ip.IsIPv6SiteLocal
                || ip.IsIPv6Multicast
                || (bytes[0] & 0xFE) == 0xFC;                                 // fc00::/7 unique local
        }
    }
}
