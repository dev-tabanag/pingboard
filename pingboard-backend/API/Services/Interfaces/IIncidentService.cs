using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // Reading incidents of one workspace. Any member can read. Incidents are opened and resolved by the monitor
    // worker (see MonitorCheckService), never by the API, so there is nothing to create or edit here.
    public interface IIncidentService
    {
        // Newest first. `monitorId` limits the list to one monitor (404 if it isn't in this workspace).
        Task<ServiceResult<IncidentListModel>> GetAllAsync(
            Guid userId,
            Guid workspaceId,
            IncidentStatusFilterModel status,
            Guid? monitorId,
            int limit,
            int offset,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<IncidentDetailModel>> GetByIdAsync(Guid userId, Guid workspaceId, Guid incidentId, CancellationToken cancellationToken = default);
    }
}
