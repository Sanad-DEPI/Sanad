namespace SANAD.Application.Features.Donations;

public interface IDonationExpiryService
{
    Task<int> ExpirePendingAsync(CancellationToken cancellationToken = default);
}
