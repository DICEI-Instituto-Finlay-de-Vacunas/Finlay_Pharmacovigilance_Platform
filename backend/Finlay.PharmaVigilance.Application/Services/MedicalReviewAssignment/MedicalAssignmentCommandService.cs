using Finlay.PharmaVigilance.Application.Common;
using Finlay.PharmaVigilance.Application.Common.EventBus;
using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.Helpers;
using Finlay.PharmaVigilance.Application.IServices;
using Finlay.PharmaVigilance.Application.IServices.Common;
using Finlay.PharmaVigilance.Application.IUnitOfWorkPattern;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Enum;
using Finlay.PharmaVigilance.Domain.Events;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Application.Services;

public class MedicalReviewAssignmentCommandService(
    IUnitOfWork unitOfWork,
    IUserContextService currentUser,
    IEventBus notices) : IMedicalReviewAssignmentCommandService
{
    public async Task AssignAsync(MedicalReviewAssignmentDTO dto, bool replace)
    {
        var head = await CurrentHeadAsync();

        var report = await unitOfWork.GetRepository<AefiReport>()
            .GetAllByItems(ReportRules.InMunicipality(head.MunicipalityId), r => r.Id == dto.AefiReportId)
            .FirstOrDefaultAsync()
            ?? (await unitOfWork.GetRepository<AefiReport>().GetAllByItems(r => r.Id == dto.AefiReportId).AnyAsync()
                ? throw new UnauthorizedAccessException("Este reporte no es de su municipio.")
                : throw new KeyNotFoundException("Ese reporte no existe."));

        if (report.Status == ReportStatus.Draft)
            throw new InvalidOperationException("Antes hay que decidir si este reporte está repetido.");
        if (report.Status is ReportStatus.Approved or ReportStatus.Closed or ReportStatus.Rejected)
            throw new ConflictException("Este reporte ya está cerrado.");

        var reviewer = await unitOfWork.GetRepository<MedicalReviewer>()
            .FirstOrDefaultAsync(r => r.Id == dto.MedicalReviewerId, default, r => r.User)
            ?? throw new KeyNotFoundException("Ese médico no existe.");
        if (reviewer.MunicipalityId != head.MunicipalityId)
            throw new InvalidOperationException("El médico debe ser de su municipio.");

        var current = await unitOfWork.GetRepository<MedicalReviewAssignment>()
            .FirstOrDefaultAsync(a => a.AefiReportId == report.Id && a.Status == ReviewAssignmentStatus.Pending);

        if (current?.MedicalReviewerId == reviewer.Id)
            return; // a repeated click or a retry after losing the connection
        if (current is not null && !replace)
            throw new ConflictException("Otra persona ya asignó este reporte.");
        if (current is not null)
            current.Status = ReviewAssignmentStatus.Cancelled;

        await unitOfWork.GetRepository<MedicalReviewAssignment>().CreateAsync(new MedicalReviewAssignment
        {
            AefiReportId = report.Id,
            MedicalReviewerId = reviewer.Id,
            SectionResponsibleId = head.Id,
            AssignedAt = CubaTime.Now,
            Status = ReviewAssignmentStatus.Pending
        });
        report.Status = ReportStatus.UnderReview;
        report.Version++;

        await notices.PublishAsync(new ReviewerAssignedEvent
        {
            MedicalReviewerId = reviewer.Id,
            ReportNumber = report.NotificationNumber
        });

        try
        {
            await unitOfWork.CompleteAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("El reporte cambió a la vez. Actualice la lista y vuelva a intentarlo.");
        }
    }

    public async Task DeleteAsync(Guid assignmentId)
    {
        var head = await CurrentHeadAsync();
        var assignment = await unitOfWork.GetRepository<MedicalReviewAssignment>()
            .FirstOrDefaultAsync(a => a.Id == assignmentId, default, a => a.AefiReport)
            ?? throw new KeyNotFoundException("Esa asignación no existe.");

        if (!await unitOfWork.GetRepository<AefiReport>()
                .GetAllByItems(ReportRules.InMunicipality(head.MunicipalityId), r => r.Id == assignment.AefiReportId).AnyAsync())
            throw new UnauthorizedAccessException("Este reporte no es de su municipio.");
        if (assignment.Status != ReviewAssignmentStatus.Pending)
            throw new ConflictException("Esta asignación ya terminó.");

        assignment.Status = ReviewAssignmentStatus.Cancelled;
        assignment.AefiReport.Status = ReportStatus.Submitted;
        assignment.AefiReport.Version++;
        await unitOfWork.CompleteAsync();
    }

    private async Task<SectionResponsible> CurrentHeadAsync()
    {
        var userId = currentUser.GetUserId();
        return await unitOfWork.GetRepository<SectionResponsible>().FirstOrDefaultAsync(s => s.UserId == userId)
            ?? throw new UnauthorizedAccessException("User is not a section responsible.");
    }
}
