using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // Planned maintenance: while a window runs, failing checks of its monitors open no incident and send no alert.
    [ApiController]
    [Route("api/workspaces/{workspaceId:guid}/maintenance-windows")]
    [Authorize]
    public class MaintenanceWindowsController : ApiControllerBase
    {
        private readonly IMaintenanceWindowService _windowService;

        public MaintenanceWindowsController(IMaintenanceWindowService windowService)
        {
            _windowService = windowService;
        }

        /// <summary>Lists upcoming, running and recently finished maintenance.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<MaintenanceWindowModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<MaintenanceWindowModel>>> GetAll(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _windowService.GetAllAsync(User.GetUserId(), workspaceId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Plans maintenance for one monitor or all of them.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(MaintenanceWindowModel), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<MaintenanceWindowModel>> Create(Guid workspaceId, CreateMaintenanceWindowRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _windowService.CreateAsync(User.GetUserId(), workspaceId, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return StatusCode(StatusCodes.Status201Created, result.Value);
        }

        /// <summary>Cancels planned maintenance, or ends a running one at once.</summary>
        [HttpDelete("{windowId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid workspaceId, Guid windowId, CancellationToken cancellationToken)
        {
            var result = await _windowService.DeleteAsync(User.GetUserId(), workspaceId, windowId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return NoContent();
        }
    }
}
