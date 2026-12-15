using DataAccess.Entities;

namespace DataAccess.Repositories.Interfaces
{
    public interface IRefreshTokenRepository
    {
        Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default);

        // Returns the token together with its User, or null if no token has this hash.
        Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken = default);

        // Marks every token of the user that is not yet revoked as revoked. Call SaveChangesAsync to apply it.
        Task RevokeAllActiveForUserAsync(Guid userId, DateTime revokedAt, CancellationToken cancellationToken = default);

        // Saves every pending change on the shared DbContext (this includes changes made through other repositories).
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
