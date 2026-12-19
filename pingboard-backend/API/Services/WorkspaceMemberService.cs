using API.EmailTemplates;
using API.Models;
using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using DataAccess;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace API.Services
{
    public class WorkspaceMemberService : IWorkspaceMemberService
    {
        private static readonly ServiceError MemberNotFound = ServiceError.NotFound("Member not found.");

        private readonly ApplicationDbContext _context;
        private readonly IWorkspaceAccessService _accessService;
        private readonly IEmailSenderService _emailSender;
        private readonly FrontendSettings _frontendSettings;

        public WorkspaceMemberService(
            ApplicationDbContext context,
            IWorkspaceAccessService accessService,
            IEmailSenderService emailSender,
            IOptions<FrontendSettings> frontendSettings)
        {
            _context = context;
            _accessService = accessService;
            _emailSender = emailSender;
            _frontendSettings = frontendSettings.Value;
        }

        public async Task<ServiceResult<List<WorkspaceMemberResponseModel>>> GetAllAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<List<WorkspaceMemberResponseModel>>.Fail(access.Error!);
            }

            var members = await _context.WorkspaceMembers
                .AsNoTracking()
                .Include(m => m.User)
                .Where(m => m.WorkspaceId == workspaceId)
                .OrderBy(m => m.JoinedAt)
                .ToListAsync(cancellationToken);

            return ServiceResult<List<WorkspaceMemberResponseModel>>.Ok(members.Select(ToResponse).ToList());
        }

        public async Task<ServiceResult<WorkspaceMemberResponseModel>> UpdateRoleAsync(Guid userId, Guid workspaceId, Guid memberUserId, WorkspaceRole role, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Owner, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<WorkspaceMemberResponseModel>.Fail(access.Error!);
            }

            if (role is not (WorkspaceRole.Admin or WorkspaceRole.Member))
            {
                return ServiceResult<WorkspaceMemberResponseModel>.Fail(ServiceError.BadRequest("The role must be Admin or Member."));
            }

            var member = await FindMemberAsync(workspaceId, memberUserId, cancellationToken);
            if (member is null)
            {
                return ServiceResult<WorkspaceMemberResponseModel>.Fail(MemberNotFound);
            }

            if (member.Role == WorkspaceRole.Owner)
            {
                return ServiceResult<WorkspaceMemberResponseModel>.Fail(ServiceError.BadRequest("The owner's role can't be changed."));
            }

            member.Role = role;
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<WorkspaceMemberResponseModel>.Ok(ToResponse(member));
        }

        public async Task<ServiceResult> RemoveAsync(Guid userId, Guid workspaceId, Guid memberUserId, CancellationToken cancellationToken = default)
        {
            var isLeaving = userId == memberUserId;

            // Leaving needs only membership. Removing someone else needs at least the Admin role.
            var access = await _accessService.GetMembershipAsync(
                userId, workspaceId, isLeaving ? WorkspaceRole.Member : WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult.Fail(access.Error!);
            }

            var member = isLeaving ? access.Value! : await FindMemberAsync(workspaceId, memberUserId, cancellationToken);
            if (member is null)
            {
                return ServiceResult.Fail(MemberNotFound);
            }

            if (member.Role == WorkspaceRole.Owner)
            {
                return ServiceResult.Fail(ServiceError.BadRequest(
                    "The owner can't be removed. Delete the workspace instead."));
            }

            // Only the Owner can remove an Admin.
            if (!isLeaving && member.Role == WorkspaceRole.Admin && !access.Value!.Role.IsAtLeast(WorkspaceRole.Owner))
            {
                return ServiceResult.Fail(ServiceError.Forbidden("Only the owner can remove an admin."));
            }

            // Someone else removing a member sends that member an email; leaving on your own needs none. Their address is
            // read before the removal, and only in that case: when leaving, the membership comes from the access check,
            // which does not load the User.
            var removedEmail = isLeaving ? null : member.User!.Email!;
            var workspaceName = access.Value!.Workspace!.Name!;

            _context.WorkspaceMembers.Remove(member);

            var memberEmail = removedEmail ?? await _context.Users
                .Where(u => u.Id == memberUserId)
                .Select(u => u.Email!)
                .FirstAsync(cancellationToken);
            await _context.RemoveAlertEmailAsync(workspaceId, memberEmail, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            // The removal already happened, so a failed email is only logged by the sender and does not undo it.
            if (removedEmail is not null)
            {
                var remover = await _context.Users.AsNoTracking().FirstAsync(u => u.Id == userId, cancellationToken);

                await _emailSender.SendAsync(
                    MemberRemovedEmailTemplate.Create(removedEmail, workspaceName, remover.FullName!, remover.Email!, _frontendSettings.BaseUrl),
                    cancellationToken);
            }

            return ServiceResult.Ok();
        }

        // The membership of a user in this workspace. Always filtered by workspace, so other tenants stay hidden.
        private async Task<WorkspaceMember?> FindMemberAsync(Guid workspaceId, Guid memberUserId, CancellationToken cancellationToken)
        {
            return await _context.WorkspaceMembers
                .Include(m => m.User)
                .FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.UserId == memberUserId, cancellationToken);
        }
    
        // Maps a membership (with User loaded) to the model that is safe to return.
        private static WorkspaceMemberResponseModel ToResponse(WorkspaceMember member)
        {
            return new WorkspaceMemberResponseModel
            {
                UserId = member.UserId,
                FullName = member.User!.FullName!,
                Email = member.User.Email!,
                Role = member.Role,
                JoinedAt = member.JoinedAt
            };
        }
    }
}
