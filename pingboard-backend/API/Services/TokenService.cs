using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using API.Services.Interfaces;
using API.Settings;
using DataAccess.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace API.Services
{
    public class TokenService : ITokenService
    {
        private readonly JwtSettings _settings;
        private readonly TimeProvider _timeProvider;
        private readonly SymmetricSecurityKey _signingKey;
        private readonly JsonWebTokenHandler _tokenHandler = new();

        public TokenService(IOptions<JwtSettings> settings, TimeProvider timeProvider)
        {
            _settings = settings.Value;
            _timeProvider = timeProvider;
            _signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));
        }

        public (string Token, DateTime ExpiresAt) CreateAccessToken(User user) =>
            Create(user, _settings.Audience, _settings.AccessTokenMinutes);

        public (string Token, DateTime ExpiresAt) CreateAdminAccessToken(User user) =>
            Create(user, _settings.AdminAudience, _settings.AdminTokenMinutes);

        private (string Token, DateTime ExpiresAt) Create(User user, string audience, int minutes)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var expiresAt = now.AddMinutes(minutes);

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                    new Claim(JwtRegisteredClaimNames.Email, user.Email!),
                    new Claim(JwtRegisteredClaimNames.Name, user.FullName!),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
                }),
                Issuer = _settings.Issuer,
                Audience = audience,
                IssuedAt = now,
                NotBefore = now,
                Expires = expiresAt,
                SigningCredentials = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256)
            };

            return (_tokenHandler.CreateToken(descriptor), expiresAt);
        }

        public string GenerateRefreshToken()
        {
            // 64 random bytes, written in a URL-safe form.
            return Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(64));
        }

        public string GenerateInvitationToken()
        {
            // 32 random bytes (256 bits) are plenty for a token that expires, and keep the link short.
            return Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        }

        public string HashToken(string token)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
