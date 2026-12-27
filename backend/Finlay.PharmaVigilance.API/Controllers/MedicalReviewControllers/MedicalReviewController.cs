using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Finlay.PharmaVigilance.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("GeneralQuery")]
public class MedicalReviewController(IMedicalReviewCommandService reviews) : ControllerBase
{
    /// <summary>
    /// Closes a report. 409 means that the report changed since the version the reviewer had.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "MedicalReviewer")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateMedicalReview(
        [FromBody] MedicalReviewDto dto, [FromHeader(Name = "Idempotency-Key")] string? key)
    {
        await reviews.CreateAsync(dto, key);
        return StatusCode(StatusCodes.Status201Created, new { reportId = dto.ReportId });
    }

    [HttpDelete]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteMedicalReview(Guid id)
    {
        await reviews.DeleteAsync(id);
        return NoContent();
    }
}
