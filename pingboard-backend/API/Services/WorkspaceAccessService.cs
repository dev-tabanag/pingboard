using API.Services.Interfaces;
using API.Utilities;
using DataAccess;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    public class WorkspaceAccessService : IWorkspaceAccessService
    {
        private readonly ApplicationDbContext _context;

        public WorkspaceAccessService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<WorkspaceMember>> GetMembershipAsync(Guid userId, Guid workspaceId, WorkspaceRole minimumRole = WorkspaceRole.Member, CancellationToken cancellationToken = default)
        {
            var membership = await _context.WorkspaceMembers
                .Include(m => m.Workspace!).ThenInclude(w => w.Plan)
                .FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken);

            if (membership is null)
            {
                return ServiceResult<WorkspaceMember>.Fail(ServiceError.NotFound("Workspace not found."));
            }

            if (!membership.Role.IsAtLeast(minimumRole))
            {
                return ServiceResult<WorkspaceMember>.Fail(ServiceError.Forbidden(
                    $"This action needs the {minimumRole} role or higher in this workspace."));
            }

            return ServiceResult<WorkspaceMember>.Ok(membership);
        }
    }
}
