using System.ComponentModel.DataAnnotations;
using SANAD.Domain.Constants;

namespace SANAD.Application.Features.StaffAdministration;

public sealed class StaffAdministrationService(IStaffAccountStore store) : IStaffAdministrationService
{
    private static readonly EmailAddressAttribute EmailValidator = new();

    public Task<IReadOnlyList<StaffAccountDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        store.GetAllAsync(cancellationToken);

    public Task<StaffAdministrationResult<StaffAccountDto>> CreateAsync(
        CreateStaffAccountRequest request,
        CancellationToken cancellationToken = default,
        string? actorUserId = null)
    {
        if (request is null ||
            string.IsNullOrWhiteSpace(request.Email) ||
            request.Email.Length > 256 ||
            !EmailValidator.IsValid(request.Email.Trim()) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length is < 8 or > 128 ||
            !IsAllowedStaffRole(request.Role))
        {
            return Task.FromResult(
                StaffAdministrationResult<StaffAccountDto>.Invalid("Invalid staff account details."));
        }

        return store.CreateAsync(request, cancellationToken, actorUserId);
    }

    public Task<StaffAdministrationResult<StaffAccountDto>> ChangeRoleAsync(
        string userId,
        ChangeStaffRoleRequest request,
        CancellationToken cancellationToken = default,
        string? actorUserId = null)
    {
        if (string.IsNullOrWhiteSpace(userId) || request is null || !IsAllowedStaffRole(request.Role))
        {
            return Task.FromResult(
                StaffAdministrationResult<StaffAccountDto>.Invalid("Invalid staff role change."));
        }

        return store.ChangeRoleAsync(userId, request.Role, cancellationToken, actorUserId);
    }

    public Task<StaffAdministrationResult<StaffAccountDto>> SetActiveAsync(
        string userId,
        bool? isActive,
        CancellationToken cancellationToken = default,
        string? actorUserId = null)
    {
        if (string.IsNullOrWhiteSpace(userId) || isActive is null)
        {
            return Task.FromResult(
                StaffAdministrationResult<StaffAccountDto>.Invalid("User identifier and active state are required."));
        }

        return store.SetActiveAsync(userId, isActive.Value, cancellationToken, actorUserId);
    }

    private static bool IsAllowedStaffRole(string role) =>
        AppRoles.StaffAdministration.Contains(role, StringComparer.Ordinal);
}
