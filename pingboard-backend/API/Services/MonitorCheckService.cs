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
    public class MonitorCheckService : IMonitorCheckService
    {
        // A monitor goes Down after this many failed checks in a row (one failure can be a blip).
        private const int FailuresBeforeDown = 2;

        // Extra time on top of the timeout before a leased monitor is handed out again.
        private const int LeaseGraceSeconds = 30;

        private readonly ApplicationDbContext _context;
        private readonly TimeProvider _timeProvider;
        private readonly MonitorWorkerSettings _settings;

        public MonitorCheckService(ApplicationDbContext context, TimeProvider timeProvider, IOptions<MonitorWorkerSettings> settings)
        {
            _context = context;
            _timeProvider = timeProvider;
            _settings = settings.Value;
        }

        public async Task<List<UptimeMonitor>> ClaimDueAsync(int limit, CancellationToken cancellationToken = default)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;

            // FOR UPDATE SKIP LOCKED: when several API instances poll at once, each one gets different rows.
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var due = await _context.Monitors
                .FromSql($"""
                    SELECT * FROM "Monitors"
                    WHERE "IsActive" = TRUE AND "NextCheckAt" <= {now}
                    ORDER BY "NextCheckAt"
                    LIMIT {limit}
                    FOR UPDATE SKIP LOCKED
                    """)
                .ToListAsync(cancellationToken);

            foreach (var monitor in due)
            {
                monitor.NextCheckAt = now.AddSeconds(monitor.TimeoutSeconds + LeaseGraceSeconds);
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return due;
        }

        public async Task<MonitorStatusChange?> RecordAsync(Guid monitorId, CheckOutcome outcome, CancellationToken cancellationToken = default)
        {
            var monitor = await _context.Monitors.FirstOrDefaultAsync(m => m.Id == monitorId, cancellationToken);
            if (monitor is null)
            {
                return null;
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var previous = monitor.CurrentStatus;

            _context.CheckResults.Add(new CheckResult
            {
                MonitorId = monitor.Id,
                CheckedAt = now,
                IsUp = outcome.IsUp,
                StatusCode = outcome.StatusCode,
                ResponseTimeMs = outcome.ResponseTimeMs,
                ErrorType = outcome.ErrorType,
                ErrorMessage = outcome.ErrorMessage
            });

            monitor.LastCheckedAt = now;

            if (outcome.IsUp)
            {
                monitor.ConsecutiveFailures = 0;
                monitor.CurrentStatus = MonitorStatus.Up;
            }
            else
            {
                monitor.ConsecutiveFailures++;
                if (monitor.ConsecutiveFailures >= FailuresBeforeDown)
                {
                    monitor.CurrentStatus = MonitorStatus.Down;
                }
            }

            // A paused monitor keeps its schedule (the check was already running when it was paused).
            if (monitor.IsActive)
            {
                // A first failure is confirmed soon instead of waiting a whole interval.
                var isConfirmingFailure = !outcome.IsUp && monitor.CurrentStatus != MonitorStatus.Down;
                var delaySeconds = isConfirmingFailure
                    ? Math.Min(monitor.IntervalSeconds, _settings.RetryDelaySeconds)
                    : monitor.IntervalSeconds;

                monitor.NextCheckAt = now.AddSeconds(delaySeconds);
            }

            await _context.SaveChangesAsync(cancellationToken);

            return new MonitorStatusChange(monitor.Id, monitor.Name!, previous, monitor.CurrentStatus);
        }
    }
}
