using API.Models;
using API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // The public status pages. No sign-in: this is what a workspace shares with its own customers.
    [ApiController]
    [Route("api/status")]
    [AllowAnonymous]
    public class PublicStatusController : ApiControllerBase
    {
        private readonly IPublicStatusService _publicStatus;

        public PublicStatusController(IPublicStatusService publicStatus)
        {
            _publicStatus = publicStatus;
        }

        /// <summary>A public status page: current status, 90 day uptime and recent incidents.</summary>
        [HttpGet("{slug:maxlength(60)}")]
        [ProducesResponseType(typeof(PublicStatusPageModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PublicStatusPageModel>> Get(string slug, CancellationToken cancellationToken)
        {
            var result = await _publicStatus.GetBySlugAsync(slug, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }
    }
}
