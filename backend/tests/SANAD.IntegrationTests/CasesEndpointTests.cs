using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SANAD.Application.Common;
using SANAD.Application.Features.Cases;
using SANAD.Application.Features.Documents;
using SANAD.Application.Features.ScoringRules;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Infrastructure.Identity;
using SANAD.Infrastructure.Persistence;

namespace SANAD.IntegrationTests;

public sealed class CasesEndpointTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Beneficiary_CreateSubmitAndGetOwnCase_Succeeds()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var token = await LoginAsync(beneficiaryEmail, beneficiaryPassword);

        var created = await CreateCaseAsync(token);
        Assert.Equal(CaseStatus.Draft, created.Status);
        Assert.NotNull(created.Survey);

        var submitResponse = await PostAsync($"/api/cases/{created.Id}/submit", token);
        var submitBody = await ReadApiAsync<CaseDto>(submitResponse);
        Assert.True(submitResponse.StatusCode == HttpStatusCode.OK, await submitResponse.Content.ReadAsStringAsync());
        Assert.Equal(CaseStatus.PendingReview, submitBody.Data!.Status);

        var myCasesResponse = await Client.SendAsync(GetWithToken("/api/cases/me", token));
        var myCases = await ReadApiAsync<IReadOnlyList<CaseDto>>(myCasesResponse);
        Assert.Equal(HttpStatusCode.OK, myCasesResponse.StatusCode);
        Assert.Single(myCases.Data!);
        Assert.Equal(created.Id, myCases.Data![0].Id);
    }

    [Fact]
    public async Task BeneficiaryMustUploadRequiredDocumentsBeforeSubmission_ReviewerVerifiesBeforeApproval()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken, uploadRequiredDocuments: false);

        var blockedSubmitResponse = await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);
        var blockedSubmitBody = await ReadApiAsync<CaseDto>(blockedSubmitResponse);
        Assert.Equal(HttpStatusCode.BadRequest, blockedSubmitResponse.StatusCode);
        Assert.Contains("Required documents must be uploaded", blockedSubmitBody.Message!, StringComparison.OrdinalIgnoreCase);

        await UploadRequiredDocumentsAsync(created, beneficiaryToken);
        var submitResponse = await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);
        var submitBody = await ReadApiAsync<CaseDto>(submitResponse);
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);
        Assert.Equal(CaseStatus.PendingReview, submitBody.Data!.Status);

        var fieldToken = await CreateRoleTokenAsync(AppRoles.FieldOfficer);
        await ApproveAsync(created.Id, fieldToken, CaseApprovalStep.FieldAssessment);

        var reviewerToken = await CreateRoleTokenAsync(AppRoles.DocumentReviewer);
        var blockedApprovalResponse = await PostJsonAsync($"/api/cases/{created.Id}/approvals", reviewerToken, new
        {
            step = CaseApprovalStep.DocumentVerification,
            decision = CaseApprovalDecision.Approved,
            comment = "Documents reviewed."
        });
        var blockedApprovalBody = await ReadApiAsync<CaseDto>(blockedApprovalResponse);
        Assert.Equal(HttpStatusCode.BadRequest, blockedApprovalResponse.StatusCode);
        Assert.Contains("Required documents must be verified", blockedApprovalBody.Message!, StringComparison.OrdinalIgnoreCase);

        await VerifyDocumentsAsync(created.Id, reviewerToken);
        var approveResponse = await PostJsonAsync($"/api/cases/{created.Id}/approvals", reviewerToken, new
        {
            step = CaseApprovalStep.DocumentVerification,
            decision = CaseApprovalDecision.Approved,
            comment = "Documents reviewed."
        });
        var approveBody = await ReadApiAsync<CaseDto>(approveResponse);
        Assert.Equal(HttpStatusCode.OK, approveResponse.StatusCode);
        Assert.Equal(CaseStatus.Verified, approveBody.Data!.Status);
    }

    [Fact]
    public async Task BeneficiaryCanDeleteDocumentsOnlyWhileCaseIsDraft()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);

        var documentsResponse = await Client.SendAsync(GetWithToken($"/api/documents/cases/{created.Id}", beneficiaryToken));
        var documents = await ReadApiAsync<IReadOnlyList<DocumentDto>>(documentsResponse);
        var document = Assert.Single(documents.Data!);

        var reviewerToken = await CreateRoleTokenAsync(AppRoles.DocumentReviewer);
        using (var reviewerDelete = new HttpRequestMessage(HttpMethod.Delete, $"/api/documents/{document.Id}"))
        {
            reviewerDelete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", reviewerToken);
            var reviewerDeleteResponse = await Client.SendAsync(reviewerDelete);
            Assert.Equal(HttpStatusCode.Forbidden, reviewerDeleteResponse.StatusCode);
        }

        using (var delete = new HttpRequestMessage(HttpMethod.Delete, $"/api/documents/{document.Id}"))
        {
            delete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", beneficiaryToken);
            var deleteResponse = await Client.SendAsync(delete);
            var deleteBody = await ReadApiAsync<bool>(deleteResponse);
            Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
            Assert.True(deleteBody.Data);
        }

        var afterDeleteResponse = await Client.SendAsync(GetWithToken($"/api/documents/cases/{created.Id}", beneficiaryToken));
        var afterDelete = await ReadApiAsync<IReadOnlyList<DocumentDto>>(afterDeleteResponse);
        Assert.Empty(afterDelete.Data!);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var deletedDocument = await db.Set<Document>().IgnoreQueryFilters().SingleAsync(item => item.Id == document.Id);
            Assert.True(deletedDocument.IsDeleted);
            Assert.Equal(await GetUserIdAsync(beneficiaryEmail), deletedDocument.DeletedById);
            Assert.NotNull(deletedDocument.DeletedAt);
        }

        await UploadRequiredDocumentsAsync(created, beneficiaryToken);
        var submitResponse = await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);

        var submittedDocumentsResponse = await Client.SendAsync(GetWithToken($"/api/documents/cases/{created.Id}", beneficiaryToken));
        var submittedDocuments = await ReadApiAsync<IReadOnlyList<DocumentDto>>(submittedDocumentsResponse);
        var submittedDocument = Assert.Single(submittedDocuments.Data!);
        using var lateDelete = new HttpRequestMessage(HttpMethod.Delete, $"/api/documents/{submittedDocument.Id}");
        lateDelete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", beneficiaryToken);
        var lateDeleteResponse = await Client.SendAsync(lateDelete);
        Assert.Equal(HttpStatusCode.BadRequest, lateDeleteResponse.StatusCode);

        var afterBlockedDeleteResponse = await Client.SendAsync(GetWithToken($"/api/documents/cases/{created.Id}", beneficiaryToken));
        var afterBlockedDelete = await ReadApiAsync<IReadOnlyList<DocumentDto>>(afterBlockedDeleteResponse);
        Assert.Single(afterBlockedDelete.Data!);
    }

    [Fact]
    public async Task SecondActiveCase_IsRejected()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var token = await LoginAsync(beneficiaryEmail, beneficiaryPassword);

        await CreateCaseAsync(token);

        var response = await PostJsonAsync("/api/cases", token, BuildCreateCaseRequest());
        var body = await ReadApiAsync<CaseDto>(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(body.Succeeded);
        Assert.Contains("active case", body.Message!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ApprovalChain_FieldOfficerDocumentReviewerManager_WorksInOrder()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);
        await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);

        var fieldToken = await CreateRoleTokenAsync(AppRoles.FieldOfficer);
        var docToken = await CreateRoleTokenAsync(AppRoles.DocumentReviewer);
        var managerToken = await CreateRoleTokenAsync(AppRoles.Manager);

        var fieldResult = await ApproveAsync(created.Id, fieldToken, CaseApprovalStep.FieldAssessment);
        Assert.Equal(CaseStatus.PendingReview, fieldResult.Status);

        var docResult = await ApproveAsync(created.Id, docToken, CaseApprovalStep.DocumentVerification);
        Assert.Equal(CaseStatus.Verified, docResult.Status);

        await EnsureActiveScoringRulesAsync(managerToken);
        var eligibilityResult = await ApproveAsync(created.Id, managerToken, CaseApprovalStep.Eligibility);
        Assert.Equal(CaseStatus.Verified, eligibilityResult.Status);
        Assert.Contains(eligibilityResult.Approvals!, a => a.Step == CaseApprovalStep.Eligibility && a.Decision == CaseApprovalDecision.Approved);
    }

    [Fact]
    public async Task DocumentReviewer_CannotApproveBeforeFieldAssessment()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);
        await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);

        var docToken = await CreateRoleTokenAsync(AppRoles.DocumentReviewer);
        var response = await PostJsonAsync($"/api/cases/{created.Id}/approvals", docToken, new
        {
            step = CaseApprovalStep.DocumentVerification,
            decision = CaseApprovalDecision.Approved,
            comment = "ok"
        });
        var body = await ReadApiAsync<CaseDto>(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Field assessment", body.Message!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DocumentReviewerQueue_ExposesOnlyCurrentFieldAssessmentReadiness()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);
        await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);

        var reviewerToken = await CreateRoleTokenAsync(AppRoles.DocumentReviewer);
        var queueResponse = await Client.SendAsync(GetWithToken("/api/cases?page=1&pageSize=100", reviewerToken));
        var queue = await ReadApiAsync<IReadOnlyList<CaseDto>>(queueResponse);
        var pendingCase = Assert.Single(queue.Data!, item => item.Id == created.Id);
        Assert.False(pendingCase.FieldAssessmentApproved);
        Assert.Null(pendingCase.Survey);

        var fieldToken = await CreateRoleTokenAsync(AppRoles.FieldOfficer);
        var fieldCaseResponse = await Client.SendAsync(GetWithToken($"/api/cases/{created.Id}", fieldToken));
        var fieldCaseJson = await fieldCaseResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("\"fieldAssessmentApproved\"", fieldCaseJson, StringComparison.OrdinalIgnoreCase);

        await ApproveAsync(created.Id, fieldToken, CaseApprovalStep.FieldAssessment);

        var updatedQueueResponse = await Client.SendAsync(GetWithToken("/api/cases?page=1&pageSize=100", reviewerToken));
        var updatedQueue = await ReadApiAsync<IReadOnlyList<CaseDto>>(updatedQueueResponse);
        var readyCase = Assert.Single(updatedQueue.Data!, item => item.Id == created.Id);
        Assert.True(readyCase.FieldAssessmentApproved);
        Assert.Null(readyCase.Survey);
    }

    [Fact]
    public async Task RejectedCase_CanReturnToDraftAndResubmit()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);
        await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);

        var fieldToken = await CreateRoleTokenAsync(AppRoles.FieldOfficer);
        var rejectResponse = await PostJsonAsync($"/api/cases/{created.Id}/approvals", fieldToken, new
        {
            step = CaseApprovalStep.FieldAssessment,
            decision = CaseApprovalDecision.Rejected,
            comment = "Missing info"
        });
        var rejected = await ReadApiAsync<CaseDto>(rejectResponse);
        Assert.Equal(CaseStatus.Rejected, rejected.Data!.Status);

        var returnResponse = await PostAsync($"/api/cases/{created.Id}/return-to-draft", beneficiaryToken);
        var draft = await ReadApiAsync<CaseDto>(returnResponse);
        Assert.Equal(CaseStatus.Draft, draft.Data!.Status);

        var resubmitResponse = await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);
        var resubmitted = await ReadApiAsync<CaseDto>(resubmitResponse);
        Assert.Equal(CaseStatus.PendingReview, resubmitted.Data!.Status);
    }

    [Fact]
    public async Task FieldOfficer_CannotReadIdentityFields()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);
        await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);

        var fieldToken = await CreateRoleTokenAsync(AppRoles.FieldOfficer);
        var response = await Client.SendAsync(GetWithToken($"/api/cases/{created.Id}", fieldToken));
        var json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("\"familyId\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"createdByUserId\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"statusHistory\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"survey\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"headFullName\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"nationalId\"", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DocumentReviewer_CannotReadSurvey()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);
        await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);

        var docToken = await CreateRoleTokenAsync(AppRoles.DocumentReviewer);
        var response = await Client.SendAsync(GetWithToken($"/api/cases/{created.Id}", docToken));
        var json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("\"survey\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"approvals\"", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WithdrawnCase_CannotBeReopened()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);
        await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);

        var withdrawResponse = await PostJsonAsync($"/api/cases/{created.Id}/withdraw", beneficiaryToken, new { comment = "No longer needed" });
        var withdrawn = await ReadApiAsync<CaseDto>(withdrawResponse);
        Assert.Equal(CaseStatus.Withdrawn, withdrawn.Data!.Status);

        var returnResponse = await PostAsync($"/api/cases/{created.Id}/return-to-draft", beneficiaryToken);
        Assert.Equal(HttpStatusCode.BadRequest, returnResponse.StatusCode);
    }

    [Fact]
    public async Task FamilyDeactivationAndReactivation_PausesAndResumesActiveCase()
    {
        var (beneficiaryEmail, beneficiaryPassword, familyId) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);
        var submitResponse = await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);
        var submitted = await ReadApiAsync<CaseDto>(submitResponse);
        Assert.True(submitResponse.StatusCode == HttpStatusCode.OK, await submitResponse.Content.ReadAsStringAsync());

        var managerToken = await CreateRoleTokenAsync(AppRoles.Manager);
        var deactivateResponse = await PatchJsonAsync(
            $"/api/families/{familyId}/deactivate",
            managerToken,
            new { reason = "Temporary account review" });
        Assert.True(deactivateResponse.StatusCode == HttpStatusCode.OK, await deactivateResponse.Content.ReadAsStringAsync());

        var pausedResponse = await Client.SendAsync(GetWithToken($"/api/cases/{created.Id}", managerToken));
        var paused = await ReadApiAsync<CaseDto>(pausedResponse);
        Assert.Equal(HttpStatusCode.OK, pausedResponse.StatusCode);
        Assert.Equal(CaseStatus.Paused, paused.Data!.Status);

        var reactivateResponse = await PatchJsonAsync($"/api/families/{familyId}/reactivate", managerToken, new { });
        Assert.True(reactivateResponse.StatusCode == HttpStatusCode.OK, await reactivateResponse.Content.ReadAsStringAsync());

        var resumedResponse = await Client.SendAsync(GetWithToken($"/api/cases/{created.Id}", beneficiaryToken));
        var resumed = await ReadApiAsync<CaseDto>(resumedResponse);
        Assert.Equal(HttpStatusCode.OK, resumedResponse.StatusCode);
        Assert.Equal(CaseStatus.PendingReview, resumed.Data!.Status);
        Assert.Equal(submitted.Data!.SubmittedAt, resumed.Data.SubmittedAt);
        Assert.Contains(resumed.Data.StatusHistory!, history => history.ToStatus == CaseStatus.Paused);
        Assert.Contains(resumed.Data.StatusHistory!, history => history.FromStatus == CaseStatus.Paused);
    }

    [Fact]
    public async Task FieldOfficer_CannotEditSurveyAfterFieldAssessmentApproval()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);
        await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);

        var fieldToken = await CreateRoleTokenAsync(AppRoles.FieldOfficer);
        var updateBeforeApproval = await PutJsonAsync(
            $"/api/cases/{created.Id}/survey",
            fieldToken,
            new { survey = BuildSurveyPayload() });
        Assert.True(updateBeforeApproval.StatusCode == HttpStatusCode.OK, await updateBeforeApproval.Content.ReadAsStringAsync());

        await ApproveAsync(created.Id, fieldToken, CaseApprovalStep.FieldAssessment);

        var updateAfterApproval = await PutJsonAsync(
            $"/api/cases/{created.Id}/survey",
            fieldToken,
            new { survey = BuildSurveyPayload() });
        var body = await ReadApiAsync<CaseDto>(updateAfterApproval);

        Assert.Equal(HttpStatusCode.BadRequest, updateAfterApproval.StatusCode);
        Assert.Contains("locked", body.Message!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SameUser_CannotDecideMultipleApprovalStepsForOneSubmission()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);
        await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);

        var (staffEmail, staffPassword) = await CreateUserAsync(AppRoles.FieldOfficer);
        var fieldOfficerToken = await LoginAsync(staffEmail, staffPassword);

        await ApproveAsync(created.Id, fieldOfficerToken, CaseApprovalStep.FieldAssessment);

        using (var scope = Factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var staffUser = await users.FindByEmailAsync(staffEmail);
            Assert.NotNull(staffUser);
            Assert.True((await users.RemoveFromRoleAsync(staffUser, AppRoles.FieldOfficer)).Succeeded);
            Assert.True((await users.AddToRoleAsync(staffUser, AppRoles.DocumentReviewer)).Succeeded);
        }

        var documentReviewerToken = await LoginAsync(staffEmail, staffPassword);

        var response = await PostJsonAsync($"/api/cases/{created.Id}/approvals", documentReviewerToken, new
        {
            step = CaseApprovalStep.DocumentVerification,
            decision = CaseApprovalDecision.Approved,
            comment = "second step"
        });
        var body = await ReadApiAsync<CaseDto>(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("may not decide multiple approval steps", body.Message!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RejectionWithoutReason_IsRejectedByTheApi()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);
        await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);

        var fieldToken = await CreateRoleTokenAsync(AppRoles.FieldOfficer);
        var response = await PostJsonAsync($"/api/cases/{created.Id}/approvals", fieldToken, new
        {
            step = CaseApprovalStep.FieldAssessment,
            decision = CaseApprovalDecision.Rejected,
            comment = "   "
        });
        var body = await ReadApiAsync<CaseDto>(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("rejection reason", body.Message!, StringComparison.OrdinalIgnoreCase);

        var caseResponse = await Client.SendAsync(GetWithToken($"/api/cases/{created.Id}", beneficiaryToken));
        var unchanged = await ReadApiAsync<CaseDto>(caseResponse);
        Assert.Equal(CaseStatus.PendingReview, unchanged.Data!.Status);
    }

    [Fact]
    public async Task FinalPayoutHook_ClosesEligibilityApprovedCase()
    {
        var (beneficiaryEmail, beneficiaryPassword, _) = await CreateBeneficiaryWithFamilyAsync();
        var beneficiaryToken = await LoginAsync(beneficiaryEmail, beneficiaryPassword);
        var created = await CreateCaseAsync(beneficiaryToken);
        await PostAsync($"/api/cases/{created.Id}/submit", beneficiaryToken);

        var fieldToken = await CreateRoleTokenAsync(AppRoles.FieldOfficer);
        var (managerEmail, managerPassword) = await CreateUserAsync(AppRoles.Manager);
        var managerId = await GetUserIdAsync(managerEmail);
        var managerToken = await LoginAsync(managerEmail, managerPassword);
        var docToken = await CreateRoleTokenAsync(AppRoles.DocumentReviewer);

        await ApproveAsync(created.Id, fieldToken, CaseApprovalStep.FieldAssessment);
        await ApproveAsync(created.Id, docToken, CaseApprovalStep.DocumentVerification);
        await EnsureActiveScoringRulesAsync(managerToken);
        await ApproveAsync(created.Id, managerToken, CaseApprovalStep.Eligibility);

        using var scope = Factory.Services.CreateScope();
        var caseService = scope.ServiceProvider.GetRequiredService<ICaseService>();
        var closeResult = await caseService.CloseAfterFinalPayoutAsync(created.Id, managerId);

        Assert.True(closeResult.Succeeded, closeResult.Message);
        Assert.Equal(CaseStatus.Closed, closeResult.Data!.Status);
        var historyCount = closeResult.Data.StatusHistory!.Count;

        var closeRetry = await caseService.CloseAfterFinalPayoutAsync(created.Id, managerId);
        Assert.True(closeRetry.Succeeded, closeRetry.Message);
        Assert.Equal(historyCount, closeRetry.Data!.StatusHistory!.Count);

        var caseResponse = await Client.SendAsync(GetWithToken($"/api/cases/{created.Id}", beneficiaryToken));
        var closed = await ReadApiAsync<CaseDto>(caseResponse);
        Assert.Equal(CaseStatus.Closed, closed.Data!.Status);
    }

    private async Task<CaseDto> CreateCaseAsync(string beneficiaryToken)
        => await CreateCaseAsync(beneficiaryToken, uploadRequiredDocuments: true);

    private async Task<CaseDto> CreateCaseAsync(string beneficiaryToken, bool uploadRequiredDocuments)
    {
        var response = await PostJsonAsync("/api/cases", beneficiaryToken, BuildCreateCaseRequest());
        var body = await ReadApiAsync<CaseDto>(response);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(body.Succeeded);
        var created = body.Data!;
        if (uploadRequiredDocuments)
        {
            await UploadRequiredDocumentsAsync(created, beneficiaryToken);
        }

        return created;
    }

    private async Task<CaseDto> ApproveAsync(Guid caseId, string token, string step)
    {
        if (step == CaseApprovalStep.DocumentVerification)
        {
            await VerifyDocumentsAsync(caseId, token);
        }

        var response = await PostJsonAsync($"/api/cases/{caseId}/approvals", token, new
        {
            step,
            decision = CaseApprovalDecision.Approved,
            comment = "approved"
        });
        var body = await ReadApiAsync<CaseDto>(response);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return body.Data!;
    }

    private async Task UploadRequiredDocumentsAsync(CaseDto caseEntity, string beneficiaryToken)
    {
        Assert.NotNull(caseEntity.FamilyId);
        Guid familyMemberId;
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            familyMemberId = await db.FamilyMembers
                .Where(member => member.FamilyId == caseEntity.FamilyId)
                .Select(member => member.Id)
                .SingleAsync();
        }

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(DocumentType.Id), "type");
        content.Add(new StringContent(familyMemberId.ToString()), "familyMemberId");
        content.Add(new ByteArrayContent(Encoding.ASCII.GetBytes("%PDF-1.4")), "file", "identity.pdf");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/documents/cases/{caseEntity.Id}")
        {
            Content = content
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", beneficiaryToken);

        var response = await Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private async Task VerifyDocumentsAsync(Guid caseId, string reviewerToken)
    {
        var listResponse = await Client.SendAsync(GetWithToken($"/api/documents/cases/{caseId}", reviewerToken));
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var documents = await ReadApiAsync<IReadOnlyList<DocumentDto>>(listResponse);
        foreach (var document in documents.Data!)
        {
            var response = await PostAsync($"/api/documents/{document.Id}/verify", reviewerToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    private async Task EnsureActiveScoringRulesAsync(string managerToken)
    {
        var createResponse = await PostJsonAsync("/api/scoring/rule-sets", managerToken, new
        {
            weightFinancial = 0.35m,
            weightSocial = 0.25m,
            weightHealth = 0.25m,
            weightEducation = 0.15m,
            povertyThreshold = 2000m,
            waitLambda = 0.30m,
            waitMaxDays = 60,
            baseScoreThreshold = 50m,
            pointTablesJson = "{}"
        });
        var created = await ReadApiAsync<ScoringRuleSetDto>(createResponse);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Auditor approval activates the rule set used by the scoring endpoint.
        var (auditorEmail, auditorPassword) = await CreateUserAsync(AppRoles.Auditor);
        var auditorToken = await LoginAsync(auditorEmail, auditorPassword);
        var reviewResponse = await PostJsonAsync(
            $"/api/scoring/rule-sets/{created.Data!.Id}/review",
            auditorToken,
            new { outcome = "Approved", comments = "مراجعة معتمدة" });
        Assert.Equal(HttpStatusCode.OK, reviewResponse.StatusCode);
        var reviewed = await ReadApiAsync<ScoringRuleSetDto>(reviewResponse);
        Assert.True(reviewed.Data!.IsActive);
    }

    private async Task<HttpResponseMessage> PostAsync(string url, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await Client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> PostJsonAsync<T>(string url, string token, T payload)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await Client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> PutJsonAsync<T>(string url, string token, T payload)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, url)
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await Client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> PatchJsonAsync<T>(string url, string token, T payload)
    {
        using var request = new HttpRequestMessage(HttpMethod.Patch, url)
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await Client.SendAsync(request);
    }

    private async Task<string> GetUserIdAsync(string email)
    {
        using var scope = Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        Assert.NotNull(user);
        return user!.Id;
    }

    private async Task<string> CreateRoleTokenAsync(string role)
    {
        var (email, password) = await CreateUserAsync(role);
        return await LoginAsync(email, password);
    }

    private async Task<(string Email, string Password, Guid FamilyId)> CreateBeneficiaryWithFamilyAsync()
    {
        var (email, password) = await CreateUserAsync(AppRoles.Beneficiary);
        using (var scope = Factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByEmailAsync(email);
            Assert.NotNull(user);
            user.IsOnboardingComplete = false;
            var update = await users.UpdateAsync(user);
            Assert.True(update.Succeeded);
        }

        var token = await LoginAsync(email, password);
        var nationalId = NewNationalId();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/families")
        {
            Content = JsonContent.Create(new
            {
                headFullName = "أحمد علي",
                address = "١٢ شارع النيل، القاهرة",
                phone = "+201234567890",
                governorate = "القاهرة",
                members = new[]
                {
                    new
                    {
                        fullName = "أحمد علي",
                        nationalId,
                        birthDate = "1990-01-01",
                        gender = "Male",
                        relation = "Head",
                        isProvider = true,
                        isHouseholdHead = true
                    }
                }
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);
        var body = await ReadApiAsync<SANAD.Application.Features.Families.FamilyDto>(response);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (email, password, body.Data!.Id);
    }

    private static object BuildCreateCaseRequest() => new
    {
        survey = BuildSurveyPayload()
    };

    private static object BuildSurveyPayload() => new
    {
        monthlyIncome = 2000m,
        monthlyRent = 500m,
        familySize = 4,
        housingType = "Rented",
        providerStatus = "Unemployed",
        childrenUnder6 = 1,
        chronicIllnessCount = 0,
        disabilitySeverity = "None",
        monthlyMedicalSpend = 100m,
        schoolAgeChildren = 2,
        childrenInSchool = 2,
        homeCondition = "Fair",
        needsIncomeProof = false,
        needsMedicalProof = false,
        needsHousingProof = false
    };

    private static string NewNationalId()
    {
        // A structurally valid ID: century 2, birth date 1990-01-01, random governorate/serial digits.
        var digits = Guid.NewGuid().ToString("N");
        var suffix = string.Concat(digits.Take(7).Select(character => (char)('0' + (character % 10))));
        return $"2900101{suffix}";
    }
}
