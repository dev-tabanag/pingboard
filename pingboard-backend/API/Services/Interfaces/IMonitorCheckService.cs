using API.Utilities;
using DataAccess.Entities;
using DataAccess.Enums;

namespace API.Services.Interfaces
{
    // The database side of the worker: take due monitors, then save what the check found.
    public interface IMonitorCheckService
    {
        // Atomically takes up to `limit` active monitors that are due. Each one is leased: its NextCheckAt is pushed
        // forward, so another API instance (or the next poll) will not take it while this check runs. If the instance
        // crashes, the monitor is simply checked again when the lease runs out.
        Task<List<UptimeMonitor>> ClaimDueAsync(int limit, CancellationToken cancellationToken = default);

        // Saves the CheckResult, updates the monitor's status and schedules its next check.
        // Returns null when the monitor was deleted while it was being checked.
        Task<MonitorStatusChange?> RecordAsync(Guid monitorId, CheckOutcome outcome, CancellationToken cancellationToken = default);
    }

    // Previous equal to Current means the status did not change.
    public record MonitorStatusChange(Guid MonitorId, string MonitorName, MonitorStatus Previous, MonitorStatus Current);
}
