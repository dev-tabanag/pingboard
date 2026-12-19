using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // The GitHub repositories of one workspace and their deploys.
    [ApiController]
    [Route("api/workspaces/{workspaceId:guid}")]
    [Authorize]
    public class GitHubRepositoriesController : ApiControllerBase
    {
        private readonly IGitHubRepositoryService _repositoryService;

        public GitHubRepositoriesController(IGitHubRepositoryService repositoryService)
        {
            _repositoryService = repositoryService;
        }

        /// <summary>Lists the connected repositories.</summary>
        [HttpGet("repositories")]
        [ProducesResponseType(typeof(List<GitHubRepositoryResponseModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<GitHubRepositoryResponseModel>>> GetAll(Guid workspaceId, CancellationToken cancellationToken)
        {
            var result = await _repositoryService.GetAllAsync(User.GetUserId(), workspaceId, ApiBaseUrl(), cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Connects a repository and returns its webhook address and secret.</summary>
        [HttpPost("repositories")]
        [ProducesResponseType(typeof(GitHubRepositorySecretModel), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<GitHubRepositorySecretModel>> Create(Guid workspaceId, CreateGitHubRepositoryRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _repositoryService.CreateAsync(User.GetUserId(), workspaceId, request, ApiBaseUrl(), cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return StatusCode(StatusCodes.Status201Created, result.Value);
        }

        /// <summary>Changes the tracked branch and which monitors the repository deploys to.</summary>
        [HttpPut("repositories/{repositoryId:guid}")]
        [ProducesResponseType(typeof(GitHubRepositoryResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<GitHubRepositoryResponseModel>> Update(Guid workspaceId, Guid repositoryId, UpdateGitHubRepositoryRequestModel request, CancellationToken cancellationToken)
        {
            var result = await _repositoryService.UpdateAsync(User.GetUserId(), workspaceId, repositoryId, request, ApiBaseUrl(), cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Replaces the webhook secret; the old one stops working.</summary>
        [HttpPost("repositories/{repositoryId:guid}/secret")]
        [ProducesResponseType(typeof(GitHubRepositorySecretModel), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<GitHubRepositorySecretModel>> ResetSecret(Guid workspaceId, Guid repositoryId, CancellationToken cancellationToken)
        {
            var result = await _repositoryService.ResetSecretAsync(User.GetUserId(), workspaceId, repositoryId, ApiBaseUrl(), cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        /// <summary>Disconnects a repository and deletes its deploys.</summary>
        [HttpDelete("repositories/{repositoryId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid workspaceId, Guid repositoryId, CancellationToken cancellationToken)
        {
            var result = await _repositoryService.DeleteAsync(User.GetUserId(), workspaceId, repositoryId, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return NoContent();
        }

        /// <summary>Lists the latest deploys of the workspace.</summary>
        [HttpGet("deploys")]
        [ProducesResponseType(typeof(List<DeployResponseModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<DeployResponseModel>>> GetDeploys(Guid workspaceId, [FromQuery] int limit = 30, CancellationToken cancellationToken = default)
        {
            var result = await _repositoryService.GetDeploysAsync(User.GetUserId(), workspaceId, limit, cancellationToken);
            if (!result.IsSuccess)
            {
                return ErrorResponse(result.Error!);
            }

            return result.Value!;
        }

        private string ApiBaseUrl() => $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
    }
}
