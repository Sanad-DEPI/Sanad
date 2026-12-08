using SANAD.Domain.Enums;

namespace SANAD.Domain.Models;

public sealed class Donation
{
    private Donation()
    {
    }

    public Guid Id { get; private set; }
    public Guid? DonorId { get; private set; }
    public Guid? CategoryId { get; private set; }
    public string? GuestReceiptEmail { get; private set; }
    public string? GuestReceiptToken { get; private set; }
    public decimal Amount { get; private set; }
    public decimal FeeAmount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public DonationStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ConfirmedAt { get; private set; }

    public static Donation Create(
        Guid donorId,
        Guid categoryId,
        decimal amount,
        decimal feeAmount,
        string currency,
        DateTime createdAt)
    {
        if (donorId == Guid.Empty)
        {
            throw new ArgumentException("Donor id is required.", nameof(donorId));
        }

        if (categoryId == Guid.Empty)
        {
            throw new ArgumentException("Category id is required.", nameof(categoryId));
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");
        }

        if (feeAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(feeAmount), "Fee amount cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentException("Currency is required.", nameof(currency));
        }

        return new Donation
        {
            Id = Guid.NewGuid(),
            DonorId = donorId,
            CategoryId = categoryId,
            Amount = amount,
            FeeAmount = feeAmount,
            Currency = currency.Trim(),
            Status = DonationStatus.Pending,
            CreatedAt = createdAt
        };
    }

    /// <summary>
    /// Creates a guest donation (FR-ROLE-13): no Donor account and no donation category.
    /// The receipt email and its one-time access token are the only guest identifiers kept.
    /// </summary>
    public static Donation CreateGuest(
        string guestReceiptEmail,
        string guestReceiptToken,
        decimal amount,
        decimal feeAmount,
        string currency,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(guestReceiptEmail))
        {
            throw new ArgumentException("A guest receipt email is required.", nameof(guestReceiptEmail));
        }

        if (string.IsNullOrWhiteSpace(guestReceiptToken))
        {
            throw new ArgumentException("A guest receipt token is required.", nameof(guestReceiptToken));
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");
        }

        if (feeAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(feeAmount), "Fee amount cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentException("Currency is required.", nameof(currency));
        }

        return new Donation
        {
            Id = Guid.NewGuid(),
            DonorId = null,
            CategoryId = null,
            GuestReceiptEmail = guestReceiptEmail.Trim(),
            GuestReceiptToken = guestReceiptToken.Trim(),
            Amount = amount,
            FeeAmount = feeAmount,
            Currency = currency.Trim(),
            Status = DonationStatus.Pending,
            CreatedAt = createdAt
        };
    }

    public void MarkSucceeded(DateTime confirmedAt)
    {
        if (Status is not (DonationStatus.Pending or DonationStatus.Failed))
        {
            throw new InvalidOperationException($"Donation status {Status} does not allow this transition.");
        }

        Status = DonationStatus.Succeeded;
        ConfirmedAt = confirmedAt;
    }

    public void MarkFailed()
    {
        EnsureStatus(DonationStatus.Pending);

        Status = DonationStatus.Failed;
    }

    public void MarkRefunded()
    {
        if (Status is not (DonationStatus.Succeeded or DonationStatus.RefundPending or DonationStatus.RefundReview))
        {
            throw new InvalidOperationException($"Donation status {Status} does not allow this transition.");
        }

        Status = DonationStatus.Refunded;
    }

    public void MarkRefundPending()
    {
        EnsureStatus(DonationStatus.Succeeded);
        Status = DonationStatus.RefundPending;
    }

    public void MarkRefundReview()
    {
        if (Status is not (DonationStatus.RefundPending or DonationStatus.Succeeded))
        {
            throw new InvalidOperationException($"Donation status {Status} does not allow this transition.");
        }

        Status = DonationStatus.RefundReview;
    }

    public void MarkRefundNotProcessed()
    {
        if (Status is not (DonationStatus.RefundPending or DonationStatus.RefundReview))
        {
            throw new InvalidOperationException($"Donation status {Status} does not allow this transition.");
        }

        Status = DonationStatus.Succeeded;
    }

    private void EnsureStatus(DonationStatus expected)
    {
        if (Status != expected)
        {
            throw new InvalidOperationException($"Donation status {Status} does not allow this transition.");
        }
    }
}
