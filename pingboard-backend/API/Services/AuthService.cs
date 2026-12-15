using API.Models;
using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using DataAccess.Entities;
using DataAccess.Exceptions;
using DataAccess.Repositories.Interfaces;
using Microsoft.Extensions.Options;

namespace API.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ITokenService _tokenService;
        private readonly JwtSettings _jwtSettings;
        private readonly TimeProvider _timeProvider;

        public AuthService(
            IUserRepository userRepository,
            IRefreshTokenRepository refreshTokenRepository,
            IPasswordHasher passwordHasher,
            ITokenService tokenService,
            IOptions<JwtSettings> jwtSettings,
            TimeProvider timeProvider)
        {
            _userRepository = userRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
            _jwtSettings = jwtSettings.Value;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
        {
            var email = EmailNormalizer.Normalize(request.Email);

            if (await _userRepository.EmailExistsAsync(email, cancellationToken))
            {
                return ServiceResult<AuthResponse>.Fail(ServiceError.Conflict("An account with this email already exists."));
            }

            var now = UtcNow();
            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                FullName = request.FullName.Trim(),
                EmailVerified = false,
                CreatedAt = now
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

            await _userRepository.AddAsync(user, cancellationToken);
            var response = await IssueTokensAsync(user, now, cancellationToken);

            try
            {
                // Saves the new user and their first refresh token together.
                await _userRepository.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateEmailException)
            {
                // Someone registered the same email between our check and the save.
                return ServiceResult<AuthResponse>.Fail(ServiceError.Conflict("An account with this email already exists."));
            }

            return ServiceResult<AuthResponse>.Ok(response);
        }

        public async Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
        {
            var email = EmailNormalizer.Normalize(request.Email);
            var user = await _userRepository.GetByEmailAsync(email, cancellationToken);

            // Same message for "no such user" and "wrong password", so the API does not reveal which emails exist.
            if (user is null || !_passwordHasher.VerifyPassword(user, user.PasswordHash!, request.Password))
            {
                return ServiceResult<AuthResponse>.Fail(ServiceError.Unauthorized("Invalid email or password."));
            }

            var response = await IssueTokensAsync(user, UtcNow(), cancellationToken);
            await _refreshTokenRepository.SaveChangesAsync(cancellationToken);

            return ServiceResult<AuthResponse>.Ok(response);
        }

        public async Task<ServiceResult<AuthResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
        {
            var now = UtcNow();
            var storedToken = await _refreshTokenRepository.GetByHashAsync(_tokenService.HashToken(request.RefreshToken), cancellationToken);

            if (storedToken is null)
            {
                return ServiceResult<AuthResponse>.Fail(ServiceError.Unauthorized("Invalid refresh token."));
            }

            if (storedToken.RevokedAt is not null)
            {
                // A refresh token can only be used once. Seeing a used one again means it may have been stolen,
                // so every session of this user is ended.
                await _refreshTokenRepository.RevokeAllActiveForUserAsync(storedToken.UserId, now, cancellationToken);
                await _refreshTokenRepository.SaveChangesAsync(cancellationToken);
                return ServiceResult<AuthResponse>.Fail(ServiceError.Unauthorized("This refresh token was already used. Please log in again."));
            }

            if (storedToken.ExpiresAt <= now)
            {
                return ServiceResult<AuthResponse>.Fail(ServiceError.Unauthorized("The refresh token has expired. Please log in again."));
            }

            // Rotation: the old token is retired and a new one is issued, saved in a single step.
            storedToken.RevokedAt = now;
            var response = await IssueTokensAsync(storedToken.User!, now, cancellationToken);
            await _refreshTokenRepository.SaveChangesAsync(cancellationToken);

            return ServiceResult<AuthResponse>.Ok(response);
        }

        public async Task LogoutAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
        {
            var storedToken = await _refreshTokenRepository.GetByHashAsync(_tokenService.HashToken(request.RefreshToken), cancellationToken);

            if (storedToken is null || storedToken.RevokedAt is not null)
            {
                return;
            }

            storedToken.RevokedAt = UtcNow();
            await _refreshTokenRepository.SaveChangesAsync(cancellationToken);
        }

        // Creates the access token and a new refresh token for the user. The refresh token is added to the
        // DbContext but not saved: the caller saves, so it can be part of a larger change.
        private async Task<AuthResponse> IssueTokensAsync(User user, DateTime now, CancellationToken cancellationToken)
        {
            var (accessToken, accessTokenExpiresAt) = _tokenService.CreateAccessToken(user);

            var refreshToken = _tokenService.GenerateRefreshToken();
            var refreshTokenExpiresAt = now.AddDays(_jwtSettings.RefreshTokenDays);

            await _refreshTokenRepository.AddAsync(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                TokenHash = _tokenService.HashToken(refreshToken),
                ExpiresAt = refreshTokenExpiresAt,
                CreatedAt = now
            }, cancellationToken);

            return new AuthResponse
            {
                AccessToken = accessToken,
                AccessTokenExpiresAt = accessTokenExpiresAt,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = refreshTokenExpiresAt,
                User = UserResponse.FromEntity(user)
            };
        }

        private DateTime UtcNow() => _timeProvider.GetUtcNow().UtcDateTime;
    }
}
