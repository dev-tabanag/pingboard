using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class ProcessedWebhookEventConfiguration : IEntityTypeConfiguration<ProcessedWebhookEvent>
    {
        public void Configure(EntityTypeBuilder<ProcessedWebhookEvent> builder)
        {
            builder.Property(e => e.Provider).HasConversion<string>().HasMaxLength(50);

            builder.HasIndex(e => new { e.Provider, e.EventId }).IsUnique();
        }
    }
}
