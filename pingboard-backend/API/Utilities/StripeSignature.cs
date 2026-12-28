using System.Security.Cryptography;
using System.Text;

namespace API.Utilities
{
    // Checks the Stripe-Signature header: "t=<unix time>,v1=<hex>" where v1 is the HMAC-SHA256 of "<t>.<raw body>"
    // with the endpoint's signing secret. Old timestamps are refused so a captured request can't be replayed.
    public static class StripeSignature
    {
        public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

        public static bool IsValid(byte[] body, string secret, string? header, DateTimeOffset now)
        {
            if (string.IsNullOrWhiteSpace(header) || string.IsNullOrEmpty(secret))
            {
                return false;
            }

            string? timestamp = null;
            var signatures = new List<string>();
            foreach (var part in header.Split(','))
            {
                var pair = part.Split('=', 2);
                if (pair.Length != 2)
                {
                    continue;
                }

                if (pair[0].Trim() == "t")
                {
                    timestamp = pair[1].Trim();
                }
                else if (pair[0].Trim() == "v1")
                {
                    signatures.Add(pair[1].Trim());
                }
            }

            if (timestamp is null || !long.TryParse(timestamp, out var seconds) || signatures.Count == 0)
            {
                return false;
            }

            if ((now - DateTimeOffset.FromUnixTimeSeconds(seconds)).Duration() > Tolerance)
            {
                return false;
            }

            var signed = Encoding.UTF8.GetBytes(timestamp + ".").Concat(body).ToArray();
            var expected = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed));

            // Constant-time comparison, so response timing says nothing about how much of a guess was right.
            return signatures.Any(signature => CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(expected),
                Encoding.ASCII.GetBytes(signature.ToUpperInvariant())));
        }
    }
}
