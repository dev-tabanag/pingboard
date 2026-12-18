using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using DataAccess;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasherService _passwordHasher;
        private readonly TimeProvider _timeProvider;

        private static readonly ServiceError UserNotFound = ServiceError.NotFound("User not found.");
        private static readonly ServiceError EmailTaken = ServiceError.Conflict("An account with this email already exists.");

        public UserService(
            ApplicationDbContext context,
            IPasswordHasherService passwordHasher,
            TimeProvider timeProvider)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _timeProvider = timeProvider;
        }

        public async Task<List<UserResponseModel>> GetAllAsync(Guid requesterId, CancellationToken cancellationToken = default)
        {
            // The requester plus every user who shares at least one workspace with them.
            var requesterWorkspaceIds = _context.WorkspaceMembers
                .Where(m => m.UserId == requesterId)
                .Select(m => m.WorkspaceId);

            var users = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == requesterId
                    || _context.WorkspaceMembers.Any(m => m.UserId == u.Id && requesterWorkspaceIds.Contains(m.WorkspaceId)))
                .OrderBy(u => u.FullName)
                .ToListAsync(cancellationToken);

            return users.Select(UserMapper.ToResponse).ToList();
        }

        public async Task<ServiceResult<UserResponseModel>> GetByIdAsync(Guid requesterId, Guid userId, CancellationToken cancellationToken = default)
        {
            // Users may only see themselves and people who share a workspace with them. Anyone else gets "not found",
            // so the API does not reveal whether that user exists.
            var canView = requesterId == userId
                || await _context.WorkspaceMembers.AnyAsync(
                    m => m.UserId == requesterId
                        && _context.WorkspaceMembers.Any(o => o.UserId == userId && o.WorkspaceId == m.WorkspaceId),
                    cancellationToken);

            var user = canView
                ? await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
                : null;

            if (user is null)
            {
                return ServiceResult<UserResponseModel>.Fail(UserNotFound);
            }

            return ServiceResult<UserResponseModel>.Ok(UserMapper.ToResponse(user));
        }

        public async Task<ServiceResult<UserResponseModel>> UpdateAsync(Guid userId, UpdateUserRequestModel request, CancellationToken cancellationToken = default)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null)
            {
                return ServiceResult<UserResponseModel>.Fail(UserNotFound);
            }

            var email = EmailNormalizer.Normalize(request.Email);

            if (email != user.Email)
            {
                if (await _context.Users.AnyAsync(u => u.Email == email, cancellationToken))
                {
                    return ServiceResult<UserResponseModel>.Fail(EmailTaken);
                }

                await _context.ChangeAlertEmailAsync(userId, user.Email!, email, cancellationToken);
                user.Email = email;
                user.EmailVerified = false;
            }

            user.FullName = request.FullName.Trim();

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.IsDuplicateEmail())
            {
                return ServiceResult<UserResponseModel>.Fail(EmailTaken);
            }

            return ServiceResult<UserResponseModel>.Ok(UserMapper.ToResponse(user));
        }

        public async Task<ServiceResult> ChangePasswordAsync(Guid userId, ChangePasswordRequestModel request, CancellationToken cancellationToken = default)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null)
            {
                return ServiceResult.Fail(UserNotFound);
            }

            if (!_passwordHasher.VerifyPassword(user, user.PasswordHash!, request.CurrentPassword))
            {
                return ServiceResult.Fail(ServiceError.BadRequest("The current password is incorrect."));
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);

            // End all sessions, so a refresh token that was stolen before the password change stops working.
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            await _context.RevokeAllActiveRefreshTokensAsync(userId, now, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null)
            {
                return ServiceResult.Fail(UserNotFound);
            }

            // A workspace must never be left without an owner.
            var isSoleOwner = await _context.WorkspaceMembers
                .Where(m => m.UserId == userId && m.Role == WorkspaceRole.Owner)
                .AnyAsync(
                    m => !_context.WorkspaceMembers.Any(
                        o => o.WorkspaceId == m.WorkspaceId && o.Role == WorkspaceRole.Owner && o.UserId != userId),
                    cancellationToken);

            if (isSoleOwner)
            {
                return ServiceResult.Fail(ServiceError.Conflict(
                    "You are the only owner of at least one workspace. Transfer ownership or delete the workspace first."));
            }

            // Invitations.InvitedByUserId is "restrict", so the invitations this user sent must be removed first.
            var sentInvitations = await _context.Invitations
                .Where(i => i.InvitedByUserId == userId)
                .ToListAsync(cancellationToken);

            _context.Invitations.RemoveRange(sentInvitations);

            var workspaceIds = await _context.WorkspaceMembers
                .Where(m => m.UserId == userId)
                .Select(m => m.WorkspaceId)
                .ToListAsync(cancellationToken);
            foreach (var workspaceId in workspaceIds)
            {
                await _context.RemoveAlertEmailAsync(workspaceId, user.Email!, cancellationToken);
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }
    }
}
