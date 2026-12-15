using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class DeployConfiguration : IEntityTypeConfiguration<Deploy>
    {
        public void Configure(EntityTypeBuilder<Deploy> builder)
        {
            builder.Property(d => d.Source).HasConversion<string>().HasMaxLength(50);

            // One deploy per commit per repository.
            builder.HasIndex(d => new { d.GitHubRepositoryId, d.CommitSha }).IsUnique();

            // Used to find the latest deploy before an incident started.
            builder.HasIndex(d => new { d.GitHubRepositoryId, d.DeployedAt });

            builder.HasOne(d => d.GitHubRepository)
                .WithMany(r => r.Deploys)
                .HasForeignKey(d => d.GitHubRepositoryId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
