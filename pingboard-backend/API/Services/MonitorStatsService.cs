using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using DataAccess;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    public class MonitorStatsService : IMonitorStatsService
    {
        private readonly ApplicationDbContext _context;
        private readonly IWorkspaceAccessService _accessService;
        private readonly IDailyStatsService _dailyStats;
        private readonly TimeProvider _timeProvider;

        public MonitorStatsService(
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

        public async Task<ServiceResult<MonitorStatsModel>> GetAsync(Guid userId, Guid workspaceId, Guid monitorId, MonitorStatsRangeModel range, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<MonitorStatsModel>.Fail(access.Error!);
            }

            // The workspace filter keeps a monitor id from another workspace unreachable.
            if (!await _context.Monitors.AnyAsync(m => m.Id == monitorId && m.WorkspaceId == workspaceId, cancellationToken))
            {
                return ServiceResult<MonitorStatsModel>.Fail(ServiceError.NotFound("Monitor not found."));
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var today = DateOnly.FromDateTime(now);

            // The strip always shows whole days. It reads the daily numbers, which the 30 and 90 day ranges also use.
            var stripDays = range == MonitorStatsRangeModel.Last90Days ? 90 : 30;
            var stripFrom = today.AddDays(-(stripDays - 1));
            var daily = await _dailyStats.GetAsync([monitorId], stripFrom, today, cancellationToken);

            var model = new MonitorStatsModel
            {
                Range = range,
                To = now,
                DailyUptime = BuildDailyUptime(daily, stripFrom, today)
            };

            if (range is MonitorStatsRangeModel.Last24Hours or MonitorStatsRangeModel.Last7Days)
            {
                await FillFromRawChecksAsync(model, monitorId, now, today, cancellationToken);
            }
            else
            {
                FillFromDailyNumbers(model, daily, today);
            }

            await FillIncidentsAsync(model, monitorId, now, cancellationToken);

            return ServiceResult<MonitorStatsModel>.Ok(model);
        }

        // 24 hours and 7 days: the raw checks are always still stored (every plan keeps at least 7 days),
        // so these can be exact, hour by hour.
        private async Task FillFromRawChecksAsync(MonitorStatsModel model, Guid monitorId, DateTime now, DateOnly today, CancellationToken cancellationToken)
        {
            var is24Hours = model.Range == MonitorStatsRangeModel.Last24Hours;
            var bucketHours = is24Hours ? 1 : 6;
            var from = is24Hours
                ? new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Utc).AddHours(-23)
                : today.AddDays(-6).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            model.From = from;

            var hours = await _context.Database.SqlQuery<HourlyStatRow>($"""
                SELECT date_trunc('hour', "CheckedAt" AT TIME ZONE 'UTC') AS "Bucket",
                       COUNT(*)::int AS "Total",
                       (COUNT(*) FILTER (WHERE "IsUp"))::int AS "UpChecks",
                       (COALESCE(SUM("ResponseTimeMs") FILTER (WHERE "IsUp" AND "ResponseTimeMs" IS NOT NULL), 0))::bigint AS "SumMs",
                       (COUNT(*) FILTER (WHERE "IsUp" AND "ResponseTimeMs" IS NOT NULL))::int AS "CountMs",
                       (COALESCE(MAX("ResponseTimeMs") FILTER (WHERE "IsUp"), 0))::int AS "MaxMs"
                FROM "CheckResults"
                WHERE "MonitorId" = {monitorId} AND "CheckedAt" >= {from} AND "CheckedAt" <= {now}
                GROUP BY 1
                ORDER BY 1
                """).ToListAsync(cancellationToken);

            Summarize(
                model,
                hours.Sum(h => h.Total),
                hours.Sum(h => h.UpChecks),
                hours.Sum(h => h.SumMs),
                hours.Sum(h => h.CountMs),
                hours.Any(h => h.UpChecks > 0) ? hours.Max(h => h.MaxMs) : (int?)null);

            for (var start = from; start <= now; start = start.AddHours(bucketHours))
            {
                var end = start.AddHours(bucketHours);
                var inBucket = hours.Where(h => h.Bucket >= start && h.Bucket < end).ToList();

                var countMs = inBucket.Sum(h => h.CountMs);
                var upChecks = inBucket.Sum(h => h.UpChecks);
                model.ResponseTimes.Add(new ResponseTimePointModel
                {
                    Time = start,
                    AverageMs = countMs > 0 ? (int)Math.Round((double)inBucket.Sum(h => h.SumMs) / countMs) : null,
                    MaxMs = upChecks > 0 ? inBucket.Max(h => h.MaxMs) : null
                });
            }

            // The 95th percentile needs every response time, which only the raw checks have.
            var p95 = await _context.Database.SqlQuery<double?>($"""
                SELECT percentile_cont(0.95) WITHIN GROUP (ORDER BY "ResponseTimeMs") AS "Value"
                FROM "CheckResults"
                WHERE "MonitorId" = {monitorId} AND "CheckedAt" >= {from} AND "CheckedAt" <= {now}
                  AND "IsUp" AND "ResponseTimeMs" IS NOT NULL
                """).ToListAsync(cancellationToken);
            model.P95ResponseTimeMs = p95.FirstOrDefault() is { } value ? (int)Math.Round(value) : null;
        }

        // 30 and 90 days: built from the daily numbers (rolled up, plus today from the raw checks).
        private static void FillFromDailyNumbers(MonitorStatsModel model, List<DailyTotals> daily, DateOnly today)
        {
            var days = model.Range == MonitorStatsRangeModel.Last30Days ? 30 : 90;
            var firstDay = today.AddDays(-(days - 1));
            model.From = firstDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

            var inRange = daily.Where(d => d.Date >= firstDay && d.Date <= today).ToList();
            var byDate = inRange.ToDictionary(d => d.Date);

            // The weight of a day's average is its number of successful checks.
            var successfulChecks = inRange.Where(d => d.AverageResponseTimeMs is not null).Sum(d => d.UpChecks);
            var weightedSum = inRange.Where(d => d.AverageResponseTimeMs is not null).Sum(d => d.AverageResponseTimeMs!.Value * d.UpChecks);

            Summarize(
                model,
                inRange.Sum(d => d.TotalChecks),
                inRange.Sum(d => d.UpChecks),
                (long)Math.Round(weightedSum),
                successfulChecks,
                inRange.Any(d => d.MaxResponseTimeMs is not null) ? inRange.Max(d => d.MaxResponseTimeMs) : null);

            for (var day = firstDay; day <= today; day = day.AddDays(1))
            {
                byDate.TryGetValue(day, out var totals);
                model.ResponseTimes.Add(new ResponseTimePointModel
                {
                    Time = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                    AverageMs = totals?.AverageResponseTimeMs is { } average ? (int)Math.Round(average) : null,
                    MaxMs = totals?.MaxResponseTimeMs
                });
            }
        }

        // `successfulChecks` and `responseTimeSum` are over the checks that were up and have a response time.
        private static void Summarize(MonitorStatsModel model, int totalChecks, int upChecks, long responseTimeSum, int successfulChecks, int? maxResponseTimeMs)
        {
            model.TotalChecks = totalChecks;
            model.FailedChecks = totalChecks - upChecks;
            model.UptimePercent = totalChecks > 0 ? Math.Round(100.0 * upChecks / totalChecks, 2) : null;
            model.AverageResponseTimeMs = successfulChecks > 0 ? (int)Math.Round((double)responseTimeSum / successfulChecks) : null;
            model.MaxResponseTimeMs = maxResponseTimeMs;
        }

        private static List<DailyUptimeModel> BuildDailyUptime(List<DailyTotals> daily, DateOnly from, DateOnly to)
        {
            var byDate = daily.ToDictionary(d => d.Date);
            var strip = new List<DailyUptimeModel>();

            for (var day = from; day <= to; day = day.AddDays(1))
            {
                byDate.TryGetValue(day, out var totals);
                strip.Add(new DailyUptimeModel
                {
                    Date = day,
                    TotalChecks = totals?.TotalChecks ?? 0,
                    UptimePercent = totals is { TotalChecks: > 0 } ? Math.Round(100.0 * totals.UpChecks / totals.TotalChecks, 2) : null
                });
            }

            return strip;
        }

        // The incidents that overlap the range, and how long they kept the monitor down within it.
        private async Task FillIncidentsAsync(MonitorStatsModel model, Guid monitorId, DateTime now, CancellationToken cancellationToken)
        {
            var from = model.From;

            var incidents = await _context.Incidents
                .AsNoTracking()
                .Where(i => i.MonitorId == monitorId && i.StartedAt < now && (i.ResolvedAt == null || i.ResolvedAt > from))
                .Select(i => new { i.StartedAt, i.ResolvedAt })
                .ToListAsync(cancellationToken);

            model.IncidentCount = incidents.Count;
            model.DowntimeSeconds = (long)incidents.Sum(i =>
            {
                var start = i.StartedAt > from ? i.StartedAt : from;
                var end = i.ResolvedAt is { } resolved && resolved < now ? resolved : now;
                return Math.Max(0, (end - start).TotalSeconds);
            });
        }
    }
}
