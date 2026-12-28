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

        /// <summary>All users. `search` matches name or email; `sort` is name, email, status, workspaces, lastActive or joined; `filter` is active, suspended or admins.</summary>
        [HttpGet("users")]
        public async Task<ActionResult<AdminPageModel<AdminUserModel>>> Users([FromQuery] AdminListQueryModel list, CancellationToken cancellationToken = default) =>
            await _adminService.GetUsersAsync(Normalize(list), cancellationToken);

        /// <summary>One user: account, workspaces and the latest admin actions on it.</summary>
        [HttpGet("users/{userId:guid}")]
        [ProducesResponseType(typeof(AdminUserDetailModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AdminUserDetailModel>> GetUser(Guid userId, CancellationToken cancellationToken)
        {
            var result = await _adminService.GetUserAsync(userId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Makes a user a super admin.</summary>
        [HttpPost("users/{userId:guid}/make-admin")]
        [ProducesResponseType(typeof(AdminUserModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public Task<ActionResult<AdminUserModel>> MakeAdmin(Guid userId, CancellationToken cancellationToken) => SetPlatformAdmin(userId, true, cancellationToken);

        /// <summary>Takes the super admin role away (not from yourself).</summary>
        [HttpPost("users/{userId:guid}/remove-admin")]
        [ProducesResponseType(typeof(AdminUserModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public Task<ActionResult<AdminUserModel>> RemoveAdmin(Guid userId, CancellationToken cancellationToken) => SetPlatformAdmin(userId, false, cancellationToken);

        private async Task<ActionResult<AdminUserModel>> SetPlatformAdmin(Guid userId, bool isAdmin, CancellationToken cancellationToken)
        {
            var result = await _adminService.SetPlatformAdminAsync(User.GetUserId(), userId, isAdmin, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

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

        /// <summary>All workspaces. `search` matches the name or the owner's email; `sort` is name, owner, plan, members, monitors or created; `filter` is a plan id.</summary>
        [HttpGet("workspaces")]
        public async Task<ActionResult<AdminPageModel<AdminWorkspaceModel>>> Workspaces([FromQuery] AdminListQueryModel list, CancellationToken cancellationToken = default) =>
            await _adminService.GetWorkspacesAsync(Normalize(list), cancellationToken);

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

        /// <summary>Incidents of every workspace. `filter` is All, Ongoing or Resolved; `sort` is monitor, workspace, status, started, duration or error.</summary>
        [HttpGet("incidents")]
        [ProducesResponseType(typeof(AdminPageModel<AdminIncidentModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<AdminPageModel<AdminIncidentModel>>> Incidents([FromQuery] AdminListQueryModel list, CancellationToken cancellationToken = default)
        {
            var result = await _adminService.GetIncidentsAsync(Normalize(list), cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>The audit log. `sort` is when, admin or action.</summary>
        [HttpGet("audit-log")]
        public async Task<ActionResult<AdminPageModel<AdminAuditEntryModel>>> AuditLog([FromQuery] AdminListQueryModel list, CancellationToken cancellationToken = default) =>
            await _adminService.GetAuditLogAsync(Normalize(list), cancellationToken);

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

        // Keeps the page size and position in range.
        private static AdminListQueryModel Normalize(AdminListQueryModel list)
        {
            list.Limit = Math.Clamp(list.Limit, 1, MaxPageSize);
            list.Offset = Math.Max(0, list.Offset);
            return list;
        }
    }
}
