using Finlay.PharmaVigilance.Application.DTO;

namespace Finlay.PharmaVigilance.Application.IServices;

public interface IMedicalReviewAssignmentCommandService
{
    /// <param name="replace">Take the report from a reviewer who does not answer.</param>
    Task AssignAsync(MedicalReviewAssignmentDTO dto, bool replace);
    Task DeleteAsync(Guid assignmentId);
}
