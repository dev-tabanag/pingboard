using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // Managing one workspace's status pages.
    [ApiController]
    [Route("api/workspaces/{workspaceId:guid}/status-pages")]
    [Authorize]
    public class StatusPagesController : ApiControllerBase
    {
        private readonly IStatusPageService _statusPageService;

        public StatusPagesController(IStatusPageService statusPageService)
        {
            _statusPageService = statusPageService;
        }

        /// <summary>Lists the status pages.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<StatusPageResponseModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<StatusPageResponseModel>>> GetAll(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _statusPageService.GetAllAsync(User.GetUserId(), workspaceId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Creates a status page.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(StatusPageResponseModel), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<StatusPageResponseModel>> Create(Guid workspaceId, StatusPageRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _statusPageService.CreateAsync(User.GetUserId(), workspaceId, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return StatusCode(StatusCodes.Status201Created, result.Value);
        }

        /// <summary>Replaces a status page's title, address, visibility and monitors.</summary>
        [HttpPut("{statusPageId:guid}")]
        [ProducesResponseType(typeof(StatusPageResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<StatusPageResponseModel>> Update(Guid workspaceId, Guid statusPageId, StatusPageRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _statusPageService.UpdateAsync(User.GetUserId(), workspaceId, statusPageId, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Deletes a status page.</summary>
        [HttpDelete("{statusPageId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid workspaceId, Guid statusPageId, CancellationToken cancellationToken)
        {
            var result = await _statusPageService.DeleteAsync(User.GetUserId(), workspaceId, statusPageId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return NoContent();
        }

        /// <summary>What visitors would see, also while the page is private.</summary>
        [HttpGet("{statusPageId:guid}/preview")]
        [ProducesResponseType(typeof(PublicStatusPageModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PublicStatusPageModel>> Preview(Guid workspaceId, Guid statusPageId, CancellationToken cancellationToken)
        {
            var result = await _statusPageService.PreviewAsync(User.GetUserId(), workspaceId, statusPageId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }
    }
}
