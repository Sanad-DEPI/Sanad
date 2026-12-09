using SANAD.Application.Common;
using SANAD.Application.Features.Cases;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;

namespace SANAD.Application.Features.SpecificNeeds;

public interface ISpecificNeedService
{
    Task<ApiResponse<SpecificNeedDto>> CreateAsync(Guid caseId, string userId, IReadOnlyCollection<string> roles,
        CreateSpecificNeedRequest request, CancellationToken cancellationToken = default);

    Task<ApiResponse<IReadOnlyList<SpecificNeedDto>>> ListAsync(Guid caseId, string userId, IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The approved review view for the Document Reviewer: no price, funded amount or funding
    /// status. The exact remaining field set is UNRESOLVED — REQUIRES DECISION.
    /// </summary>
    Task<ApiResponse<IReadOnlyList<ReviewerSpecificNeedDto>>> ListForReviewAsync(
        Guid caseId, string userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default);

    Task<ApiResponse<ReviewerSpecificNeedDto>> RecordPartialAssistanceAsync(Guid needId, string userId, IReadOnlyCollection<string> roles,
        PartialAssistanceRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Specific needs (requirements FR-NEED-1..2, FR-DOC-10; provisional decisions 11 and 12).
/// Case access always goes through Module 1's ICaseService.
/// FundedAmount is updated later by Module 4, not here.
/// </summary>
public sealed class SpecificNeedService(
    ICaseService cases,
    ISpecificNeedRepository needs,
    TimeProvider timeProvider) : ISpecificNeedService
{
    public async Task<ApiResponse<SpecificNeedDto>> CreateAsync(
        Guid caseId, string userId, IReadOnlyCollection<string> roles,
        CreateSpecificNeedRequest request, CancellationToken cancellationToken = default)
    {
        if (!roles.Contains(AppRoles.FieldOfficer))
        {
            return ApiResponse<SpecificNeedDto>.Fail("Only the field officer can create specific needs.");
        }

        if (string.IsNullOrWhiteSpace(request.Description) || string.IsNullOrWhiteSpace(request.Category))
        {
            return ApiResponse<SpecificNeedDto>.Fail("Description and category are required.");
        }

        if (request.EstimatedPrice <= 0m)
        {
            return ApiResponse<SpecificNeedDto>.Fail("The estimated price must be greater than zero.");
        }

        var access = await cases.GetCaseByIdAsync(caseId, userId, roles, cancellationToken);
        if (!access.Succeeded || access.Data is null)
        {
            return ApiResponse<SpecificNeedDto>.Fail(access.Message ?? "Case not found.");
        }

        if (access.Data.Status != CaseStatus.PendingReview)
        {
            return ApiResponse<SpecificNeedDto>.Fail("Needs can be added only while the case is PendingReview.");
        }

        var need = new SpecificNeed
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            ValuedById = userId,
            Description = request.Description.Trim(),
            Category = request.Category.Trim(),
            EstimatedPrice = decimal.Round(request.EstimatedPrice, 2, MidpointRounding.AwayFromZero),
            FundedAmount = 0m,
            Status = NeedStatus.Open,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        await needs.AddAsync(need, cancellationToken);
        return ApiResponse<SpecificNeedDto>.Ok(ToDto(need));
    }

    public async Task<ApiResponse<IReadOnlyList<SpecificNeedDto>>> ListAsync(
        Guid caseId, string userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        // The Document Reviewer must not receive needs-assessment or financial data (FR-ROLE-8),
        // so this full view is limited to the Field Officer. The reviewer uses ListForReviewAsync.
        if (!roles.Contains(AppRoles.FieldOfficer))
        {
            return ApiResponse<IReadOnlyList<SpecificNeedDto>>.Fail("Only the field officer can view needs.");
        }

        var access = await cases.GetCaseByIdAsync(caseId, userId, roles, cancellationToken);
        if (!access.Succeeded)
        {
            return ApiResponse<IReadOnlyList<SpecificNeedDto>>.Fail(access.Message ?? "Not authorized.");
        }

        var list = await needs.ListByCaseAsync(caseId, cancellationToken);
        return ApiResponse<IReadOnlyList<SpecificNeedDto>>.Ok(list.Select(ToDto).ToList());
    }

    public async Task<ApiResponse<IReadOnlyList<ReviewerSpecificNeedDto>>> ListForReviewAsync(
        Guid caseId, string userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        if (!roles.Contains(AppRoles.DocumentReviewer))
        {
            return ApiResponse<IReadOnlyList<ReviewerSpecificNeedDto>>.Fail("Only the document reviewer can use the review view.");
        }

        var access = await cases.GetCaseByIdAsync(caseId, userId, roles, cancellationToken);
        if (!access.Succeeded)
        {
            return ApiResponse<IReadOnlyList<ReviewerSpecificNeedDto>>.Fail(access.Message ?? "Not authorized.");
        }

        var list = await needs.ListByCaseAsync(caseId, cancellationToken);
        return ApiResponse<IReadOnlyList<ReviewerSpecificNeedDto>>.Ok(list.Select(ToReviewDto).ToList());
    }

    public async Task<ApiResponse<ReviewerSpecificNeedDto>> RecordPartialAssistanceAsync(
        Guid needId, string userId, IReadOnlyCollection<string> roles,
        PartialAssistanceRequest request, CancellationToken cancellationToken = default)
    {
        if (!roles.Contains(AppRoles.DocumentReviewer))
        {
            return ApiResponse<ReviewerSpecificNeedDto>.Fail("Only the document reviewer can record partial assistance.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return ApiResponse<ReviewerSpecificNeedDto>.Fail("A reason is required.");
        }

        var need = await needs.GetByIdAsync(needId, cancellationToken);
        if (need is null)
        {
            return ApiResponse<ReviewerSpecificNeedDto>.Fail("Need not found.");
        }

        var access = await cases.GetCaseByIdAsync(need.CaseId, userId, roles, cancellationToken);
        if (!access.Succeeded || access.Data is null)
        {
            return ApiResponse<ReviewerSpecificNeedDto>.Fail(access.Message ?? "Not authorized.");
        }

        if (access.Data.Status != CaseStatus.PendingReview)
        {
            return ApiResponse<ReviewerSpecificNeedDto>.Fail("Partial assistance can be recorded only while the case is PendingReview.");
        }

        need.PartialAssistanceSuitable = request.Suitable;
        need.PartialAssistanceReason = request.Reason.Trim();

        await needs.UpdateAsync(need, cancellationToken);
        return ApiResponse<ReviewerSpecificNeedDto>.Ok(ToReviewDto(need));
    }

    private static ReviewerSpecificNeedDto ToReviewDto(SpecificNeed n) =>
        new(n.Id, n.CaseId, n.Description, n.Category, n.PartialAssistanceSuitable,
            n.PartialAssistanceReason, n.CreatedAt);

    private static SpecificNeedDto ToDto(SpecificNeed n) =>
        new(n.Id, n.CaseId, n.Description, n.Category, n.EstimatedPrice, n.FundedAmount, n.Status,
            n.PartialAssistanceSuitable, n.PartialAssistanceReason, n.CreatedAt);
}