using API.Services.Interfaces;
using API.Utilities;
using DataAccess;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    public class DailyStatsService : IDailyStatsService
    {
        private readonly ApplicationDbContext _context;

        public DailyStatsService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<DailyTotals>> GetAsync(IReadOnlyCollection<Guid> monitorIds, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        {
            if (monitorIds.Count == 0)
            {
                return [];
            }

            var ids = monitorIds.ToArray();

            // 1. The days that were rolled up.
            var rolled = await _context.MonitorDailyStats
                .AsNoTracking()
                .Where(s => ids.Contains(s.MonitorId) && s.Date >= from && s.Date <= to)
                .ToListAsync(cancellationToken);

            var result = rolled
                .Select(s => new DailyTotals(
                    s.MonitorId,
                    s.Date,
                    s.TotalChecks,
                    s.UpChecks,
                    s.UpChecks > 0 ? s.AvgResponseTimeMs : null,
                    s.UpChecks > 0 ? s.MaxResponseTimeMs : null))
                .ToList();

            var known = result.Select(r => (r.MonitorId, r.Date)).ToHashSet();

            // 2. The days after a monitor's latest rolled-up day come from the raw checks. Monitors with the same
            // starting day are read in one query; most monitors share the same one (yesterday + 1 = today).
            var latestRolled = rolled
                .GroupBy(s => s.MonitorId)
                .ToDictionary(g => g.Key, g => g.Max(s => s.Date));

            var toExclusive = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

            foreach (var group in ids.GroupBy(id => latestRolled.TryGetValue(id, out var latest) ? latest.AddDays(1) : from))
            {
                if (group.Key > to)
                {
                    continue;
                }

                var rawFrom = group.Key.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var groupIds = group.ToArray();

                var rows = await _context.Database.SqlQuery<DailyStatRow>($"""
                    SELECT "MonitorId",
                           ("CheckedAt" AT TIME ZONE 'UTC')::date AS "Date",
                           COUNT(*)::int AS "Total",
                           (COUNT(*) FILTER (WHERE "IsUp"))::int AS "UpChecks",
                           (COALESCE(SUM("ResponseTimeMs") FILTER (WHERE "IsUp" AND "ResponseTimeMs" IS NOT NULL), 0))::bigint AS "SumMs",
                           (COUNT(*) FILTER (WHERE "IsUp" AND "ResponseTimeMs" IS NOT NULL))::int AS "CountMs",
                           (COALESCE(MAX("ResponseTimeMs") FILTER (WHERE "IsUp"), 0))::int AS "MaxMs"
                    FROM "CheckResults"
                    WHERE "MonitorId" = ANY({groupIds}) AND "CheckedAt" >= {rawFrom} AND "CheckedAt" < {toExclusive}
                    GROUP BY 1, 2
                    """).ToListAsync(cancellationToken);

                foreach (var row in rows)
                {
                    // A rolled-up day always wins over the raw checks that may still be there.
                    if (known.Add((row.MonitorId, row.Date)))
                    {
                        result.Add(new DailyTotals(
                            row.MonitorId,
                            row.Date,
                            row.Total,
                            row.UpChecks,
                            row.CountMs > 0 ? (double)row.SumMs / row.CountMs : null,
                            row.UpChecks > 0 ? row.MaxMs : null));
                    }
                }
            }

            return result;
        }
    }
}
