using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // The owner's back-office. Callers must already have passed the PlatformAdmin policy.
    public interface IAdminService
    {
        Task<AdminOverviewModel> GetOverviewAsync(CancellationToken cancellationToken = default);

        Task<AdminPageModel<AdminUserModel>> GetUsersAsync(AdminListQueryModel list, CancellationToken cancellationToken = default);

        Task<ServiceResult<AdminUserDetailModel>> GetUserAsync(Guid userId, CancellationToken cancellationToken = default);

        // Gives or takes away the super admin role. Not for yourself, so there is always an admin left.
        Task<ServiceResult<AdminUserModel>> SetPlatformAdminAsync(Guid adminId, Guid userId, bool isAdmin, CancellationToken cancellationToken = default);

        Task<ServiceResult<AdminUserModel>> SetSuspendedAsync(Guid adminId, Guid userId, bool suspended, CancellationToken cancellationToken = default);

        Task<AdminPageModel<AdminWorkspaceModel>> GetWorkspacesAsync(AdminListQueryModel list, CancellationToken cancellationToken = default);

        Task<ServiceResult<AdminWorkspaceModel>> SetWorkspacePlanAsync(Guid adminId, Guid workspaceId, AdminSetPlanRequestModel request, CancellationToken cancellationToken = default);

        Task<List<AdminPlanModel>> GetPlansAsync(CancellationToken cancellationToken = default);

        // Incidents of every workspace. Filter: All, Ongoing or Resolved.
        Task<ServiceResult<AdminPageModel<AdminIncidentModel>>> GetIncidentsAsync(AdminListQueryModel list, CancellationToken cancellationToken = default);

        Task<AdminPageModel<AdminAuditEntryModel>> GetAuditLogAsync(AdminListQueryModel list, CancellationToken cancellationToken = default);

        Task<AdminHealthModel> GetHealthAsync(CancellationToken cancellationToken = default);
    }
}
