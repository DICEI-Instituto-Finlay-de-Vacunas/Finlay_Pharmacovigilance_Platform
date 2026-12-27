using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Finlay.PharmaVigilance.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("GeneralQuery")]
[Authorize(Roles = "SectionResponsible")]
public class MedicalReviewAssignmentController(IMedicalReviewAssignmentCommandService assignments) : ControllerBase
{
    [HttpPost("create")]
    public async Task<IActionResult> CreateAssignment([FromBody] MedicalReviewAssignmentDTO dto)
    {
        await assignments.AssignAsync(dto, replace: false);
        return StatusCode(StatusCodes.Status201Created);
    }

    /// <summary>Takes the report from a reviewer who does not answer and gives it to another one.</summary>
    [HttpPost("reassigned")]
    public async Task<IActionResult> Reassignment([FromBody] MedicalReviewAssignmentDTO dto)
    {
        await assignments.AssignAsync(dto, replace: true);
        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpDelete("delete")]
    public async Task<IActionResult> DeleteAssigment([FromQuery] Guid assignmentId)
    {
        await assignments.DeleteAsync(assignmentId);
        return NoContent();
    }
}
