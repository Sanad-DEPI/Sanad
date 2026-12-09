using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SANAD.Application.Common;
using SANAD.Application.Features.Donations;

namespace SANAD.API.Controllers;

[ApiController]
[Route("api/donation-categories")]
public sealed class DonationCategoriesController(IDonationService donationService) : ControllerBase
{
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DonationCategoryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken)
    {
        var categories = await donationService.ListCategoriesAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<DonationCategoryDto>>.Ok(categories));
    }
}
