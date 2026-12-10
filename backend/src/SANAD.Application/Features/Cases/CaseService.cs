using SANAD.Application.Common;
using SANAD.Application.Features.Allocations;
using SANAD.Application.Features.Documents;
using SANAD.Application.Features.Families;
using SANAD.Application.Features.Scoring;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Exceptions;

namespace SANAD.Application.Features.Cases;

public sealed class CaseService(
    ICaseRepository caseRepository,
    IFamilyRepository familyRepository,
    IDocumentReadinessService documentReadiness,
    IScoringService scoringService,
    IScoreResultRepository scoreResults,
    TimeProvider timeProvider,
    IAllocationReleaseService? releases = null) : ICaseService
{
    private static readonly HashSet<string> AllowedHousingTypes = new(HousingType.All, StringComparer.Ordinal);

    public async Task<ApiResponse<CaseDto>> CreateCaseAsync(string userId, CreateCaseRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return ApiResponse<CaseDto>.Fail("User identifier is required.");
        }

        if (request.Survey is null)
        {
            return ApiResponse<CaseDto>.Fail("Survey is required.");
        }

        var surveyError = ValidateSurvey(request.Survey);
        if (surveyError is not null)
        {
            return ApiResponse<CaseDto>.Fail(surveyError);
        }

        var family = await familyRepository.GetByBeneficiaryUserIdAsync(userId, includeMembers: false, cancellationToken);
        if (family is null)
        {
            return ApiResponse<CaseDto>.Fail("No family profile found for this account.");
        }

        if (family.IsDeleted)
        {
            return ApiResponse<CaseDto>.Fail("A deactivated family cannot submit a case.");
        }

        if (await caseRepository.HasOpenCaseForFamilyAsync(family.Id, cancellationToken))
        {
            return ApiResponse<CaseDto>.Fail("An active case already exists for this family. A new case can be submitted only after the previous case is closed.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var caseEntity = new Case
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            CreatedByUserId = userId,
            Status = CaseStatus.Draft,
            SubmittedAt = null,
            CurrentSubmissionCycleId = Guid.NewGuid(),
            VerifiedAt = null,
            PausedDays = 0,
            IsDeleted = false,
            Survey = MapSurvey(request.Survey)
        };

        var creationHistory = new CaseStatusHistory
        {
            Id = Guid.NewGuid(),
            CaseId = caseEntity.Id,
            FromStatus = CaseStatus.Draft,
            ToStatus = CaseStatus.Draft,
            ReviewerId = userId,
            Reason = "Case created.",
            ChangedAt = now
        };
        caseEntity.StatusHistory.Add(creationHistory);
        await caseRepository.AddStatusHistoryAsync(creationHistory, cancellationToken);

        await caseRepository.AddAsync(caseEntity, cancellationToken);
        try
        {
            await caseRepository.SaveChangesAsync(cancellationToken);
        }
        catch (ActiveCaseExistsException exception)
        {
            return ApiResponse<CaseDto>.Fail(exception.Message);
        }

        return ApiResponse<CaseDto>.Ok(MapCase(caseEntity, CaseView.Owner));
    }

    public async Task<ApiResponse<CaseDto>> GetCaseByIdAsync(Guid caseId, string userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        if (caseId == Guid.Empty)
        {
            return ApiResponse<CaseDto>.Fail("Case identifier is required.");
        }

        var caseEntity = await caseRepository.GetByIdAsync(caseId, includeDetails: true, cancellationToken);
        if (caseEntity is null)
        {
            return ApiResponse<CaseDto>.Fail("Case not found.");
        }

        if (roles.Contains(AppRoles.Manager))
        {
            return ApiResponse<CaseDto>.Ok(MapCase(caseEntity, CaseView.Manager));
        }

        if (roles.Contains(AppRoles.Beneficiary) && await IsBeneficiaryOwnerAsync(caseEntity, userId, cancellationToken))
        {
            return ApiResponse<CaseDto>.Ok(MapCase(caseEntity, CaseView.Owner));
        }

        if (roles.Contains(AppRoles.DocumentReviewer) &&
            (caseEntity.Status == CaseStatus.PendingReview || caseEntity.Status == CaseStatus.Verified))
        {
            return ApiResponse<CaseDto>.Ok(MapCase(caseEntity, CaseView.DocumentReviewer));
        }

        if (roles.Contains(AppRoles.FieldOfficer) && caseEntity.Status == CaseStatus.PendingReview)
        {
            return ApiResponse<CaseDto>.Ok(MapCase(caseEntity, CaseView.FieldOfficer));
        }

        return ApiResponse<CaseDto>.Fail("You are not authorized to view this case.");
    }

    public async Task<ApiResponse<IReadOnlyList<CaseDto>>> GetMyCasesAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return ApiResponse<IReadOnlyList<CaseDto>>.Fail("User identifier is required.");
        }

        var family = await familyRepository.GetByBeneficiaryUserIdAsync(userId, includeMembers: false, cancellationToken);
        if (family is null)
        {
            return ApiResponse<IReadOnlyList<CaseDto>>.Fail("No family profile found for this account.");
        }

        var cases = await caseRepository.GetByFamilyIdAsync(family.Id, includeDetails: true, cancellationToken);
        return ApiResponse<IReadOnlyList<CaseDto>>.Ok(cases.Select(item => MapCase(item, CaseView.Owner)).ToList());
    }

    public async Task<ApiResponse<IReadOnlyList<CaseDto>>> GetAllCasesAsync(string userId, IReadOnlyCollection<string> roles, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            page = 1;
        }

        if (pageSize < 1 || pageSize > 100)
        {
            pageSize = 20;
        }

        if (roles.Contains(AppRoles.Manager))
        {
            var cases = await caseRepository.GetAllAsync(page, pageSize, includeDetails: true, cancellationToken);
            return ApiResponse<IReadOnlyList<CaseDto>>.Ok(cases.Select(item => MapCase(item, CaseView.Manager)).ToList());
        }

        if (roles.Contains(AppRoles.DocumentReviewer))
        {
            var cases = await caseRepository.GetByStatusesAsync(
                [CaseStatus.PendingReview, CaseStatus.Verified],
                page,
                pageSize,
                includeDetails: true,
                cancellationToken);
            return ApiResponse<IReadOnlyList<CaseDto>>.Ok(cases.Select(item => MapCase(item, CaseView.DocumentReviewer)).ToList());
        }

        if (roles.Contains(AppRoles.FieldOfficer))
        {
            var cases = await caseRepository.GetByStatusesAsync(
                [CaseStatus.PendingReview],
                page,
                pageSize,
                includeDetails: true,
                cancellationToken);
            return ApiResponse<IReadOnlyList<CaseDto>>.Ok(cases.Select(item => MapCase(item, CaseView.FieldOfficer)).ToList());
        }

        return ApiResponse<IReadOnlyList<CaseDto>>.Fail("You are not authorized to view the case queue.");
    }

    public async Task<ApiResponse<CaseDto>> SubmitCaseAsync(Guid caseId, string userId, CancellationToken cancellationToken = default)
    {
        var caseEntity = await caseRepository.GetByIdAsync(caseId, includeDetails: true, cancellationToken);
        if (caseEntity is null)
        {
            return ApiResponse<CaseDto>.Fail("Case not found.");
        }

        if (!await IsBeneficiaryOwnerAsync(caseEntity, userId, cancellationToken))
        {
            return ApiResponse<CaseDto>.Fail("You are not authorized to submit this case.");
        }

        if (caseEntity.Status != CaseStatus.Draft)
        {
            return ApiResponse<CaseDto>.Fail("Only Draft cases can be submitted. Return a Rejected case to Draft first.");
        }

        if (caseEntity.Survey is null)
        {
            return ApiResponse<CaseDto>.Fail("A complete survey is required before submission.");
        }

        var surveyError = ValidateSurvey(MapSurveyRequest(caseEntity.Survey));
        if (surveyError is not null)
        {
            return ApiResponse<CaseDto>.Fail(surveyError);
        }

        var missingDocuments = await documentReadiness.GetMissingRequirementsAsync(
            caseEntity.Id,
            caseEntity.FamilyId,
            caseEntity.Survey,
            requireVerified: false,
            cancellationToken);
        if (missingDocuments.Count > 0)
        {
            return ApiResponse<CaseDto>.Fail("Required documents must be uploaded before case submission.");
        }

        if (await caseRepository.HasOpenCaseForFamilyAsync(caseEntity.FamilyId, cancellationToken, caseEntity.Id))
        {
            return ApiResponse<CaseDto>.Fail("Another active case already exists for this family.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        caseEntity.Status = CaseStatus.PendingReview;
        caseEntity.SubmittedAt = now;
        caseEntity.CurrentSubmissionCycleId ??= Guid.NewGuid();
        caseEntity.VerifiedAt = null;
        await AddHistoryAsync(caseEntity, CaseStatus.Draft, CaseStatus.PendingReview, userId, "Case submitted for review.", now, cancellationToken);

        try
        {
            await caseRepository.SaveChangesAsync(cancellationToken);
        }
        catch (ActiveCaseExistsException exception)
        {
            return ApiResponse<CaseDto>.Fail(exception.Message);
        }

        return ApiResponse<CaseDto>.Ok(MapCase(caseEntity, CaseView.Owner));
    }

    public async Task<ApiResponse<CaseDto>> UpdateSurveyAsync(Guid caseId, string userId, IReadOnlyCollection<string> roles, UpdateCaseSurveyRequest request, CancellationToken cancellationToken = default)
    {
        var caseEntity = await caseRepository.GetByIdAsync(caseId, includeDetails: true, cancellationToken);
        if (caseEntity is null)
        {
            return ApiResponse<CaseDto>.Fail("Case not found.");
        }

        if (request.Survey is null)
        {
            return ApiResponse<CaseDto>.Fail("Survey is required.");
        }

        var surveyError = ValidateSurvey(request.Survey);
        if (surveyError is not null)
        {
            return ApiResponse<CaseDto>.Fail(surveyError);
        }

        var isOwner = await IsBeneficiaryOwnerAsync(caseEntity, userId, cancellationToken);
        var beneficiaryMayEdit = roles.Contains(AppRoles.Beneficiary) && isOwner && caseEntity.Status == CaseStatus.Draft;
        var fieldOfficerMayEdit = roles.Contains(AppRoles.FieldOfficer) && caseEntity.Status == CaseStatus.PendingReview;

        if (!beneficiaryMayEdit && !fieldOfficerMayEdit)
        {
            return ApiResponse<CaseDto>.Fail("You are not authorized to update this survey in the current case state.");
        }

        if (fieldOfficerMayEdit && HasApproval(caseEntity, CaseApprovalStep.FieldAssessment, CaseApprovalDecision.Approved))
        {
            return ApiResponse<CaseDto>.Fail("The field assessment is already approved and the survey is locked.");
        }

        if (caseEntity.Survey is null)
        {
            caseEntity.Survey = MapSurvey(request.Survey);
            caseEntity.Survey.CaseId = caseEntity.Id;
        }
        else
        {
            ApplySurvey(caseEntity.Survey, request.Survey);
        }

        await caseRepository.SaveChangesAsync(cancellationToken);
        return ApiResponse<CaseDto>.Ok(MapCase(caseEntity, roles.Contains(AppRoles.FieldOfficer) ? CaseView.FieldOfficer : CaseView.Owner));
    }

    public async Task<ApiResponse<CaseDto>> RecordApprovalAsync(Guid caseId, string actorId, IReadOnlyCollection<string> roles, string step, string decision, CaseDecisionRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(actorId))
        {
            return ApiResponse<CaseDto>.Fail("User identifier is required.");
        }

        if (!CaseApprovalStep.All.Contains(step, StringComparer.Ordinal))
        {
            return ApiResponse<CaseDto>.Fail("Unknown approval step.");
        }

        if (!CaseApprovalDecision.All.Contains(decision, StringComparer.Ordinal))
        {
            return ApiResponse<CaseDto>.Fail("Unknown approval decision.");
        }

        var requiredRole = RequiredRoleForStep(step);
        if (!roles.Contains(requiredRole))
        {
            return ApiResponse<CaseDto>.Fail("You are not authorized to record this approval step.");
        }

        if (decision == CaseApprovalDecision.Rejected && string.IsNullOrWhiteSpace(request.Comment))
        {
            return ApiResponse<CaseDto>.Fail("A rejection reason is required.");
        }

        var caseEntity = await caseRepository.GetByIdAsync(caseId, includeDetails: true, cancellationToken);
        if (caseEntity is null)
        {
            return ApiResponse<CaseDto>.Fail("Case not found.");
        }

        var workflowError = ValidateApprovalStep(caseEntity, step, actorId);
        if (workflowError is not null)
        {
            return ApiResponse<CaseDto>.Fail(workflowError);
        }

        if (step == CaseApprovalStep.DocumentVerification &&
            decision == CaseApprovalDecision.Approved)
        {
            if (caseEntity.Survey is null)
            {
                return ApiResponse<CaseDto>.Fail("The case survey is required before document verification.");
            }

            var missingDocuments = await documentReadiness.GetMissingRequirementsAsync(
                caseEntity.Id,
                caseEntity.FamilyId,
                caseEntity.Survey,
                requireVerified: true,
                cancellationToken);
            if (missingDocuments.Count > 0)
            {
                return ApiResponse<CaseDto>.Fail(
                    $"Required documents must be verified before document approval: {string.Join(", ", missingDocuments)}.");
            }
        }

        ScoreResult? eligibilityScore = null;
        if (step == CaseApprovalStep.Eligibility)
        {
            var score = await scoringService.CalculateAsync(caseId, cancellationToken);
            if (score is null || score.SubmissionCycleId != caseEntity.CurrentSubmissionCycleId)
            {
                return ApiResponse<CaseDto>.Fail("A current-cycle eligibility recommendation is required.");
            }

            eligibilityScore = await scoreResults.GetLatestByCaseAsync(caseId, cancellationToken);
            if (eligibilityScore is null ||
                eligibilityScore.SubmissionCycleId != caseEntity.CurrentSubmissionCycleId ||
                eligibilityScore.EligibilityRecommendation is null)
            {
                return ApiResponse<CaseDto>.Fail("A current-cycle eligibility recommendation is required.");
            }

            if (eligibilityScore.EligibilityRecommendation == EligibilityRecommendation.RequiresReview &&
                decision != CaseApprovalDecision.Rejected)
            {
                return ApiResponse<CaseDto>.Fail("Cases requiring review must be returned for correction.");
            }

            if (eligibilityScore.EligibilityRecommendation == EligibilityRecommendation.RecommendedNotEligible &&
                decision == CaseApprovalDecision.Approved &&
                string.IsNullOrWhiteSpace(request.Comment))
            {
                return ApiResponse<CaseDto>.Fail("A reason is required to override a not-eligible recommendation.");
            }
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var approval = new CaseApproval
        {
            Id = Guid.NewGuid(),
            CaseId = caseEntity.Id,
            SubmissionCycleId = caseEntity.CurrentSubmissionCycleId,
            ScoreResultId = eligibilityScore?.Id,
            EligibilityRecommendation = eligibilityScore?.EligibilityRecommendation,
            ActorId = actorId,
            Step = step,
            Decision = decision,
            Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim(),
            DecidedAt = now
        };

        caseEntity.Approvals.Add(approval);
        await caseRepository.AddApprovalAsync(approval, cancellationToken);

        switch (step)
        {
            case CaseApprovalStep.FieldAssessment when decision == CaseApprovalDecision.Rejected:
                await TransitionStatusAsync(caseEntity, CaseStatus.Rejected, actorId, approval.Comment, now, cancellationToken);
                break;
            case CaseApprovalStep.DocumentVerification when decision == CaseApprovalDecision.Approved:
                caseEntity.VerifiedAt = now;
                await TransitionStatusAsync(caseEntity, CaseStatus.Verified, actorId, approval.Comment, now, cancellationToken);
                break;
            case CaseApprovalStep.DocumentVerification when decision == CaseApprovalDecision.Rejected:
                await TransitionStatusAsync(caseEntity, CaseStatus.Rejected, actorId, approval.Comment, now, cancellationToken);
                break;
            case CaseApprovalStep.Eligibility when decision == CaseApprovalDecision.Rejected:
                await TransitionStatusAsync(caseEntity, CaseStatus.Rejected, actorId, approval.Comment, now, cancellationToken);
                break;
        }

        await caseRepository.SaveChangesAsync(cancellationToken);
        return ApiResponse<CaseDto>.Ok(MapCase(caseEntity, CaseViewForRole(requiredRole)));
    }

    public async Task<ApiResponse<CaseDto>> ReturnToDraftAsync(Guid caseId, string userId, CancellationToken cancellationToken = default)
    {
        var caseEntity = await caseRepository.GetByIdAsync(caseId, includeDetails: true, cancellationToken);
        if (caseEntity is null)
        {
            return ApiResponse<CaseDto>.Fail("Case not found.");
        }

        if (!await IsBeneficiaryOwnerAsync(caseEntity, userId, cancellationToken))
        {
            return ApiResponse<CaseDto>.Fail("You are not authorized to correct this case.");
        }

        if (caseEntity.Status != CaseStatus.Rejected)
        {
            return ApiResponse<CaseDto>.Fail("Only Rejected cases can be returned to Draft.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        caseEntity.VerifiedAt = null;
        caseEntity.CurrentSubmissionCycleId = Guid.NewGuid();
        await TransitionStatusAsync(caseEntity, CaseStatus.Draft, userId, "Returned to Draft for correction.", now, cancellationToken);

        await caseRepository.SaveChangesAsync(cancellationToken);
        return ApiResponse<CaseDto>.Ok(MapCase(caseEntity, CaseView.Owner));
    }

    public async Task<ApiResponse<CaseDto>> WithdrawCaseAsync(Guid caseId, string userId, CaseDecisionRequest request, CancellationToken cancellationToken = default)
    {
        var caseEntity = await caseRepository.GetByIdAsync(caseId, includeDetails: true, cancellationToken);
        if (caseEntity is null)
        {
            return ApiResponse<CaseDto>.Fail("Case not found.");
        }

        if (!await IsBeneficiaryOwnerAsync(caseEntity, userId, cancellationToken))
        {
            return ApiResponse<CaseDto>.Fail("You are not authorized to withdraw this case.");
        }

        if (!CaseStatus.Withdrawable.Contains(caseEntity.Status, StringComparer.Ordinal))
        {
            return ApiResponse<CaseDto>.Fail("This case cannot be withdrawn in its current status.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        await TransitionStatusAsync(caseEntity, CaseStatus.Withdrawn, userId, request.Comment, now, cancellationToken);

        await caseRepository.SaveChangesAsync(cancellationToken);

        var dto = MapCase(caseEntity, CaseView.Owner);
        if (releases is null)
        {
            return ApiResponse<CaseDto>.Ok(dto);
        }

        try
        {
            // Reverses only outstanding, unconsumed allocations and cancels open payouts. The
            // withdrawal itself is already committed, so a release failure is reported instead of
            // failing the withdrawal.
            await releases.ReleaseCaseWithdrawalAsync(caseEntity.Id, cancellationToken);
            return ApiResponse<CaseDto>.Ok(dto);
        }
        catch (Exception)
        {
            return new ApiResponse<CaseDto>
            {
                Succeeded = true,
                Data = dto,
                Message = "The case was withdrawn, but releasing its allocations requires attention."
            };
        }
    }

    public async Task<ApiResponse<CaseDto>> CloseAfterFinalPayoutAsync(Guid caseId, string actorId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(actorId))
        {
            return ApiResponse<CaseDto>.Fail("User identifier is required.");
        }

        var caseEntity = await caseRepository.GetByIdAsync(caseId, includeDetails: true, cancellationToken);
        if (caseEntity is null)
        {
            return ApiResponse<CaseDto>.Fail("Case not found.");
        }

        if (caseEntity.Status == CaseStatus.Closed &&
            HasApproval(caseEntity, CaseApprovalStep.Eligibility, CaseApprovalDecision.Approved))
        {
            return ApiResponse<CaseDto>.Ok(MapCase(caseEntity, CaseView.Manager));
        }

        if (caseEntity.Status != CaseStatus.Verified)
        {
            return ApiResponse<CaseDto>.Fail("Only a Verified case can be closed after final payout.");
        }

        if (!HasApproval(caseEntity, CaseApprovalStep.Eligibility, CaseApprovalDecision.Approved))
        {
            return ApiResponse<CaseDto>.Fail("Final eligibility approval is required before closure.");
        }

        await TransitionStatusAsync(caseEntity, CaseStatus.Closed, actorId, "Closed automatically after final payout.", timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        await caseRepository.SaveChangesAsync(cancellationToken);
        return ApiResponse<CaseDto>.Ok(MapCase(caseEntity, CaseView.Manager));
    }

    public async Task PauseActiveCaseForFamilyAsync(Guid familyId, string actorId, string reason, CancellationToken cancellationToken = default)
    {
        var caseEntity = await caseRepository.GetOpenCaseForFamilyAsync(familyId, cancellationToken);
        if (caseEntity is null || caseEntity.Status == CaseStatus.Paused)
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        await TransitionStatusAsync(caseEntity, CaseStatus.Paused, actorId, reason, now, cancellationToken);
    }

    public async Task ResumePausedCaseForFamilyAsync(Guid familyId, string actorId, CancellationToken cancellationToken = default)
    {
        var caseEntity = await caseRepository.GetPausedCaseForFamilyAsync(familyId, cancellationToken);
        if (caseEntity is null)
        {
            return;
        }

        var pauseEvent = caseEntity.StatusHistory
            .Where(history => history.ToStatus == CaseStatus.Paused)
            .OrderByDescending(history => history.ChangedAt)
            .FirstOrDefault();

        if (pauseEvent is null || !CaseStatus.Active.Contains(pauseEvent.FromStatus, StringComparer.Ordinal))
        {
            throw new InvalidOperationException("Cannot resume a paused case because its previous status is missing from history.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var pausedDays = (int)Math.Max(0, (now - pauseEvent.ChangedAt).Days);
        caseEntity.PausedDays += pausedDays;
        await TransitionStatusAsync(caseEntity, pauseEvent.FromStatus, actorId, "Family account reactivated.", now, cancellationToken);
    }

    private static string RequiredRoleForStep(string step) => step switch
    {
        CaseApprovalStep.FieldAssessment => AppRoles.FieldOfficer,
        CaseApprovalStep.DocumentVerification => AppRoles.DocumentReviewer,
        CaseApprovalStep.Eligibility => AppRoles.Manager,
        _ => string.Empty
    };

    private static CaseView CaseViewForRole(string role) => role switch
    {
        AppRoles.DocumentReviewer => CaseView.DocumentReviewer,
        AppRoles.FieldOfficer => CaseView.FieldOfficer,
        _ => CaseView.Manager
    };

    private static string? ValidateApprovalStep(Case caseEntity, string step, string actorId)
    {
        if (caseEntity.CurrentSubmissionCycleId is null)
        {
            return "A stable submission cycle is required before recording approval.";
        }

        var currentApprovals = caseEntity.Approvals
            .Where(approval => approval.SubmissionCycleId == caseEntity.CurrentSubmissionCycleId)
            .ToList();

        if (currentApprovals.Any(approval => approval.ActorId == actorId && approval.Step != step))
        {
            return "A user may not decide multiple approval steps for the same case.";
        }

        if (currentApprovals.Any(approval => approval.Step == step))
        {
            return "A decision for this approval step has already been recorded for the current submission.";
        }

        return step switch
        {
            CaseApprovalStep.FieldAssessment when caseEntity.Status != CaseStatus.PendingReview =>
                "Field assessment can be recorded only while the case is PendingReview.",
            CaseApprovalStep.DocumentVerification when caseEntity.Status != CaseStatus.PendingReview =>
                "Document verification can be recorded only while the case is PendingReview.",
            CaseApprovalStep.DocumentVerification when !HasApproval(caseEntity, CaseApprovalStep.FieldAssessment, CaseApprovalDecision.Approved) =>
                "Field assessment approval is required before document verification.",
            CaseApprovalStep.Eligibility when caseEntity.Status != CaseStatus.Verified =>
                "Eligibility decisions can be recorded only for Verified cases.",
            CaseApprovalStep.Eligibility when !HasApproval(caseEntity, CaseApprovalStep.DocumentVerification, CaseApprovalDecision.Approved) =>
                "Document verification approval is required before an eligibility decision.",
            _ => null
        };
    }

    private static bool HasApproval(Case caseEntity, string step, string decision) =>
        caseEntity.CurrentSubmissionCycleId is not null &&
        caseEntity.Approvals.Any(approval =>
            approval.SubmissionCycleId == caseEntity.CurrentSubmissionCycleId &&
            approval.Step == step &&
            approval.Decision == decision);

    private async Task TransitionStatusAsync(
        Case caseEntity,
        string toStatus,
        string actorId,
        string? reason,
        DateTime changedAt,
        CancellationToken cancellationToken)
    {
        var fromStatus = caseEntity.Status;
        caseEntity.Status = toStatus;
        await AddHistoryAsync(caseEntity, fromStatus, toStatus, actorId, reason, changedAt, cancellationToken);
    }

    private async Task AddHistoryAsync(
        Case caseEntity,
        string fromStatus,
        string toStatus,
        string actorId,
        string? reason,
        DateTime changedAt,
        CancellationToken cancellationToken)
    {
        var history = new CaseStatusHistory
        {
            Id = Guid.NewGuid(),
            CaseId = caseEntity.Id,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            ReviewerId = actorId,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            ChangedAt = changedAt
        };

        caseEntity.StatusHistory.Add(history);
        await caseRepository.AddStatusHistoryAsync(history, cancellationToken);
    }

    private async Task<bool> IsBeneficiaryOwnerAsync(Case caseEntity, string userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        var family = await familyRepository.GetByIdAsync(caseEntity.FamilyId, includeMembers: false, cancellationToken);
        return family is not null && family.PrimaryBeneficiaryUserId == userId;
    }

    private static string? ValidateSurvey(CaseSurveyRequest request)
    {
        if (request.FamilySize < 1)
        {
            return "FamilySize must be at least 1.";
        }

        var negativeValue = request.MonthlyIncome < 0 ||
                             request.MonthlyRent < 0 ||
                             request.ChildrenUnder6 < 0 ||
                             request.ChronicIllnessCount < 0 ||
                             request.MonthlyMedicalSpend < 0 ||
                             request.SchoolAgeChildren < 0 ||
                             request.ChildrenInSchool < 0;
        if (negativeValue)
        {
            return "Survey numeric values cannot be negative.";
        }

        if (request.ChildrenInSchool > request.SchoolAgeChildren)
        {
            return "ChildrenInSchool cannot exceed SchoolAgeChildren.";
        }

        if (string.IsNullOrWhiteSpace(request.HousingType) || !AllowedHousingTypes.Contains(request.HousingType))
        {
            return "HousingType must be one of: Owned, Rented, NoStableHousing.";
        }

        if (string.IsNullOrWhiteSpace(request.ProviderStatus) ||
            string.IsNullOrWhiteSpace(request.DisabilitySeverity) ||
            string.IsNullOrWhiteSpace(request.HomeCondition))
        {
            return "ProviderStatus, DisabilitySeverity and HomeCondition are required.";
        }

        if (request.NeedsIncomeProof is null ||
            request.NeedsMedicalProof is null ||
            request.NeedsHousingProof is null)
        {
            return "Income, Medical and Housing proof selections are required.";
        }

        return null;
    }

    private static CaseSurvey MapSurvey(CaseSurveyRequest request) => new()
    {
        MonthlyIncome = request.MonthlyIncome,
        MonthlyRent = request.MonthlyRent,
        FamilySize = request.FamilySize,
        HousingType = request.HousingType.Trim(),
        ProviderStatus = request.ProviderStatus.Trim(),
        ChildrenUnder6 = request.ChildrenUnder6,
        ChronicIllnessCount = request.ChronicIllnessCount,
        DisabilitySeverity = request.DisabilitySeverity.Trim(),
        MonthlyMedicalSpend = request.MonthlyMedicalSpend,
        SchoolAgeChildren = request.SchoolAgeChildren,
        ChildrenInSchool = request.ChildrenInSchool,
        HomeCondition = request.HomeCondition.Trim(),
        NeedsIncomeProof = request.NeedsIncomeProof!.Value,
        NeedsMedicalProof = request.NeedsMedicalProof!.Value,
        NeedsHousingProof = request.NeedsHousingProof!.Value
    };

    private static void ApplySurvey(CaseSurvey entity, CaseSurveyRequest request)
    {
        entity.MonthlyIncome = request.MonthlyIncome;
        entity.MonthlyRent = request.MonthlyRent;
        entity.FamilySize = request.FamilySize;
        entity.HousingType = request.HousingType.Trim();
        entity.ProviderStatus = request.ProviderStatus.Trim();
        entity.ChildrenUnder6 = request.ChildrenUnder6;
        entity.ChronicIllnessCount = request.ChronicIllnessCount;
        entity.DisabilitySeverity = request.DisabilitySeverity.Trim();
        entity.MonthlyMedicalSpend = request.MonthlyMedicalSpend;
        entity.SchoolAgeChildren = request.SchoolAgeChildren;
        entity.ChildrenInSchool = request.ChildrenInSchool;
        entity.HomeCondition = request.HomeCondition.Trim();
        entity.NeedsIncomeProof = request.NeedsIncomeProof!.Value;
        entity.NeedsMedicalProof = request.NeedsMedicalProof!.Value;
        entity.NeedsHousingProof = request.NeedsHousingProof!.Value;
    }

    private static CaseSurveyRequest MapSurveyRequest(CaseSurvey survey) => new()
    {
        MonthlyIncome = survey.MonthlyIncome,
        MonthlyRent = survey.MonthlyRent,
        FamilySize = survey.FamilySize,
        HousingType = survey.HousingType,
        ProviderStatus = survey.ProviderStatus,
        ChildrenUnder6 = survey.ChildrenUnder6,
        ChronicIllnessCount = survey.ChronicIllnessCount,
        DisabilitySeverity = survey.DisabilitySeverity,
        MonthlyMedicalSpend = survey.MonthlyMedicalSpend,
        SchoolAgeChildren = survey.SchoolAgeChildren,
        ChildrenInSchool = survey.ChildrenInSchool,
        HomeCondition = survey.HomeCondition,
        NeedsIncomeProof = survey.NeedsIncomeProof,
        NeedsMedicalProof = survey.NeedsMedicalProof,
        NeedsHousingProof = survey.NeedsHousingProof
    };

    private static CaseDto MapCase(Case caseEntity, CaseView view)
    {
        var isOwnerView = view is CaseView.Owner or CaseView.Manager;
        var allowedApprovalSteps = view switch
        {
            CaseView.DocumentReviewer => new[] { CaseApprovalStep.DocumentVerification },
            CaseView.FieldOfficer => new[] { CaseApprovalStep.FieldAssessment },
            _ => CaseApprovalStep.All
        };

        return new CaseDto
        {
            Id = caseEntity.Id,
            FamilyId = view is CaseView.DocumentReviewer or CaseView.Owner or CaseView.Manager ? caseEntity.FamilyId : null,
            CreatedByUserId = view is CaseView.Owner or CaseView.Manager ? caseEntity.CreatedByUserId : null,
            Status = caseEntity.Status,
            SubmittedAt = caseEntity.SubmittedAt,
            VerifiedAt = caseEntity.VerifiedAt,
            FieldAssessmentApproved = view == CaseView.DocumentReviewer
                ? HasApproval(caseEntity, CaseApprovalStep.FieldAssessment, CaseApprovalDecision.Approved)
                : null,
            PausedDays = caseEntity.PausedDays,
            Survey = view is CaseView.FieldOfficer or CaseView.Owner or CaseView.Manager && caseEntity.Survey is not null
                ? new CaseSurveyDto
                {
                    CaseId = caseEntity.Survey.CaseId,
                    MonthlyIncome = caseEntity.Survey.MonthlyIncome,
                    MonthlyRent = caseEntity.Survey.MonthlyRent,
                    FamilySize = caseEntity.Survey.FamilySize,
                    HousingType = caseEntity.Survey.HousingType,
                    ProviderStatus = caseEntity.Survey.ProviderStatus,
                    ChildrenUnder6 = caseEntity.Survey.ChildrenUnder6,
                    ChronicIllnessCount = caseEntity.Survey.ChronicIllnessCount,
                    DisabilitySeverity = caseEntity.Survey.DisabilitySeverity,
                    MonthlyMedicalSpend = caseEntity.Survey.MonthlyMedicalSpend,
                    SchoolAgeChildren = caseEntity.Survey.SchoolAgeChildren,
                    ChildrenInSchool = caseEntity.Survey.ChildrenInSchool,
                    HomeCondition = caseEntity.Survey.HomeCondition,
                    NeedsIncomeProof = caseEntity.Survey.NeedsIncomeProof,
                    NeedsMedicalProof = caseEntity.Survey.NeedsMedicalProof,
                    NeedsHousingProof = caseEntity.Survey.NeedsHousingProof
                }
                : null,
            Approvals = isOwnerView || view is CaseView.DocumentReviewer or CaseView.FieldOfficer
                ? caseEntity.Approvals
                    .Where(approval => allowedApprovalSteps.Contains(approval.Step, StringComparer.Ordinal))
                    .OrderBy(approval => approval.DecidedAt)
                    .Select(approval => new CaseApprovalDto
                    {
                        Id = approval.Id,
                        CaseId = isOwnerView ? approval.CaseId : null,
                        ActorId = isOwnerView ? approval.ActorId : null,
                        Step = approval.Step,
                        Decision = approval.Decision,
                        Comment = isOwnerView ? approval.Comment : null,
                        DecidedAt = approval.DecidedAt,
                        SubmissionCycleId = view == CaseView.Manager ? approval.SubmissionCycleId : null,
                        ScoreResultId = view == CaseView.Manager ? approval.ScoreResultId : null,
                        EligibilityRecommendation = view == CaseView.Manager
                            ? approval.EligibilityRecommendation
                            : null
                    })
                    .ToList()
                : null,
            StatusHistory = isOwnerView
                ? caseEntity.StatusHistory
                    .OrderBy(history => history.ChangedAt)
                    .Select(history => new CaseStatusHistoryDto
                    {
                        Id = history.Id,
                        CaseId = history.CaseId,
                        FromStatus = history.FromStatus,
                        ToStatus = history.ToStatus,
                        ReviewerId = history.ReviewerId,
                        Reason = history.Reason,
                        ChangedAt = history.ChangedAt
                    })
                    .ToList()
                : null
        };
    }

    private enum CaseView
    {
        Owner,
        Manager,
        DocumentReviewer,
        FieldOfficer
    }
}
