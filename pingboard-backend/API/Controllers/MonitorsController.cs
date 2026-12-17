using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // The monitors of one workspace. Every call checks workspace membership first (404 for outsiders).
    [ApiController]
    [Route("api/workspaces/{workspaceId:guid}/monitors")]
    [Authorize]
    public class MonitorsController : ApiControllerBase
    {
        private readonly IMonitorService _monitorService;

        public MonitorsController(IMonitorService monitorService)
        {
            _monitorService = monitorService;
        }

        /// <summary>Lists the workspace's monitors. Any member.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<MonitorResponseModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<MonitorResponseModel>>> GetAll(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _monitorService.GetAllAsync(User.GetUserId(), workspaceId, cancellationToken);
            return result.IsSuccess ? result.Value! : ErrorResponse(result.Error!);
        }

        /// <summary>Gets one monitor. Any member.</summary>
        [HttpGet("{monitorId:guid}")]
        [ProducesResponseType(typeof(MonitorResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MonitorResponseModel>> GetById(Guid workspaceId, Guid monitorId, CancellationToken cancellationToken)
        {
            var result = await _monitorService.GetByIdAsync(User.GetUserId(), workspaceId, monitorId, cancellationToken);
            return result.IsSuccess ? result.Value! : ErrorResponse(result.Error!);
        }

        /// <summary>The last 24 hours in summary and the most recent checks of a monitor. Any member.</summary>
        [HttpGet("{monitorId:guid}/checks")]
        [ProducesResponseType(typeof(MonitorChecksModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MonitorChecksModel>> GetChecks(Guid workspaceId, Guid monitorId, CancellationToken cancellationToken, [FromQuery] int limit = 50)
        {
            var result = await _monitorService.GetChecksAsync(User.GetUserId(), workspaceId, monitorId, limit, cancellationToken);
            return result.IsSuccess ? result.Value! : ErrorResponse(result.Error!);
        }

        /// <summary>Creates a monitor. Owner or Admin. Subject to the plan's monitor and interval limits.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(MonitorResponseModel), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<MonitorResponseModel>> Create(Guid workspaceId, MonitorRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _monitorService.CreateAsync(User.GetUserId(), workspaceId, request, cancellationToken);
            return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : ErrorResponse(result.Error!);
        }

        /// <summary>Replaces a monitor's settings. Owner or Admin.</summary>
        [HttpPut("{monitorId:guid}")]
        [ProducesResponseType(typeof(MonitorResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<MonitorResponseModel>> Update(Guid workspaceId, Guid monitorId, MonitorRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _monitorService.UpdateAsync(User.GetUserId(), workspaceId, monitorId, request, cancellationToken);
            return result.IsSuccess ? result.Value! : ErrorResponse(result.Error!);
        }

        /// <summary>Deletes a monitor with its check history and incidents. Owner or Admin.</summary>
        [HttpDelete("{monitorId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid workspaceId, Guid monitorId, CancellationToken cancellationToken)
        {
            var result = await _monitorService.DeleteAsync(User.GetUserId(), workspaceId, monitorId, cancellationToken);
            return result.IsSuccess ? NoContent() : ErrorResponse(result.Error!);
        }

        /// <summary>Stops checking a monitor. Owner or Admin.</summary>
        [HttpPost("{monitorId:guid}/pause")]
        [ProducesResponseType(typeof(MonitorResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MonitorResponseModel>> Pause(Guid workspaceId, Guid monitorId, CancellationToken cancellationToken)
        {
            var result = await _monitorService.SetActiveAsync(User.GetUserId(), workspaceId, monitorId, false, cancellationToken);
            return result.IsSuccess ? result.Value! : ErrorResponse(result.Error!);
        }

        /// <summary>Starts checking a paused monitor again. Owner or Admin.</summary>
        [HttpPost("{monitorId:guid}/resume")]
        [ProducesResponseType(typeof(MonitorResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MonitorResponseModel>> Resume(Guid workspaceId, Guid monitorId, CancellationToken cancellationToken)
        {
            var result = await _monitorService.SetActiveAsync(User.GetUserId(), workspaceId, monitorId, true, cancellationToken);
            return result.IsSuccess ? result.Value! : ErrorResponse(result.Error!);
        }
    }
}
