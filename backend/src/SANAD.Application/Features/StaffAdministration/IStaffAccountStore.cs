namespace SANAD.Application.Features.StaffAdministration;

public interface IStaffAccountStore
{
    Task<IReadOnlyList<StaffAccountDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<StaffAdministrationResult<StaffAccountDto>> CreateAsync(
        CreateStaffAccountRequest request,
        CancellationToken cancellationToken = default,
        string? actorUserId = null);

    Task<StaffAdministrationResult<StaffAccountDto>> ChangeRoleAsync(
        string userId,
        string role,
        CancellationToken cancellationToken = default,
        string? actorUserId = null);

    Task<StaffAdministrationResult<StaffAccountDto>> SetActiveAsync(
        string userId,
        bool isActive,
        CancellationToken cancellationToken = default,
        string? actorUserId = null);
}
