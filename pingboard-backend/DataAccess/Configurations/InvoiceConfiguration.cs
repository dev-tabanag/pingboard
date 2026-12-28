using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
    {
        public void Configure(EntityTypeBuilder<Invoice> builder)
        {
            builder.Property(i => i.Amount).HasPrecision(10, 2);
            builder.HasIndex(i => i.Number).IsUnique();
            builder.HasIndex(i => new { i.WorkspaceId, i.IssuedAt });

            builder.HasOne(i => i.Workspace)
                .WithMany(w => w.Invoices)
                .HasForeignKey(i => i.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
