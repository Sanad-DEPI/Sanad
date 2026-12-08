using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class PayoutConfiguration : IEntityTypeConfiguration<Payout>
{
    public void Configure(EntityTypeBuilder<Payout> builder)
    {
        builder.ToTable("Payouts", table =>
            table.HasCheckConstraint(
                "CK_Payouts_Status",
                "[Status] IN ('Requested', 'Authorized', 'AuditApproved', 'Returned', 'Executed', 'Failed', 'Cancelled')"));
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Method).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(100);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.IsFinal).IsRequired();

        // Set only when the transfer succeeded but closing the case failed. The payout is never
        // re-executed; the Manager clears this through the reconciliation action.
        builder.Property(x => x.RequiresReconciliation).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.ReconciliationReason).HasMaxLength(500);
        builder.Property(x => x.ReconciliationRequiredAt);

        // Replaced on every state change, so two people cannot act on the same payout at once.
        builder.Property(x => x.ConcurrencyStamp).IsConcurrencyToken().IsRequired();

        // Financial records stay visible even if the case is later soft-deleted, so there is
        // deliberately no query filter here.
        builder.HasOne<Case>()
            .WithMany()
            .HasForeignKey(x => x.CaseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.CaseId);
        builder.HasIndex(x => x.Status);

        builder.HasMany(x => x.Approvals)
            .WithOne(x => x.Payout)
            .HasForeignKey(x => x.PayoutId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
