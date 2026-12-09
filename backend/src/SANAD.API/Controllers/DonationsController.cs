using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Audit;
using SANAD.Application.Features.Donations;
using SANAD.Application.Features.Reports;
using SANAD.Domain.Constants;

namespace SANAD.API.Controllers;

/// <summary>
/// Donation checkout, donor history, guest giving and receipts.
/// A donor never selects a beneficiary case. Guest donations create no Donor account and no
/// donation category (FR-PAY-5, FR-ROLE-13) and are limited to the general fund.
/// </summary>
[ApiController]
[Route("api/donations")]
public sealed class DonationsController(
    IDonationService donationService,
    IDonationReceiptPdfRenderer receiptPdfRenderer,
    IAuditTrail auditTrail) : ControllerBase
{
    /// <summary>
    /// Starts a checkout for a signed-in donor. The donation is Pending; the gateway webhook
    /// confirms or fails it. Amount is limited by the configured donation limits and the category
    /// must be active. The response contains the hosted-checkout URL and the pending expiry.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.Donor)]
    [ProducesResponseType(typeof(ApiResponse<CreateDonationResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> CreateAsync([FromBody] CreateDonationRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<CreateDonationResponse>.Fail("Token has no user identifier."));
        }

        var result = await donationService.CreateAsync(userId, request, cancellationToken);
        if (result.Succeeded && result.Value is not null)
        {
            await auditTrail.RecordAsync(
                userId,
                AuditActions.DonationCreated,
                AuditEntityNames.Donation,
                result.Value.DonationId.ToString(),
                "Pending",
                cancellationToken);
        }

        return ToActionResult(result, StatusCodes.Status201Created);
    }

    /// <summary>
    /// Starts a general-fund checkout for a guest. No account is created and no category is
    /// accepted. The response includes the one-time receipt token; keep it to read the guest
    /// receipt after payment succeeds.
    /// </summary>
    [HttpPost("guest")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<GuestDonationResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> CreateGuestAsync(
        [FromBody] CreateGuestDonationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await donationService.CreateGuestAsync(request, cancellationToken);
        return ToActionResult(result, StatusCodes.Status201Created);
    }

    /// <summary>Lists the signed-in donor's own donations, newest first.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = AppRoles.Donor)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DonationDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListMineAsync(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<IReadOnlyList<DonationDto>>.Fail("Token has no user identifier."));
        }

        var donations = await donationService.ListMineAsync(userId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<DonationDto>>.Ok(donations));
    }

    /// <summary>
    /// Returns the receipt of one successful donation owned by the signed-in donor. Another
    /// donor's donation returns 404. A pending or failed donation returns 409.
    /// </summary>
    [HttpGet("{id:guid}/receipt")]
    [Authorize(Roles = AppRoles.Donor)]
    [ProducesResponseType(typeof(ApiResponse<DonationReceiptDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetReceiptAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<DonationReceiptDto>.Fail("Token has no user identifier."));
        }

        var result = await donationService.GetReceiptAsync(id, userId, cancellationToken);
        return ToActionResult(result, StatusCodes.Status200OK);
    }

    /// <summary>
    /// Returns one guest receipt when the request includes the token issued at guest checkout.
    /// A missing or wrong token and an unknown donation both return 404.
    /// </summary>
    [HttpGet("guest/{id:guid}/receipt")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<DonationReceiptDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetGuestReceiptAsync(
        Guid id,
        [FromQuery] string? token,
        CancellationToken cancellationToken)
    {
        var result = await donationService.GetGuestReceiptAsync(id, token ?? string.Empty, cancellationToken);
        return ToActionResult(result, StatusCodes.Status200OK);
    }

    /// <summary>
    /// Downloads the receipt of one successful donation owned by the signed-in donor as a PDF.
    /// The language comes from the lang query value (ar or en), then the Accept-Language header,
    /// and defaults to Arabic. The X-Report-Sha256 header carries the SHA-256 of the file.
    /// Errors use the same status codes as the JSON receipt.
    /// </summary>
    [HttpGet("{id:guid}/receipt/pdf")]
    [Authorize(Roles = AppRoles.Donor)]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, "application/pdf")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetReceiptPdfAsync(
        Guid id,
        [FromQuery] string? lang,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<DonationReceiptDto>.Fail("Token has no user identifier."));
        }

        var result = await donationService.GetReceiptAsync(id, userId, cancellationToken);
        return ToPdfResult(result, lang);
    }

    /// <summary>
    /// Downloads one guest receipt as a PDF when the request includes the token issued at guest
    /// checkout. A missing or wrong token and an unknown donation both return 404.
    /// </summary>
    [HttpGet("guest/{id:guid}/receipt/pdf")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, "application/pdf")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetGuestReceiptPdfAsync(
        Guid id,
        [FromQuery] string? token,
        [FromQuery] string? lang,
        CancellationToken cancellationToken)
    {
        var result = await donationService.GetGuestReceiptAsync(id, token ?? string.Empty, cancellationToken);
        return ToPdfResult(result, lang);
    }

    /// <summary>
    /// Manager and Treasurer view of donations. Results are paged; page is 1-based and pageSize is
    /// clamped to 1..100.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = AppRoles.Manager + "," + AppRoles.Treasurer)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DonationDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListAllAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var donations = await donationService.ListAllAsync(page, pageSize, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<DonationDto>>.Ok(donations));
    }

    [HttpPost("{id:guid}/refund")]
    [Authorize(Roles = AppRoles.Manager)]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> RefundAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<DonationDto>.Fail("Token has no user identifier."));
        }

        var result = await donationService.RefundAsync(id, cancellationToken);
        if (result.Succeeded)
        {
            await auditTrail.RecordAsync(
                userId,
                AuditActions.DonationRefundRequested,
                AuditEntityNames.Donation,
                id.ToString(),
                "RefundRequested",
                cancellationToken);
        }

        return ToActionResult(result, StatusCodes.Status200OK);
    }

    [HttpPost("{id:guid}/refund/resolve")]
    [Authorize(Roles = AppRoles.Manager + "," + AppRoles.Treasurer)]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> ResolveRefundAsync(
        Guid id,
        [FromBody] ResolveDonationRefundRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<DonationDto>.Fail("Token has no user identifier."));
        }

        var result = await donationService.ResolveRefundAsync(id, userId, request, cancellationToken);
        if (result.Succeeded)
        {
            await auditTrail.RecordAsync(
                userId,
                AuditActions.DonationRefundResolved,
                AuditEntityNames.Donation,
                id.ToString(),
                "RefundResolved",
                cancellationToken);
        }

        return ToActionResult(result, StatusCodes.Status200OK);
    }

    private IActionResult ToPdfResult(ServiceResult<DonationReceiptDto> result, string? lang)
    {
        if (!result.Succeeded || result.Value is null)
        {
            return ToActionResult(result, StatusCodes.Status200OK);
        }

        var language = ReportLanguageResolver.Resolve(lang, Request.Headers.AcceptLanguage.ToString());
        var bytes = receiptPdfRenderer.Render(result.Value, language);

        Response.Headers["X-Report-Sha256"] = Convert.ToHexStringLower(SHA256.HashData(bytes));
        return File(bytes, "application/pdf", $"receipt-{result.Value.ReceiptNumber}.pdf");
    }

    private string? GetUserId()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                     ?? User.FindFirst("sub")?.Value
                     ?? User.FindFirst("nameid")?.Value;

        return string.IsNullOrWhiteSpace(userId) ? null : userId;
    }

    private IActionResult ToActionResult<T>(ServiceResult<T> result, int successStatusCode)
    {
        if (result.Succeeded)
        {
            return StatusCode(successStatusCode, ApiResponse<T>.Ok(result.Value!));
        }

        var body = ApiResponse<T>.Fail(result.Error ?? "The request could not be completed.");
        return result.Status switch
        {
            ServiceStatus.Invalid => BadRequest(body),
            ServiceStatus.NotFound => NotFound(body),
            ServiceStatus.Conflict => Conflict(body),
            ServiceStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, body),
            ServiceStatus.Unavailable => StatusCode(StatusCodes.Status503ServiceUnavailable, body),
            _ => StatusCode(StatusCodes.Status500InternalServerError, body)
        };
    }
}
