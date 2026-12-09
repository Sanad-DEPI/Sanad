using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Identity;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        // Declares the trigger from integration/AuditLog.AppendOnly.Trigger.sql so EF Core
        // does not emit a bare OUTPUT clause, which SQL Server rejects on triggered tables.
        b.ToTable("AuditLogs", t => t.HasTrigger("TR_AuditLogs_AppendOnly"));
        b.HasKey(x => x.Id);
        b.Property(x => x.UserId).IsRequired(false).HasMaxLength(450);
        b.Property(x => x.Action).IsRequired().HasMaxLength(100);
        b.Property(x => x.EntityName).IsRequired().HasMaxLength(100);
        b.Property(x => x.EntityId).IsRequired().HasMaxLength(450);
        b.Property(x => x.OldValue).IsRequired(false).HasMaxLength(4000);
        b.Property(x => x.NewValue).IsRequired(false).HasMaxLength(4000);
        b.Property(x => x.At).IsRequired();
        // ERD: USER ||--o{ AUDITLOG. Optional because UserId nullability is still unresolved.
        // No FK for the generic EntityName/EntityId pair.
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.EntityName, x.EntityId, x.At });
        b.HasIndex(x => x.At);
    }
}
