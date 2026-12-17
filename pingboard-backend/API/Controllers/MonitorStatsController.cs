using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // A monitor's statistics. Every call checks workspace membership first (404 for outsiders).
    [ApiController]
    [Route("api/workspaces/{workspaceId:guid}/monitors/{monitorId:guid}/stats")]
    [Authorize]
    public class MonitorStatsController : ApiControllerBase
    {
        private readonly IMonitorStatsService _statsService;

        public MonitorStatsController(IMonitorStatsService statsService)
        {
            _statsService = statsService;
        }

        /// <summary>
        /// Uptime, response times, incidents and the daily uptime strip of a monitor. Any member.
        /// range: Last24Hours (default), Last7Days, Last30Days or Last90Days.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(MonitorStatsModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MonitorStatsModel>> Get(
            Guid workspaceId,
            Guid monitorId,
            CancellationToken cancellationToken,
            [FromQuery] MonitorStatsRangeModel range = MonitorStatsRangeModel.Last24Hours)
        {
            var result = await _statsService.GetAsync(User.GetUserId(), workspaceId, monitorId, range, cancellationToken);
            return result.IsSuccess ? result.Value! : ErrorResponse(result.Error!);
        }
    }
}
