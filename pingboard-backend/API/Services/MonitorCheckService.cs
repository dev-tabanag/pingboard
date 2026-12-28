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

        // How far back to look for the first failed check of an outage (only matters for a monitor that was
        // already Down with a very long streak before incidents existed).
        private const int MaxFailuresToLookBack = 1000;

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

            // Planned maintenance: a failing check is expected, so it is not stored, doesn't count towards "down" and
            // opens no incident (and so no alert, and no downtime in the uptime figures). A passing check is normal.
            if (!outcome.IsUp && await IsInMaintenanceAsync(monitor, now, cancellationToken))
            {
                monitor.LastCheckedAt = now;
                if (monitor.IsActive)
                {
                    monitor.NextCheckAt = now.AddSeconds(monitor.IntervalSeconds);
                }

                await _context.SaveChangesAsync(cancellationToken);
                return new MonitorStatusChange(monitor.WorkspaceId, monitor.Id, monitor.Name!, previous, previous, null, null);
            }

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

            // The certificate is only probed now and then; when it was, remember what it said.
            if (outcome.SslCheckedAt is not null)
            {
                monitor.SslExpiresAt = outcome.SslExpiresAt;
                monitor.SslCheckedAt = outcome.SslCheckedAt;
            }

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

            // Incidents follow the status: Down opens one, recovering from Down resolves it. They are added to the
            // same DbContext, so the CheckResult, the monitor and the incident are saved together below.
            Guid? openedIncidentId = null;
            Guid? resolvedIncidentId = null;

            if (monitor.CurrentStatus == MonitorStatus.Down)
            {
                openedIncidentId = await OpenIncidentIfNeededAsync(monitor, outcome, now, cancellationToken);
            }
            else if (outcome.IsUp && previous == MonitorStatus.Down)
            {
                resolvedIncidentId = await ResolveOngoingIncidentAsync(monitor.Id, now, cancellationToken);
            }

            await _context.SaveChangesAsync(cancellationToken);

            return new MonitorStatusChange(
                monitor.WorkspaceId, monitor.Id, monitor.Name!, previous, monitor.CurrentStatus, openedIncidentId, resolvedIncidentId);
        }

        private Task<bool> IsInMaintenanceAsync(UptimeMonitor monitor, DateTime now, CancellationToken cancellationToken) =>
            _context.MaintenanceWindows.AnyAsync(
                m => m.WorkspaceId == monitor.WorkspaceId && m.StartsAt <= now && m.EndsAt > now && (m.MonitorId == null || m.MonitorId == monitor.Id),
                cancellationToken);

        // Opens an incident for a Down monitor unless one is already ongoing (a monitor has at most one at a time).
        // Returns the new incident's id, or null if nothing was opened.
        private async Task<Guid?> OpenIncidentIfNeededAsync(UptimeMonitor monitor, CheckOutcome outcome, DateTime now, CancellationToken cancellationToken)
        {
            var alreadyOngoing = await _context.Incidents
                .AnyAsync(i => i.MonitorId == monitor.Id && i.ResolvedAt == null, cancellationToken);
            if (alreadyOngoing)
            {
                return null;
            }

            var startedAt = await FindOutageStartAsync(monitor, now, cancellationToken);
            var incident = new Incident
            {
                Id = Guid.NewGuid(),
                MonitorId = monitor.Id,
                StartedAt = startedAt,
                SuspectedDeployId = monitor.GitHubRepositoryId is { } repositoryId
                    ? await _context.FindSuspectedDeployIdAsync(repositoryId, startedAt, cancellationToken)
                    : null,
                ErrorType = outcome.ErrorType,
                ErrorMessage = outcome.ErrorMessage
            };

            _context.Incidents.Add(incident);
            await _context.QueueDownAlertsAsync(monitor.WorkspaceId, incident.Id, now, cancellationToken);
            return incident.Id;
        }

        // The outage began at the first failed check of the current streak, not when the monitor was confirmed Down
        // (that is one retry later). The deploy linking of a later step compares against this time.
        // The failed checks before this one are still in the database; the current one is not saved yet.
        private async Task<DateTime> FindOutageStartAsync(UptimeMonitor monitor, DateTime now, CancellationToken cancellationToken)
        {
            var earlierFailures = Math.Min(monitor.ConsecutiveFailures - 1, MaxFailuresToLookBack);
            if (earlierFailures <= 0)
            {
                return now;
            }

            var earlierChecks = await _context.CheckResults
                .Where(c => c.MonitorId == monitor.Id)
                .OrderByDescending(c => c.CheckedAt)
                .Take(earlierFailures)
                .Select(c => c.CheckedAt)
                .ToListAsync(cancellationToken);

            return earlierChecks.Count > 0 ? earlierChecks.Min() : now;
        }

        // Marks the monitor's ongoing incident as resolved. Returns its id, or null if there was none.
        private async Task<Guid?> ResolveOngoingIncidentAsync(Guid monitorId, DateTime now, CancellationToken cancellationToken)
        {
            var incident = await _context.Incidents
                .FirstOrDefaultAsync(i => i.MonitorId == monitorId && i.ResolvedAt == null, cancellationToken);
            if (incident is null)
            {
                return null;
            }

            incident.ResolvedAt = now;
            await _context.QueueRecoveryAlertsAsync(incident.Id, now, cancellationToken);
            return incident.Id;
        }
    }
}
