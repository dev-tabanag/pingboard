using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    public interface IInvitationService
    {
        // Owner or Admin. Saves the invitation and emails the link. Inviting an email that already has a pending
        // invitation replaces it (this is how to "resend"). Enforces the plan's member limit.
        Task<ServiceResult<CreatedInvitationResponseModel>> CreateAsync(Guid userId, Guid workspaceId, CreateInvitationRequestModel request, CancellationToken cancellationToken = default);

        // Owner or Admin. Invitations that are neither accepted nor expired.
        Task<ServiceResult<List<InvitationResponseModel>>> GetPendingAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

        // Owner or Admin. Cancels a pending invitation, so its link stops working.
        Task<ServiceResult> RevokeAsync(Guid userId, Guid workspaceId, Guid invitationId, CancellationToken cancellationToken = default);

        // Anonymous. Shows who invited the person and to what, so the accept page can explain itself before sign-in.
        // NotFound if the token is unknown, already used, or expired.
        Task<ServiceResult<InvitationLookupResponseModel>> LookupAsync(string token, CancellationToken cancellationToken = default);

        // Adds the signed-in user to the workspace. They must be signed in with the email the invitation was sent to.
        Task<ServiceResult<WorkspaceResponseModel>> AcceptAsync(Guid userId, string token, CancellationToken cancellationToken = default);
    }
}
