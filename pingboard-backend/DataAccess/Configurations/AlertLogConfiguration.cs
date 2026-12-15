using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class AlertLogConfiguration : IEntityTypeConfiguration<AlertLog>
    {
        public void Configure(EntityTypeBuilder<AlertLog> builder)
        {
            builder.Property(l => l.Event).HasConversion<string>().HasMaxLength(50);

            builder.HasIndex(l => l.IncidentId);

            builder.HasOne(l => l.Incident)
                .WithMany(i => i.AlertLogs)
                .HasForeignKey(l => l.IncidentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(l => l.AlertChannel)
                .WithMany(c => c.AlertLogs)
                .HasForeignKey(l => l.AlertChannelId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
