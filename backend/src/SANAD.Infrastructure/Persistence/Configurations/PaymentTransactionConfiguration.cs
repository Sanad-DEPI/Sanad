using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Models;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.ToTable("PaymentTransactions");

        builder.HasKey(transaction => transaction.Id);
        builder.Property(transaction => transaction.Id).ValueGeneratedNever();

        builder.Property(transaction => transaction.Gateway).IsRequired().HasMaxLength(50);
        builder.Property(transaction => transaction.GatewayRef).IsRequired().HasMaxLength(200);
        builder.Property(transaction => transaction.GatewayTransactionId).HasMaxLength(100);
        builder.Property(transaction => transaction.Status).IsRequired().HasMaxLength(50);
        builder.Property(transaction => transaction.PayloadHash).HasMaxLength(128);

        builder.HasIndex(transaction => transaction.GatewayRef).IsUnique();

        builder.HasOne<Donation>()
            .WithMany()
            .HasForeignKey(transaction => transaction.DonationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
