using Finlay.PharmaVigilance.Application.Common;
using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.Helpers;
using Finlay.PharmaVigilance.Application.IServices;
using Finlay.PharmaVigilance.Application.IServices.Common;
using Finlay.PharmaVigilance.Application.IUnitOfWorkPattern;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Enum;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Application.Services;

public class MedicalReviewCommandService(
    IUnitOfWork unitOfWork,
    IUserContextService currentUser,
    ReportFields fields) : IMedicalReviewCommandService
{
    public async Task CreateAsync(MedicalReviewDto dto, string? idempotencyKey)
    {
        var userId = currentUser.GetUserId();
        var reviewer = await unitOfWork.GetRepository<MedicalReviewer>().FirstOrDefaultAsync(r => r.UserId == userId, default, r => r.User)
            ?? throw new UnauthorizedAccessException("User is not a medical reviewer.");

        // The answer to an earlier attempt was lost on the way: it is already done.
        if (idempotencyKey is not null && await unitOfWork.GetRepository<MedicalReview>()
                .GetAllByItems(m => m.IdempotencyKey == idempotencyKey && m.MedicalReviewAssignment.MedicalReviewerId == reviewer.Id)
                .AnyAsync())
            return;

        var assignment = await unitOfWork.GetRepository<MedicalReviewAssignment>()
            .FirstOrDefaultAsync(a => a.AefiReportId == dto.ReportId && a.MedicalReviewerId == reviewer.Id
                                      && a.Status == ReviewAssignmentStatus.Pending)
            ?? throw new UnauthorizedAccessException("Este reporte ya no está asignado a usted.");

        var report = await unitOfWork.GetRepository<AefiReport>().FirstOrDefaultAsync(r => r.Id == dto.ReportId, default,
                r => r.VaccinatedSubject, r => r.Reporter, r => r.Vaccinations, r => r.AdverseEvents)
            ?? throw new KeyNotFoundException("Ese reporte no existe.");

        if (dto.Version is not null && dto.Version != report.Version)
            throw new ConflictException("El reporte cambió mientras usted lo evaluaba. Revise los datos nuevos antes de cerrarlo.");

        var evaluated = dto.ClinicalMedicalReviews.ToDictionary(c => c.AdverseEventId);
        if (report.AdverseEvents.Any(e => !evaluated.ContainsKey(e.Id)) || evaluated.Count != report.AdverseEvents.Count)
            throw new ArgumentException("Hay que evaluar todos los síntomas del reporte.");

        await fields.ApplyAsync(report, dto.Completions, UserRole.MedicalReviewer.ToString(), reviewer.User);

        foreach (var adverseEvent in report.AdverseEvents)
        {
            var clinical = evaluated[adverseEvent.Id];
            adverseEvent.LaboratoryResults = clinical.LaboratoryResults;
            adverseEvent.MedDRACode = clinical.MedDRACode;
            adverseEvent.RetClassification = clinical.RetClassification;
        }

        var now = CubaTime.Now;
        var reviewedAt = dto.ReviewedAt is { } written ? CubaTime.Normalize(written) : now;

        assignment.Status = ReviewAssignmentStatus.Completed;
        report.Status = ReportStatus.Approved;
        report.Version++;

        await unitOfWork.GetRepository<MedicalReview>().CreateAsync(new MedicalReview
        {
            MedicalReviewAssignment = assignment,
            Causality = dto.Causality!.Value,
            ClinicalSignificance = dto.ClinicalSignificance!.Value,
            ReviewedAt = reviewedAt > now || reviewedAt < assignment.AssignedAt ? now : reviewedAt,
            IdempotencyKey = idempotencyKey
        });

        try
        {
            await unitOfWork.CompleteAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("El reporte cambió mientras usted lo evaluaba. Revise los datos nuevos antes de cerrarlo.");
        }
    }

    public async Task DeleteAsync(Guid medicalReviewId)
    {
        await unitOfWork.GetRepository<MedicalReview>().DeleteByIdAsync(medicalReviewId);
        await unitOfWork.CompleteAsync();
    }
}
