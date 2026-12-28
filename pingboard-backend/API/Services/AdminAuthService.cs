using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using DataAccess;
using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace API.Services
{
    public class AdminAuthService : IAdminAuthService
    {
        private const int MaxWrongCodes = 5;
        private static readonly TimeSpan LockFor = TimeSpan.FromMinutes(15);

        private static readonly ServiceError NotAdmin = ServiceError.Forbidden("This account is not a platform admin.");
        private static readonly ServiceError WrongCode = ServiceError.Unauthorized("That code is not right. Check the code in your authenticator app.");

        private readonly ApplicationDbContext _context;
        private readonly ITotpService _totp;
        private readonly ITokenService _tokens;
        private readonly ISecretProtectorService _secrets;
        private readonly IMemoryCache _cache;

        public AdminAuthService(ApplicationDbContext context, ITotpService totp, ITokenService tokens, ISecretProtectorService secrets, IMemoryCache cache)
        {
            _context = context;
            _totp = totp;
            _tokens = tokens;
            _secrets = secrets;
            _cache = cache;
        }

        public async Task<ServiceResult<AdminTotpStatusModel>> GetStatusAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            var user = await FindAdminAsync(userId, cancellationToken);
            return user is null
                ? ServiceResult<AdminTotpStatusModel>.Fail(NotAdmin)
                : ServiceResult<AdminTotpStatusModel>.Ok(new AdminTotpStatusModel { Enabled = user.TotpEnabled });
        }

        public async Task<ServiceResult<AdminTotpSetupModel>> BeginSetupAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            var user = await FindAdminAsync(userId, cancellationToken);
            if (user is null)
            {
                return ServiceResult<AdminTotpSetupModel>.Fail(NotAdmin);
            }

            if (user.TotpEnabled)
            {
                return ServiceResult<AdminTotpSetupModel>.Fail(ServiceError.Conflict(
                    "Two-factor sign-in is already on. To start over, clear it in the database."));
            }

            var secret = _totp.GenerateSecret();
            user.TotpSecret = _secrets.Protect(secret);
            user.TotpLastStep = 0;
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<AdminTotpSetupModel>.Ok(new AdminTotpSetupModel { Secret = secret, Uri = _totp.BuildUri(user.Email!, secret) });
        }

        public async Task<ServiceResult<AdminTokenResponseModel>> EnableAsync(Guid userId, string code, CancellationToken cancellationToken = default)
        {
            var user = await FindAdminAsync(userId, cancellationToken);
            if (user is null)
            {
                return ServiceResult<AdminTokenResponseModel>.Fail(NotAdmin);
            }

            if (user.TotpEnabled || user.TotpSecret is null)
            {
                return ServiceResult<AdminTokenResponseModel>.Fail(ServiceError.Conflict("Start the setup first."));
            }

            var checkedCode = CheckCode(user, code);
            if (!checkedCode.IsSuccess)
            {
                return ServiceResult<AdminTokenResponseModel>.Fail(checkedCode.Error!);
            }

            user.TotpEnabled = true;
            await _context.SaveChangesAsync(cancellationToken);
            return ServiceResult<AdminTokenResponseModel>.Ok(IssueToken(user));
        }

        public async Task<ServiceResult<AdminTokenResponseModel>> CreateTokenAsync(Guid userId, string code, CancellationToken cancellationToken = default)
        {
            var user = await FindAdminAsync(userId, cancellationToken);
            if (user is null)
            {
                return ServiceResult<AdminTokenResponseModel>.Fail(NotAdmin);
            }

            if (!user.TotpEnabled || user.TotpSecret is null)
            {
                return ServiceResult<AdminTokenResponseModel>.Fail(ServiceError.Conflict("Set up two-factor sign-in first."));
            }

            var checkedCode = CheckCode(user, code);
            if (!checkedCode.IsSuccess)
            {
                return ServiceResult<AdminTokenResponseModel>.Fail(checkedCode.Error!);
            }

            await _context.SaveChangesAsync(cancellationToken);
            return ServiceResult<AdminTokenResponseModel>.Ok(IssueToken(user));
        }

        // Checks the code, with a lock after too many wrong ones and no reuse of a code. Saves nothing: the caller does.
        private ServiceResult CheckCode(User user, string code)
        {
            var key = $"admin-totp-fail:{user.Id}";
            var failures = _cache.TryGetValue(key, out int count) ? count : 0;
            if (failures >= MaxWrongCodes)
            {
                return ServiceResult.Fail(ServiceError.Forbidden("Too many wrong codes. Try again in 15 minutes."));
            }

            if (!_totp.Verify(_secrets.Unprotect(user.TotpSecret!), code, out var step) || step <= user.TotpLastStep)
            {
                _cache.Set(key, failures + 1, LockFor);
                return ServiceResult.Fail(WrongCode);
            }

            _cache.Remove(key);
            user.TotpLastStep = step;
            return ServiceResult.Ok();
        }

        private AdminTokenResponseModel IssueToken(User user)
        {
            var (token, expiresAt) = _tokens.CreateAdminAccessToken(user);
            return new AdminTokenResponseModel { AccessToken = token, ExpiresAt = expiresAt };
        }

        // Only an unsuspended platform admin may use any of this.
        private Task<User?> FindAdminAsync(Guid userId, CancellationToken cancellationToken) =>
            _context.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsPlatformAdmin && !u.IsSuspended, cancellationToken);
    }
}
