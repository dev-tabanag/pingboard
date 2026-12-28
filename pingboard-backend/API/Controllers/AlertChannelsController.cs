using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // Who gets emailed when a monitor of the workspace goes down or recovers. Owners and Admins only.
    [ApiController]
    [Route("api/workspaces/{workspaceId:guid}/alert-channels")]
    [Authorize]
    public class AlertChannelsController : ApiControllerBase
    {
        private readonly IAlertChannelService _alertChannelService;

        public AlertChannelsController(IAlertChannelService alertChannelService)
        {
            _alertChannelService = alertChannelService;
        }

        /// <summary>Lists the alert channels (email, webhook, Discord).</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<AlertChannelResponseModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<AlertChannelResponseModel>>> GetAll(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _alertChannelService.GetAllAsync(User.GetUserId(), workspaceId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Adds an email address, webhook or Discord channel to the alert list.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(AlertChannelResponseModel), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AlertChannelResponseModel>> Create(Guid workspaceId, CreateAlertChannelRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _alertChannelService.CreateAsync(User.GetUserId(), workspaceId, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return StatusCode(StatusCodes.Status201Created, result.Value);
        }

        /// <summary>The quiet hours of the workspace.</summary>
        [HttpGet("quiet-hours")]
        [ProducesResponseType(typeof(QuietHoursModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<QuietHoursModel>> GetQuietHours(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _alertChannelService.GetQuietHoursAsync(User.GetUserId(), workspaceId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Sets (or switches off) the quiet hours: alerts raised in that window wait until it ends.</summary>
        [HttpPut("quiet-hours")]
        [ProducesResponseType(typeof(QuietHoursModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<QuietHoursModel>> SetQuietHours(Guid workspaceId, QuietHoursModel request, CancellationToken cancellationToken)
        {
            var result = await _alertChannelService.SetQuietHoursAsync(User.GetUserId(), workspaceId, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Turns an address on or off.</summary>
        [HttpPut("{channelId:guid}")]
        [ProducesResponseType(typeof(AlertChannelResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AlertChannelResponseModel>> Update(Guid workspaceId, Guid channelId, UpdateAlertChannelRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _alertChannelService.SetActiveAsync(User.GetUserId(), workspaceId, channelId, request.IsActive!.Value, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Sends a test message to a webhook or Discord channel.</summary>
        [HttpPost("{channelId:guid}/test")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Test(Guid workspaceId, Guid channelId, CancellationToken cancellationToken)
        {
            var result = await _alertChannelService.TestAsync(User.GetUserId(), workspaceId, channelId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return NoContent();
        }

        /// <summary>Removes an address from the alert list.</summary>
        [HttpDelete("{channelId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid workspaceId, Guid channelId, CancellationToken cancellationToken)
        {
            var result = await _alertChannelService.DeleteAsync(User.GetUserId(), workspaceId, channelId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return NoContent();
        }
    }
}
