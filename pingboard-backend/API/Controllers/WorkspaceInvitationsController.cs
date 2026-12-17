using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // Inviting people to one workspace. Owners and Admins only.
    [ApiController]
    [Route("api/workspaces/{workspaceId:guid}/invitations")]
    [Authorize]
    public class WorkspaceInvitationsController : ApiControllerBase
    {
        private readonly IInvitationService _invitationService;

        public WorkspaceInvitationsController(IInvitationService invitationService)
        {
            _invitationService = invitationService;
        }

        /// <summary>Lists invitations that are neither accepted nor expired.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<InvitationResponseModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<InvitationResponseModel>>> GetPending(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _invitationService.GetPendingAsync(User.GetUserId(), workspaceId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Invites someone by email. Inviting the same email again replaces the old invitation.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(CreatedInvitationResponseModel), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CreatedInvitationResponseModel>> Create(Guid workspaceId, CreateInvitationRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _invitationService.CreateAsync(User.GetUserId(), workspaceId, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return StatusCode(StatusCodes.Status201Created, result.Value);
        }

        /// <summary>Cancels a pending invitation.</summary>
        [HttpDelete("{invitationId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Revoke(Guid workspaceId, Guid invitationId, CancellationToken cancellationToken)
        {
            var result = await _invitationService.RevokeAsync(User.GetUserId(), workspaceId, invitationId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return NoContent();
        }
    }
}
