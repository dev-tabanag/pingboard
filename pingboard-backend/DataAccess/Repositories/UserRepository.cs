using DataAccess.Entities;
using DataAccess.Enums;
using DataAccess.Exceptions;
using DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DataAccess.Repositories
{
    public class UserRepository : IUserRepository
    {
        // Name of the unique index created by UserConfiguration.
        private const string EmailIndexName = "IX_Users_Email";

        private readonly ApplicationDbContext _context;

        public UserRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        }

        public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        }

        public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
        {
            return await _context.Users.AnyAsync(u => u.Email == email, cancellationToken);
        }

        public async Task<List<User>> GetVisibleToAsync(Guid requesterId, CancellationToken cancellationToken = default)
        {
            var requesterWorkspaceIds = _context.WorkspaceMembers
                .Where(m => m.UserId == requesterId)
                .Select(m => m.WorkspaceId);

            return await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == requesterId
                    || _context.WorkspaceMembers.Any(m => m.UserId == u.Id && requesterWorkspaceIds.Contains(m.WorkspaceId)))
                .OrderBy(u => u.FullName)
                .ToListAsync(cancellationToken);
        }

        public async Task<bool> SharesWorkspaceAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken = default)
        {
            return await _context.WorkspaceMembers.AnyAsync(
                m => m.UserId == userId
                    && _context.WorkspaceMembers.Any(o => o.UserId == otherUserId && o.WorkspaceId == m.WorkspaceId),
                cancellationToken);
        }

        public async Task<bool> IsSoleOwnerOfAnyWorkspaceAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            return await _context.WorkspaceMembers
                .Where(m => m.UserId == userId && m.Role == WorkspaceRole.Owner)
                .AnyAsync(
                    m => !_context.WorkspaceMembers.Any(
                        o => o.WorkspaceId == m.WorkspaceId && o.Role == WorkspaceRole.Owner && o.UserId != userId),
                    cancellationToken);
        }

        public async Task AddAsync(User user, CancellationToken cancellationToken = default)
        {
            await _context.Users.AddAsync(user, cancellationToken);
        }

        public async Task RemoveAsync(User user, CancellationToken cancellationToken = default)
        {
            // Invitations.InvitedByUserId is "restrict", so the invitations this user sent must be removed first.
            var sentInvitations = await _context.Invitations
                .Where(i => i.InvitedByUserId == user.Id)
                .ToListAsync(cancellationToken);

            _context.Invitations.RemoveRange(sentInvitations);
            _context.Users.Remove(user);
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: EmailIndexName
            })
            {
                throw new DuplicateEmailException(ex);
            }
        }
    }
}
