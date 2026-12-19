using System.Security.Cryptography;
using System.Text;

namespace API.Utilities
{
    // Checks the X-Hub-Signature-256 header: "sha256=" + HMAC-SHA256 of the raw request body with the webhook secret.
    // Only someone who knows the secret can produce it, so this is what proves a call came from the user's GitHub.
    public static class GitHubSignature
    {
        private const string Prefix = "sha256=";

        public static bool IsValid(byte[] body, string secret, string? header)
        {
            if (header is null || !header.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var expected = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body));

            // Compared in constant time, so response timing says nothing about how much of a guess was right.
            return CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(expected),
                Encoding.ASCII.GetBytes(header[Prefix.Length..].ToUpperInvariant()));
        }
    }
}
