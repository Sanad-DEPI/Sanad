namespace SANAD.Application.Features.Donations;

public sealed record DonationDto(
    Guid Id,
    Guid? DonorId,
    Guid? CategoryId,
    string CategoryName,
    decimal Amount,
    decimal FeeAmount,
    string Currency,
    string Status,
    DateTime CreatedAt,
    DateTime? ConfirmedAt);
