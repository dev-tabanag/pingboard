using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using DataAccess.Entities;
using DataAccess.Exceptions;
using DataAccess.Repositories.Interfaces;

namespace API.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly TimeProvider _timeProvider;

        private static readonly ServiceError UserNotFound = ServiceError.NotFound("User not found.");
        private static readonly ServiceError EmailTaken = ServiceError.Conflict("An account with this email already exists.");

        public UserService(
            IUserRepository userRepository,
            IRefreshTokenRepository refreshTokenRepository,
            IPasswordHasher passwordHasher,
            TimeProvider timeProvider)
        {
            _userRepository = userRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _passwordHasher = passwordHasher;
            _timeProvider = timeProvider;
        }

        public async Task<List<UserResponse>> GetAllAsync(Guid requesterId, CancellationToken cancellationToken = default)
        {
            var users = await _userRepository.GetVisibleToAsync(requesterId, cancellationToken);

            return users.Select(UserResponse.FromEntity).ToList();
        }

        public async Task<ServiceResult<UserResponse>> GetByIdAsync(Guid requesterId, Guid userId, CancellationToken cancellationToken = default)
        {
            // Users may only see themselves and people who share a workspace with them. Anyone else gets "not found",
            // so the API does not reveal whether that user exists.
            var canView = requesterId == userId
                || await _userRepository.SharesWorkspaceAsync(requesterId, userId, cancellationToken);

            var user = canView ? await _userRepository.GetByIdAsync(userId, cancellationToken) : null;

            if (user is null)
            {
                return ServiceResult<UserResponse>.Fail(UserNotFound);
            }

            return ServiceResult<UserResponse>.Ok(UserResponse.FromEntity(user));
        }

        public async Task<ServiceResult<UserResponse>> UpdateAsync(Guid userId, UpdateUserRequest request, CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
            if (user is null)
            {
                return ServiceResult<UserResponse>.Fail(UserNotFound);
            }

            var email = EmailNormalizer.Normalize(request.Email);

            if (email != user.Email)
            {
                if (await _userRepository.EmailExistsAsync(email, cancellationToken))
                {
                    return ServiceResult<UserResponse>.Fail(EmailTaken);
                }

                user.Email = email;
                user.EmailVerified = false;
            }

            user.FullName = request.FullName.Trim();

            try
            {
                await _userRepository.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateEmailException)
            {
                return ServiceResult<UserResponse>.Fail(EmailTaken);
            }

            return ServiceResult<UserResponse>.Ok(UserResponse.FromEntity(user));
        }

        public async Task<ServiceResult> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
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
            await _refreshTokenRepository.RevokeAllActiveForUserAsync(userId, now, cancellationToken);

            await _userRepository.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
            if (user is null)
            {
                return ServiceResult.Fail(UserNotFound);
            }

            // A workspace must never be left without an owner.
            if (await _userRepository.IsSoleOwnerOfAnyWorkspaceAsync(userId, cancellationToken))
            {
                return ServiceResult.Fail(ServiceError.Conflict(
                    "You are the only owner of at least one workspace. Transfer ownership or delete the workspace first."));
            }

            await _userRepository.RemoveAsync(user, cancellationToken);
            await _userRepository.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }
    }
}
