using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class MonitorDailyStatConfiguration : IEntityTypeConfiguration<MonitorDailyStat>
    {
        public void Configure(EntityTypeBuilder<MonitorDailyStat> builder)
        {
            builder.HasKey(s => new { s.MonitorId, s.Date });

            builder.HasOne(s => s.Monitor)
                .WithMany(m => m.DailyStats)
                .HasForeignKey(s => s.MonitorId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
