using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // The invited person's side: look at an invitation, then accept it. The token travels in the request body, not
    // the URL, so it does not end up in server logs.
    [ApiController]
    [Route("api/invitations")]
    public class InvitationsController : ApiControllerBase
    {
        private readonly IInvitationService _invitationService;

        public InvitationsController(IInvitationService invitationService)
        {
            _invitationService = invitationService;
        }

        /// <summary>Shows what an invitation is for, so the page can explain it before the person signs in.</summary>
        [HttpPost("lookup")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(InvitationLookupResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<InvitationLookupResponseModel>> Lookup(InvitationTokenRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _invitationService.LookupAsync(request.Token, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Joins the workspace. You must be signed in with the email the invitation was sent to.</summary>
        [HttpPost("accept")]
        [Authorize]
        [ProducesResponseType(typeof(WorkspaceResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<WorkspaceResponseModel>> Accept(InvitationTokenRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _invitationService.AcceptAsync(User.GetUserId(), request.Token, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }
    }
}
