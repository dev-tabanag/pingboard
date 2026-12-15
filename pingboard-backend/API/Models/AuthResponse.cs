namespace API.Models
{
    public class AuthResponse
    {
        // Short-lived JWT. Send it as "Authorization: Bearer <token>".
        public string AccessToken { get; set; } = string.Empty;

        public DateTime AccessTokenExpiresAt { get; set; }

        // Long-lived opaque token used only to get a new access token. It can be used once.
        public string RefreshToken { get; set; } = string.Empty;

        public DateTime RefreshTokenExpiresAt { get; set; }

        public UserResponse User { get; set; } = new();
    }
}
