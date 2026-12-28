using API.Settings;
using DataAccess;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using API.Utilities;

namespace API.Authorization
{
    // Policy "PlatformAdmin": the signed-in user must be an unsuspended platform admin. It is checked against the
    // database on every request instead of a token claim, so taking the flag away works at once. The token must also be
    // an admin token (its own audience), which is only issued after an authenticator code.
    public class PlatformAdminRequirement : IAuthorizationRequirement
    {
        public const string PolicyName = "PlatformAdmin";
    }

    public class PlatformAdminHandler : AuthorizationHandler<PlatformAdminRequirement>
    {
        private readonly ApplicationDbContext _context;
        private readonly string _adminAudience;

        public PlatformAdminHandler(ApplicationDbContext context, IOptions<JwtSettings> jwt)
        {
            _context = context;
            _adminAudience = jwt.Value.AdminAudience;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PlatformAdminRequirement requirement)
        {
            if (context.User.Identity?.IsAuthenticated != true)
            {
                return;
            }

            // Only a token from the admin sign-in (with an authenticator code) opens the admin area.
            if (!context.User.HasClaim(JwtRegisteredClaimNames.Aud, _adminAudience))
            {
                return;
            }

            Guid userId;
            try
            {
                userId = context.User.GetUserId();
            }
            catch (InvalidOperationException)
            {
                return;
            }

            var isAdmin = await _context.Users.AnyAsync(u => u.Id == userId && u.IsPlatformAdmin && !u.IsSuspended);
            if (isAdmin)
            {
                context.Succeed(requirement);
            }
        }
    }
}
