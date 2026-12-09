namespace SANAD.Application.Features.Donations;

public interface IDonationService
{
    Task<IReadOnlyList<DonationCategoryDto>> ListCategoriesAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<CreateDonationResponse>> CreateAsync(string userId, CreateDonationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Creates a general-fund donation for a guest with no account or category.</summary>
    Task<ServiceResult<GuestDonationResponse>> CreateGuestAsync(CreateGuestDonationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Returns the receipt of one donation owned by the signed-in donor.</summary>
    Task<ServiceResult<DonationReceiptDto>> GetReceiptAsync(Guid donationId, string userId, CancellationToken cancellationToken = default);

    /// <summary>Returns one guest receipt only when the receipt token matches.</summary>
    Task<ServiceResult<DonationReceiptDto>> GetGuestReceiptAsync(Guid donationId, string receiptToken, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DonationDto>> ListMineAsync(string userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DonationDto>> ListAllAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    Task<ServiceResult<DonationDto>> RefundAsync(Guid donationId, CancellationToken cancellationToken = default);

    Task<ServiceResult<DonationDto>> ResolveRefundAsync(
        Guid donationId,
        string actorId,
        ResolveDonationRefundRequest request,
        CancellationToken cancellationToken = default);
}
