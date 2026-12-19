using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using API.Models;
using API.Services.Interfaces;
using API.Utilities;
using DataAccess;
using DataAccess.Entities;
using DataAccess.Enums;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace API.Services
{
    public partial class GitHubWebhookService : IGitHubWebhookService
    {
        private const int MaxMessageLength = 500;

        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        private readonly ApplicationDbContext _context;
        private readonly ISecretProtectorService _secrets;
        private readonly TimeProvider _timeProvider;

        public GitHubWebhookService(ApplicationDbContext context, ISecretProtectorService secrets, TimeProvider timeProvider)
        {
            _context = context;
            _secrets = secrets;
            _timeProvider = timeProvider;
        }

        public async Task<ServiceResult<string>> HandleAsync(Guid repositoryId, string? eventName, string? deliveryId, string? signature, string? contentType, byte[] body, CancellationToken cancellationToken = default)
        {
            var repository = await _context.GitHubRepositories.FirstOrDefaultAsync(r => r.Id == repositoryId, cancellationToken);
            if (repository is null)
            {
                return ServiceResult<string>.Fail(ServiceError.NotFound("Unknown webhook address."));
            }

            // Nothing in the body is read before the signature has been checked.
            if (!GitHubSignature.IsValid(body, _secrets.Unprotect(repository.WebhookSecret!), signature))
            {
                return ServiceResult<string>.Fail(ServiceError.Unauthorized(
                    "The signature does not match. Check that the webhook's secret is the one PingBoard gave you."));
            }

            if (string.IsNullOrWhiteSpace(eventName) || string.IsNullOrWhiteSpace(deliveryId) || deliveryId.Length > 100)
            {
                return ServiceResult<string>.Fail(ServiceError.BadRequest("The GitHub event headers are missing."));
            }

            var eventId = $"{repository.Id:N}:{deliveryId}";
            if (await IsProcessedAsync(eventId, cancellationToken))
            {
                return ServiceResult<string>.Ok("Already processed.");
            }

            var json = ReadJson(body, contentType);
            string outcome;
            try
            {
                if (json is null || FullName(json) is { } fullName && !fullName.Equals($"{repository.Owner}/{repository.Name}", StringComparison.OrdinalIgnoreCase))
                {
                    return ServiceResult<string>.Fail(ServiceError.BadRequest(
                        $"This webhook address belongs to {repository.Owner}/{repository.Name}."));
                }

                outcome = eventName switch
                {
                    "ping" => "Connected.",
                    "push" => await SavePushAsync(repository, Read<GitHubPushPayloadModel>(json), cancellationToken),
                    "deployment_status" => await SaveDeploymentAsync(repository, Read<GitHubDeploymentStatusPayloadModel>(json), cancellationToken),
                    _ => $"Ignored: {eventName} events are not used."
                };
            }
            catch (JsonException)
            {
                return ServiceResult<string>.Fail(ServiceError.BadRequest("The payload is not valid JSON."));
            }

            // Saved together with the deploy, so a delivery is marked as handled only if its work was stored.
            _context.ProcessedWebhookEvents.Add(new ProcessedWebhookEvent
            {
                Id = Guid.NewGuid(),
                Provider = WebhookProvider.GitHub,
                EventId = eventId,
                ProcessedAt = UtcNow()
            });

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // The same delivery, or the same commit, arrived twice at the same moment. If this one was not the
                // duplicate delivery, answering with an error makes it visible on GitHub, where it can be redelivered.
                _context.ChangeTracker.Clear();
                if (!await IsProcessedAsync(eventId, cancellationToken))
                {
                    return ServiceResult<string>.Fail(ServiceError.Conflict("Another event for this commit was being saved. Redeliver this one."));
                }

                return ServiceResult<string>.Ok("Already processed.");
            }

            return ServiceResult<string>.Ok(outcome);
        }

        // A push to the tracked branch: the head commit counts as deployed now.
        private async Task<string> SavePushAsync(GitHubRepository repository, GitHubPushPayloadModel push, CancellationToken cancellationToken)
        {
            if (push.Ref != $"refs/heads/{repository.TrackedBranch}")
            {
                return $"Ignored: only pushes to {repository.TrackedBranch} count.";
            }

            var commit = push.HeadCommit;
            if (push.Deleted || commit?.Id is null || !CommitShaPattern().IsMatch(commit.Id))
            {
                return "Ignored: the push has no commit.";
            }

            var deploy = await FindDeployAsync(repository.Id, commit.Id, cancellationToken);
            if (deploy is null)
            {
                _context.Deploys.Add(NewDeploy(repository, commit.Id, DeploySource.Push,
                    commit.Message, commit.Author?.Name));
            }
            else if (deploy.Source == DeploySource.Push && !await IsBlamedAsync(deploy.Id, cancellationToken))
            {
                // The same commit pushed again, e.g. the branch was reset back to it.
                deploy.DeployedAt = UtcNow();
            }

            return "Deploy saved.";
        }

        // A successful deployment: more accurate than the push, because the code has actually gone live.
        private async Task<string> SaveDeploymentAsync(GitHubRepository repository, GitHubDeploymentStatusPayloadModel payload, CancellationToken cancellationToken)
        {
            var sha = payload.Deployment?.Sha;
            if (payload.DeploymentStatus?.State != "success" || sha is null || !CommitShaPattern().IsMatch(sha))
            {
                return "Ignored: only successful deployments count.";
            }

            var environment = payload.DeploymentStatus.Environment ?? payload.Deployment!.Environment;
            if (environment?.Contains("preview", StringComparison.OrdinalIgnoreCase) == true)
            {
                return "Ignored: preview deployments are not live.";
            }

            environment = Truncate(environment, 100);
            var deploy = await FindDeployAsync(repository.Id, sha, cancellationToken);

            // A commit pushed to the tracked branch is already known. Otherwise the deployment must name that branch,
            // or be a production deployment of a commit (some hosts give the SHA as the ref).
            var isTracked = deploy is not null
                || payload.Deployment!.Ref == repository.TrackedBranch
                || payload.Deployment.Ref == sha && string.Equals(environment, "production", StringComparison.OrdinalIgnoreCase);
            if (!isTracked)
            {
                return $"Ignored: not a deployment of {repository.TrackedBranch}.";
            }

            if (deploy is null)
            {
                var added = NewDeploy(repository, sha, DeploySource.DeploymentStatus,
                    string.IsNullOrWhiteSpace(payload.Deployment!.Description) ? $"Deployment of {sha[..7]}" : payload.Deployment.Description,
                    payload.Deployment.Creator?.Login);
                added.Environment = environment;
                _context.Deploys.Add(added);
            }
            else if (!await IsBlamedAsync(deploy.Id, cancellationToken))
            {
                // Not for a deploy already blamed for an incident: moving its time would rewrite that history.
                deploy.Source = DeploySource.DeploymentStatus;
                deploy.Environment = environment;
                deploy.DeployedAt = UtcNow();
            }

            return "Deploy saved.";
        }

        private Deploy NewDeploy(GitHubRepository repository, string sha, DeploySource source, string? message, string? author)
        {
            // Only the first line of the commit message: the summary.
            var summary = message?.ReplaceLineEndings("\n").Split('\n')[0].Trim();

            return new Deploy
            {
                Id = Guid.NewGuid(),
                GitHubRepositoryId = repository.Id,
                Source = source,
                CommitSha = sha,
                CommitMessage = Truncate(string.IsNullOrEmpty(summary) ? "(no message)" : summary, MaxMessageLength),
                AuthorName = Truncate(string.IsNullOrWhiteSpace(author) ? "Unknown" : author, 200),
                Branch = repository.TrackedBranch,
                // Built here rather than taken from the payload, so it can only ever point at GitHub.
                CommitUrl = $"https://github.com/{repository.Owner}/{repository.Name}/commit/{sha}",
                DeployedAt = UtcNow()
            };
        }

        private Task<Deploy?> FindDeployAsync(Guid repositoryId, string sha, CancellationToken cancellationToken) =>
            _context.Deploys.FirstOrDefaultAsync(d => d.GitHubRepositoryId == repositoryId && d.CommitSha == sha, cancellationToken);

        private Task<bool> IsBlamedAsync(Guid deployId, CancellationToken cancellationToken) =>
            _context.Incidents.AnyAsync(i => i.SuspectedDeployId == deployId, cancellationToken);

        private Task<bool> IsProcessedAsync(string eventId, CancellationToken cancellationToken) =>
            _context.ProcessedWebhookEvents.AnyAsync(e => e.Provider == WebhookProvider.GitHub && e.EventId == eventId, cancellationToken);

        // GitHub sends JSON, or a form with the JSON in "payload" (the default when adding a webhook).
        private static string? ReadJson(byte[] body, string? contentType)
        {
            var text = Encoding.UTF8.GetString(body);
            if (contentType?.StartsWith("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase) != true)
            {
                return text;
            }

            return QueryHelpers.ParseQuery(text).TryGetValue("payload", out var payload) ? payload.ToString() : null;
        }

        private static string? FullName(string json)
        {
            using var document = JsonDocument.Parse(json);

            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("repository", out var repository)
                && repository.ValueKind == JsonValueKind.Object
                && repository.TryGetProperty("full_name", out var name)
                    ? name.GetString()
                    : null;
        }

        private static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, JsonOptions) ?? throw new JsonException();

        private static string? Truncate(string? value, int length) =>
            value is null || value.Length <= length ? value : value[..length];

        private DateTime UtcNow() => _timeProvider.GetUtcNow().UtcDateTime;

        [GeneratedRegex("^[0-9a-fA-F]{7,64}$")]
        private static partial Regex CommitShaPattern();
    }
}
