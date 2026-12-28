using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // Called by Stripe, not by the web app. There is no login: each call is proven by its signature instead.
    [ApiController]
    [Route("api/webhooks/stripe")]
    [AllowAnonymous]
    public class StripeWebhooksController : ApiControllerBase
    {
        private const int MaxBodyBytes = 1024 * 1024;

        private readonly IStripeWebhookService _webhookService;

        public StripeWebhooksController(IStripeWebhookService webhookService)
        {
            _webhookService = webhookService;
        }

        /// <summary>Receives subscription events.</summary>
        [HttpPost]
        [RequestSizeLimit(MaxBodyBytes)]
        [DisableFormBinding]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Receive(CancellationToken cancellationToken)
        {
            // The signature covers the exact bytes, so the body is read raw instead of bound to a model.
            using var buffer = new MemoryStream();
            try
            {
                await Request.Body.CopyToAsync(buffer, cancellationToken);
            }
            catch (BadHttpRequestException exception)
            {
                return Problem(statusCode: exception.StatusCode);
            }

            var result = await _webhookService.HandleAsync(Request.Headers["Stripe-Signature"], buffer.ToArray(), cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return Ok(new { message = result.Value });
        }
    }
}
