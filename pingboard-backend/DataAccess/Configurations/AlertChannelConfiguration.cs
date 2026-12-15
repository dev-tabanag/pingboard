using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class AlertChannelConfiguration : IEntityTypeConfiguration<AlertChannel>
    {
        public void Configure(EntityTypeBuilder<AlertChannel> builder)
        {
            builder.Property(c => c.Type).HasConversion<string>().HasMaxLength(50);

            builder.HasOne(c => c.Workspace)
                .WithMany(w => w.AlertChannels)
                .HasForeignKey(c => c.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
