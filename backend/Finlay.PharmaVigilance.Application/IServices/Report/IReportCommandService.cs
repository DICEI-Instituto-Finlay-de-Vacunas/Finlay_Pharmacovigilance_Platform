using Finlay.PharmaVigilance.Application.DTO;

namespace Finlay.PharmaVigilance.Application.IServices;

public interface IReportCommandService
{
    /// <summary>The report already stored with that key, if any: a retry never creates another one.</summary>
    Task<CreateReportResponseDto?> FindByKeyAsync(string idempotencyKey);

    Task<CreateReportResponseDto> CreatePublicReportAsync(PublicAefiReportDto dto, string idempotencyKey, bool senderVerified);

    /// <summary>A reviewer types a report received on paper or by phone.</summary>
    Task<CreateReportResponseDto> CreateStaffReportAsync(StaffReportDto dto, string idempotencyKey);

    /// <summary>Details added later from the same phone, which is the only one that knows the key.</summary>
    Task AddDetailsAsync(ComplementDto dto, string idempotencyKey);

    /// <summary>An administrator sends an unassigned report to a municipal head.</summary>
    Task RouteAsync(Guid reportId, Guid sectionResponsibleId);
}
