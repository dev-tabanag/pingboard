using DataAccess.Entities;

namespace DataAccess.Repositories.Interfaces
{
    public interface IUserRepository
    {
        Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

        // The email must already be normalized (trimmed, lower case).
        Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

        Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

        // The requesting user plus every user who shares at least one workspace with them.
        Task<List<User>> GetVisibleToAsync(Guid requesterId, CancellationToken cancellationToken = default);

        Task<bool> SharesWorkspaceAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken = default);

        // True if the user is the only Owner of at least one workspace.
        Task<bool> IsSoleOwnerOfAnyWorkspaceAsync(Guid userId, CancellationToken cancellationToken = default);

        Task AddAsync(User user, CancellationToken cancellationToken = default);

        // Marks the user (and the invitations they sent) for deletion. Call SaveChangesAsync to apply it.
        Task RemoveAsync(User user, CancellationToken cancellationToken = default);

        // Saves every pending change on the shared DbContext (this includes changes made through other repositories).
        // Throws DuplicateEmailException if the email is already taken.
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
