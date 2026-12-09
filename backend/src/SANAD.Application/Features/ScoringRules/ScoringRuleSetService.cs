using SANAD.Domain.Constants;
using SANAD.Domain.Entities;

namespace SANAD.Application.Features.ScoringRules;

/// <summary>
/// Saves scoring rule sets as new versions (requirements FR-SC-7 and FR-SC-8) under the approved
/// governance workflow: Manager draft -> Auditor review -> Manager approval -> Manager activation.
/// Invalid input throws ArgumentException, which the API maps to HTTP 400.
/// </summary>
public sealed class ScoringRuleSetService(
    IScoringRuleSetRepository repository,
    TimeProvider timeProvider) : IScoringRuleSetService
{
    public async Task<ScoringRuleSetDto> CreateAsync(
        CreateScoringRuleSetRequest request,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorUserId);

        var ruleSet = new ScoringRuleSet
        {
            Id = Guid.NewGuid(),
            IsActive = false,
            CreatedById = actorUserId,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        Apply(request, ruleSet);
        Validate(ruleSet);
        await repository.AddDraftAsync(ruleSet, cancellationToken);

        return ToDto(ruleSet);
    }

    public async Task<ScoringRuleSetDto?> UpdateDraftAsync(
        Guid id,
        UpdateScoringRuleSetRequest request,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorUserId);

        var ruleSet = await repository.GetByIdAsync(id, cancellationToken);
        if (ruleSet is null)
        {
            return null;
        }

        EnsureEditable(ruleSet);

        Apply(request, ruleSet);
        // A changed configuration invalidates any earlier review and approval.
        ruleSet.ResetReviewAndApproval();
        Validate(ruleSet);
        await repository.SaveChangesAsync(cancellationToken);

        return ToDto(ruleSet);
    }

    public async Task<ScoringRuleSetDto?> ReviewAsync(
        Guid id,
        ReviewScoringRuleSetRequest request,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorUserId);

        if (!ScoringReviewOutcome.All.Contains(request.Outcome, StringComparer.Ordinal))
        {
            throw new ArgumentException("The review outcome must be Approved or Rejected.", nameof(request));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(request.Comments);

        var ruleSet = await repository.GetByIdAsync(id, cancellationToken);
        if (ruleSet is null)
        {
            return null;
        }

        if (ruleSet.ApprovedAt is not null)
        {
            throw new ArgumentException("An approved scoring rule set can no longer be reviewed.");
        }

        if (ruleSet.ActivatedAt is not null || ruleSet.IsActive)
        {
            throw new ArgumentException("An active scoring rule set can no longer be reviewed.");
        }

        ruleSet.ReviewedById = actorUserId;
        ruleSet.ReviewedAt = timeProvider.GetUtcNow().UtcDateTime;
        ruleSet.ReviewOutcome = request.Outcome;
        ruleSet.ReviewComments = request.Comments.Trim();
        await repository.SaveChangesAsync(cancellationToken);

        return ToDto(ruleSet);
    }

    public async Task<ScoringRuleSetDto?> ApproveAsync(
        Guid id,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorUserId);

        var ruleSet = await repository.GetByIdAsync(id, cancellationToken);
        if (ruleSet is null)
        {
            return null;
        }

        if (ruleSet.ApprovedAt is not null)
        {
            throw new ArgumentException("This scoring rule set has already been approved.");
        }

        if (ruleSet.ActivatedAt is not null || ruleSet.IsActive)
        {
            throw new ArgumentException("An active scoring rule set can no longer be approved.");
        }

        if (!ruleSet.HasApprovedAuditorReview())
        {
            throw new ArgumentException("The Auditor must review and accept the rule set before the Manager can approve it.");
        }

        ruleSet.ApprovedById = actorUserId;
        ruleSet.ApprovedAt = timeProvider.GetUtcNow().UtcDateTime;
        await repository.SaveChangesAsync(cancellationToken);

        return ToDto(ruleSet);
    }

    public async Task<ScoringRuleSetDto?> ActivateAsync(
        Guid id,
        string actorUserId,
        bool confirmed,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorUserId);

        if (!confirmed)
        {
            throw new ArgumentException("Explicit confirmation is required to activate a scoring rule set.");
        }

        var ruleSet = await repository.GetByIdAsync(id, cancellationToken);
        if (ruleSet is null)
        {
            return null;
        }

        if (ruleSet.ActivatedAt is not null || ruleSet.IsActive)
        {
            throw new ArgumentException("An activated scoring rule set cannot be activated again.");
        }

        if (!ruleSet.HasApprovedAuditorReview())
        {
            throw new ArgumentException("A scoring rule set must be reviewed and accepted by the Auditor before activation.");
        }

        if (ruleSet.ApprovedAt is null)
        {
            throw new ArgumentException("A scoring rule set must be approved before activation.");
        }

        ruleSet.ActivatedById = actorUserId;
        ruleSet.ActivatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await repository.ActivateAsync(ruleSet, cancellationToken);

        return ToDto(ruleSet);
    }

    public async Task<ScoringRuleSetDto?> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var active = await repository.GetActiveAsync(cancellationToken);
        return active is null ? null : ToDto(active);
    }

    public async Task<IReadOnlyList<ScoringRuleSetDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var all = await repository.ListAsync(cancellationToken);
        return all.Select(ToDto).ToList();
    }

    private static void Apply(CreateScoringRuleSetRequest request, ScoringRuleSet ruleSet)
    {
        ruleSet.WeightFinancial = request.WeightFinancial;
        ruleSet.WeightSocial = request.WeightSocial;
        ruleSet.WeightHealth = request.WeightHealth;
        ruleSet.WeightEducation = request.WeightEducation;
        ruleSet.PovertyThreshold = request.PovertyThreshold;
        ruleSet.WaitLambda = request.WaitLambda;
        ruleSet.WaitMaxDays = request.WaitMaxDays;
        ruleSet.BaseScoreThreshold = request.BaseScoreThreshold;
        ruleSet.PointTablesJson = request.PointTablesJson;
    }

    private static void EnsureEditable(ScoringRuleSet ruleSet)
    {
        if (ruleSet.IsActive || ruleSet.ActivatedAt is not null)
        {
            throw new ArgumentException("An active scoring rule set can no longer be edited.");
        }

        if (ruleSet.ApprovedAt is not null)
        {
            throw new ArgumentException("An approved scoring rule set can no longer be edited; save a new version.");
        }
    }

    private static void Validate(ScoringRuleSet ruleSet)
    {
        if (!ruleSet.HasValidWeights())
        {
            throw new ArgumentException("Each weight must be between 0 and 1, and the four weights must sum to 1.00.");
        }

        if (ruleSet.PovertyThreshold <= 0m)
        {
            throw new ArgumentException("The poverty threshold must be greater than zero.");
        }

        if (ruleSet.WaitLambda < 0m)
        {
            throw new ArgumentException("The waiting boost (lambda) cannot be negative.");
        }

        if (ruleSet.WaitMaxDays < 1)
        {
            throw new ArgumentException("The maximum waiting days must be at least 1.");
        }

        if (ruleSet.BaseScoreThreshold is < 0m or > 100m)
        {
            throw new ArgumentException("The BaseScore threshold must be between 0 and 100.");
        }

        ScoringPointTables.Parse(ruleSet.PointTablesJson).Validate();
    }

    private static ScoringRuleSetDto ToDto(ScoringRuleSet ruleSet) =>
        new(
            ruleSet.Id,
            ruleSet.Version,
            ruleSet.WeightFinancial,
            ruleSet.WeightSocial,
            ruleSet.WeightHealth,
            ruleSet.WeightEducation,
            ruleSet.PovertyThreshold,
            ruleSet.WaitLambda,
            ruleSet.WaitMaxDays,
            ruleSet.BaseScoreThreshold,
            ruleSet.PointTablesJson,
            ruleSet.IsActive,
            ruleSet.ReviewedById,
            ruleSet.ReviewedAt,
            ruleSet.ReviewOutcome,
            ruleSet.ReviewComments,
            ruleSet.ApprovedById,
            ruleSet.ApprovedAt,
            ruleSet.ActivatedById,
            ruleSet.ActivatedAt,
            ruleSet.CreatedById,
            ruleSet.CreatedAt);
}
