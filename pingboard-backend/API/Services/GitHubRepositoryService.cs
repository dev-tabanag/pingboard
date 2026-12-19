using System.Security.Cryptography;
using API.Models;
using API.Services.Interfaces;
using API.Settings;
using API.Utilities;
using DataAccess;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace API.Services
{
    public class GitHubRepositoryService : IGitHubRepositoryService
    {
        private const int MaxRepositoriesPerWorkspace = 10;
        private const int MaxDeploys = 100;

        private static readonly ServiceError RepositoryNotFound = ServiceError.NotFound("Repository not found.");

        private readonly ApplicationDbContext _context;
        private readonly IWorkspaceAccessService _accessService;
        private readonly ISecretProtectorService _secrets;
        private readonly TimeProvider _timeProvider;
        private readonly PlanLimitSettings _planLimits;
        private readonly GitHubSettings _settings;

        public GitHubRepositoryService(
            ApplicationDbContext context,
            IWorkspaceAccessService accessService,
            ISecretProtectorService secrets,
            TimeProvider timeProvider,
            IOptions<PlanLimitSettings> planLimits,
            IOptions<GitHubSettings> settings)
        {
            _context = context;
            _accessService = accessService;
            _secrets = secrets;
            _timeProvider = timeProvider;
            _planLimits = planLimits.Value;
            _settings = settings.Value;
        }

        public async Task<ServiceResult<List<GitHubRepositoryResponseModel>>> GetAllAsync(Guid userId, Guid workspaceId, string apiBaseUrl, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<List<GitHubRepositoryResponseModel>>.Fail(access.Error!);
            }

            var repositories = await _context.GitHubRepositories
                .AsNoTracking()
                .Where(r => r.WorkspaceId == workspaceId)
                .OrderBy(r => r.CreatedAt)
                .ToListAsync(cancellationToken);

            var webhookBaseUrl = access.Value!.Role.IsAtLeast(WorkspaceRole.Admin) ? apiBaseUrl : null;
            var responses = new List<GitHubRepositoryResponseModel>();
            foreach (var repository in repositories)
            {
                responses.Add(await ToResponseAsync(repository, webhookBaseUrl, cancellationToken));
            }

            return ServiceResult<List<GitHubRepositoryResponseModel>>.Ok(responses);
        }

        public async Task<ServiceResult<GitHubRepositorySecretModel>> CreateAsync(Guid userId, Guid workspaceId, CreateGitHubRepositoryRequestModel request, string apiBaseUrl, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<GitHubRepositorySecretModel>.Fail(access.Error!);
            }

            var plan = access.Value!.Workspace!.Plan!;
            if (!_planLimits.AllowsGitHub(plan))
            {
                return ServiceResult<GitHubRepositorySecretModel>.Fail(ServiceError.Conflict(
                    $"GitHub deploys are not part of the {plan.Name} plan. Upgrade to connect a repository."));
            }

            var existing = await _context.GitHubRepositories
                .Where(r => r.WorkspaceId == workspaceId)
                .Select(r => new { r.Owner, r.Name })
                .ToListAsync(cancellationToken);

            // GitHub names ignore case.
            if (existing.Any(r => string.Equals(r.Owner, request.Owner, StringComparison.OrdinalIgnoreCase)
                && string.Equals(r.Name, request.Name, StringComparison.OrdinalIgnoreCase)))
            {
                return ServiceResult<GitHubRepositorySecretModel>.Fail(ServiceError.Conflict("This repository is already connected."));
            }

            if (existing.Count >= MaxRepositoriesPerWorkspace)
            {
                return ServiceResult<GitHubRepositorySecretModel>.Fail(ServiceError.Conflict(
                    $"A workspace can connect up to {MaxRepositoriesPerWorkspace} repositories."));
            }

            var secret = NewSecret();
            var repository = new GitHubRepository
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspaceId,
                Owner = request.Owner,
                Name = request.Name,
                TrackedBranch = request.TrackedBranch.Trim(),
                WebhookSecret = _secrets.Protect(secret),
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
            };
            _context.GitHubRepositories.Add(repository);
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<GitHubRepositorySecretModel>.Ok(new GitHubRepositorySecretModel
            {
                Repository = await ToResponseAsync(repository, apiBaseUrl, cancellationToken),
                WebhookSecret = secret
            });
        }

        public async Task<ServiceResult<GitHubRepositoryResponseModel>> UpdateAsync(Guid userId, Guid workspaceId, Guid repositoryId, UpdateGitHubRepositoryRequestModel request, string apiBaseUrl, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<GitHubRepositoryResponseModel>.Fail(access.Error!);
            }

            var repository = await FindAsync(workspaceId, repositoryId, cancellationToken);
            if (repository is null)
            {
                return ServiceResult<GitHubRepositoryResponseModel>.Fail(RepositoryNotFound);
            }

            // Only monitors of this workspace can be chosen; the ones now linked here are loaded to unlink the rest.
            var chosen = request.MonitorIds!.ToHashSet();
            var monitors = await _context.Monitors
                .Where(m => m.WorkspaceId == workspaceId && (m.GitHubRepositoryId == repositoryId || chosen.Contains(m.Id)))
                .ToListAsync(cancellationToken);

            if (chosen.Any(id => monitors.All(m => m.Id != id)))
            {
                return ServiceResult<GitHubRepositoryResponseModel>.Fail(ServiceError.NotFound("Monitor not found."));
            }

            foreach (var monitor in monitors)
            {
                monitor.GitHubRepositoryId = chosen.Contains(monitor.Id) ? repositoryId : null;
            }

            repository.TrackedBranch = request.TrackedBranch.Trim();
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<GitHubRepositoryResponseModel>.Ok(await ToResponseAsync(repository, apiBaseUrl, cancellationToken));
        }

        public async Task<ServiceResult<GitHubRepositorySecretModel>> ResetSecretAsync(Guid userId, Guid workspaceId, Guid repositoryId, string apiBaseUrl, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<GitHubRepositorySecretModel>.Fail(access.Error!);
            }

            var repository = await FindAsync(workspaceId, repositoryId, cancellationToken);
            if (repository is null)
            {
                return ServiceResult<GitHubRepositorySecretModel>.Fail(RepositoryNotFound);
            }

            var secret = NewSecret();
            repository.WebhookSecret = _secrets.Protect(secret);
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<GitHubRepositorySecretModel>.Ok(new GitHubRepositorySecretModel
            {
                Repository = await ToResponseAsync(repository, apiBaseUrl, cancellationToken),
                WebhookSecret = secret
            });
        }

        public async Task<ServiceResult> DeleteAsync(Guid userId, Guid workspaceId, Guid repositoryId, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Admin, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult.Fail(access.Error!);
            }

            var repository = await FindAsync(workspaceId, repositoryId, cancellationToken);
            if (repository is null)
            {
                return ServiceResult.Fail(RepositoryNotFound);
            }

            // The database deletes its deploys and unlinks its monitors and incidents.
            _context.GitHubRepositories.Remove(repository);
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }

        public async Task<ServiceResult<List<DeployResponseModel>>> GetDeploysAsync(Guid userId, Guid workspaceId, int limit, CancellationToken cancellationToken = default)
        {
            var access = await _accessService.GetMembershipAsync(userId, workspaceId, WorkspaceRole.Member, cancellationToken);
            if (!access.IsSuccess)
            {
                return ServiceResult<List<DeployResponseModel>>.Fail(access.Error!);
            }

            var deploys = await _context.Deploys
                .AsNoTracking()
                .Include(d => d.GitHubRepository)
                .Where(d => d.GitHubRepository!.WorkspaceId == workspaceId)
                .OrderByDescending(d => d.DeployedAt)
                .Take(Math.Clamp(limit, 1, MaxDeploys))
                .ToListAsync(cancellationToken);

            return ServiceResult<List<DeployResponseModel>>.Ok(deploys.Select(ToDeployResponse).ToList());
        }

        private Task<GitHubRepository?> FindAsync(Guid workspaceId, Guid repositoryId, CancellationToken cancellationToken) =>
            _context.GitHubRepositories.FirstOrDefaultAsync(r => r.Id == repositoryId && r.WorkspaceId == workspaceId, cancellationToken);

        // 32 random bytes as hex: easy to copy into GitHub.
        private static string NewSecret() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

        // `apiBaseUrl` is null for people who may not see the webhook address.
        private async Task<GitHubRepositoryResponseModel> ToResponseAsync(GitHubRepository repository, string? apiBaseUrl, CancellationToken cancellationToken)
        {
            var deliveryPrefix = $"{repository.Id:N}:";
            var publicUrl = string.IsNullOrWhiteSpace(_settings.PublicApiUrl) ? apiBaseUrl : _settings.PublicApiUrl;

            return new GitHubRepositoryResponseModel
            {
                Id = repository.Id,
                Owner = repository.Owner!,
                Name = repository.Name!,
                TrackedBranch = repository.TrackedBranch!,
                MonitorIds = await _context.Monitors
                    .Where(m => m.GitHubRepositoryId == repository.Id)
                    .Select(m => m.Id)
                    .ToListAsync(cancellationToken),
                LastDeliveryAt = await _context.ProcessedWebhookEvents
                    .Where(e => e.Provider == WebhookProvider.GitHub && e.EventId!.StartsWith(deliveryPrefix))
                    .MaxAsync(e => (DateTime?)e.ProcessedAt, cancellationToken),
                LastDeployAt = await _context.Deploys
                    .Where(d => d.GitHubRepositoryId == repository.Id)
                    .MaxAsync(d => (DateTime?)d.DeployedAt, cancellationToken),
                WebhookUrl = apiBaseUrl is null ? null : $"{publicUrl!.TrimEnd('/')}/api/webhooks/github/{repository.Id}",
                CreatedAt = repository.CreatedAt
            };
        }

        private static DeployResponseModel ToDeployResponse(Deploy deploy)
        {
            return new DeployResponseModel
            {
                Id = deploy.Id,
                CommitSha = deploy.CommitSha!,
                CommitMessage = deploy.CommitMessage!,
                AuthorName = deploy.AuthorName!,
                Branch = deploy.Branch!,
                CommitUrl = deploy.CommitUrl!,
                Source = deploy.Source,
                DeployedAt = deploy.DeployedAt,
                RepositoryId = deploy.GitHubRepositoryId,
                RepositoryName = $"{deploy.GitHubRepository!.Owner}/{deploy.GitHubRepository.Name}",
                Environment = deploy.Environment
            };
        }
    }
}
