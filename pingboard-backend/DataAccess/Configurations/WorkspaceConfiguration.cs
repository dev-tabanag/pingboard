using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class WorkspaceConfiguration : IEntityTypeConfiguration<Workspace>
    {
        public void Configure(EntityTypeBuilder<Workspace> builder)
        {
            builder.Property(w => w.SubscriptionStatus).HasConversion<string>().HasMaxLength(50);

            // A plan that still has workspaces cannot be deleted.
            builder.HasOne(w => w.Plan)
                .WithMany(p => p.Workspaces)
                .HasForeignKey(w => w.PlanId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
