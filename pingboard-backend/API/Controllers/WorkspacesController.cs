using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // A workspace is a company or team. Everything else a user adds (monitors, status pages, ...) lives inside one.
    // A user who is not a member of a workspace gets 404, never 403, so workspaces of other tenants stay hidden.
    [ApiController]
    [Route("api/workspaces")]
    [Authorize]
    public class WorkspacesController : ApiControllerBase
    {
        private readonly IWorkspaceService _workspaceService;

        public WorkspacesController(IWorkspaceService workspaceService)
        {
            _workspaceService = workspaceService;
        }

        /// <summary>Lists the workspaces you belong to.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<WorkspaceResponseModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<List<WorkspaceResponseModel>>> GetAll(CancellationToken cancellationToken)
        {
            return await _workspaceService.GetAllAsync(User.GetUserId(), cancellationToken);
        }

        /// <summary>Gets a workspace you belong to.</summary>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(WorkspaceResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<WorkspaceResponseModel>> GetById(Guid id, CancellationToken cancellationToken)
        {
            var result = await _workspaceService.GetByIdAsync(User.GetUserId(), id, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Creates a workspace on the Free plan. You become its Owner.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(WorkspaceResponseModel), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<WorkspaceResponseModel>> Create(CreateWorkspaceRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _workspaceService.CreateAsync(User.GetUserId(), request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
        }

        /// <summary>Renames a workspace. Owners and Admins only.</summary>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(WorkspaceResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<WorkspaceResponseModel>> Update(Guid id, UpdateWorkspaceRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _workspaceService.UpdateAsync(User.GetUserId(), id, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Deletes a workspace and everything in it. Owners only.</summary>
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            var result = await _workspaceService.DeleteAsync(User.GetUserId(), id, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return NoContent();
        }
    }
}
