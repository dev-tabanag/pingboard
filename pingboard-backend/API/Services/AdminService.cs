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
        private readonly BillingSettings _billing;

        public AdminService(ApplicationDbContext context, TimeProvider timeProvider, IOptions<SmtpSettings> smtp, IOptions<StripeSettings> stripe, IOptions<BillingSettings> billing)
        {
            _context = context;
            _timeProvider = timeProvider;
            _smtp = smtp.Value;
            _stripe = stripe.Value;
            _billing = billing.Value;
        }

        public async Task<AdminOverviewModel> GetOverviewAsync(CancellationToken cancellationToken = default)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var today = DateOnly.FromDateTime(now);
            var since30 = now.Date.AddDays(-29);
            var since14 = today.AddDays(-13);

            var byPlan = await _context.Workspaces
                .AsNoTracking()
                .GroupBy(w => w.Plan!.Name)
                .Select(g => new AdminPlanCountModel { PlanName = g.Key!, Count = g.Count() })
                .ToListAsync(cancellationToken);

            var signups = await _context.Users.AsNoTracking()
                .Where(u => u.CreatedAt >= since30)
                .GroupBy(u => u.CreatedAt.Date)
                .Select(g => new { Day = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            var incidents = await _context.Incidents.AsNoTracking()
                .Where(i => i.StartedAt >= since30)
                .GroupBy(i => i.StartedAt.Date)
                .Select(g => new { Day = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            var checks = await _context.MonitorDailyStats.AsNoTracking()
                .Where(d => d.Date >= since14)
                .GroupBy(d => d.Date)
                .Select(g => new { g.Key, Total = g.Sum(d => (long)d.TotalChecks), Up = g.Sum(d => (long)d.UpChecks) })
                .ToListAsync(cancellationToken);

            var recentUsers = await QueryUsers(_context.Users.AsNoTracking())
                .OrderByDescending(u => u.CreatedAt)
                .Take(6)
                .ToListAsync(cancellationToken);

            var recentIncidents = await QueryIncidents(_context.Incidents.AsNoTracking().OrderByDescending(i => i.StartedAt).Take(8))
                .ToListAsync(cancellationToken);

            return new AdminOverviewModel
            {
                Users = await _context.Users.CountAsync(cancellationToken),
                UsersLast7Days = await _context.Users.CountAsync(u => u.CreatedAt >= now.AddDays(-7), cancellationToken),
                SuspendedUsers = await _context.Users.CountAsync(u => u.IsSuspended, cancellationToken),
                ActiveUsersLast7Days = await _context.RefreshTokens
                    .Where(t => t.CreatedAt >= now.AddDays(-7))
                    .Select(t => t.UserId)
                    .Distinct()
                    .CountAsync(cancellationToken),
                Workspaces = await _context.Workspaces.CountAsync(cancellationToken),
                PaidWorkspaces = await _context.Workspaces.CountAsync(w => w.StripeSubscriptionId != null, cancellationToken),
                Monitors = await _context.Monitors.CountAsync(cancellationToken),
                ActiveMonitors = await _context.Monitors.CountAsync(m => m.IsActive, cancellationToken),
                OngoingIncidents = await _context.Incidents.CountAsync(i => i.ResolvedAt == null, cancellationToken),
                IncidentsLast24Hours = await _context.Incidents.CountAsync(i => i.StartedAt >= now.AddHours(-24), cancellationToken),
                WorkspacesByPlan = byPlan.OrderBy(p => p.PlanName).ToList(),
                SignupsByDay = FillDays(signups.ToDictionary(s => DateOnly.FromDateTime(s.Day), s => s.Count), today, 30),
                IncidentsByDay = FillDays(incidents.ToDictionary(s => DateOnly.FromDateTime(s.Day), s => s.Count), today, 30),
                ChecksByDay = Enumerable.Range(0, 14)
                    .Select(i => since14.AddDays(i))
                    .Select(day => checks.FirstOrDefault(c => c.Key == day) is { } c
                        ? new AdminDayChecksModel { Date = day, TotalChecks = c.Total, UpChecks = c.Up }
                        : new AdminDayChecksModel { Date = day })
                    .ToList(),
                RecentUsers = recentUsers,
                RecentIncidents = recentIncidents
            };
        }

        // Sort keys: name, email, status, workspaces, lastActive, joined. Filters: active, suspended, admins.
        public async Task<AdminPageModel<AdminUserModel>> GetUsersAsync(AdminListQueryModel list, CancellationToken cancellationToken = default)
        {
            var (sort, desc) = ReadSort(list);

            var query = _context.Users.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(list.Search))
            {
                var pattern = Pattern(list.Search);
                query = query.Where(u => EF.Functions.ILike(u.Email!, pattern, "\\") || EF.Functions.ILike(u.FullName!, pattern, "\\"));
            }

            query = list.Filter?.ToLowerInvariant() switch
            {
                "active" => query.Where(u => !u.IsSuspended),
                "suspended" => query.Where(u => u.IsSuspended),
                "admins" => query.Where(u => u.IsPlatformAdmin),
                _ => query
            };

            var projected = QueryUsers(query);
            var ordered = sort switch
            {
                "name" => Order(projected, u => u.FullName.ToLower(), desc),
                "email" => Order(projected, u => u.Email.ToLower(), desc),
                "status" => Order(projected, u => u.IsSuspended, desc),
                "workspaces" => Order(projected, u => u.WorkspaceCount, desc),
                // People who never signed in always go last.
                "lastactive" => desc
                    ? projected.OrderBy(u => u.LastActiveAt == null).ThenByDescending(u => u.LastActiveAt)
                    : projected.OrderBy(u => u.LastActiveAt == null).ThenBy(u => u.LastActiveAt),
                "joined" => Order(projected, u => u.CreatedAt, desc),
                _ => projected.OrderByDescending(u => u.CreatedAt)
            };

            var items = await ordered.ThenBy(u => u.Id).Skip(list.Offset).Take(list.Limit).ToListAsync(cancellationToken);
            return new AdminPageModel<AdminUserModel> { Items = items, Total = await query.CountAsync(cancellationToken) };
        }

        public async Task<ServiceResult<AdminUserDetailModel>> GetUserAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            var user = await QueryUsers(_context.Users.AsNoTracking().Where(u => u.Id == userId)).FirstOrDefaultAsync(cancellationToken);
            if (user is null)
            {
                return ServiceResult<AdminUserDetailModel>.Fail(UserNotFound);
            }

            var workspaces = await _context.WorkspaceMembers.AsNoTracking()
                .Where(m => m.UserId == userId)
                .OrderBy(m => m.Workspace!.Name)
                .Select(m => new AdminUserWorkspaceModel
                {
                    Id = m.WorkspaceId,
                    Name = m.Workspace!.Name!,
                    Role = m.Role.ToString(),
                    PlanName = m.Workspace.Plan!.Name!,
                    MonitorCount = m.Workspace.Monitors.Count,
                    JoinedAt = m.JoinedAt
                })
                .ToListAsync(cancellationToken);

            var activity = await _context.AuditLogs.AsNoTracking()
                .Where(a => a.EntityType == "User" && a.EntityId == userId)
                .OrderByDescending(a => a.CreatedAt)
                .Take(10)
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

            return ServiceResult<AdminUserDetailModel>.Ok(new AdminUserDetailModel { User = user, Workspaces = workspaces, Activity = activity });
        }

        public async Task<ServiceResult<AdminUserModel>> SetPlatformAdminAsync(Guid adminId, Guid userId, bool isAdmin, CancellationToken cancellationToken = default)
        {
            if (userId == adminId)
            {
                return ServiceResult<AdminUserModel>.Fail(ServiceError.Conflict("You can't change your own admin role."));
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null)
            {
                return ServiceResult<AdminUserModel>.Fail(UserNotFound);
            }

            if (isAdmin && (user.IsSuspended || !user.EmailVerified))
            {
                return ServiceResult<AdminUserModel>.Fail(ServiceError.Conflict("Only a verified, active account can become a super admin."));
            }

            if (user.IsPlatformAdmin != isAdmin)
            {
                user.IsPlatformAdmin = isAdmin;
                AddAudit(adminId, isAdmin ? "user.admin_granted" : "user.admin_revoked", "User", user.Id, null, new { user.Email }, _timeProvider.GetUtcNow().UtcDateTime);
                await _context.SaveChangesAsync(cancellationToken);
            }

            return ServiceResult<AdminUserModel>.Ok(await QueryUsers(_context.Users.AsNoTracking().Where(u => u.Id == userId)).FirstAsync(cancellationToken));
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
                LastActiveAt = await _context.RefreshTokens.Where(t => t.UserId == user.Id).MaxAsync(t => (DateTime?)t.CreatedAt, cancellationToken),
                CreatedAt = user.CreatedAt
            });
        }

        // Sort keys: name, owner, plan, members, monitors, created. Filter: a plan id.
        public async Task<AdminPageModel<AdminWorkspaceModel>> GetWorkspacesAsync(AdminListQueryModel list, CancellationToken cancellationToken = default)
        {
            var (sort, desc) = ReadSort(list);

            var query = _context.Workspaces.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(list.Search))
            {
                var pattern = Pattern(list.Search);
                query = query.Where(w => EF.Functions.ILike(w.Name!, pattern, "\\")
                    || w.Members.Any(m => m.Role == WorkspaceRole.Owner && EF.Functions.ILike(m.User!.Email!, pattern, "\\")));
            }

            if (Guid.TryParse(list.Filter, out var planId))
            {
                query = query.Where(w => w.PlanId == planId);
            }

            var projected = query.Select(w => new
            {
                w.Id,
                w.Name,
                w.PlanId,
                PlanName = w.Plan!.Name,
                w.SubscriptionStatus,
                HasSubscription = w.StripeSubscriptionId != null,
                IsDemoSubscription = w.StripeSubscriptionId != null && w.StripeSubscriptionId.StartsWith("demo_"),
                OwnerEmail = w.Members.Where(m => m.Role == WorkspaceRole.Owner).Select(m => m.User!.Email).FirstOrDefault(),
                MemberCount = w.Members.Count,
                MonitorCount = w.Monitors.Count,
                w.CreatedAt
            });

            var ordered = sort switch
            {
                "name" => Order(projected, w => w.Name!.ToLower(), desc),
                "owner" => Order(projected, w => (w.OwnerEmail ?? "").ToLower(), desc),
                "plan" => Order(projected, w => w.PlanName, desc),
                "members" => Order(projected, w => w.MemberCount, desc),
                "monitors" => Order(projected, w => w.MonitorCount, desc),
                "created" => Order(projected, w => w.CreatedAt, desc),
                _ => projected.OrderByDescending(w => w.CreatedAt)
            };

            var rows = await ordered.ThenBy(w => w.Id).Skip(list.Offset).Take(list.Limit).ToListAsync(cancellationToken);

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
                    IsDemoSubscription = r.IsDemoSubscription,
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
                    "This workspace has a subscription. Its plan follows the subscription."));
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
                    IsDemoSubscription = w.StripeSubscriptionId != null && w.StripeSubscriptionId.StartsWith("demo_"),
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

        // Sort keys: monitor, workspace, status, started, duration, error. Filters: Ongoing, Resolved (anything else = all).
        public async Task<ServiceResult<AdminPageModel<AdminIncidentModel>>> GetIncidentsAsync(AdminListQueryModel list, CancellationToken cancellationToken = default)
        {
            var (sort, desc) = ReadSort(list);
            var now = _timeProvider.GetUtcNow().UtcDateTime;

            var query = _context.Incidents.AsNoTracking().AsQueryable();
            switch (list.Filter?.ToLowerInvariant())
            {
                case null or "" or "all":
                    break;
                case "ongoing":
                    query = query.Where(i => i.ResolvedAt == null);
                    break;
                case "resolved":
                    query = query.Where(i => i.ResolvedAt != null);
                    break;
                default:
                    return ServiceResult<AdminPageModel<AdminIncidentModel>>.Fail(ServiceError.BadRequest("The filter must be All, Ongoing or Resolved."));
            }

            if (!string.IsNullOrWhiteSpace(list.Search))
            {
                var pattern = Pattern(list.Search);
                query = query.Where(i => EF.Functions.ILike(i.Monitor!.Name!, pattern, "\\")
                    || EF.Functions.ILike(i.Monitor.Url!, pattern, "\\")
                    || EF.Functions.ILike(i.Monitor.Workspace!.Name!, pattern, "\\")
                    || (i.ErrorMessage != null && EF.Functions.ILike(i.ErrorMessage, pattern, "\\")));
            }

            var ordered = sort switch
            {
                "monitor" => Order(query, i => i.Monitor!.Name!.ToLower(), desc),
                "workspace" => Order(query, i => i.Monitor!.Workspace!.Name!.ToLower(), desc),
                "status" => Order(query, i => i.ResolvedAt == null, desc),
                "started" => Order(query, i => i.StartedAt, desc),
                "duration" => Order(query, i => (i.ResolvedAt ?? now) - i.StartedAt, desc),
                "error" => Order(query, i => i.ErrorType, desc),
                _ => query.OrderByDescending(i => i.StartedAt)
            };

            var items = await QueryIncidents(ordered.ThenBy(i => i.Id).Skip(list.Offset).Take(list.Limit)).ToListAsync(cancellationToken);
            return ServiceResult<AdminPageModel<AdminIncidentModel>>.Ok(
                new AdminPageModel<AdminIncidentModel> { Items = items, Total = await query.CountAsync(cancellationToken) });
        }

        // Sort keys: when, admin, action. Search matches the action, the thing changed and the admin's email.
        public async Task<AdminPageModel<AdminAuditEntryModel>> GetAuditLogAsync(AdminListQueryModel list, CancellationToken cancellationToken = default)
        {
            var (sort, desc) = ReadSort(list);

            var query = _context.AuditLogs.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(list.Search))
            {
                var pattern = Pattern(list.Search);
                query = query.Where(a => EF.Functions.ILike(a.Action!, pattern, "\\")
                    || EF.Functions.ILike(a.EntityType!, pattern, "\\")
                    || (a.User != null && EF.Functions.ILike(a.User.Email!, pattern, "\\")));
            }

            var ordered = sort switch
            {
                "admin" => Order(query, a => (a.User!.Email ?? "").ToLower(), desc),
                "action" => Order(query, a => a.Action!, desc),
                "when" => Order(query, a => a.CreatedAt, desc),
                _ => query.OrderByDescending(a => a.CreatedAt)
            };

            var items = await ordered
                .ThenBy(a => a.Id)
                .Skip(list.Offset)
                .Take(list.Limit)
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

            return new AdminPageModel<AdminAuditEntryModel> { Items = items, Total = await query.CountAsync(cancellationToken) };
        }

        public async Task<AdminHealthModel> GetHealthAsync(CancellationToken cancellationToken = default)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var health = new AdminHealthModel
            {
                ServerTime = now,
                EmailConfigured = _smtp.IsConfigured,
                BillingConfigured = _stripe.IsConfigured || _billing.DemoMode,
                BillingDemo = _billing.DemoMode && !_stripe.IsConfigured,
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

        private IQueryable<AdminUserModel> QueryUsers(IQueryable<User> users) =>
            users.Select(u => new AdminUserModel
            {
                Id = u.Id,
                Email = u.Email!,
                FullName = u.FullName!,
                EmailVerified = u.EmailVerified,
                IsSuspended = u.IsSuspended,
                IsPlatformAdmin = u.IsPlatformAdmin,
                WorkspaceCount = u.WorkspaceMemberships.Count,
                LastActiveAt = u.RefreshTokens.Max(t => (DateTime?)t.CreatedAt),
                CreatedAt = u.CreatedAt
            });

        // The caller sorts (and pages) the incidents first.
        private static IQueryable<AdminIncidentModel> QueryIncidents(IQueryable<Incident> incidents) =>
            incidents.Select(i => new AdminIncidentModel
            {
                Id = i.Id,
                MonitorName = i.Monitor!.Name!,
                MonitorUrl = i.Monitor.Url!,
                WorkspaceId = i.Monitor.WorkspaceId,
                WorkspaceName = i.Monitor.Workspace!.Name!,
                StartedAt = i.StartedAt,
                ResolvedAt = i.ResolvedAt,
                ErrorType = i.ErrorType.ToString(),
                ErrorMessage = i.ErrorMessage
            });

        // One entry for each of the last `days` days, with 0 where nothing happened.
        private static List<AdminDayCountModel> FillDays(Dictionary<DateOnly, int> counts, DateOnly today, int days) =>
            Enumerable.Range(0, days)
                .Select(i => today.AddDays(i - (days - 1)))
                .Select(day => new AdminDayCountModel { Date = day, Count = counts.GetValueOrDefault(day) })
                .ToList();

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

        // The sort key (lower case) and direction the table asked for.
        private static (string Sort, bool Descending) ReadSort(AdminListQueryModel list) =>
            ((list.Sort ?? "").Trim().ToLowerInvariant(), string.Equals(list.Dir, "desc", StringComparison.OrdinalIgnoreCase));

        private static IOrderedQueryable<T> Order<T, TKey>(IQueryable<T> query, System.Linq.Expressions.Expression<Func<T, TKey>> key, bool descending) =>
            descending ? query.OrderByDescending(key) : query.OrderBy(key);

        // "%text%" for ILIKE, with the wildcard characters of the search text made harmless.
        private static string Pattern(string search) =>
            "%" + search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
    }
}
