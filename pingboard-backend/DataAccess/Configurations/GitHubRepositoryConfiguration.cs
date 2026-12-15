using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class GitHubRepositoryConfiguration : IEntityTypeConfiguration<GitHubRepository>
    {
        public void Configure(EntityTypeBuilder<GitHubRepository> builder)
        {
            // The same repository can only be connected once per workspace.
            builder.HasIndex(r => new { r.WorkspaceId, r.Owner, r.Name }).IsUnique();

            builder.HasOne(r => r.Workspace)
                .WithMany(w => w.GitHubRepositories)
                .HasForeignKey(r => r.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
