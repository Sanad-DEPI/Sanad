using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Data;
using SANAD.Application.Common;
using SANAD.Domain.Entities;
using SANAD.Domain.Models;
using SANAD.Infrastructure.Identity;
using SANAD.Infrastructure.Persistence.Interceptors;

namespace SANAD.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options), IUnitOfWork
{
    public DbSet<Family> Families => Set<Family>();

    public DbSet<FamilyMember> FamilyMembers => Set<FamilyMember>();

    public DbSet<Case> Cases => Set<Case>();

    public DbSet<CaseSurvey> CaseSurveys => Set<CaseSurvey>();

    public DbSet<CaseStatusHistory> CaseStatusHistories => Set<CaseStatusHistory>();

    public DbSet<CaseApproval> CaseApprovals => Set<CaseApproval>();

    // Module 4: Fund Allocation & Payouts.
    public DbSet<DonationAllocation> DonationAllocations => Set<DonationAllocation>();

    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    public DbSet<Payout> Payouts => Set<Payout>();

    public DbSet<PayoutApproval> PayoutApprovals => Set<PayoutApproval>();

    public DbSet<AllocationConsumption> AllocationConsumptions => Set<AllocationConsumption>();

    public DbSet<AllocationRelease> AllocationReleases => Set<AllocationRelease>();

    public DbSet<PayoutAllocationSource> PayoutAllocationSources => Set<PayoutAllocationSource>();

    public DbSet<SpecificNeedPurchase> SpecificNeedPurchases => Set<SpecificNeedPurchase>();

    public DbSet<SpecificNeedPurchaseSource> SpecificNeedPurchaseSources => Set<SpecificNeedPurchaseSource>();

    public DbSet<PayoutCancellation> PayoutCancellations => Set<PayoutCancellation>();

    public DbSet<DonationRefundResolution> DonationRefundResolutions => Set<DonationRefundResolution>();

    public DbSet<Donor> Donors => Set<Donor>();

    public DbSet<DonationCategory> DonationCategories => Set<DonationCategory>();

    public DbSet<Donation> Donations => Set<Donation>();

    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();

    public DbSet<PaymentWebhookEvent> PaymentWebhookEvents => Set<PaymentWebhookEvent>();

    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Writes the ledger entries of a donation in the same save that confirms it.
        optionsBuilder.AddInterceptors(DonationLedgerInterceptor.Instance);
    }

    public async Task<T> ExecuteInSerializableTransactionAsync<T>(
        Func<Task<T>> work,
        CancellationToken cancellationToken = default)
    {
        if (!Database.IsRelational())
        {
            return await work();
        }

        await using var transaction = await Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var result = await work();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ApplicationUser>()
            .Property(user => user.IsActive)
            .HasDefaultValue(true);
        builder.Entity<ApplicationUser>()
            .Property(user => user.IsOnboardingComplete)
            .HasDefaultValue(true);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
