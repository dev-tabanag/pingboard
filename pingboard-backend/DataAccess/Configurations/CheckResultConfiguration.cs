using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class CheckResultConfiguration : IEntityTypeConfiguration<CheckResult>
    {
        public void Configure(EntityTypeBuilder<CheckResult> builder)
        {
            builder.Property(c => c.ErrorType).HasConversion<string>().HasMaxLength(50);

            builder.HasIndex(c => new { c.MonitorId, c.CheckedAt });

            builder.HasOne(c => c.Monitor)
                .WithMany(m => m.CheckResults)
                .HasForeignKey(c => c.MonitorId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
