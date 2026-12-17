using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // Monitors of one workspace. Members can read; Owners and Admins can change.
    public interface IMonitorService
    {
        Task<ServiceResult<List<MonitorResponseModel>>> GetAllAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        Task<ServiceResult<MonitorResponseModel>> GetByIdAsync(Guid userId, Guid workspaceId, Guid monitorId, CancellationToken cancellationToken = default);

        Task<ServiceResult<MonitorResponseModel>> CreateAsync(Guid userId, Guid workspaceId, MonitorRequestModel request, CancellationToken cancellationToken = default);

        Task<ServiceResult<MonitorResponseModel>> UpdateAsync(Guid userId, Guid workspaceId, Guid monitorId, MonitorRequestModel request, CancellationToken cancellationToken = default);

        // The last 24 hours in summary plus the most recent checks. Any member.
        Task<ServiceResult<MonitorChecksModel>> GetChecksAsync(Guid userId, Guid workspaceId, Guid monitorId, int limit, CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteAsync(Guid userId, Guid workspaceId, Guid monitorId, CancellationToken cancellationToken = default);

        // Pausing stops checks; resuming makes the monitor due right away.
        Task<ServiceResult<MonitorResponseModel>> SetActiveAsync(Guid userId, Guid workspaceId, Guid monitorId, bool isActive, CancellationToken cancellationToken = default);
    }
}
