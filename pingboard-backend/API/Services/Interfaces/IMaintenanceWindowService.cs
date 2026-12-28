using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // Planned maintenance of a workspace. Everyone in the workspace can see it; Owners and Admins manage it.
    public interface IMaintenanceWindowService
    {
        Task<ServiceResult<List<MaintenanceWindowModel>>> GetAllAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        Task<ServiceResult<MaintenanceWindowModel>> CreateAsync(Guid userId, Guid workspaceId, CreateMaintenanceWindowRequestModel request, CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteAsync(Guid userId, Guid workspaceId, Guid windowId, CancellationToken cancellationToken = default);
    }
}
