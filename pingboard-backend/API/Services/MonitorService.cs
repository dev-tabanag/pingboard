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
    public class MonitorService : IMonitorService
    {
        private static readonly ServiceError MonitorNotFound = ServiceError.NotFound("Monitor not found.");

        private readonly ApplicationDbContext _context;
        private readonly IWorkspaceAccessService _accessService;
        private readonly TimeProvider _timeProvider;
        private readonly IHostEnvironment _environment;
        private readonly PlanLimitSettings _planLimits;
        private readonly ILiveUpdateService _liveUpdates;

        public MonitorService(
            ApplicationDbContext context,
            IWorkspaceAccessService accessService,
            TimeProvider timeProvider,
            IHostEnvironment environment,
            IOptions<PlanLimitSettings> planLimits,
            ILiveUpdateService liveUpdates)
        {
            _liveUpdates = liveUpdates;
            _planLimits = planLimits.Value;
            _context = context;
            _accessService = accessService;
            _timeProvider = timeProvider;
            _environment = environment;
        }

        public async Task<ServiceResult<List<MonitorResponseModel>>> GetAllAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<List<MonitorResponseModel>>.Fail(access.Error!);
            }

            // Each monitor comes with its latest check, so the list can show the status code and response time.
            var monitors = await _context.Monitors
                .AsNoTracking()
                .Where(m => m.WorkspaceId == workspaceId)
                .OrderBy(m => m.CreatedAt)
                .Select(m => new
                {
                    Monitor = m,
                    LastCheck = m.CheckResults.OrderByDescending(c => c.CheckedAt).FirstOrDefault()
                })
                .ToListAsync(cancellationToken);

            var includeSecrets = CanChange(access.Value!);
            return ServiceResult<List<MonitorResponseModel>>.Ok(
                monitors.Select(m => ToResponse(m.Monitor, includeSecrets, m.LastCheck)).ToList());
        }

        public async Task<ServiceResult<MonitorResponseModel>> GetByIdAsync(Guid userId, Guid workspaceId, Guid monitorId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<MonitorResponseModel>.Fail(access.Error!);
            }

            var monitor = await _context.Monitors
                .AsNoTracking()
                .Where(m => m.Id == monitorId && m.WorkspaceId == workspaceId)
                .Select(m => new
                {
                    Monitor = m,
                    LastCheck = m.CheckResults.OrderByDescending(c => c.CheckedAt).FirstOrDefault()
                })
                .FirstOrDefaultAsync(cancellationToken);
            if (monitor is null)
            {
                return ServiceResult<MonitorResponseModel>.Fail(MonitorNotFound);
            }

            return ServiceResult<MonitorResponseModel>.Ok(
                ToResponse(monitor.Monitor, CanChange(access.Value!), monitor.LastCheck));
        }

        public async Task<ServiceResult<MonitorResponseModel>> CreateAsync(Guid userId, Guid workspaceId, MonitorRequestModel request, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<MonitorResponseModel>.Fail(access.Error!);
            }

            var plan = access.Value!.Workspace!.Plan!;

            var invalid = Validate(request, plan);
            if (invalid is not null)
            {
                return ServiceResult<MonitorResponseModel>.Fail(invalid);
            }

            var monitorCount = await _context.Monitors.CountAsync(m => m.WorkspaceId == workspaceId, cancellationToken);
            if (monitorCount >= plan.MaxMonitors)
            {
                return ServiceResult<MonitorResponseModel>.Fail(ServiceError.Conflict(
                    $"The {plan.Name} plan allows up to {plan.MaxMonitors} monitors. Upgrade the plan or delete a monitor."));
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;

            var monitor = new UptimeMonitor
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspaceId,
                CurrentStatus = MonitorStatus.Unknown,
                IsActive = true,
                NextCheckAt = now,
                CreatedAt = now
            };
            Apply(monitor, request);

            _context.Monitors.Add(monitor);
            await _context.SaveChangesAsync(cancellationToken);
            await NotifyChangedAsync(monitor);

            return ServiceResult<MonitorResponseModel>.Ok(ToResponse(monitor, includeSecrets: true));
        }

        public async Task<ServiceResult<MonitorResponseModel>> UpdateAsync(Guid userId, Guid workspaceId, Guid monitorId, MonitorRequestModel request, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<MonitorResponseModel>.Fail(access.Error!);
            }

            var invalid = Validate(request, access.Value!.Workspace!.Plan!);
            if (invalid is not null)
            {
                return ServiceResult<MonitorResponseModel>.Fail(invalid);
            }

            var monitor = await _context.Monitors.FirstOrDefaultAsync(m => m.Id == monitorId && m.WorkspaceId == workspaceId, cancellationToken);
            if (monitor is null)
            {
                return ServiceResult<MonitorResponseModel>.Fail(MonitorNotFound);
            }

            Apply(monitor, request);

            // A shorter interval takes effect right away instead of after the old, longer wait.
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var latestNextCheck = now.AddSeconds(monitor.IntervalSeconds);
            if (monitor.NextCheckAt > latestNextCheck)
            {
                monitor.NextCheckAt = latestNextCheck;
            }

            await _context.SaveChangesAsync(cancellationToken);
            await NotifyChangedAsync(monitor);

            return ServiceResult<MonitorResponseModel>.Ok(ToResponse(monitor, includeSecrets: true));
        }

        public async Task<ServiceResult<MonitorChecksModel>> GetChecksAsync(Guid userId, Guid workspaceId, Guid monitorId, int limit, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<MonitorChecksModel>.Fail(access.Error!);
            }

            // The workspace filter keeps a monitor id from another workspace unreachable.
            if (!await _context.Monitors.AnyAsync(m => m.Id == monitorId && m.WorkspaceId == workspaceId, cancellationToken))
            {
                return ServiceResult<MonitorChecksModel>.Fail(MonitorNotFound);
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var since = now.AddHours(-24);

            // The summary is calculated by the database, so it stays cheap however often the monitor checks.
            var summary = await _context.CheckResults
                .Where(c => c.MonitorId == monitorId && c.CheckedAt >= since)
                .GroupBy(c => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Up = g.Count(c => c.IsUp),
                    AverageMs = g.Where(c => c.IsUp && c.ResponseTimeMs != null).Average(c => (double?)c.ResponseTimeMs)
                })
                .FirstOrDefaultAsync(cancellationToken);

            // One average per hour for the chart (24 numbers), also grouped by the database.
            var hourly = await _context.CheckResults
                .Where(c => c.MonitorId == monitorId && c.CheckedAt >= since && c.IsUp && c.ResponseTimeMs != null)
                .GroupBy(c => c.CheckedAt.Date.AddHours(c.CheckedAt.Hour))
                .Select(g => new { Hour = g.Key, AverageMs = g.Average(c => (double)c.ResponseTimeMs!) })
                .ToListAsync(cancellationToken);

            var currentHour = now.Date.AddHours(now.Hour);
            var series = new List<int?>(24);
            for (var hoursAgo = 23; hoursAgo >= 0; hoursAgo--)
            {
                var bucket = hourly.FirstOrDefault(h => h.Hour == currentHour.AddHours(-hoursAgo));
                series.Add(bucket is null ? null : (int)Math.Round(bucket.AverageMs));
            }

            var recent = await _context.CheckResults
                .AsNoTracking()
                .Where(c => c.MonitorId == monitorId)
                .OrderByDescending(c => c.CheckedAt)
                .Take(Math.Clamp(limit, 1, 200))
                .ToListAsync(cancellationToken);

            return ServiceResult<MonitorChecksModel>.Ok(new MonitorChecksModel
            {
                Checks24h = summary?.Total ?? 0,
                Uptime24h = summary is { Total: > 0 } ? Math.Round(100.0 * summary.Up / summary.Total, 2) : null,
                AverageResponseTimeMs24h = summary?.AverageMs is { } average ? (int)Math.Round(average) : null,
                HourlyResponseTimesMs = series,
                Recent = recent.Select(CheckResultMapper.ToResponse).ToList()
            });
        }

        public async Task<ServiceResult> DeleteAsync(Guid userId, Guid workspaceId, Guid monitorId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult.Fail(access.Error!);
            }

            var monitor = await _context.Monitors.FirstOrDefaultAsync(m => m.Id == monitorId && m.WorkspaceId == workspaceId, cancellationToken);
            if (monitor is null)
            {
                return ServiceResult.Fail(MonitorNotFound);
            }

            // Check results, incidents and daily stats are removed with it (cascade).
            _context.Monitors.Remove(monitor);
            await _context.SaveChangesAsync(cancellationToken);
            await NotifyChangedAsync(monitor, incidentsChanged: true);

            return ServiceResult.Ok();
        }

        public async Task<ServiceResult<MonitorResponseModel>> SetActiveAsync(Guid userId, Guid workspaceId, Guid monitorId, bool isActive, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<MonitorResponseModel>.Fail(access.Error!);
            }

            var monitor = await _context.Monitors.FirstOrDefaultAsync(m => m.Id == monitorId && m.WorkspaceId == workspaceId, cancellationToken);
            if (monitor is null)
            {
                return ServiceResult<MonitorResponseModel>.Fail(MonitorNotFound);
            }

            if (monitor.IsActive != isActive)
            {
                monitor.IsActive = isActive;
                if (isActive)
                {
                    monitor.NextCheckAt = _timeProvider.GetUtcNow().UtcDateTime;
                }

                await _context.SaveChangesAsync(cancellationToken);
                await NotifyChangedAsync(monitor);
            }

            return ServiceResult<MonitorResponseModel>.Ok(ToResponse(monitor, includeSecrets: true));
        }

        // Lets other members (and the user's other tabs) see the change without reloading.
        private Task NotifyChangedAsync(UptimeMonitor monitor, bool incidentsChanged = false)
        {
            return _liveUpdates.MonitorChangedAsync(new MonitorChangedModel
            {
                WorkspaceId = monitor.WorkspaceId,
                MonitorId = monitor.Id,
                StatusChanged = true,
                IncidentsChanged = incidentsChanged
            });
        }

        // Owners and Admins can change monitors, and are the only ones who see headers and bodies.
        private static bool CanChange(WorkspaceMember membership) => membership.Role.IsAtLeast(WorkspaceRole.Admin);

        private ServiceError? Validate(MonitorRequestModel request, Plan plan)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return ServiceError.BadRequest("Give the monitor a name.");
            }

            var urlError = MonitorInputValidator.ValidateUrl(request.Url, _environment.IsDevelopment(), out _);
            if (urlError is not null)
            {
                return ServiceError.BadRequest(urlError);
            }

            var minInterval = _planLimits.GetMinIntervalSeconds(plan);
            if (request.IntervalSeconds < minInterval)
            {
                return ServiceError.Conflict(
                    $"The {plan.Name} plan checks at most every {minInterval} seconds. Choose a longer interval or upgrade the plan.");
            }

            if (request.TimeoutSeconds > request.IntervalSeconds)
            {
                return ServiceError.BadRequest("The timeout can't be longer than the check interval.");
            }

            if (!string.IsNullOrEmpty(request.RequestBody) && request.Method != MonitorHttpMethod.Post)
            {
                return ServiceError.BadRequest("A request body can only be sent with the POST method.");
            }

            if (!string.IsNullOrWhiteSpace(request.ExpectedKeyword) && request.Method == MonitorHttpMethod.Head)
            {
                return ServiceError.BadRequest("A HEAD request has no page to search. Use GET or POST to look for text.");
            }

            if (request.SslExpiryWarnDays is not null && !request.Url.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return ServiceError.BadRequest("The SSL certificate warning is only for https addresses.");
            }

            var headerError = MonitorInputValidator.ValidateHeaders(request.RequestHeaders);
            return headerError is null ? null : ServiceError.BadRequest(headerError);
        }

        // Copies the editable fields. The URL is stored in its trimmed form.
        private static void Apply(UptimeMonitor monitor, MonitorRequestModel request)
        {
            // A different address or warning period means the stored certificate date no longer applies.
            var certificateStale = monitor.Url != request.Url.Trim() || monitor.SslExpiryWarnDays != request.SslExpiryWarnDays;
            if (certificateStale)
            {
                monitor.SslExpiresAt = null;
                monitor.SslCheckedAt = null;
            }

            monitor.Name = request.Name.Trim();
            monitor.Url = request.Url.Trim();
            monitor.ExpectedKeyword = string.IsNullOrWhiteSpace(request.ExpectedKeyword) ? null : request.ExpectedKeyword.Trim();
            monitor.SslExpiryWarnDays = request.SslExpiryWarnDays;
            monitor.Method = request.Method;
            monitor.ExpectedStatusCode = request.ExpectedStatusCode;
            monitor.IntervalSeconds = request.IntervalSeconds;
            monitor.TimeoutSeconds = request.TimeoutSeconds;
            monitor.FollowRedirects = request.FollowRedirects;
            monitor.RequestHeaders = request.RequestHeaders is { Count: > 0 }
                ? JsonSerializer.Serialize(request.RequestHeaders)
                : null;
            monitor.RequestBody = string.IsNullOrEmpty(request.RequestBody) ? null : request.RequestBody;
        }
    
        // Maps a monitor to the model that is safe to return. `includeSecrets` is false for plain Members.
        private static MonitorResponseModel ToResponse(UptimeMonitor monitor, bool includeSecrets, CheckResult? lastCheck = null)
        {
            return new MonitorResponseModel
            {
                Id = monitor.Id,
                Name = monitor.Name!,
                Url = monitor.Url!,
                Method = monitor.Method,
                ExpectedStatusCode = monitor.ExpectedStatusCode,
                IntervalSeconds = monitor.IntervalSeconds,
                TimeoutSeconds = monitor.TimeoutSeconds,
                FollowRedirects = monitor.FollowRedirects,
                ExpectedKeyword = monitor.ExpectedKeyword,
                SslExpiryWarnDays = monitor.SslExpiryWarnDays,
                SslExpiresAt = monitor.SslExpiryWarnDays is null ? null : monitor.SslExpiresAt,
                RequestHeaders = includeSecrets && monitor.RequestHeaders is not null
                    ? JsonSerializer.Deserialize<Dictionary<string, string>>(monitor.RequestHeaders)
                    : null,
                RequestBody = includeSecrets ? monitor.RequestBody : null,
                IsActive = monitor.IsActive,
                CurrentStatus = monitor.CurrentStatus,
                LastCheckedAt = monitor.LastCheckedAt,
                LastStatusCode = lastCheck?.StatusCode,
                LastResponseTimeMs = lastCheck?.ResponseTimeMs,
                LastErrorMessage = lastCheck?.ErrorMessage,
                CreatedAt = monitor.CreatedAt
            };
        }
    }
}
