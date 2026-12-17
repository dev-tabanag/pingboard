using DataAccess;
using Microsoft.EntityFrameworkCore;

namespace API.Utilities
{
    public static class ApplicationDbContextExtensions
    {
        // Marks every refresh token of the user that is not yet revoked as revoked. Nothing is saved here:
        // the caller calls SaveChangesAsync, so this change is saved together with the caller's other changes.
        public static async Task RevokeAllActiveRefreshTokensAsync(
            this ApplicationDbContext context,
            Guid userId,
            DateTime revokedAt,
            CancellationToken cancellationToken = default)
        {
            var activeTokens = await context.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAt = revokedAt;
            }
        }
    }
}
