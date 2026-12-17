using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // The numbers on the workspace dashboard. Any workspace member can read.
    public interface IDashboardService
    {
        Task<ServiceResult<DashboardModel>> GetAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);
    }
}
