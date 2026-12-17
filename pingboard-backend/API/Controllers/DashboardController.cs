using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // The workspace dashboard. Every call checks workspace membership first (404 for outsiders).
    [ApiController]
    [Route("api/workspaces/{workspaceId:guid}/dashboard")]
    [Authorize]
    public class DashboardController : ApiControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        /// <summary>Monitor counts, uptime, ongoing incidents and a row per monitor, in one call. Any member.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(DashboardModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<DashboardModel>> Get(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _dashboardService.GetAsync(User.GetUserId(), workspaceId, cancellationToken);
            return result.IsSuccess ? result.Value! : ErrorResponse(result.Error!);
        }
    }
}
