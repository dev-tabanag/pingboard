using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using DataAccess;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    public class DashboardService : IDashboardService
    {
        private const int MaxOngoingIncidentsShown = 5;

        private readonly ApplicationDbContext _context;
        private readonly IWorkspaceAccessService _accessService;
        private readonly IDailyStatsService _dailyStats;
        private readonly TimeProvider _timeProvider;

        public DashboardService(
            ApplicationDbContext context,
            IWorkspaceAccessService accessService,
            IDailyStatsService dailyStats,
            TimeProvider timeProvider)
        {
            _context = context;
            _accessService = accessService;
            _dailyStats = dailyStats;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<DashboardModel>> GetAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<DashboardModel>.Fail(access.Error!);
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var today = DateOnly.FromDateTime(now);
            var since24Hours = now.AddHours(-24);

            var monitors = await _context.Monitors
                .AsNoTracking()
                .Where(m => m.WorkspaceId == workspaceId)
                .OrderBy(m => m.CreatedAt)
                .Select(m => new { m.Id, m.Name, m.Url, m.IsActive, m.CurrentStatus, m.LastCheckedAt })
                .ToListAsync(cancellationToken);

            var ids = monitors.Select(m => m.Id).ToArray();

            // Last 24 hours: one grouped query for all the workspace's monitors.
            var last24Hours = ids.Length == 0
                ? new Dictionary<Guid, MonitorWindowRow>()
                : (await _context.Database.SqlQuery<MonitorWindowRow>($"""
                    SELECT "MonitorId",
                           COUNT(*)::int AS "Total",
                           (COUNT(*) FILTER (WHERE "IsUp"))::int AS "UpChecks",
                           (COALESCE(SUM("ResponseTimeMs") FILTER (WHERE "IsUp" AND "ResponseTimeMs" IS NOT NULL), 0))::bigint AS "SumMs",
                           (COUNT(*) FILTER (WHERE "IsUp" AND "ResponseTimeMs" IS NOT NULL))::int AS "CountMs"
                    FROM "CheckResults"
                    WHERE "MonitorId" = ANY({ids}) AND "CheckedAt" >= {since24Hours}
                    GROUP BY "MonitorId"
                    """).ToListAsync(cancellationToken)).ToDictionary(r => r.MonitorId);

            // Last 30 days (today and the 29 days before it), from the daily numbers.
            var last30Days = (await _dailyStats.GetAsync(ids, today.AddDays(-29), today, cancellationToken))
                .GroupBy(d => d.MonitorId)
                .ToDictionary(g => g.Key, g => (Total: g.Sum(d => d.TotalChecks), Up: g.Sum(d => d.UpChecks)));

            // An incident has no WorkspaceId of its own: it belongs to its monitor.
            var ongoing = _context.Incidents.AsNoTracking().Where(i => i.Monitor!.WorkspaceId == workspaceId && i.ResolvedAt == null);

            var ongoingIncidentCount = await ongoing.CountAsync(cancellationToken);
            var ongoingIncidents = await ongoing
                .Include(i => i.Monitor)
                .Include(i => i.SuspectedDeploy)
                .OrderByDescending(i => i.StartedAt)
                .Take(MaxOngoingIncidentsShown)
                .ToListAsync(cancellationToken);
            var since30Days = now.AddDays(-30);
            var incidentsLast30Days = await _context.Incidents
                .CountAsync(i => i.Monitor!.WorkspaceId == workspaceId && i.StartedAt >= since30Days, cancellationToken);

            var ongoingMonitorIds = await ongoing.Select(i => i.MonitorId).ToListAsync(cancellationToken);

            var rows = monitors.Select(m =>
            {
                last24Hours.TryGetValue(m.Id, out var window);
                last30Days.TryGetValue(m.Id, out var month);

                return new DashboardMonitorModel
                {
                    Id = m.Id,
                    Name = m.Name!,
                    Url = m.Url!,
                    IsActive = m.IsActive,
                    CurrentStatus = m.CurrentStatus,
                    LastCheckedAt = m.LastCheckedAt,
                    HasOngoingIncident = ongoingMonitorIds.Contains(m.Id),
                    Uptime24h = Percent(window?.UpChecks, window?.Total),
                    Uptime30d = Percent(month.Up, month.Total),
                    AverageResponseTimeMs24h = window is { CountMs: > 0 } ? (int)Math.Round((double)window.SumMs / window.CountMs) : null
                };
            }).ToList();

            var activeMonitors = monitors.Where(m => m.IsActive).ToList();
            var totalSuccessful = last24Hours.Values.Sum(w => w.CountMs);

            return ServiceResult<DashboardModel>.Ok(new DashboardModel
            {
                Monitors = new DashboardCountsModel
                {
                    Total = monitors.Count,
                    Paused = monitors.Count - activeMonitors.Count,
                    Up = activeMonitors.Count(m => m.CurrentStatus == MonitorStatus.Up),
                    Down = activeMonitors.Count(m => m.CurrentStatus == MonitorStatus.Down),
                    Pending = activeMonitors.Count(m => m.CurrentStatus == MonitorStatus.Unknown)
                },
                Uptime24h = Average(rows.Select(r => r.Uptime24h)),
                Uptime30d = Average(rows.Select(r => r.Uptime30d)),
                AverageResponseTimeMs24h = totalSuccessful > 0
                    ? (int)Math.Round((double)last24Hours.Values.Sum(w => w.SumMs) / totalSuccessful)
                    : null,
                OngoingIncidentCount = ongoingIncidentCount,
                IncidentsLast30Days = incidentsLast30Days,
                OngoingIncidents = ongoingIncidents.Select(i => IncidentMapper.ToResponse(i, now)).ToList(),
                MonitorList = rows
            });
        }

        // Uptime in percent, 0-100 with two decimals. Null when there were no checks.
        private static double? Percent(int? up, int? total)
        {
            return total is > 0 ? Math.Round(100.0 * up!.Value / total.Value, 2) : null;
        }

        // The average of the monitors that have a value, so a monitor without checks doesn't count as 0%.
        private static double? Average(IEnumerable<double?> values)
        {
            var present = values.Where(v => v is not null).Select(v => v!.Value).ToList();
            return present.Count > 0 ? Math.Round(present.Average(), 2) : null;
        }
    }
}
