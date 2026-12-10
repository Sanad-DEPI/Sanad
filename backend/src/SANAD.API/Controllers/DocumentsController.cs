using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Audit;
using SANAD.Application.Features.Documents;
using SANAD.Domain.Constants;

namespace SANAD.API.Controllers;

/// <summary>
/// Case documents. Case access is enforced by Module 1 through ICaseService;
/// upload/deletion are Beneficiary-only and review is DocumentReviewer-only.
/// Every document read that returns file content is audited even though no data changes.
/// </summary>
[ApiController]
[Route("api/documents")]
[Authorize(Roles = $"{AppRoles.Beneficiary},{AppRoles.Manager},{AppRoles.DocumentReviewer}")]
public sealed class DocumentsController(
    IDocumentService service,
    IAuditTrail auditTrail,
    ILogger<DocumentsController> logger) : ControllerBase
{
    [HttpPost("cases/{caseId:guid}")]
    [Authorize(Roles = AppRoles.Beneficiary)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<DocumentDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<DocumentDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<DocumentDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UploadAsync(
        Guid caseId,
        [FromForm] string type,
        [FromForm] Guid? familyMemberId,
        [FromForm] Guid? replacesDocumentId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        if (file is null || file.Length == 0)
        {
            return BadRequest(ApiResponse<DocumentDto>.Fail("A file is required."));
        }

        await using var stream = file.OpenReadStream();
        var result = await service.UploadAsync(
            caseId,
            userId,
            GetRoles(),
            type,
            file.FileName,
            stream,
            familyMemberId,
            replacesDocumentId,
            cancellationToken);

        if (result.Succeeded && result.Data is not null)
        {
            await auditTrail.RecordAsync(
                userId,
                AuditActions.DocumentUploaded,
                AuditEntityNames.Document,
                result.Data.Id.ToString(),
                result.Data.Type,
                cancellationToken);
        }

        return result.Succeeded
            ? StatusCode(StatusCodes.Status201Created, result)
            : ToError(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.Beneficiary)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var result = await service.DeleteAsync(id, userId, GetRoles(), cancellationToken);
        if (result.Succeeded)
        {
            await AuditAsync(userId, AuditActions.DocumentDeleted, id, null, cancellationToken);
        }

        return result.Succeeded ? Ok(result) : ToError(result);
    }

    [HttpGet("cases/{caseId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DocumentDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DocumentDto>>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DocumentDto>>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListAsync(Guid caseId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var result = await service.ListAsync(caseId, userId, GetRoles(), cancellationToken);
        return result.Succeeded ? Ok(result) : ToError(result);
    }

    [HttpPost("{id:guid}/verify")]
    [Authorize(Roles = AppRoles.DocumentReviewer)]
    [ProducesResponseType(typeof(ApiResponse<DocumentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<DocumentDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<DocumentDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> VerifyAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var result = await service.VerifyAsync(id, userId, GetRoles(), cancellationToken);
        if (result.Succeeded)
        {
            await AuditAsync(userId, AuditActions.DocumentVerified, id, null, cancellationToken);
        }

        return result.Succeeded ? Ok(result) : ToError(result);
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = AppRoles.DocumentReviewer)]
    [ProducesResponseType(typeof(ApiResponse<DocumentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<DocumentDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<DocumentDto>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectAsync(
        Guid id,
        [FromBody] RejectDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var result = await service.RejectAsync(id, userId, GetRoles(), request.Reason, cancellationToken);
        if (result.Succeeded)
        {
            // The rejection reason is not copied into the audit record; only the outcome is stored.
            await AuditAsync(userId, AuditActions.DocumentRejected, id, null, cancellationToken);
        }

        return result.Succeeded ? Ok(result) : ToError(result);
    }

    [HttpGet("{id:guid}/file")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var result = await service.OpenAsync(id, userId, GetRoles(), cancellationToken);
        if (!result.Succeeded || result.Data is null) return ToError(result);

        // FR-DOC-9: every authorized document view is audited. Only the document id and the actor
        // are recorded; names printed on the proof and the file contents never reach the audit log.
        await AuditAsync(userId, AuditActions.DocumentFileDownloaded, id, null, cancellationToken);

        logger.LogInformation("Document {DocumentId} viewed by user {UserId}", id, userId);

        return File(result.Data.Content, result.Data.ContentType, result.Data.FileName);
    }

    private Task AuditAsync(
        string actorId,
        string action,
        Guid documentId,
        string? outcome,
        CancellationToken cancellationToken) =>
        auditTrail.RecordAsync(
            actorId,
            action,
            AuditEntityNames.Document,
            documentId.ToString(),
            outcome,
            cancellationToken);

    private IActionResult ToError<T>(ApiResponse<T> result)
    {
        var message = result.Message ?? string.Empty;
        if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
            return NotFound(result);
        if (message.Contains("not authorized", StringComparison.OrdinalIgnoreCase)
            || message.StartsWith("Only the", StringComparison.OrdinalIgnoreCase))
            return StatusCode(StatusCodes.Status403Forbidden, result);
        return BadRequest(result);
    }

    private string? GetUserId() =>
        User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? User.FindFirst("sub")?.Value
        ?? User.FindFirst("nameid")?.Value;

    private IReadOnlyCollection<string> GetRoles() =>
        User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToList();
}
