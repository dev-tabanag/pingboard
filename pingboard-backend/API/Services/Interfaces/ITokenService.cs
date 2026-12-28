using DataAccess.Entities;

namespace API.Services.Interfaces
{
    public interface ITokenService
    {
        // Creates a signed JWT access token for the user and tells when it expires (UTC).
        (string Token, DateTime ExpiresAt) CreateAccessToken(User user);

        // A short-lived token for the admin area only: its own audience, and no refresh token.
        (string Token, DateTime ExpiresAt) CreateAdminAccessToken(User user);

        // Creates a new random refresh token. Only its hash (see HashToken) is stored in the database.
        string GenerateRefreshToken();

        // Creates a random, URL-safe token for an invitation link. Like refresh tokens, only its hash is stored.
        string GenerateInvitationToken();

        // SHA-256 hash (hex) of a refresh token, used to store and look up tokens without keeping the real value.
        string HashToken(string token);
    }
}
