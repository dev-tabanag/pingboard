using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // The plan and subscription of a workspace. Owners and Admins can look; only the Owner can change the plan.
    [ApiController]
    [Route("api/workspaces/{workspaceId:guid}/billing")]
    [Authorize]
    public class BillingController : ApiControllerBase
    {
        private readonly IBillingService _billingService;

        public BillingController(IBillingService billingService)
        {
            _billingService = billingService;
        }

        /// <summary>The plans, and which one the workspace is on.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(BillingResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BillingResponseModel>> Get(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _billingService.GetAsync(User.GetUserId(), workspaceId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Starts a Stripe Checkout for a paid plan. Returns the page to send the browser to.</summary>
        [HttpPost("checkout")]
        [ProducesResponseType(typeof(BillingLinkResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<BillingLinkResponseModel>> Checkout(Guid workspaceId, CheckoutRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _billingService.CreateCheckoutAsync(User.GetUserId(), workspaceId, request.PlanId!.Value, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Demo billing only: moves the workspace to a paid plan without a payment.</summary>
        [HttpPost("demo/subscribe")]
        [ProducesResponseType(typeof(BillingResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<BillingResponseModel>> DemoSubscribe(Guid workspaceId, CheckoutRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _billingService.DemoSubscribeAsync(User.GetUserId(), workspaceId, request.PlanId!.Value, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Demo billing only: the payment records of the workspace, newest first.</summary>
        [HttpGet("invoices")]
        [ProducesResponseType(typeof(List<InvoiceModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<InvoiceModel>>> Invoices(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _billingService.GetInvoicesAsync(User.GetUserId(), workspaceId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Demo billing only: starts a free trial of Pro (once per workspace, from the Free plan).</summary>
        [HttpPost("demo/trial")]
        [ProducesResponseType(typeof(BillingResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<BillingResponseModel>> DemoTrial(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _billingService.DemoStartTrialAsync(User.GetUserId(), workspaceId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Demo billing only: ends the demo subscription (back to Free).</summary>
        [HttpPost("demo/cancel")]
        [ProducesResponseType(typeof(BillingResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<BillingResponseModel>> DemoCancel(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _billingService.DemoCancelAsync(User.GetUserId(), workspaceId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Opens the Stripe billing portal (payment method, invoices, change or cancel the plan).</summary>
        [HttpPost("portal")]
        [ProducesResponseType(typeof(BillingLinkResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<BillingLinkResponseModel>> Portal(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _billingService.CreatePortalAsync(User.GetUserId(), workspaceId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }
    }
}
