using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class IncidentConfiguration : IEntityTypeConfiguration<Incident>
    {
        public void Configure(EntityTypeBuilder<Incident> builder)
        {
            builder.Property(i => i.ErrorType).HasConversion<string>().HasMaxLength(50);

            builder.HasIndex(i => new { i.MonitorId, i.StartedAt });

            // Partial unique index: a monitor can have at most one ongoing incident (ResolvedAt IS NULL).
            builder.HasIndex(i => i.MonitorId)
                .IsUnique()
                .HasDatabaseName("IX_Incidents_MonitorId_Ongoing")
                .HasFilter("\"ResolvedAt\" IS NULL");

            builder.HasOne(i => i.Monitor)
                .WithMany(m => m.Incidents)
                .HasForeignKey(i => i.MonitorId)
                .OnDelete(DeleteBehavior.Cascade);

            // Deleting a deploy keeps the incident; it just loses the suspected deploy.
            builder.HasOne(i => i.SuspectedDeploy)
                .WithMany(d => d.Incidents)
                .HasForeignKey(i => i.SuspectedDeployId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
