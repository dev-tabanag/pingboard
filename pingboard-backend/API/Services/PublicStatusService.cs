using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using DataAccess;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace API.Services
{
    public class PublicStatusService : IPublicStatusService
    {
        private const int UptimeDays = 90;
        private const int IncidentDays = 30;
        private const int MaxIncidents = 20;

        // Anyone can call the public endpoint as often as they like, so the database is asked at most this often per page.
        private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(15);

        private static readonly ServiceError PageNotFound = ServiceError.NotFound("Status page not found.");

        private readonly ApplicationDbContext _context;
        private readonly IDailyStatsService _dailyStats;
        private readonly IMemoryCache _cache;
        private readonly TimeProvider _timeProvider;

        public PublicStatusService(
            ApplicationDbContext context,
            IDailyStatsService dailyStats,
            IMemoryCache cache,
            TimeProvider timeProvider)
        {
            _context = context;
            _dailyStats = dailyStats;
            _cache = cache;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<PublicStatusPageModel>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
        {
            slug = slug.ToLowerInvariant();

            if (_cache.TryGetValue(CacheKey(slug), out PublicStatusPageModel? cached))
            {
                return ServiceResult<PublicStatusPageModel>.Ok(cached!);
            }

            var pageId = await _context.StatusPages
                .Where(p => p.Slug == slug && p.IsPublic)
                .Select(p => (Guid?)p.Id)
                .FirstOrDefaultAsync(cancellationToken);

            var model = pageId is null ? null : await BuildAsync(pageId.Value, cancellationToken);
            if (model is null)
            {
                return ServiceResult<PublicStatusPageModel>.Fail(PageNotFound);
            }

            _cache.Set(CacheKey(slug), model, CacheDuration);
            return ServiceResult<PublicStatusPageModel>.Ok(model);
        }

        public void Forget(string slug) => _cache.Remove(CacheKey(slug));

        public async Task<PublicStatusPageModel?> BuildAsync(Guid statusPageId, CancellationToken cancellationToken = default)
        {
            var page = await _context.StatusPages
                .AsNoTracking()
                .Where(p => p.Id == statusPageId)
                .Select(p => new { p.Title, p.WorkspaceId })
                .FirstOrDefaultAsync(cancellationToken);
            if (page is null)
            {
                return null;
            }

            var monitors = await _context.StatusPageMonitors
                .AsNoTracking()
                .Where(s => s.StatusPageId == statusPageId && s.Monitor!.WorkspaceId == page.WorkspaceId)
                .OrderBy(s => s.SortOrder)
                .Select(s => new
                {
                    s.MonitorId,
                    Name = s.DisplayName ?? s.Monitor!.Name,
                    s.Monitor!.IsActive,
                    s.Monitor.CurrentStatus
                })
                .ToListAsync(cancellationToken);

            var ids = monitors.Select(m => m.MonitorId).ToArray();
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var today = DateOnly.FromDateTime(now);
            var firstDay = today.AddDays(1 - UptimeDays);

            var days = (await _dailyStats.GetAsync(ids, firstDay, today, cancellationToken))
                .ToDictionary(d => (d.MonitorId, d.Date));

            var incidentsSince = now.AddDays(-IncidentDays);
            var incidents = await _context.Incidents
                .AsNoTracking()
                .Where(i => ids.Contains(i.MonitorId) && (i.ResolvedAt == null || i.ResolvedAt >= incidentsSince))
                // Ongoing ones first, so the limit never drops them.
                .OrderByDescending(i => i.ResolvedAt == null)
                .ThenByDescending(i => i.StartedAt)
                .Take(MaxIncidents)
                .Select(i => new { i.MonitorId, i.StartedAt, i.ResolvedAt })
                .ToListAsync(cancellationToken);

            var down = incidents.Where(i => i.ResolvedAt == null).Select(i => i.MonitorId).ToHashSet();
            var names = monitors.ToDictionary(m => m.MonitorId, m => m.Name!);

            var rows = monitors.Select(m =>
            {
                var daily = new List<DailyUptimeModel>(UptimeDays);
                var total = 0;
                var up = 0;

                for (var date = firstDay; date <= today; date = date.AddDays(1))
                {
                    days.TryGetValue((m.MonitorId, date), out var day);
                    total += day?.TotalChecks ?? 0;
                    up += day?.UpChecks ?? 0;
                    daily.Add(new DailyUptimeModel
                    {
                        Date = date,
                        UptimePercent = Percent(day?.UpChecks ?? 0, day?.TotalChecks ?? 0),
                        TotalChecks = day?.TotalChecks ?? 0
                    });
                }

                return new PublicStatusMonitorModel
                {
                    Name = m.Name!,
                    // An open incident counts even when the monitor was paused while down: it never recovered.
                    Status = down.Contains(m.MonitorId) || (m.IsActive && m.CurrentStatus == MonitorStatus.Down)
                        ? PublicMonitorStatusModel.Down
                        : !m.IsActive ? PublicMonitorStatusModel.Paused
                        : m.CurrentStatus == MonitorStatus.Up ? PublicMonitorStatusModel.Up
                        : PublicMonitorStatusModel.Unknown,
                    UptimePercent90d = Percent(up, total),
                    DailyUptime = daily
                };
            }).ToList();

            return new PublicStatusPageModel
            {
                Title = page.Title!,
                Status = Overall(rows),
                Monitors = rows,
                Incidents = incidents
                    .OrderByDescending(i => i.StartedAt)
                    .Select(i => new PublicStatusIncidentModel
                    {
                        MonitorName = names[i.MonitorId],
                        StartedAt = i.StartedAt,
                        ResolvedAt = i.ResolvedAt,
                        DurationSeconds = (long)Math.Max(0, ((i.ResolvedAt ?? now) - i.StartedAt).TotalSeconds)
                    })
                    .ToList(),
                UpdatedAt = now
            };
        }

        private static string CacheKey(string slug) => $"status-page:{slug}";

        // Paused monitors say nothing about whether things work, so they don't count.
        private static PublicOverallStatusModel Overall(List<PublicStatusMonitorModel> monitors)
        {
            var down = monitors.Count(m => m.Status == PublicMonitorStatusModel.Down);
            var up = monitors.Count(m => m.Status == PublicMonitorStatusModel.Up);

            if (down > 0)
            {
                return up > 0 ? PublicOverallStatusModel.PartialOutage : PublicOverallStatusModel.MajorOutage;
            }

            return up > 0 ? PublicOverallStatusModel.Operational : PublicOverallStatusModel.Unknown;
        }

        // Rounded down, so a day or a period with any failed check never reads as 100%.
        private static double? Percent(int up, int total)
        {
            return total > 0 ? Math.Floor(10000.0 * up / total) / 100 : null;
        }
    }
}
