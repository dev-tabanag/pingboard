using DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataAccess.Configurations
{
    public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            builder.Property(a => a.Details).HasColumnType("jsonb");

            builder.HasIndex(a => new { a.WorkspaceId, a.CreatedAt });
            builder.HasIndex(a => a.CreatedAt);

            builder.HasOne(a => a.Workspace)
                .WithMany(w => w.AuditLogs)
                .HasForeignKey(a => a.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);

            // Deleting a user keeps the audit trail; the entry just loses the user.
            builder.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
