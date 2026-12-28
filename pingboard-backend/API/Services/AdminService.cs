using System.Text.Json;
using API.Models;
using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using DataAccess;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace API.Services
{
    public class AdminService : IAdminService
    {
        private static readonly ServiceError UserNotFound = ServiceError.NotFound("User not found.");
        private static readonly ServiceError WorkspaceNotFound = ServiceError.NotFound("Workspace not found.");

        private readonly ApplicationDbContext _context;
        private readonly TimeProvider _timeProvider;
        private readonly SmtpSettings _smtp;
        private readonly StripeSettings _stripe;

        public AdminService(ApplicationDbContext context, TimeProvider timeProvider, IOptions<SmtpSettings> smtp, IOptions<StripeSettings> stripe)
        {
            _context = context;
            _timeProvider = timeProvider;
            _smtp = smtp.Value;
            _stripe = stripe.Value;
        }

        public async Task<AdminOverviewModel> GetOverviewAsync(CancellationToken cancellationToken = default)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;

            var byPlan = await _context.Workspaces
                .AsNoTracking()
                .GroupBy(w => w.Plan!.Name)
                .Select(g => new AdminPlanCountModel { PlanName = g.Key!, Count = g.Count() })
                .ToListAsync(cancellationToken);

            return new AdminOverviewModel
            {
                Users = await _context.Users.CountAsync(cancellationToken),
                UsersLast7Days = await _context.Users.CountAsync(u => u.CreatedAt >= now.AddDays(-7), cancellationToken),
                Workspaces = await _context.Workspaces.CountAsync(cancellationToken),
                PaidWorkspaces = await _context.Workspaces.CountAsync(w => w.StripeSubscriptionId != null, cancellationToken),
                Monitors = await _context.Monitors.CountAsync(cancellationToken),
                ActiveMonitors = await _context.Monitors.CountAsync(m => m.IsActive, cancellationToken),
                OngoingIncidents = await _context.Incidents.CountAsync(i => i.ResolvedAt == null, cancellationToken),
                WorkspacesByPlan = byPlan.OrderBy(p => p.PlanName).ToList()
            };
        }

        public async Task<AdminPageModel<AdminUserModel>> GetUsersAsync(string? search, int limit, int offset, CancellationToken cancellationToken = default)
        {
            var query = _context.Users.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = Pattern(search);
                query = query.Where(u => EF.Functions.ILike(u.Email!, pattern, "\\") || EF.Functions.ILike(u.FullName!, pattern, "\\"));
            }

            var items = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip(offset)
                .Take(limit)
                .Select(u => new AdminUserModel
                {
                    Id = u.Id,
                    Email = u.Email!,
                    FullName = u.FullName!,
                    EmailVerified = u.EmailVerified,
                    IsSuspended = u.IsSuspended,
                    IsPlatformAdmin = u.IsPlatformAdmin,
                    WorkspaceCount = u.WorkspaceMemberships.Count,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return new AdminPageModel<AdminUserModel> { Items = items, Total = await query.CountAsync(cancellationToken) };
        }

        public async Task<ServiceResult<AdminUserModel>> SetSuspendedAsync(Guid adminId, Guid userId, bool suspended, CancellationToken cancellationToken = default)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null)
            {
                return ServiceResult<AdminUserModel>.Fail(UserNotFound);
            }

            if (suspended && (user.IsPlatformAdmin || user.Id == adminId))
            {
                return ServiceResult<AdminUserModel>.Fail(ServiceError.Conflict("Platform admins can't be suspended."));
            }

            if (user.IsSuspended != suspended)
            {
                var now = _timeProvider.GetUtcNow().UtcDateTime;
                user.IsSuspended = suspended;
                if (suspended)
                {
                    // Ends every session: the refresh tokens stop working at once.
                    await _context.RevokeAllActiveRefreshTokensAsync(user.Id, now, cancellationToken);
                }

                AddAudit(adminId, suspended ? "user.suspended" : "user.unsuspended", "User", user.Id, null, new { user.Email }, now);
                await _context.SaveChangesAsync(cancellationToken);
            }

            return ServiceResult<AdminUserModel>.Ok(new AdminUserModel
            {
                Id = user.Id,
                Email = user.Email!,
                FullName = user.FullName!,
                EmailVerified = user.EmailVerified,
                IsSuspended = user.IsSuspended,
                IsPlatformAdmin = user.IsPlatformAdmin,
                WorkspaceCount = await _context.WorkspaceMembers.CountAsync(m => m.UserId == user.Id, cancellationToken),
                CreatedAt = user.CreatedAt
            });
        }

        public async Task<AdminPageModel<AdminWorkspaceModel>> GetWorkspacesAsync(string? search, int limit, int offset, CancellationToken cancellationToken = default)
        {
            var query = _context.Workspaces.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = Pattern(search);
                query = query.Where(w => EF.Functions.ILike(w.Name!, pattern, "\\"));
            }

            var rows = await query
                .OrderByDescending(w => w.CreatedAt)
                .Skip(offset)
                .Take(limit)
                .Select(w => new
                {
                    w.Id,
                    w.Name,
                    w.PlanId,
                    PlanName = w.Plan!.Name,
                    w.SubscriptionStatus,
                    HasSubscription = w.StripeSubscriptionId != null,
                    OwnerEmail = w.Members.Where(m => m.Role == WorkspaceRole.Owner).Select(m => m.User!.Email).FirstOrDefault(),
                    MemberCount = w.Members.Count,
                    MonitorCount = w.Monitors.Count,
                    w.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return new AdminPageModel<AdminWorkspaceModel>
            {
                Items = rows.Select(r => new AdminWorkspaceModel
                {
                    Id = r.Id,
                    Name = r.Name!,
                    PlanId = r.PlanId,
                    PlanName = r.PlanName!,
                    SubscriptionStatus = r.SubscriptionStatus.ToString(),
                    HasSubscription = r.HasSubscription,
                    OwnerEmail = r.OwnerEmail,
                    MemberCount = r.MemberCount,
                    MonitorCount = r.MonitorCount,
                    CreatedAt = r.CreatedAt
                }).ToList(),
                Total = await query.CountAsync(cancellationToken)
            };
        }

        public async Task<ServiceResult<AdminWorkspaceModel>> SetWorkspacePlanAsync(Guid adminId, Guid workspaceId, AdminSetPlanRequestModel request, CancellationToken cancellationToken = default)
        {
            var workspace = await _context.Workspaces.Include(w => w.Plan).FirstOrDefaultAsync(w => w.Id == workspaceId, cancellationToken);
            if (workspace is null)
            {
                return ServiceResult<AdminWorkspaceModel>.Fail(WorkspaceNotFound);
            }

            if (workspace.StripeSubscriptionId is not null)
            {
                return ServiceResult<AdminWorkspaceModel>.Fail(ServiceError.Conflict(
                    "This workspace pays through Stripe. Its plan follows the subscription."));
            }

            var plan = await _context.Plans.FirstOrDefaultAsync(p => p.Id == request.PlanId, cancellationToken);
            if (plan is null)
            {
                return ServiceResult<AdminWorkspaceModel>.Fail(ServiceError.BadRequest("That plan does not exist."));
            }

            if (workspace.PlanId != plan.Id)
            {
                AddAudit(adminId, "workspace.plan_changed", "Workspace", workspace.Id, workspace.Id,
                    new { from = workspace.Plan!.Name, to = plan.Name, reason = request.Reason?.Trim() }, _timeProvider.GetUtcNow().UtcDateTime);
                workspace.PlanId = plan.Id;
                await _context.SaveChangesAsync(cancellationToken);
            }

            var row = await _context.Workspaces.AsNoTracking()
                .Where(w => w.Id == workspaceId)
                .Select(w => new AdminWorkspaceModel
                {
                    Id = w.Id,
                    Name = w.Name!,
                    PlanId = w.PlanId,
                    PlanName = w.Plan!.Name!,
                    SubscriptionStatus = w.SubscriptionStatus.ToString(),
                    HasSubscription = w.StripeSubscriptionId != null,
                    OwnerEmail = w.Members.Where(m => m.Role == WorkspaceRole.Owner).Select(m => m.User!.Email).FirstOrDefault(),
                    MemberCount = w.Members.Count,
                    MonitorCount = w.Monitors.Count,
                    CreatedAt = w.CreatedAt
                })
                .FirstAsync(cancellationToken);
            return ServiceResult<AdminWorkspaceModel>.Ok(row);
        }

        public async Task<List<AdminPlanModel>> GetPlansAsync(CancellationToken cancellationToken = default) =>
            await _context.Plans
                .AsNoTracking()
                .OrderBy(p => p.PriceMonthly)
                .Select(p => new AdminPlanModel
                {
                    Id = p.Id,
                    Name = p.Name!,
                    PriceMonthly = p.PriceMonthly,
                    MaxMonitors = p.MaxMonitors,
                    MinIntervalSeconds = p.MinIntervalSeconds,
                    MaxMembers = p.MaxMembers,
                    MaxStatusPages = p.MaxStatusPages,
                    GitHubIntegration = p.GitHubIntegration,
                    CheckRetentionDays = p.CheckRetentionDays,
                    WorkspaceCount = p.Workspaces.Count
                })
                .ToListAsync(cancellationToken);

        public async Task<AdminPageModel<AdminAuditEntryModel>> GetAuditLogAsync(int limit, int offset, CancellationToken cancellationToken = default)
        {
            var items = await _context.AuditLogs
                .AsNoTracking()
                .OrderByDescending(a => a.CreatedAt)
                .Skip(offset)
                .Take(limit)
                .Select(a => new AdminAuditEntryModel
                {
                    Id = a.Id,
                    CreatedAt = a.CreatedAt,
                    Action = a.Action!,
                    EntityType = a.EntityType!,
                    EntityId = a.EntityId,
                    WorkspaceId = a.WorkspaceId,
                    AdminEmail = a.User!.Email,
                    Details = a.Details!
                })
                .ToListAsync(cancellationToken);

            return new AdminPageModel<AdminAuditEntryModel> { Items = items, Total = await _context.AuditLogs.CountAsync(cancellationToken) };
        }

        public async Task<AdminHealthModel> GetHealthAsync(CancellationToken cancellationToken = default)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var health = new AdminHealthModel
            {
                ServerTime = now,
                EmailConfigured = _smtp.IsConfigured,
                BillingConfigured = _stripe.IsConfigured,
                DatabaseOk = await _context.Database.CanConnectAsync(cancellationToken)
            };

            if (!health.DatabaseOk)
            {
                return health;
            }

            health.ActiveMonitors = await _context.Monitors.CountAsync(m => m.IsActive, cancellationToken);
            health.LastCheckAt = await _context.Monitors.MaxAsync(m => m.LastCheckedAt, cancellationToken);
            health.MonitorsCheckedLastHour = await _context.Monitors.CountAsync(m => m.LastCheckedAt >= now.AddHours(-1), cancellationToken);
            health.OverdueMonitors = await _context.Monitors.CountAsync(m => m.IsActive && m.NextCheckAt < now.AddMinutes(-2), cancellationToken);
            health.PendingAlerts = await _context.AlertLogs.CountAsync(l => l.NextAttemptAt != null, cancellationToken);
            health.FailedAlertsLast24Hours = await _context.AlertLogs.CountAsync(
                l => !l.Success && l.NextAttemptAt == null && l.SentAt >= now.AddHours(-24), cancellationToken);
            health.OngoingIncidents = await _context.Incidents.CountAsync(i => i.ResolvedAt == null, cancellationToken);
            return health;
        }

        // Every admin action is written down. Saved by the caller together with the change itself.
        private void AddAudit(Guid adminId, string action, string entityType, Guid entityId, Guid? workspaceId, object details, DateTime now)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = adminId,
                WorkspaceId = workspaceId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Details = JsonSerializer.Serialize(details),
                CreatedAt = now
            });
        }

        // "%text%" for ILIKE, with the wildcard characters of the search text made harmless.
        private static string Pattern(string search) =>
            "%" + search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
    }
}
