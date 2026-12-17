using API.Utilities;
using DataAccess.Entities;

namespace API.Services.Interfaces
{
    // Sends one HTTP request for a monitor and reports what happened. Never throws for an unreachable site:
    // timeouts, DNS and TLS problems come back as a failed CheckOutcome.
    public interface IMonitorCheckerService
    {
        Task<CheckOutcome> CheckAsync(UptimeMonitor monitor, CancellationToken cancellationToken);
    }
}
