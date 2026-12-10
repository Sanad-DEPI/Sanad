using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using SANAD.Application.Features.Allocations;
using SANAD.Domain.Constants;
using SANAD.Domain.Enums;
using SANAD.Domain.Entities;
using SANAD.Domain.Exceptions;
using SANAD.Domain.Models;

namespace SANAD.Application.Features.Donations;

public sealed class DonationService : IDonationService
{
    private readonly IDonationStore store;
    private readonly IReadOnlyList<IPaymentGateway> gateways;
    private readonly DonationSettings settings;
    private readonly TimeProvider time;
    private readonly IAllocationReleaseService? releases;

        public DonationService(IDonationStore store, IEnumerable<IPaymentGateway> gateways, DonationSettings settings, TimeProvider time, IAllocationReleaseService? releases = null)
    {
        this.store = store;
        this.gateways = gateways.ToList();
        this.settings = settings;
        this.time = time;
        this.releases = releases;
    }

    


    private const int MaxPageSize = 100;

    public async Task<IReadOnlyList<DonationCategoryDto>> ListCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var categories = await store.ListCategoriesAsync(cancellationToken);
        return categories
            .Where(category => category.IsActive)
            .Select(category => new DonationCategoryDto(category.Id, category.Name))
            .ToList();
    }

    public async Task<ServiceResult<CreateDonationResponse>> CreateAsync(
        string userId,
        CreateDonationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Fail<CreateDonationResponse>(ServiceStatus.Forbidden, "A user is required to donate.");
        }

        if (request.CategoryId is null || request.CategoryId == Guid.Empty)
        {
            return Fail<CreateDonationResponse>(ServiceStatus.Invalid, "A donation category is required.");
        }

        if (request.Amount is null)
        {
            return Fail<CreateDonationResponse>(ServiceStatus.Invalid, "An amount is required.");
        }

        var amount = request.Amount.Value;
        if (decimal.Round(amount, 2) != amount)
        {
            return Fail<CreateDonationResponse>(ServiceStatus.Invalid, "Amount cannot have more than two decimal places.");
        }

        if (amount < settings.MinAmount || amount > settings.MaxAmount)
        {
            return Fail<CreateDonationResponse>(
                ServiceStatus.Invalid,
                $"Amount must be between {settings.MinAmount:0.##} and {settings.MaxAmount:0.##}.");
        }

        var paymentMethod = NormalizePaymentMethod(request.PaymentMethod);
        if (paymentMethod is null)
        {
            return Fail<CreateDonationResponse>(ServiceStatus.Invalid, "Unsupported payment method.");
        }

        var category = await store.GetCategoryAsync(request.CategoryId.Value, cancellationToken);
        if (category is null || !category.IsActive)
        {
            return Fail<CreateDonationResponse>(ServiceStatus.Invalid, "The donation category is unknown or inactive.");
        }

        var donor = await store.GetDonorByUserIdAsync(userId, cancellationToken);
        if (donor is null)
        {
            donor = Donor.Create(userId, PreferredChannel.Email);
            store.AddDonor(donor);
        }
        else if (donor.IsDeleted)
        {
            return Fail<CreateDonationResponse>(ServiceStatus.Forbidden, "The donor account is disabled.");
        }

        var now = time.GetUtcNow().UtcDateTime;
        var fee = DonationFeeCalculator.Calculate(amount, settings.FeePercentage);
        var donation = Donation.Create(donor.Id, category.Id, amount, fee, settings.Currency, now);
        store.AddDonation(donation);
        await store.SaveChangesAsync(cancellationToken);

        GatewayPaymentSession session;
        IPaymentGateway gateway = default!;
        try
        {
            gateway = ResolveGateway(paymentMethod);
            session = await gateway.CreatePaymentAsync(
                new GatewayPaymentRequest(donation.Id, donation.Amount, donation.Currency, settings.ExpiryMinutes * 60, paymentMethod),
                cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            donation.MarkFailed();
            await store.SaveChangesAsync(cancellationToken);
            return Fail<CreateDonationResponse>(ServiceStatus.Unavailable, "The payment gateway is unavailable. Try again later.");
        }

        store.AddTransaction(PaymentTransaction.Create(donation.Id, gateway.Name, session.GatewayRef, "Initiated"));
        await store.SaveChangesAsync(cancellationToken);

        return ServiceResult<CreateDonationResponse>.Ok(new CreateDonationResponse(
            donation.Id,
            session.PaymentUrl,
            donation.Amount,
            donation.FeeAmount,
            donation.Currency,
            donation.CreatedAt.AddMinutes(settings.ExpiryMinutes)));
    }

    public async Task<ServiceResult<GuestDonationResponse>> CreateGuestAsync(
        CreateGuestDonationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Amount is null)
        {
            return Fail<GuestDonationResponse>(ServiceStatus.Invalid, "An amount is required.");
        }

        var amount = request.Amount.Value;
        if (decimal.Round(amount, 2) != amount)
        {
            return Fail<GuestDonationResponse>(ServiceStatus.Invalid, "Amount cannot have more than two decimal places.");
        }

        if (amount < settings.MinAmount || amount > settings.MaxAmount)
        {
            return Fail<GuestDonationResponse>(
                ServiceStatus.Invalid,
                $"Amount must be between {settings.MinAmount:0.##} and {settings.MaxAmount:0.##}.");
        }

        var receiptEmail = request.ReceiptEmail?.Trim();
        if (string.IsNullOrWhiteSpace(receiptEmail) || !MailAddress.TryCreate(receiptEmail, out _))
        {
            return Fail<GuestDonationResponse>(ServiceStatus.Invalid, "A valid receipt email is required for a guest donation.");
        }

        var now = time.GetUtcNow().UtcDateTime;
        var fee = DonationFeeCalculator.Calculate(amount, settings.FeePercentage);
        var paymentMethod = NormalizePaymentMethod(request.PaymentMethod);
        if (paymentMethod is null)
        {
            return Fail<GuestDonationResponse>(ServiceStatus.Invalid, "Unsupported payment method.");
        }

        var receiptToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        var donation = Donation.CreateGuest(receiptEmail, receiptToken, amount, fee, settings.Currency, now);
        store.AddDonation(donation);
        await store.SaveChangesAsync(cancellationToken);

        GatewayPaymentSession session;
        IPaymentGateway gateway = default!;
        try
        {
            gateway = ResolveGateway(paymentMethod);
            session = await gateway.CreatePaymentAsync(
                new GatewayPaymentRequest(donation.Id, donation.Amount, donation.Currency, settings.ExpiryMinutes * 60, paymentMethod),
                cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            donation.MarkFailed();
            await store.SaveChangesAsync(cancellationToken);
            return Fail<GuestDonationResponse>(ServiceStatus.Unavailable, "The payment gateway is unavailable. Try again later.");
        }

        store.AddTransaction(PaymentTransaction.Create(donation.Id, gateway.Name, session.GatewayRef, "Initiated"));
        await store.SaveChangesAsync(cancellationToken);

        return ServiceResult<GuestDonationResponse>.Ok(new GuestDonationResponse(
            donation.Id,
            session.PaymentUrl,
            donation.Amount,
            donation.FeeAmount,
            donation.Currency,
            donation.CreatedAt.AddMinutes(settings.ExpiryMinutes),
            receiptToken));
    }

    public async Task<ServiceResult<DonationReceiptDto>> GetReceiptAsync(
        Guid donationId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var donor = await store.GetDonorByUserIdAsync(userId, cancellationToken);
        var donation = await store.GetDonationAsync(donationId, cancellationToken);
        if (donor is null || donation is null || donation.DonorId != donor.Id)
        {
            // Not found and not-owned are the same answer so ownership cannot be probed.
            return Fail<DonationReceiptDto>(ServiceStatus.NotFound, "Donation not found.");
        }

        return await BuildReceiptAsync(donation, cancellationToken);
    }

    public async Task<ServiceResult<DonationReceiptDto>> GetGuestReceiptAsync(
        Guid donationId,
        string receiptToken,
        CancellationToken cancellationToken = default)
    {
        var donation = await store.GetDonationAsync(donationId, cancellationToken);
        if (donation?.GuestReceiptToken is null || string.IsNullOrWhiteSpace(receiptToken))
        {
            return Fail<DonationReceiptDto>(ServiceStatus.NotFound, "Receipt not found.");
        }

        var supplied = Encoding.UTF8.GetBytes(receiptToken.Trim());
        var expected = Encoding.UTF8.GetBytes(donation.GuestReceiptToken);
        if (!CryptographicOperations.FixedTimeEquals(supplied, expected))
        {
            return Fail<DonationReceiptDto>(ServiceStatus.NotFound, "Receipt not found.");
        }

        return await BuildReceiptAsync(donation, cancellationToken);
    }

    private async Task<ServiceResult<DonationReceiptDto>> BuildReceiptAsync(
        Donation donation,
        CancellationToken cancellationToken)
    {
        if (donation.Status is not (DonationStatus.Succeeded or DonationStatus.Refunded))
        {
            return Fail<DonationReceiptDto>(ServiceStatus.Conflict, "A receipt is available only after a successful payment.");
        }

        var category = await store.GetCategoryAsync(donation.CategoryId, cancellationToken);
        var purpose = donation.CategoryId is null
            ? DonationCategoryNames.General
            : category?.Name ?? string.Empty;

        return ServiceResult<DonationReceiptDto>.Ok(new DonationReceiptDto(
            donation.Id,
            $"SN-{donation.CreatedAt:yyyy}-{donation.Id:N}".ToUpperInvariant(),
            donation.DonorId is null ? "Guest donor" : "Donor",
            purpose,
            donation.Amount,
            donation.FeeAmount,
            donation.Currency,
            donation.Status.ToString(),
            donation.CreatedAt,
            donation.ConfirmedAt,
            "SANAD — Smart Aid & Charity Management Platform"));
    }

    public async Task<IReadOnlyList<DonationDto>> ListMineAsync(string userId, CancellationToken cancellationToken = default)
    {
        var donor = await store.GetDonorByUserIdAsync(userId, cancellationToken);
        if (donor is null)
        {
            return [];
        }

        var donations = await store.ListDonationsByDonorAsync(donor.Id, cancellationToken);
        return await MapAsync(donations, cancellationToken);
    }

    public async Task<IReadOnlyList<DonationDto>> ListAllAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(page, 1);
        var safeSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var donations = await store.ListDonationsAsync((safePage - 1) * safeSize, safeSize, cancellationToken);
        return await MapAsync(donations, cancellationToken);
    }

    public async Task<ServiceResult<DonationDto>> RefundAsync(Guid donationId, CancellationToken cancellationToken = default)
    {
        var donation = await store.GetDonationAsync(donationId, cancellationToken);
        if (donation is null)
        {
            return Fail<DonationDto>(ServiceStatus.NotFound, "Donation not found.");
        }

        if (donation.Status != DonationStatus.Succeeded)
        {
            return Fail<DonationDto>(ServiceStatus.Conflict, "Only a succeeded donation can be refunded.");
        }

        var transaction = await store.GetTransactionByDonationIdAsync(donation.Id, cancellationToken);
        if (transaction is null)
        {
            return Fail<DonationDto>(ServiceStatus.Conflict, "The donation has no payment transaction to refund.");
        }

        try
        {
            donation.MarkRefundPending();
            await store.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrentOperationException)
        {
            return Fail<DonationDto>(ServiceStatus.Conflict, "Another refund is already in progress for this donation.");
        }

        try
        {
            var gateway = ResolveGatewayByName(transaction.Gateway);
            await gateway.RefundAsync(
                transaction.GatewayRef,
                transaction.GatewayTransactionId,
                donation.Amount,
                donation.Currency,
                cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            donation.MarkRefundReview();
            await store.SaveChangesAsync(cancellationToken);
            return Fail<DonationDto>(
                ServiceStatus.Unavailable,
                "The refund outcome is uncertain and requires manual resolution. The gateway will not be retried automatically.");
        }

        // The refunded status, its ledger entry, and the release of the refunded donation's
        // outstanding allocations commit together so available funds can never disagree with
        // the donation state.
        try
        {
            await store.InSerializableTransactionAsync(async () =>
            {
            donation.MarkRefunded();
            store.AddLedgerEntry(LedgerEntry.Create(
                LedgerEntryType.Refund,
                donation.Amount,
                donation.Id,
                null,
                null,
                time.GetUtcNow().UtcDateTime));
            await store.SaveChangesAsync(cancellationToken);

            if (releases is not null)
            {
                await releases.ReleaseDonationAsync(donation.Id, cancellationToken);
            }

            return true;
            }, cancellationToken);
        }
        catch (ConcurrentOperationException)
        {
            return Fail<DonationDto>(ServiceStatus.Conflict, "Another request changed this donation. Reload it and try again.");
        }

        var category = await store.GetCategoryAsync(donation.CategoryId, cancellationToken);
        return ServiceResult<DonationDto>.Ok(ToDto(donation, category?.Name ?? string.Empty));
    }

    public async Task<ServiceResult<DonationDto>> ResolveRefundAsync(
        Guid donationId,
        string actorId,
        ResolveDonationRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(actorId))
        {
            return Fail<DonationDto>(ServiceStatus.Forbidden, "A user is required to resolve a refund.");
        }

        if (request.ConfirmedRefunded is null || string.IsNullOrWhiteSpace(request.Reason))
        {
            return Fail<DonationDto>(ServiceStatus.Invalid, "A refund outcome and reason are required.");
        }

        var donation = await store.GetDonationAsync(donationId, cancellationToken);
        if (donation is null)
        {
            return Fail<DonationDto>(ServiceStatus.NotFound, "Donation not found.");
        }

        if (donation.Status is not (DonationStatus.RefundPending or DonationStatus.RefundReview))
        {
            return Fail<DonationDto>(ServiceStatus.Conflict, "Only a refund pending manual review can be resolved.");
        }

        try
        {
            await store.InSerializableTransactionAsync(async () =>
            {
            if (request.ConfirmedRefunded.Value)
            {
                if (!await store.HasRefundLedgerEntryAsync(donation.Id, cancellationToken))
                {
                    store.AddLedgerEntry(LedgerEntry.Create(
                        LedgerEntryType.Refund,
                        donation.Amount,
                        donation.Id,
                        null,
                        null,
                        time.GetUtcNow().UtcDateTime));
                }

                donation.MarkRefunded();
            }
            else
            {
                donation.MarkRefundNotProcessed();
            }

            store.AddRefundResolution(new DonationRefundResolution
            {
                Id = Guid.NewGuid(),
                DonationId = donation.Id,
                ActorId = actorId,
                ConfirmedRefunded = request.ConfirmedRefunded.Value,
                Reason = request.Reason.Trim(),
                ResolvedAt = time.GetUtcNow().UtcDateTime
            });

            await store.SaveChangesAsync(cancellationToken);

            if (request.ConfirmedRefunded.Value && releases is not null)
            {
                await releases.ReleaseDonationAsync(donation.Id, cancellationToken);
            }

            return true;
            }, cancellationToken);
        }
        catch (ConcurrentOperationException)
        {
            return Fail<DonationDto>(ServiceStatus.Conflict, "Another request changed this donation. Reload it and try again.");
        }

        var category = await store.GetCategoryAsync(donation.CategoryId, cancellationToken);
        return ServiceResult<DonationDto>.Ok(ToDto(donation, category?.Name ?? string.Empty));
    }

    private async Task<IReadOnlyList<DonationDto>> MapAsync(IReadOnlyList<Donation> donations, CancellationToken cancellationToken)
    {
        var categories = await store.ListCategoriesAsync(cancellationToken);
        var names = categories.ToDictionary(category => category.Id, category => category.Name);
        return donations
            .Select(donation => ToDto(
                donation,
                donation.CategoryId is Guid categoryId && names.TryGetValue(categoryId, out var name)
                    ? name
                    : DonationCategoryNames.General))
            .ToList();
    }

    private static DonationDto ToDto(Donation donation, string categoryName) => new(
        donation.Id,
        donation.DonorId,
        donation.CategoryId,
        categoryName,
        donation.Amount,
        donation.FeeAmount,
        donation.Currency,
        donation.Status.ToString(),
        donation.CreatedAt,
        donation.ConfirmedAt);

    private IPaymentGateway ResolveGateway(string paymentMethod)
    {
        IPaymentGateway? gateway = paymentMethod == "paymob"
            ? gateways.FirstOrDefault(g => g.Name.Equals("Paymob", StringComparison.OrdinalIgnoreCase))
            : gateways.FirstOrDefault(g => g.Name.Contains("Fake", StringComparison.OrdinalIgnoreCase));

        if (gateway is null)
        {
            throw new PaymentGatewayException("The payment gateway is unavailable.");
        }

        return gateway;
    }

    private IPaymentGateway ResolveGatewayByName(string gatewayName)
    {
        var gateway = gateways.FirstOrDefault(g => g.Name.Equals(gatewayName, StringComparison.OrdinalIgnoreCase));
        if (gateway is null)
        {
            throw new PaymentGatewayException("The payment gateway is unavailable.");
        }

        return gateway;
    }

    private static string? NormalizePaymentMethod(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "card";
        }

        var normalized = value.Trim().ToLowerInvariant();
        return normalized is "card" or "paymob" ? normalized : null;
    }

    private static ServiceResult<T> Fail<T>(ServiceStatus status, string error) => ServiceResult<T>.Failure(status, error);
}
