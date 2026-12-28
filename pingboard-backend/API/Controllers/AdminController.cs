using API.Authorization;
using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // The back-office of the owner of the whole application. Only platform admins get in (policy "PlatformAdmin").
    [ApiController]
    [Route("api/admin")]
    [Authorize(Policy = PlatformAdminRequirement.PolicyName)]
    public class AdminController : ApiControllerBase
    {
        private const int MaxPageSize = 100;

        private readonly IAdminService _adminService;

        public AdminController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        /// <summary>Totals across all workspaces.</summary>
        [HttpGet("overview")]
        public async Task<ActionResult<AdminOverviewModel>> Overview(CancellationToken cancellationToken) =>
            await _adminService.GetOverviewAsync(cancellationToken);

        /// <summary>All users, newest first. `search` matches name or email.</summary>
        [HttpGet("users")]
        public async Task<ActionResult<AdminPageModel<AdminUserModel>>> Users(string? search, int limit = 25, int offset = 0, CancellationToken cancellationToken = default) =>
            await _adminService.GetUsersAsync(search, Clamp(limit), Math.Max(0, offset), cancellationToken);

        /// <summary>Suspends a user: they are signed out and can't sign in until unsuspended.</summary>
        [HttpPost("users/{userId:guid}/suspend")]
        [ProducesResponseType(typeof(AdminUserModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public Task<ActionResult<AdminUserModel>> Suspend(Guid userId, CancellationToken cancellationToken) =>
            SetSuspended(userId, true, cancellationToken);

        /// <summary>Lets a suspended user sign in again.</summary>
        [HttpPost("users/{userId:guid}/unsuspend")]
        [ProducesResponseType(typeof(AdminUserModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<ActionResult<AdminUserModel>> Unsuspend(Guid userId, CancellationToken cancellationToken) =>
            SetSuspended(userId, false, cancellationToken);

        /// <summary>All workspaces, newest first. `search` matches the name.</summary>
        [HttpGet("workspaces")]
        public async Task<ActionResult<AdminPageModel<AdminWorkspaceModel>>> Workspaces(string? search, int limit = 25, int offset = 0, CancellationToken cancellationToken = default) =>
            await _adminService.GetWorkspacesAsync(search, Clamp(limit), Math.Max(0, offset), cancellationToken);

        /// <summary>Moves a workspace to another plan by hand (not for workspaces that pay through Stripe).</summary>
        [HttpPut("workspaces/{workspaceId:guid}/plan")]
        [ProducesResponseType(typeof(AdminWorkspaceModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AdminWorkspaceModel>> SetPlan(Guid workspaceId, AdminSetPlanRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _adminService.SetWorkspacePlanAsync(User.GetUserId(), workspaceId, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>The plans and how many workspaces are on each.</summary>
        [HttpGet("plans")]
        public async Task<ActionResult<List<AdminPlanModel>>> Plans(CancellationToken cancellationToken) =>
            await _adminService.GetPlansAsync(cancellationToken);

        /// <summary>Incidents of every workspace, newest first. `status` is All, Ongoing or Resolved.</summary>
        [HttpGet("incidents")]
        [ProducesResponseType(typeof(AdminPageModel<AdminIncidentModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<AdminPageModel<AdminIncidentModel>>> Incidents(string? status, int limit = 25, int offset = 0, CancellationToken cancellationToken = default)
        {
            var result = await _adminService.GetIncidentsAsync(status, Clamp(limit), Math.Max(0, offset), cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>The audit log, newest first.</summary>
        [HttpGet("audit-log")]
        public async Task<ActionResult<AdminPageModel<AdminAuditEntryModel>>> AuditLog(int limit = 50, int offset = 0, CancellationToken cancellationToken = default) =>
            await _adminService.GetAuditLogAsync(Clamp(limit), Math.Max(0, offset), cancellationToken);

        /// <summary>Is the system working: database, monitor worker, alerts, email, billing.</summary>
        [HttpGet("health")]
        public async Task<ActionResult<AdminHealthModel>> Health(CancellationToken cancellationToken) =>
            await _adminService.GetHealthAsync(cancellationToken);

        private async Task<ActionResult<AdminUserModel>> SetSuspended(Guid userId, bool suspended, CancellationToken cancellationToken)
        {
            var result = await _adminService.SetSuspendedAsync(User.GetUserId(), userId, suspended, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        private static int Clamp(int limit) => Math.Clamp(limit, 1, MaxPageSize);
    }
}
