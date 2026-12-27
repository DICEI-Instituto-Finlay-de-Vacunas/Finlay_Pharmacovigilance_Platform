using Finlay.PharmaVigilance.Application.DTO;

namespace Finlay.PharmaVigilance.Application.IServices;

public interface IMedicalReviewCommandService
{
    Task CreateAsync(MedicalReviewDto dto, string? idempotencyKey);
    Task DeleteAsync(Guid medicalReviewId);
}
