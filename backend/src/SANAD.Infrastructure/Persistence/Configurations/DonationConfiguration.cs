using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Models;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class DonationConfiguration : IEntityTypeConfiguration<Donation>
{
    public void Configure(EntityTypeBuilder<Donation> builder)
    {
        builder.ToTable("Donations", table =>
        {
            table.HasCheckConstraint("CK_Donations_Amount", "[Amount] > 0");
            table.HasCheckConstraint("CK_Donations_FeeAmount", "[FeeAmount] >= 0");
            table.HasCheckConstraint(
                "CK_Donations_ConfirmedAt",
                "([Status] IN ('Pending', 'Failed') AND [ConfirmedAt] IS NULL) OR ([Status] IN ('Succeeded', 'Refunded', 'RefundPending', 'RefundReview') AND [ConfirmedAt] IS NOT NULL)");
            // DR-14b: a guest donation has no Donor and no category, and always keeps a receipt
            // address. An authenticated donation belongs to a Donor and has no guest address.
            table.HasCheckConstraint(
                "CK_Donations_GuestOrDonor",
                "([DonorId] IS NULL AND [CategoryId] IS NULL AND [GuestReceiptEmail] IS NOT NULL AND [GuestReceiptToken] IS NOT NULL) OR ([DonorId] IS NOT NULL AND [GuestReceiptEmail] IS NULL AND [GuestReceiptToken] IS NULL)");
        });

        builder.HasKey(donation => donation.Id);
        builder.Property(donation => donation.Id).ValueGeneratedNever();

        builder.Property(donation => donation.Amount).HasPrecision(18, 2);
        builder.Property(donation => donation.FeeAmount).HasPrecision(18, 2);
        builder.Property(donation => donation.Currency).IsRequired().HasMaxLength(10);
        builder.Property(donation => donation.GuestReceiptEmail).HasMaxLength(320);
        builder.Property(donation => donation.GuestReceiptToken).HasMaxLength(64);
        builder.Property(donation => donation.Status)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsConcurrencyToken();

        builder.HasOne<Donor>()
            .WithMany()
            .HasForeignKey(donation => donation.DonorId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<DonationCategory>()
            .WithMany()
            .HasForeignKey(donation => donation.CategoryId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
