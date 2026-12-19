using DataAccess;
using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace API.Utilities
{
    public static class DeployLinkExtensions
    {
        // A deploy this long before an outage (or shorter) is suspected of causing it.
        public static readonly TimeSpan SuspectWindow = TimeSpan.FromMinutes(30);

        // The latest deploy of the repository that went out in the window before the outage started, or null.
        public static async Task<Guid?> FindSuspectedDeployIdAsync(this ApplicationDbContext context, Guid repositoryId, DateTime outageStart, CancellationToken cancellationToken = default)
        {
            var earliest = outageStart - SuspectWindow;

            return await context.Set<Deploy>()
                .Where(d => d.GitHubRepositoryId == repositoryId && d.DeployedAt >= earliest && d.DeployedAt <= outageStart)
                .OrderByDescending(d => d.DeployedAt)
                .Select(d => (Guid?)d.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
