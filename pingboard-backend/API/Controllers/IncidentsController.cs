using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // The incidents of one workspace (read only: the monitor worker opens and resolves them).
    // Every call checks workspace membership first (404 for outsiders).
    [ApiController]
    [Route("api/workspaces/{workspaceId:guid}/incidents")]
    [Authorize]
    public class IncidentsController : ApiControllerBase
    {
        private readonly IIncidentService _incidentService;

        public IncidentsController(IIncidentService incidentService)
        {
            _incidentService = incidentService;
        }

        /// <summary>
        /// Lists the workspace's incidents, newest first. Any member.
        /// Filters: status (All, Ongoing, Resolved) and monitorId. Paging: limit (1-100, default 50) and offset.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(IncidentListModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IncidentListModel>> GetAll(
            Guid workspaceId,
            CancellationToken cancellationToken,
            [FromQuery] IncidentStatusFilterModel status = IncidentStatusFilterModel.All,
            [FromQuery] Guid? monitorId = null,
            [FromQuery] int limit = 50,
            [FromQuery] int offset = 0)
        {
            var result = await _incidentService.GetAllAsync(User.GetUserId(), workspaceId, status, monitorId, limit, offset, cancellationToken);
            return result.IsSuccess ? result.Value! : ErrorResponse(result.Error!);
        }

        /// <summary>Gets one incident with the checks recorded while it lasted. Any member.</summary>
        [HttpGet("{incidentId:guid}")]
        [ProducesResponseType(typeof(IncidentDetailModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IncidentDetailModel>> GetById(Guid workspaceId, Guid incidentId, CancellationToken cancellationToken)
        {
            var result = await _incidentService.GetByIdAsync(User.GetUserId(), workspaceId, incidentId, cancellationToken);
            return result.IsSuccess ? result.Value! : ErrorResponse(result.Error!);
        }
    }
}
