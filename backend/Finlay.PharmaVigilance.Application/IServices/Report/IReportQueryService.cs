using Finlay.PharmaVigilance.Application.DTO;

namespace Finlay.PharmaVigilance.Application.IServices;

public interface IReportQueryService
{
    Task<ReportStatusPublicDto> GetPublicStatusAsync(string notificationNumber);

    Task<PagedResultDto<ReportListItemDto>> GetForReviewerAsync(PagedRequestDto paged, ReportListFilter filter);
    Task<ReportDetailDto> GetDetailForReviewerAsync(Guid reportId);

    Task<PagedResultDto<ReportListItemDto>> GetForMunicipalHeadAsync(PagedRequestDto paged, ReportListFilter filter);
    Task<ReportDetailDto> GetDetailForMunicipalHeadAsync(Guid reportId);

    /// <summary>Reports whose municipality is unknown or has no municipal head.</summary>
    Task<PagedResultDto<ReportListItemDto>> GetUnassignedAsync(PagedRequestDto paged);

    Task<PagedResultDto<ReportSummaryAdminDto>> GetFilter(
        PagedRequestDto paged, string? vaccineName, string? provinceName, string? severity, string? reportStatus);

    Task<ReportDetailAdminDto> GetReportDetailAdmin(Guid reportId);
    Task<IReadOnlyList<TrailItemDto>> GetTrailAsync(Guid reportId);
}
