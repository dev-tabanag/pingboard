using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class MaintenanceWindowConfiguration : IEntityTypeConfiguration<MaintenanceWindow>
    {
        public void Configure(EntityTypeBuilder<MaintenanceWindow> builder)
        {
            builder.HasIndex(m => new { m.WorkspaceId, m.EndsAt });

            builder.HasOne(m => m.Workspace)
                .WithMany(w => w.MaintenanceWindows)
                .HasForeignKey(m => m.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);

            // Deleting a monitor deletes the windows that were only for it.
            builder.HasOne(m => m.Monitor)
                .WithMany()
                .HasForeignKey(m => m.MonitorId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
