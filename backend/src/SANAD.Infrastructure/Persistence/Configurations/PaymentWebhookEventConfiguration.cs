using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Persistence.Configurations;

public sealed class PaymentWebhookEventConfiguration : IEntityTypeConfiguration<PaymentWebhookEvent>
{
    public void Configure(EntityTypeBuilder<PaymentWebhookEvent> builder)
    {
        builder.ToTable("PaymentWebhookEvents");

        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();

        builder.Property(item => item.Gateway).IsRequired().HasMaxLength(50);
        builder.Property(item => item.GatewayRef).IsRequired().HasMaxLength(200);
        builder.Property(item => item.PayloadHash).IsRequired().HasMaxLength(128);
        builder.Property(item => item.ReceivedAt).IsRequired();

        // The database, not an application status read, decides whether an event was already
        // processed. A concurrent duplicate loses this unique index and is reported as a duplicate.
        builder.HasIndex(item => new { item.Gateway, item.GatewayRef, item.PayloadHash }).IsUnique();
    }
}
