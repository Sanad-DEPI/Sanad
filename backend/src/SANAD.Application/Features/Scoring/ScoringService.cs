using System.Text.Json;
using SANAD.Application.Features.Cases;
using SANAD.Application.Features.ScoringRules;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Scoring;

namespace SANAD.Application.Features.Scoring;

/// <summary>
/// Scores a Verified case (requirements section 5.4 and the approved scoring decisions).
/// Full precision during the calculation, rounding once at the end (decision 2).
/// </summary>
public sealed class ScoringService(
    ICaseRepository cases,
    IScoringRuleSetRepository ruleSets,
    IScoreResultRepository results,
    TimeProvider timeProvider) : IScoringService
{
    private const int RefreshPageSize = 100;

    public async Task<ScoreResultDto?> CalculateAsync(Guid caseId, CancellationToken cancellationToken = default)
    {
        return await CalculateCoreAsync(caseId, null, null, false, cancellationToken);
    }

    public async Task<ScoreResultDto?> RecalculateAsync(
        Guid caseId,
        string actorUserId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (reason.Trim().Length > 1000)
        {
            throw new ArgumentException("The recalculation reason cannot exceed 1000 characters.", nameof(reason));
        }

        return await CalculateCoreAsync(caseId, actorUserId, reason.Trim(), true, cancellationToken);
    }

    public async Task RefreshDailyAsync(CancellationToken cancellationToken = default)
    {
        var page = 1;
        while (true)
        {
            var verifiedCases = await cases.GetByStatusesAsync(
                [CaseStatus.Verified],
                page,
                RefreshPageSize,
                includeDetails: false,
                cancellationToken);

            foreach (var caseEntity in verifiedCases)
            {
                await CalculateAsync(caseEntity.Id, cancellationToken);
            }

            if (verifiedCases.Count < RefreshPageSize)
            {
                return;
            }

            page++;
        }
    }

    private async Task<ScoreResultDto?> CalculateCoreAsync(
        Guid caseId,
        string? actorUserId,
        string? reason,
        bool forceHistory,
        CancellationToken cancellationToken)
    {
        var caseEntity = await cases.GetByIdAsync(caseId, includeDetails: true, cancellationToken);
        if (caseEntity is null)
        {
            return null;
        }

        if (caseEntity.Status != CaseStatus.Verified)
        {
            throw new ArgumentException("Only a Verified case can be scored.");
        }

        var ruleSet = await ruleSets.GetActiveAsync(cancellationToken)
            ?? throw new ArgumentException("There is no active scoring rule set.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        ValidateRuleSet(ruleSet);
        var pointTables = ScoringPointTables.Parse(ruleSet.PointTablesJson);
        pointTables.Validate();

        var waitDays = caseEntity.SubmittedAt is null
            ? (int?)null
            : Math.Max(0, (now.Date - caseEntity.SubmittedAt.Value.Date).Days - caseEntity.PausedDays);

        var common = new ScoreResult
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            RuleSetId = ruleSet.Id,
            SubmissionCycleId = caseEntity.CurrentSubmissionCycleId,
            EligibilityThreshold = ruleSet.BaseScoreThreshold,
            CalculationSource = forceHistory
                ? ScoreCalculationSource.Manual
                : ScoreCalculationSource.Automatic,
            CalculatedById = actorUserId,
            RecalculationReason = reason,
            InputsJson = BuildInputsJson(caseEntity, waitDays),
            CalculatedAt = now
        };

        if (caseEntity.Survey is null ||
            caseEntity.SubmittedAt is null ||
            caseEntity.CurrentSubmissionCycleId is null ||
            waitDays is null)
        {
            common.EligibilityRecommendation = EligibilityRecommendation.RequiresReview;
            return await SaveResultAsync(common, forceHistory, cancellationToken);
        }

        var survey = caseEntity.Survey;
        if (survey.MonthlyIncome < 0m ||
            survey.MonthlyRent < 0m ||
            survey.FamilySize < 1 ||
            survey.ChildrenUnder6 < 0 ||
            survey.ChronicIllnessCount < 0 ||
            survey.MonthlyMedicalSpend < 0m ||
            survey.SchoolAgeChildren < 0 ||
            survey.ChildrenInSchool < 0 ||
            survey.ChildrenInSchool > survey.SchoolAgeChildren)
        {
            common.EligibilityRecommendation = EligibilityRecommendation.RequiresReview;
            return await SaveResultAsync(common, forceHistory, cancellationToken);
        }

        decimal financial;
        decimal social;
        decimal health;
        decimal education;
        decimal baseScore;
        decimal waitFactor;
        decimal priority;
        try
        {
            financial = FinancialScoreCalculator.Calculate(
                survey.MonthlyIncome,
                survey.MonthlyRent,
                survey.FamilySize,
                survey.HousingType,
                ruleSet.PovertyThreshold,
                pointTables.Financial);

            social = SocialScoreCalculator.Calculate(
                survey.ProviderStatus,
                survey.FamilySize,
                survey.ChildrenUnder6,
                pointTables.Social);

            health = HealthScoreCalculator.Calculate(
                survey.ChronicIllnessCount,
                survey.DisabilitySeverity,
                survey.MonthlyMedicalSpend,
                survey.MonthlyIncome,
                pointTables.Health);

            education = EducationScoreCalculator.Calculate(
                survey.SchoolAgeChildren,
                survey.ChildrenInSchool,
                survey.HomeCondition,
                pointTables.Education);

            baseScore = BaseScoreCalculator.Calculate(financial, social, health, education, ruleSet);
            waitFactor = PriorityCalculator.CalculateWaitFactor(waitDays.Value, ruleSet.WaitLambda, ruleSet.WaitMaxDays);
            priority = PriorityCalculator.CalculatePriorityScore(baseScore, waitFactor);
        }
        catch (ArgumentException)
        {
            common.EligibilityRecommendation = EligibilityRecommendation.RequiresReview;
            return await SaveResultAsync(common, forceHistory, cancellationToken);
        }

        common.FinancialScore = ScoreRounding.RoundScore(financial);
        common.SocialScore = ScoreRounding.RoundScore(social);
        common.HealthScore = ScoreRounding.RoundScore(health);
        common.EducationScore = ScoreRounding.RoundScore(education);
        common.BaseScore = ScoreRounding.RoundScore(baseScore);
        common.WaitDays = waitDays.Value;
        common.WaitFactor = ScoreRounding.RoundWaitFactor(waitFactor);
        common.PriorityScore = ScoreRounding.RoundScore(priority);
        common.PriorityBand = PriorityBandCalculator.FromScore(priority);
        common.EligibilityRecommendation = baseScore >= ruleSet.BaseScoreThreshold
            ? EligibilityRecommendation.RecommendedEligible
            : EligibilityRecommendation.RecommendedNotEligible;

        return await SaveResultAsync(common, forceHistory, cancellationToken);
    }

    public async Task<ScoreResultDto?> GetLatestAsync(Guid caseId, CancellationToken cancellationToken = default)
    {
        var latest = await results.GetLatestByCaseAsync(caseId, cancellationToken);
        return latest is null ? null : ToDto(latest);
    }

    private async Task<ScoreResultDto> SaveResultAsync(
        ScoreResult result,
        bool forceHistory,
        CancellationToken cancellationToken)
    {
        var latest = await results.GetLatestByCaseAsync(result.CaseId, cancellationToken);
        if (!forceHistory && latest is not null && IsSameOutcome(latest, result))
        {
            return ToDto(latest);
        }

        await results.AddAsync(result, cancellationToken);
        return ToDto(result);
    }

    private static void ValidateRuleSet(ScoringRuleSet ruleSet)
    {
        if (!ruleSet.HasValidWeights() ||
            ruleSet.PovertyThreshold <= 0m ||
            ruleSet.WaitLambda < 0m ||
            ruleSet.WaitMaxDays < 1 ||
            ruleSet.BaseScoreThreshold is < 0m or > 100m)
        {
            throw new ArgumentException("The active scoring rule set is invalid.");
        }
    }

    private static bool IsSameOutcome(ScoreResult left, ScoreResult right) =>
        left.RuleSetId == right.RuleSetId
        && left.SubmissionCycleId == right.SubmissionCycleId
        && left.FinancialScore == right.FinancialScore
        && left.SocialScore == right.SocialScore
        && left.HealthScore == right.HealthScore
        && left.EducationScore == right.EducationScore
        && left.BaseScore == right.BaseScore
        && left.WaitFactor == right.WaitFactor
        && left.PriorityScore == right.PriorityScore
        && left.PriorityBand == right.PriorityBand
        && left.EligibilityThreshold == right.EligibilityThreshold
        && left.EligibilityRecommendation == right.EligibilityRecommendation
        && left.InputsJson == right.InputsJson;

    private static string BuildInputsJson(Case caseEntity, int? waitDays) =>
        JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["MonthlyIncome"] = caseEntity.Survey?.MonthlyIncome,
            ["MonthlyRent"] = caseEntity.Survey?.MonthlyRent,
            ["FamilySize"] = caseEntity.Survey?.FamilySize,
            ["HousingType"] = caseEntity.Survey?.HousingType,
            ["ProviderStatus"] = caseEntity.Survey?.ProviderStatus,
            ["ChildrenUnder6"] = caseEntity.Survey?.ChildrenUnder6,
            ["ChronicIllnessCount"] = caseEntity.Survey?.ChronicIllnessCount,
            ["DisabilitySeverity"] = caseEntity.Survey?.DisabilitySeverity,
            ["MonthlyMedicalSpend"] = caseEntity.Survey?.MonthlyMedicalSpend,
            ["SchoolAgeChildren"] = caseEntity.Survey?.SchoolAgeChildren,
            ["ChildrenInSchool"] = caseEntity.Survey?.ChildrenInSchool,
            ["HomeCondition"] = caseEntity.Survey?.HomeCondition,
            ["SubmittedAt"] = caseEntity.SubmittedAt,
            ["SubmissionCycleId"] = caseEntity.CurrentSubmissionCycleId,
            ["PausedDays"] = caseEntity.PausedDays,
            ["WaitDays"] = waitDays
        });

    private static ScoreResultDto ToDto(ScoreResult result) =>
        new(
            result.Id,
            result.CaseId,
            result.RuleSetId,
            result.SubmissionCycleId,
            result.FinancialScore,
            result.SocialScore,
            result.HealthScore,
            result.EducationScore,
            result.BaseScore,
            result.WaitDays,
            result.WaitFactor,
            result.PriorityScore,
            result.PriorityBand,
            result.EligibilityThreshold,
            result.EligibilityRecommendation,
            result.CalculatedAt);
}