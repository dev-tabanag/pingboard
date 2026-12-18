using API.Models;
using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using DataAccess;
using DataAccess.Constants;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace API.Services
{
    public class WorkspaceService : IWorkspaceService
    {
        private readonly ApplicationDbContext _context;
        private readonly IWorkspaceAccessService _accessService;
        private readonly TimeProvider _timeProvider;
        private readonly PlanLimitSettings _planLimits;

        public WorkspaceService(
            ApplicationDbContext context,
            IWorkspaceAccessService accessService,
            TimeProvider timeProvider,
            IOptions<PlanLimitSettings> planLimits)
        {
            _planLimits = planLimits.Value;
            _context = context;
            _accessService = accessService;
            _timeProvider = timeProvider;
        }

        public async Task<List<WorkspaceResponseModel>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            var memberships = await _context.WorkspaceMembers
                .AsNoTracking()
                .Include(m => m.Workspace!).ThenInclude(w => w.Plan)
                .Where(m => m.UserId == userId)
                .OrderBy(m => m.Workspace!.CreatedAt)
                .ToListAsync(cancellationToken);

            return memberships.Select(m => ToModel(m)).ToList();
        }

        public async Task<ServiceResult<WorkspaceResponseModel>> GetByIdAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<WorkspaceResponseModel>.Fail(access.Error!);
            }

            return ServiceResult<WorkspaceResponseModel>.Ok(ToModel(access.Value!));
        }

        public async Task<ServiceResult<WorkspaceResponseModel>> CreateAsync(Guid userId, CreateWorkspaceRequestModel request, CancellationToken cancellationToken = default)
        {
            // The access token stays valid for up to an hour after the account is deleted.
            var ownerEmail = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(cancellationToken);
            if (ownerEmail is null)
            {
                return ServiceResult<WorkspaceResponseModel>.Fail(ServiceError.NotFound("User not found."));
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;

            // The workspace and its first member (the Owner) are saved together in one SaveChangesAsync.
            var workspace = new Workspace
            {
                Id = Guid.NewGuid(),
                Name = request.Name.Trim(),
                PlanId = PlanIds.Free,
                SubscriptionStatus = SubscriptionStatus.None,
                CreatedAt = now
            };

            workspace.Members.Add(new WorkspaceMember
            {
                WorkspaceId = workspace.Id,
                UserId = userId,
                Role = WorkspaceRole.Owner,
                JoinedAt = now
            });

            _context.Workspaces.Add(workspace);
            // Alerts work without any setup: the owner is on the list from the start.
            _context.AddAlertEmail(workspace.Id, ownerEmail);
            await _context.SaveChangesAsync(cancellationToken);

            // Read it back so the response includes the plan name.
            var access = await _accessService.GetMembershipAsync(userId, workspace.Id, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<WorkspaceResponseModel>.Fail(access.Error!);
            }

            return ServiceResult<WorkspaceResponseModel>.Ok(ToModel(access.Value!));
        }

        public async Task<ServiceResult<WorkspaceResponseModel>> UpdateAsync(Guid userId, Guid workspaceId, UpdateWorkspaceRequestModel request, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<WorkspaceResponseModel>.Fail(access.Error!);
            }

            var membership = access.Value!;
            membership.Workspace!.Name = request.Name.Trim();

            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<WorkspaceResponseModel>.Ok(ToModel(membership));
        }

        public async Task<ServiceResult> DeleteAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Owner, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult.Fail(access.Error!);
            }

            // The database cascades the delete to everything the workspace owns.
            _context.Workspaces.Remove(access.Value!.Workspace!);
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }

        private WorkspaceResponseModel ToModel(WorkspaceMember membership) =>
            WorkspaceMapper.ToResponse(membership, _planLimits.GetMinIntervalSeconds(membership.Workspace!.Plan!));
    }
}
