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

            // One alert per incident, channel and event, so nobody is told the same thing twice.
            builder.HasIndex(l => new { l.IncidentId, l.AlertChannelId, l.Event }).IsUnique();

            // The alert worker only looks for rows that still have to be sent.
            builder.HasIndex(l => l.NextAttemptAt).HasFilter("\"NextAttemptAt\" IS NOT NULL");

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
