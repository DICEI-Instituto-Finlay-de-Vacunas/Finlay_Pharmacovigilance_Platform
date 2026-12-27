using Finlay.PharmaVigilance.Api.Common;
using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finlay.PharmaVigilance.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportController(
    IReportQueryService queries,
    IReportCommandService commands,
    ICaptchaService captcha,
    AbuseGuard guard) : ControllerBase
{
    private const string KeyHeader = "Idempotency-Key";

    /// <summary>Sends a report. Repeating the call with the same key returns the first answer.</summary>
    [HttpPost("createPublic")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> CreatePublicReport(
        [FromBody] PublicAefiReportDto dto, [FromHeader(Name = KeyHeader)] string key)
    {
        // First of all: the captcha of a retry is already used up.
        if (await commands.FindByKeyAsync(key) is { } existing)
            return Created(existing);

        if (!string.IsNullOrEmpty(dto.Website))
            return AbuseGuard.CaptchaRejected();

        var check = await captcha.VerifyAsync(dto.Token);
        if (check == CaptchaResult.Rejected)
            return AbuseGuard.CaptchaRejected();
        if (check == CaptchaResult.Unavailable && !guard.AllowsReport(HttpContext))
            return AbuseGuard.TooMany(HttpContext);

        return Created(await commands.CreatePublicReportAsync(dto, key, senderVerified: check == CaptchaResult.Valid));
    }

    /// <summary>Details added later from the phone that sent the report: the key is only there.</summary>
    [HttpPost("complement")]
    [AllowAnonymous]
    public async Task<IActionResult> AddDetails([FromBody] ComplementDto dto, [FromHeader(Name = KeyHeader)] string key)
    {
        if (!guard.AllowsLookup(HttpContext))
            return AbuseGuard.TooMany(HttpContext);
        await commands.AddDetailsAsync(dto, key);
        return NoContent();
    }

    /// <summary>How far a report has got. It never returns data of the person.</summary>
    [HttpGet("get-report")]
    [AllowAnonymous]
    public async Task<ActionResult<ReportStatusPublicDto>> GetPublicStatus([FromQuery] string notificationNumber)
    {
        if (!guard.AllowsLookup(HttpContext))
            return AbuseGuard.TooMany(HttpContext);
        return await queries.GetPublicStatusAsync(notificationNumber);
    }

    [HttpPost("staff")]
    [Authorize(Roles = "MedicalReviewer")]
    public async Task<IActionResult> CreateStaffReport(
        [FromBody] StaffReportDto dto, [FromHeader(Name = KeyHeader)] string key) =>
        Created(await commands.CreateStaffReportAsync(dto, key));

    [HttpGet("reviewer")]
    [Authorize(Roles = "MedicalReviewer")]
    public Task<PagedResultDto<ReportListItemDto>> GetForReviewer(
        [FromQuery] PagedRequestDto paged, [FromQuery] ReportListFilter filter) => queries.GetForReviewerAsync(paged, filter);

    [HttpGet("reviewer/{reportId:guid}")]
    [Authorize(Roles = "MedicalReviewer")]
    public Task<ReportDetailDto> GetDetailForReviewer(Guid reportId) => queries.GetDetailForReviewerAsync(reportId);

    [HttpGet("municipal")]
    [Authorize(Roles = "SectionResponsible")]
    public Task<PagedResultDto<ReportListItemDto>> GetForMunicipalHead(
        [FromQuery] PagedRequestDto paged, [FromQuery] ReportListFilter filter) => queries.GetForMunicipalHeadAsync(paged, filter);

    [HttpGet("municipal/{reportId:guid}")]
    [Authorize(Roles = "SectionResponsible")]
    public Task<ReportDetailDto> GetDetailForMunicipalHead(Guid reportId) => queries.GetDetailForMunicipalHeadAsync(reportId);

    /// <summary>Reports of a municipality without a municipal head, or whose municipality is not known.</summary>
    [HttpGet("unassigned")]
    [Authorize(Roles = "Admin")]
    public Task<PagedResultDto<ReportListItemDto>> GetUnassigned([FromQuery] PagedRequestDto paged) => queries.GetUnassignedAsync(paged);

    [HttpPost("{reportId:guid}/route")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RouteToMunicipalHead(Guid reportId, [FromBody] RouteReportDto dto)
    {
        await commands.RouteAsync(reportId, dto.SectionResponsibleId);
        return NoContent();
    }

    [HttpGet("admin/summary")]
    [Authorize(Roles = "Admin")]
    public Task<PagedResultDto<ReportSummaryAdminDto>> GetReportsSummaryAdmin(
        [FromQuery] PagedRequestDto paged, [FromQuery] string? vaccineName, [FromQuery] string? provinceName,
        [FromQuery] string? severity, [FromQuery] string? reportStatus) =>
        queries.GetFilter(paged, vaccineName, provinceName, severity, reportStatus);

    [HttpGet("admin/detail")]
    [Authorize(Roles = "Admin")]
    public Task<ReportDetailAdminDto> GetReportDetailAdmin(Guid reportId) => queries.GetReportDetailAdmin(reportId);

    /// <summary>Who saw, changed or closed a report, and when.</summary>
    [HttpGet("{reportId:guid}/trail")]
    [Authorize(Roles = "Admin")]
    public Task<IReadOnlyList<TrailItemDto>> GetTrail(Guid reportId) => queries.GetTrailAsync(reportId);

    private ObjectResult Created(CreateReportResponseDto report) =>
        StatusCode(StatusCodes.Status201Created, new { data = report });
}
