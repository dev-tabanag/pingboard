using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace API.Utilities
{
    public static class ClaimsPrincipalExtensions
    {
        // Reads the user's ID from the "sub" claim of the validated access token.
        public static Guid GetUserId(this ClaimsPrincipal principal)
        {
            var value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(value, out var userId))
            {
                // Tokens are signed by this API, so this only happens if the token was created incorrectly.
                throw new InvalidOperationException("The access token does not contain a valid user ID.");
            }

            return userId;
        }
    }
}
