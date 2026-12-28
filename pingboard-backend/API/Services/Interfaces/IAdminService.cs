using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // The owner's back-office. Callers must already have passed the PlatformAdmin policy.
    public interface IAdminService
    {
        Task<AdminOverviewModel> GetOverviewAsync(CancellationToken cancellationToken = default);

        Task<AdminPageModel<AdminUserModel>> GetUsersAsync(string? search, int limit, int offset, CancellationToken cancellationToken = default);

        Task<ServiceResult<AdminUserModel>> SetSuspendedAsync(Guid adminId, Guid userId, bool suspended, CancellationToken cancellationToken = default);

        Task<AdminPageModel<AdminWorkspaceModel>> GetWorkspacesAsync(string? search, int limit, int offset, CancellationToken cancellationToken = default);

        Task<ServiceResult<AdminWorkspaceModel>> SetWorkspacePlanAsync(Guid adminId, Guid workspaceId, AdminSetPlanRequestModel request, CancellationToken cancellationToken = default);

        Task<List<AdminPlanModel>> GetPlansAsync(CancellationToken cancellationToken = default);

        // Incidents of every workspace. status: All, Ongoing or Resolved.
        Task<ServiceResult<AdminPageModel<AdminIncidentModel>>> GetIncidentsAsync(string? status, int limit, int offset, CancellationToken cancellationToken = default);

        Task<AdminPageModel<AdminAuditEntryModel>> GetAuditLogAsync(int limit, int offset, CancellationToken cancellationToken = default);

        Task<AdminHealthModel> GetHealthAsync(CancellationToken cancellationToken = default);
    }
}
