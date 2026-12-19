using API.Models;
using API.Utilities;

namespace API.Services.Interfaces
{
    // A workspace's connected repositories and their deploys. Members may look; Owners and Admins may change.
    // `apiBaseUrl` is where this request came in, used for the webhook address when no public one is configured.
    public interface IGitHubRepositoryService
    {
        Task<ServiceResult<List<GitHubRepositoryResponseModel>>> GetAllAsync(Guid userId, Guid workspaceId, string apiBaseUrl, CancellationToken cancellationToken = default);

        Task<ServiceResult<GitHubRepositorySecretModel>> CreateAsync(Guid userId, Guid workspaceId, CreateGitHubRepositoryRequestModel request, string apiBaseUrl, CancellationToken cancellationToken = default);

        Task<ServiceResult<GitHubRepositoryResponseModel>> UpdateAsync(Guid userId, Guid workspaceId, Guid repositoryId, UpdateGitHubRepositoryRequestModel request, string apiBaseUrl, CancellationToken cancellationToken = default);

        Task<ServiceResult<GitHubRepositorySecretModel>> ResetSecretAsync(Guid userId, Guid workspaceId, Guid repositoryId, string apiBaseUrl, CancellationToken cancellationToken = default);

        Task<ServiceResult> DeleteAsync(Guid userId, Guid workspaceId, Guid repositoryId, CancellationToken cancellationToken = default);

        Task<ServiceResult<List<DeployResponseModel>>> GetDeploysAsync(Guid userId, Guid workspaceId, int limit, CancellationToken cancellationToken = default);
    }
}
