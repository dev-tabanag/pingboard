using API.Services.Interfaces;
using DataAccess;
using DataAccess.Constants;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    public class MaintenanceService : IMaintenanceService
    {
        private readonly ApplicationDbContext _context;
        private readonly TimeProvider _timeProvider;

        public MaintenanceService(ApplicationDbContext context, TimeProvider timeProvider)
        {
            _context = context;
            _timeProvider = timeProvider;

            // The first run after a long stop can have a lot of rows to go through.
            if (_context.Database.IsRelational())
            {
                _context.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));
            }
        }

        public async Task<int> ExpireTrialsAsync(CancellationToken cancellationToken = default)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var expired = await _context.Workspaces
                .Where(w => w.SubscriptionStatus == SubscriptionStatus.Trialing && w.TrialEndsAt != null && w.TrialEndsAt <= now && w.StripeSubscriptionId == null)
                .ToListAsync(cancellationToken);

            foreach (var workspace in expired)
            {
                workspace.PlanId = PlanIds.Free;
                workspace.SubscriptionStatus = SubscriptionStatus.None;
                _context.AuditLogs.Add(new AuditLog
                {
                    Id = Guid.NewGuid(),
                    WorkspaceId = workspace.Id,
                    Action = "billing.trial_ended",
                    EntityType = "Workspace",
                    EntityId = workspace.Id,
                    Details = "{}",
                    CreatedAt = now
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            return expired.Count;
        }

        public async Task<int> RollUpDailyStatsAsync(int lookbackDays, CancellationToken cancellationToken = default)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var startOfToday = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0, DateTimeKind.Utc);
            var from = startOfToday.AddDays(-lookbackDays);

            // One set-based statement: the database does the grouping, nothing is loaded into the API.
            // The WHERE on the update means a day is never overwritten by a smaller count, which protects a day whose
            // oldest raw checks were already deleted by the retention job from being rolled up again from what is left.
            // AvgResponseTimeMs / MaxResponseTimeMs are 0 on a day without any successful check (UpChecks is 0 then).
            return await _context.Database.ExecuteSqlAsync($"""
                INSERT INTO "MonitorDailyStats" ("MonitorId", "Date", "TotalChecks", "UpChecks", "AvgResponseTimeMs", "MaxResponseTimeMs")
                SELECT "MonitorId",
                       ("CheckedAt" AT TIME ZONE 'UTC')::date,
                       COUNT(*)::int,
                       (COUNT(*) FILTER (WHERE "IsUp"))::int,
                       COALESCE(AVG("ResponseTimeMs") FILTER (WHERE "IsUp" AND "ResponseTimeMs" IS NOT NULL), 0)::double precision,
                       COALESCE(MAX("ResponseTimeMs") FILTER (WHERE "IsUp"), 0)::int
                FROM "CheckResults"
                WHERE "CheckedAt" >= {from} AND "CheckedAt" < {startOfToday}
                GROUP BY 1, 2
                ON CONFLICT ("MonitorId", "Date") DO UPDATE SET
                    "TotalChecks" = EXCLUDED."TotalChecks",
                    "UpChecks" = EXCLUDED."UpChecks",
                    "AvgResponseTimeMs" = EXCLUDED."AvgResponseTimeMs",
                    "MaxResponseTimeMs" = EXCLUDED."MaxResponseTimeMs"
                WHERE EXCLUDED."TotalChecks" >= "MonitorDailyStats"."TotalChecks"
                """, cancellationToken);
        }

        public async Task<int> DeleteExpiredChecksAsync(int batchSize, CancellationToken cancellationToken = default)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var total = 0;

            while (true)
            {
                // The retention comes from the plan of the workspace that owns the monitor. The EXISTS makes sure the
                // check's day is already in MonitorDailyStats; checks of a day that isn't rolled up yet are kept.
                var deleted = await _context.Database.ExecuteSqlAsync($"""
                    DELETE FROM "CheckResults"
                    WHERE "Id" IN (
                        SELECT c."Id"
                        FROM "CheckResults" c
                        JOIN "Monitors" m ON m."Id" = c."MonitorId"
                        JOIN "Workspaces" w ON w."Id" = m."WorkspaceId"
                        JOIN "Plans" p ON p."Id" = w."PlanId"
                        WHERE c."CheckedAt" < {now} - (p."CheckRetentionDays" * INTERVAL '1 day')
                          AND EXISTS (
                              SELECT 1 FROM "MonitorDailyStats" s
                              WHERE s."MonitorId" = c."MonitorId"
                                AND s."Date" = (c."CheckedAt" AT TIME ZONE 'UTC')::date)
                        LIMIT {batchSize})
                    """, cancellationToken);

                total += deleted;
                if (deleted < batchSize)
                {
                    return total;
                }
            }
        }
    }
}
