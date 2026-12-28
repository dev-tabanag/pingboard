using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // The second step to enter the admin area. Needs a normal signed-in platform admin; the result is an admin token.
    [ApiController]
    [Route("api/admin-auth")]
    [Authorize]
    public class AdminAuthController : ApiControllerBase
    {
        private readonly IAdminAuthService _adminAuthService;

        public AdminAuthController(IAdminAuthService adminAuthService)
        {
            _adminAuthService = adminAuthService;
        }

        /// <summary>Has this admin set up an authenticator app yet?</summary>
        [HttpGet("status")]
        public async Task<ActionResult<AdminTotpStatusModel>> Status(CancellationToken cancellationToken)
        {
            var result = await _adminAuthService.GetStatusAsync(User.GetUserId(), cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Makes the secret for the authenticator app.</summary>
        [HttpPost("setup")]
        public async Task<ActionResult<AdminTotpSetupModel>> Setup(CancellationToken cancellationToken)
        {
            var result = await _adminAuthService.BeginSetupAsync(User.GetUserId(), cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Confirms the setup with the first code. Returns an admin token.</summary>
        [HttpPost("enable")]
        public async Task<ActionResult<AdminTokenResponseModel>> Enable(AdminCodeRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _adminAuthService.EnableAsync(User.GetUserId(), request.Code, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Trades an authenticator code for a short-lived admin token.</summary>
        [HttpPost("token")]
        public async Task<ActionResult<AdminTokenResponseModel>> Token(AdminCodeRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _adminAuthService.CreateTokenAsync(User.GetUserId(), request.Code, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }
    }
}
