using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // A monitor's uptime and response-time statistics. Any workspace member can read.
    public interface IMonitorStatsService
    {
        Task<ServiceResult<MonitorStatsModel>> GetAsync(Guid userId, Guid workspaceId, Guid monitorId, MonitorStatsRangeModel range, CancellationToken cancellationToken = default);
    }
}
