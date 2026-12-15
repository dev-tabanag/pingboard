using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class UptimeMonitorConfiguration : IEntityTypeConfiguration<UptimeMonitor>
    {
        public void Configure(EntityTypeBuilder<UptimeMonitor> builder)
        {
            builder.ToTable("Monitors");

            builder.Property(m => m.Method).HasConversion<string>().HasMaxLength(10);
            builder.Property(m => m.CurrentStatus).HasConversion<string>().HasMaxLength(20);
            builder.Property(m => m.RequestHeaders).HasColumnType("jsonb");

            // The worker's query: active monitors that are due for a check.
            builder.HasIndex(m => new { m.IsActive, m.NextCheckAt });

            builder.HasOne(m => m.Workspace)
                .WithMany(w => w.Monitors)
                .HasForeignKey(m => m.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);

            // Removing a repository keeps its monitors; they just lose the link.
            builder.HasOne(m => m.GitHubRepository)
                .WithMany(r => r.Monitors)
                .HasForeignKey(m => m.GitHubRepositoryId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
