using DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using API.Utilities;

namespace API.Authorization
{
    // Policy "PlatformAdmin": the signed-in user must be an unsuspended platform admin. It is checked against the
    // database on every request instead of a token claim, so taking the flag away works at once.
    public class PlatformAdminRequirement : IAuthorizationRequirement
    {
        public const string PolicyName = "PlatformAdmin";
    }

    public class PlatformAdminHandler : AuthorizationHandler<PlatformAdminRequirement>
    {
        private readonly ApplicationDbContext _context;

        public PlatformAdminHandler(ApplicationDbContext context)
        {
            _context = context;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PlatformAdminRequirement requirement)
        {
            if (context.User.Identity?.IsAuthenticated != true)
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
