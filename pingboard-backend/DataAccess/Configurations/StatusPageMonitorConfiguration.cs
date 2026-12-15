using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class StatusPageMonitorConfiguration : IEntityTypeConfiguration<StatusPageMonitor>
    {
        public void Configure(EntityTypeBuilder<StatusPageMonitor> builder)
        {
            builder.HasKey(s => new { s.StatusPageId, s.MonitorId });

            builder.HasOne(s => s.StatusPage)
                .WithMany(p => p.StatusPageMonitors)
                .HasForeignKey(s => s.StatusPageId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(s => s.Monitor)
                .WithMany(m => m.StatusPageMonitors)
                .HasForeignKey(s => s.MonitorId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
