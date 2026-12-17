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
    public class InvitationService : IInvitationService
    {
        // How long an invitation link works.
        private const int InvitationDays = 7;

        private static readonly ServiceError InvitationNotFound = ServiceError.NotFound("This invitation is invalid or has expired.");

        private readonly ApplicationDbContext _context;
        private readonly IWorkspaceAccessService _accessService;
        private readonly ITokenService _tokenService;
        private readonly IEmailSenderService _emailSender;
        private readonly FrontendSettings _frontendSettings;
        private readonly PlanLimitSettings _planLimits;
        private readonly TimeProvider _timeProvider;

        public InvitationService(
            ApplicationDbContext context,
            IWorkspaceAccessService accessService,
            ITokenService tokenService,
            IEmailSenderService emailSender,
            IOptions<FrontendSettings> frontendSettings,
            IOptions<PlanLimitSettings> planLimits,
            TimeProvider timeProvider)
        {
            _context = context;
            _accessService = accessService;
            _tokenService = tokenService;
            _emailSender = emailSender;
            _frontendSettings = frontendSettings.Value;
            _planLimits = planLimits.Value;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<CreatedInvitationResponseModel>> CreateAsync(Guid userId, Guid workspaceId, CreateInvitationRequestModel request, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<CreatedInvitationResponseModel>.Fail(access.Error!);
            }

            var inviter = access.Value!;
            var workspace = inviter.Workspace!;

            if (request.Role is not (WorkspaceRole.Admin or WorkspaceRole.Member))
            {
                return ServiceResult<CreatedInvitationResponseModel>.Fail(ServiceError.BadRequest("People can be invited as Admin or Member."));
            }

            // Stops an Admin from creating more Admins.
            if (request.Role == WorkspaceRole.Admin && !inviter.Role.IsAtLeast(WorkspaceRole.Owner))
            {
                return ServiceResult<CreatedInvitationResponseModel>.Fail(ServiceError.Forbidden("Only the owner can invite an admin."));
            }

            var email = EmailNormalizer.Normalize(request.Email);

            var isAlreadyMember = await _context.WorkspaceMembers
                .AnyAsync(m => m.WorkspaceId == workspaceId && m.User!.Email == email, cancellationToken);
            if (isAlreadyMember)
            {
                return ServiceResult<CreatedInvitationResponseModel>.Fail(ServiceError.Conflict("This person is already a member of the workspace."));
            }

            var now = UtcNow();

            // Earlier unanswered invitations for this email are replaced by the new one.
            var replaced = await _context.Invitations
                .Where(i => i.WorkspaceId == workspaceId && i.Email == email && i.AcceptedAt == null)
                .ToListAsync(cancellationToken);

            // Plan limit: members plus open invitations (not counting the ones being replaced) must stay within MaxMembers.
            var memberCount = await _context.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId, cancellationToken);
            var otherOpenInvitations = await _context.Invitations.CountAsync(
                i => i.WorkspaceId == workspaceId && i.AcceptedAt == null && i.ExpiresAt > now && i.Email != email,
                cancellationToken);

            var plan = workspace.Plan!;
            if (_planLimits.EnforceMemberLimit && memberCount + otherOpenInvitations >= plan.MaxMembers)
            {
                return ServiceResult<CreatedInvitationResponseModel>.Fail(ServiceError.Conflict(
                    $"The {plan.Name} plan allows up to {plan.MaxMembers} {(plan.MaxMembers == 1 ? "member" : "members")}. " +
                    "Upgrade the plan to invite more people."));
            }

            var token = _tokenService.GenerateInvitationToken();
            var invitation = new Invitation
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspaceId,
                Email = email,
                Role = request.Role,
                TokenHash = _tokenService.HashToken(token),
                InvitedByUserId = userId,
                ExpiresAt = now.AddDays(InvitationDays)
            };

            _context.Invitations.RemoveRange(replaced);
            _context.Invitations.Add(invitation);
            await _context.SaveChangesAsync(cancellationToken);

            // The invitation is saved before the email goes out: if the email fails, the link still works and is returned.
            var inviterUser = await _context.Users.AsNoTracking().FirstAsync(u => u.Id == userId, cancellationToken);
            invitation.InvitedByUser = inviterUser;

            var inviteLink = BuildInviteLink(token);
            var emailSent = await _emailSender.SendAsync(
                InvitationEmailTemplate.Create(email, workspace.Name!, inviterUser.FullName!, request.Role.ToString(), inviteLink, InvitationDays),
                cancellationToken);

            return ServiceResult<CreatedInvitationResponseModel>.Ok(ToCreatedResponse(invitation, inviteLink, emailSent));
        }

        public async Task<ServiceResult<List<InvitationResponseModel>>> GetPendingAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<List<InvitationResponseModel>>.Fail(access.Error!);
            }

            var now = UtcNow();
            var invitations = await _context.Invitations
                .AsNoTracking()
                .Include(i => i.InvitedByUser)
                .Where(i => i.WorkspaceId == workspaceId && i.AcceptedAt == null && i.ExpiresAt > now)
                .OrderByDescending(i => i.ExpiresAt)
                .ToListAsync(cancellationToken);

            return ServiceResult<List<InvitationResponseModel>>.Ok(invitations.Select(ToResponse).ToList());
        }

        public async Task<ServiceResult> RevokeAsync(Guid userId, Guid workspaceId, Guid invitationId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult.Fail(access.Error!);
            }

            // Filtering by workspace means an invitation of another workspace is simply "not found".
            var invitation = await _context.Invitations.FirstOrDefaultAsync(
                i => i.Id == invitationId && i.WorkspaceId == workspaceId && i.AcceptedAt == null, cancellationToken);
            if (invitation is null)
            {
                return ServiceResult.Fail(ServiceError.NotFound("Invitation not found."));
            }

            _context.Invitations.Remove(invitation);
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }

        public async Task<ServiceResult<InvitationLookupResponseModel>> LookupAsync(string token, CancellationToken cancellationToken = default)
        {
            var invitation = await FindOpenInvitationAsync(token, track: false, cancellationToken);
            if (invitation is null)
            {
                return ServiceResult<InvitationLookupResponseModel>.Fail(InvitationNotFound);
            }

            return ServiceResult<InvitationLookupResponseModel>.Ok(ToLookupResponse(invitation));
        }

        public async Task<ServiceResult<WorkspaceResponseModel>> AcceptAsync(Guid userId, string token, CancellationToken cancellationToken = default)
        {
            var invitation = await FindOpenInvitationAsync(token, track: true, cancellationToken);
            if (invitation is null)
            {
                return ServiceResult<WorkspaceResponseModel>.Fail(InvitationNotFound);
            }

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null)
            {
                return ServiceResult<WorkspaceResponseModel>.Fail(ServiceError.NotFound("User not found."));
            }

            // The link was emailed to one address, so only that account may use it. This stops a forwarded or leaked
            // link from adding somebody else.
            if (user.Email != invitation.Email)
            {
                return ServiceResult<WorkspaceResponseModel>.Fail(ServiceError.Forbidden(
                    $"This invitation was sent to {invitation.Email}. Log in with that email to accept it."));
            }

            var workspaceId = invitation.WorkspaceId;

            if (await _context.WorkspaceMembers.AnyAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken))
            {
                return ServiceResult<WorkspaceResponseModel>.Fail(ServiceError.Conflict("You are already a member of this workspace."));
            }

            // The limit is checked again here: the plan may have changed since the invitation was sent.
            var memberCount = await _context.WorkspaceMembers.CountAsync(m => m.WorkspaceId == workspaceId, cancellationToken);
            if (_planLimits.EnforceMemberLimit && memberCount >= invitation.Workspace!.Plan!.MaxMembers)
            {
                return ServiceResult<WorkspaceResponseModel>.Fail(ServiceError.Conflict(
                    "This workspace has reached the member limit of its plan. Ask the owner to upgrade."));
            }

            var now = UtcNow();
            _context.WorkspaceMembers.Add(new WorkspaceMember
            {
                WorkspaceId = workspaceId,
                UserId = userId,
                Role = invitation.Role,
                JoinedAt = now
            });
            invitation.AcceptedAt = now;

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // A second click or tab accepted the same invitation at the same moment.
                return ServiceResult<WorkspaceResponseModel>.Fail(ServiceError.Conflict("You are already a member of this workspace."));
            }

            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<WorkspaceResponseModel>.Fail(access.Error!);
            }

            return ServiceResult<WorkspaceResponseModel>.Ok(WorkspaceMapper.ToResponse(access.Value!, _planLimits.GetMinIntervalSeconds(access.Value!.Workspace!.Plan!)));
        }

        // Finds an invitation by the token from its link. Accepted and expired invitations count as "not found".
        private async Task<Invitation?> FindOpenInvitationAsync(string token, bool track, CancellationToken cancellationToken)
        {
            var tokenHash = _tokenService.HashToken(token.Trim());
            var now = UtcNow();

            var query = _context.Invitations
                .Include(i => i.Workspace!).ThenInclude(w => w.Plan)
                .Include(i => i.InvitedByUser)
                .Where(i => i.TokenHash == tokenHash && i.AcceptedAt == null && i.ExpiresAt > now);

            return await (track ? query : query.AsNoTracking()).FirstOrDefaultAsync(cancellationToken);
        }

        private string BuildInviteLink(string token)
        {
            return $"{_frontendSettings.BaseUrl.TrimEnd('/')}/invite?token={Uri.EscapeDataString(token)}";
        }

        private DateTime UtcNow() => _timeProvider.GetUtcNow().UtcDateTime;
    
        // Maps an Invitation (with InvitedByUser loaded) to the model that is safe to return (never the token hash).
        private static InvitationResponseModel ToResponse(Invitation invitation)
        {
            return new InvitationResponseModel
            {
                Id = invitation.Id,
                Email = invitation.Email!,
                Role = invitation.Role,
                InvitedByName = invitation.InvitedByUser!.FullName!,
                ExpiresAt = invitation.ExpiresAt
            };
        }

        // The response to creating an invitation: the usual model plus the link and whether the email went out.
        private static CreatedInvitationResponseModel ToCreatedResponse(Invitation invitation, string inviteLink, bool emailSent)
        {
            var response = ToResponse(invitation);

            return new CreatedInvitationResponseModel
            {
                Id = response.Id,
                Email = response.Email,
                Role = response.Role,
                InvitedByName = response.InvitedByName,
                ExpiresAt = response.ExpiresAt,
                InviteLink = inviteLink,
                EmailSent = emailSent
            };
        }

        // Maps an Invitation (with Workspace and InvitedByUser loaded) for the accept page.
        private static InvitationLookupResponseModel ToLookupResponse(Invitation invitation)
        {
            return new InvitationLookupResponseModel
            {
                Email = invitation.Email!,
                WorkspaceName = invitation.Workspace!.Name!,
                InvitedByName = invitation.InvitedByUser!.FullName!,
                Role = invitation.Role
            };
        }
    }
}
