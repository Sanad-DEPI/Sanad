using SANAD.Application.Common;

namespace SANAD.Application.Features.Allocations;

public interface IAllocationService
{
    /// <summary>
    /// Allocates available confirmed donations to eligible verified cases by descending priority.
    /// It never authorizes or executes a payout (FR-ALL-7).
    /// </summary>
    Task<ApiResponse<AllocationRunResultDto>> RunAsync(CancellationToken cancellationToken = default);

    Task<ApiResponse<IReadOnlyList<AllocationDto>>> GetAsync(
        Guid? caseId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<NeedPurchaseDto>> RequestNeedPurchaseAsync(
        Guid needId,
        string actorId,
        IReadOnlyCollection<string> roles,
        CreateNeedPurchaseRequest request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<NeedPurchaseDto>> CompleteNeedPurchaseAsync(
        Guid purchaseId,
        string actorId,
        IReadOnlyCollection<string> roles,
        string reference,
        CancellationToken cancellationToken = default);
}
