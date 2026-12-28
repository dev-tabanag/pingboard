using API.Models;
using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using DataAccess;
using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace API.Services
{
    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasherService _passwordHasher;
        private readonly ITokenService _tokenService;
        private readonly JwtSettings _jwtSettings;
        private readonly TimeProvider _timeProvider;

        public AuthService(
            ApplicationDbContext context,
            IPasswordHasherService passwordHasher,
            ITokenService tokenService,
            IOptions<JwtSettings> jwtSettings,
            TimeProvider timeProvider)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
            _jwtSettings = jwtSettings.Value;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<AuthResponseModel>> RegisterAsync(RegisterRequestModel request, CancellationToken cancellationToken = default)
        {
            var email = EmailNormalizer.Normalize(request.Email);

            if (await _context.Users.AnyAsync(u => u.Email == email, cancellationToken))
            {
                return ServiceResult<AuthResponseModel>.Fail(ServiceError.Conflict("An account with this email already exists."));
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

            _context.Users.Add(user);
            var response = IssueTokens(user, now);

            try
            {
                // Saves the new user and their first refresh token together.
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.IsDuplicateEmail())
            {
                // Someone registered the same email between our check and the save.
                return ServiceResult<AuthResponseModel>.Fail(ServiceError.Conflict("An account with this email already exists."));
            }

            return ServiceResult<AuthResponseModel>.Ok(response);
        }

        public async Task<ServiceResult<AuthResponseModel>> LoginAsync(LoginRequestModel request, CancellationToken cancellationToken = default)
        {
            var email = EmailNormalizer.Normalize(request.Email);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

            // Same message for "no such user" and "wrong password", so the API does not reveal which emails exist.
            if (user is null || !_passwordHasher.VerifyPassword(user, user.PasswordHash!, request.Password))
            {
                return ServiceResult<AuthResponseModel>.Fail(ServiceError.Unauthorized("Invalid email or password."));
            }

            if (user.IsSuspended)
            {
                return ServiceResult<AuthResponseModel>.Fail(ServiceError.Forbidden("This account has been suspended."));
            }

            var response = IssueTokens(user, UtcNow());
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<AuthResponseModel>.Ok(response);
        }

        public async Task<ServiceResult<AuthResponseModel>> RefreshAsync(RefreshTokenRequestModel request, CancellationToken cancellationToken = default)
        {
            var now = UtcNow();
            var storedToken = await FindRefreshTokenAsync(request.RefreshToken, cancellationToken);

            if (storedToken is null)
            {
                return ServiceResult<AuthResponseModel>.Fail(ServiceError.Unauthorized("Invalid refresh token."));
            }

            if (storedToken.RevokedAt is not null)
            {
                // A refresh token can only be used once. Seeing a used one again means it may have been stolen,
                // so every session of this user is ended.
                await _context.RevokeAllActiveRefreshTokensAsync(storedToken.UserId, now, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);
                return ServiceResult<AuthResponseModel>.Fail(ServiceError.Unauthorized("This refresh token was already used. Please log in again."));
            }

            if (storedToken.ExpiresAt <= now)
            {
                return ServiceResult<AuthResponseModel>.Fail(ServiceError.Unauthorized("The refresh token has expired. Please log in again."));
            }

            if (storedToken.User!.IsSuspended)
            {
                return ServiceResult<AuthResponseModel>.Fail(ServiceError.Forbidden("This account has been suspended."));
            }

            // Rotation: the old token is retired and a new one is issued, saved in a single step.
            storedToken.RevokedAt = now;
            var response = IssueTokens(storedToken.User!, now);
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<AuthResponseModel>.Ok(response);
        }

        public async Task LogoutAsync(RefreshTokenRequestModel request, CancellationToken cancellationToken = default)
        {
            var storedToken = await FindRefreshTokenAsync(request.RefreshToken, cancellationToken);

            if (storedToken is null || storedToken.RevokedAt is not null)
            {
                return;
            }

            storedToken.RevokedAt = UtcNow();
            await _context.SaveChangesAsync(cancellationToken);
        }

        // Creates the access token and a new refresh token for the user. The refresh token is added to the
        // DbContext but not saved: the caller saves, so it can be part of a larger change.
        private AuthResponseModel IssueTokens(User user, DateTime now)
        {
            var (accessToken, accessTokenExpiresAt) = _tokenService.CreateAccessToken(user);

            var refreshToken = _tokenService.GenerateRefreshToken();
            var refreshTokenExpiresAt = now.AddDays(_jwtSettings.RefreshTokenDays);

            _context.RefreshTokens.Add(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                TokenHash = _tokenService.HashToken(refreshToken),
                ExpiresAt = refreshTokenExpiresAt,
                CreatedAt = now
            });

            return new AuthResponseModel
            {
                AccessToken = accessToken,
                AccessTokenExpiresAt = accessTokenExpiresAt,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = refreshTokenExpiresAt,
                User = UserMapper.ToResponse(user)
            };
        }

        // Finds a refresh token by the hash of the token the client sent, together with its user.
        private async Task<RefreshToken?> FindRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
        {
            var tokenHash = _tokenService.HashToken(refreshToken);

            return await _context.RefreshTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
        }

        private DateTime UtcNow() => _timeProvider.GetUtcNow().UtcDateTime;
    }
}
