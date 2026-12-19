using System.Security.Cryptography;
using System.Text;
using API.Services.Interfaces;
using API.Settings;
using Microsoft.Extensions.Options;

namespace API.Services
{
    // AES-256-GCM. The stored text is Base64 of: nonce (12 bytes), tag (16 bytes), encrypted data. The tag means a
    // changed value is rejected instead of decrypting to rubbish.
    public class SecretProtectorService : ISecretProtectorService
    {
        private const int NonceSize = 12;
        private const int TagSize = 16;

        private readonly byte[] _key;

        public SecretProtectorService(IOptions<EncryptionSettings> settings)
        {
            _key = Convert.FromBase64String(settings.Value.Key);
        }

        public string Protect(string plainText)
        {
            var plain = Encoding.UTF8.GetBytes(plainText);
            var result = new byte[NonceSize + TagSize + plain.Length];
            var nonce = result.AsSpan(0, NonceSize);
            RandomNumberGenerator.Fill(nonce);

            using var aes = new AesGcm(_key, TagSize);
            aes.Encrypt(nonce, plain, result.AsSpan(NonceSize + TagSize), result.AsSpan(NonceSize, TagSize));

            return Convert.ToBase64String(result);
        }

        public string Unprotect(string protectedText)
        {
            var data = Convert.FromBase64String(protectedText);
            var plain = new byte[data.Length - NonceSize - TagSize];

            using var aes = new AesGcm(_key, TagSize);
            aes.Decrypt(data.AsSpan(0, NonceSize), data.AsSpan(NonceSize + TagSize), data.AsSpan(NonceSize, TagSize), plain);

            return Encoding.UTF8.GetString(plain);
        }
    }
}
