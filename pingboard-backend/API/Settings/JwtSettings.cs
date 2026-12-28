using System.ComponentModel.DataAnnotations;

namespace API.Settings
{
    // Bound from the "Jwt" section of appsettings. The app refuses to start if a required value is missing.
    public class JwtSettings
    {
        public const string SectionName = "Jwt";

        [Required]
        public string Issuer { get; set; } = string.Empty;

        [Required]
        public string Audience { get; set; } = string.Empty;

        // Signing key for HMAC-SHA256. Needs at least 32 characters.
        // Keep it out of source control: use appsettings.Development.json locally and the Jwt__SecretKey
        // environment variable in production.
        [Required]
        [MinLength(32)]
        public string SecretKey { get; set; } = string.Empty;

        [Range(1, 1440)]
        public int AccessTokenMinutes { get; set; } = 60;

        // Token for the admin area. A different audience, so a normal access token is never accepted there.
        [Required]
        public string AdminAudience { get; set; } = "PingBoardAdmin";

        // Short on purpose: an admin enters a fresh authenticator code when it runs out.
        [Range(1, 120)]
        public int AdminTokenMinutes { get; set; } = 15;

        [Range(1, 365)]
        public int RefreshTokenDays { get; set; } = 7;
    }
}
