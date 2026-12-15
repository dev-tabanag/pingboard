using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class StatusPageConfiguration : IEntityTypeConfiguration<StatusPage>
    {
        public void Configure(EntityTypeBuilder<StatusPage> builder)
        {
            // The slug is the public URL (/api/status/{slug}), so it must be unique across all workspaces.
            builder.HasIndex(p => p.Slug).IsUnique();

            builder.HasOne(p => p.Workspace)
                .WithMany(w => w.StatusPages)
                .HasForeignKey(p => p.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
