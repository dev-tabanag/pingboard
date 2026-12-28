using System.Security.Cryptography;
using System.Text;
using API.Services.Interfaces;

namespace API.Services
{
    public class TotpService : ITotpService
    {
        private const int StepSeconds = 30;
        private const int Digits = 6;
        private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        private readonly TimeProvider _timeProvider;

        public TotpService(TimeProvider timeProvider)
        {
            _timeProvider = timeProvider;
        }

        public string GenerateSecret() => Base32Encode(RandomNumberGenerator.GetBytes(20));

        public string BuildUri(string accountName, string secret) =>
            $"otpauth://totp/PingBoard:{Uri.EscapeDataString(accountName)}?secret={secret}&issuer=PingBoard&digits={Digits}&period={StepSeconds}";

        public bool Verify(string secret, string code, out long step)
        {
            step = 0;
            var trimmed = code.Replace(" ", "");
            if (trimmed.Length != Digits || !trimmed.All(char.IsAsciiDigit))
            {
                return false;
            }

            byte[] key;
            try
            {
                key = Base32Decode(secret);
            }
            catch (FormatException)
            {
                return false;
            }

            var current = _timeProvider.GetUtcNow().ToUnixTimeSeconds() / StepSeconds;
            for (var offset = -1; offset <= 1; offset++)
            {
                var candidate = current + offset;
                var expected = Encoding.ASCII.GetBytes(CodeFor(key, candidate));
                if (CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(trimmed)))
                {
                    step = candidate;
                    return true;
                }
            }

            return false;
        }

        // RFC 4226 HOTP with the time step as the counter.
        public static string CodeFor(byte[] key, long counter)
        {
            var message = BitConverter.GetBytes(counter);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(message);
            }

            var hash = HMACSHA1.HashData(key, message);
            var offset = hash[^1] & 0x0F;
            var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
            return (binary % (int)Math.Pow(10, Digits)).ToString().PadLeft(Digits, '0');
        }

        private static string Base32Encode(byte[] data)
        {
            var result = new StringBuilder();
            int buffer = 0, bits = 0;
            foreach (var b in data)
            {
                buffer = (buffer << 8) | b;
                bits += 8;
                while (bits >= 5)
                {
                    result.Append(Alphabet[(buffer >> (bits - 5)) & 31]);
                    bits -= 5;
                }
            }

            if (bits > 0)
            {
                result.Append(Alphabet[(buffer << (5 - bits)) & 31]);
            }

            return result.ToString();
        }

        public static byte[] Base32Decode(string text)
        {
            var bytes = new List<byte>();
            int buffer = 0, bits = 0;
            foreach (var c in text.Trim().TrimEnd('=').ToUpperInvariant())
            {
                var value = Alphabet.IndexOf(c);
                if (value < 0)
                {
                    throw new FormatException("Not Base32.");
                }

                buffer = (buffer << 5) | value;
                bits += 5;
                if (bits >= 8)
                {
                    bytes.Add((byte)((buffer >> (bits - 8)) & 0xFF));
                    bits -= 8;
                }
            }

            return bytes.ToArray();
        }
    }
}
