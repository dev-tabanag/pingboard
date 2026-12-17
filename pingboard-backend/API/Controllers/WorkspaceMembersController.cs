using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // The people in one workspace. Non-members get 404 for the whole workspace, like everywhere else.
    [ApiController]
    [Route("api/workspaces/{workspaceId:guid}/members")]
    [Authorize]
    public class WorkspaceMembersController : ApiControllerBase
    {
        private readonly IWorkspaceMemberService _memberService;

        public WorkspaceMembersController(IWorkspaceMemberService memberService)
        {
            _memberService = memberService;
        }

        /// <summary>Lists the members of a workspace you belong to.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<WorkspaceMemberResponseModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<WorkspaceMemberResponseModel>>> GetAll(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _memberService.GetAllAsync(User.GetUserId(), workspaceId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Changes a member's role between Admin and Member. Owners only.</summary>
        [HttpPut("{memberUserId:guid}")]
        [ProducesResponseType(typeof(WorkspaceMemberResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<WorkspaceMemberResponseModel>> UpdateRole(
            Guid workspaceId, Guid memberUserId, UpdateMemberRoleRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _memberService.UpdateRoleAsync(User.GetUserId(), workspaceId, memberUserId, request.Role, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Removes a member, or leaves the workspace if the id is yours. The owner cannot be removed.</summary>
        [HttpDelete("{memberUserId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Remove(Guid workspaceId, Guid memberUserId, CancellationToken cancellationToken)
        {
            var result = await _memberService.RemoveAsync(User.GetUserId(), workspaceId, memberUserId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return NoContent();
        }
    }
}
