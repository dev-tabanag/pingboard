using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // Called by GitHub, not by the web app. There is no login: each call is proven by its signature instead.
    [ApiController]
    [Route("api/webhooks/github")]
    [AllowAnonymous]
    public class GitHubWebhooksController : ApiControllerBase
    {
        // Far more than a push or deployment event needs.
        private const int MaxBodyBytes = 5 * 1024 * 1024;

        private readonly IGitHubWebhookService _webhookService;

        public GitHubWebhooksController(IGitHubWebhookService webhookService)
        {
            _webhookService = webhookService;
        }

        /// <summary>Receives push and deployment status events of one connected repository.</summary>
        [HttpPost("{repositoryId:guid}")]
        [RequestSizeLimit(MaxBodyBytes)]
        [DisableFormBinding]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Receive(Guid repositoryId, CancellationToken cancellationToken)
        {
            // The signature covers the exact bytes, so the body is read raw instead of bound to a model.
            using var buffer = new MemoryStream();
            try
            {
                await Request.Body.CopyToAsync(buffer, cancellationToken);
            }
            catch (BadHttpRequestException exception)
            {
                // Over the size limit (413), or the upload broke off.
                return Problem(statusCode: exception.StatusCode);
            }

            var result = await _webhookService.HandleAsync(
                repositoryId,
                Request.Headers["X-GitHub-Event"],
                Request.Headers["X-GitHub-Delivery"],
                Request.Headers["X-Hub-Signature-256"],
                Request.ContentType,
                buffer.ToArray(),
                cancellationToken);

            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return Ok(new { message = result.Value });
        }
    }
}
