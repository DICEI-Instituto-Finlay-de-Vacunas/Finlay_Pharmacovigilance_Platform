using System.Linq.Expressions;
using MapsterMapper;
using Mapster;
using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.Helpers;
using Finlay.PharmaVigilance.Application.IRepository;
using Finlay.PharmaVigilance.Application.IServices;
using Finlay.PharmaVigilance.Application.IServices.Common;
using Finlay.PharmaVigilance.Application.IUnitOfWorkPattern;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Enum;
using Finlay.PharmaVigilance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Application.Services;

public class ReportQueryService(
    IUnitOfWork unitOfWork,
    IMapper mapper,
    IUserContextService currentUser,
    IAuditTrail trail,
    IReportRepository reports) : IReportQueryService
{
    private static readonly ReportStatus[] Closed = [ReportStatus.Approved, ReportStatus.Rejected, ReportStatus.Closed];

    public async Task<ReportStatusPublicDto> GetPublicStatusAsync(string notificationNumber)
    {
        var code = NotificationNumberGenerator.Normalize(notificationNumber);
        return await reports.GetAllByItems(r => r.NotificationNumber == code)
            .Select(r => new ReportStatusPublicDto
            {
                NotificationNumber = r.NotificationNumber,
                Status = r.Status,
                ReceivedAt = r.CreatedAt,
                AssignedAt = r.MedicalReviewAssignments.Max(a => (DateTime?)a.AssignedAt),
                ReviewedAt = r.MedicalReviewAssignments.Max(a => (DateTime?)a.MedicalReview!.ReviewedAt)
            })
            .FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException("No encontramos un reporte con ese código. Revise las letras.");
    }

    // ---------- Reviewer ----------

    public async Task<PagedResultDto<ReportListItemDto>> GetForReviewerAsync(PagedRequestDto paged, ReportListFilter filter)
    {
        var me = await CurrentReviewerAsync();
        var status = filter.State == "done" ? ReviewAssignmentStatus.Completed : ReviewAssignmentStatus.Pending;

        var query = filter.State == "all"
            ? reports.GetAllByItems(r => r.MedicalReviewAssignments.Any(a => a.MedicalReviewerId == me.Id
                && (a.Status == ReviewAssignmentStatus.Pending || a.Status == ReviewAssignmentStatus.Completed)))
            : reports.GetAllByItems(r => r.MedicalReviewAssignments.Any(a => a.MedicalReviewerId == me.Id && a.Status == status));

        return await ListAsync(query, paged, filter);
    }

    public async Task<ReportDetailDto> GetDetailForReviewerAsync(Guid reportId)
    {
        var me = await CurrentReviewerAsync();
        return await DetailAsync(r => r.Id == reportId && r.MedicalReviewAssignments.Any(a => a.MedicalReviewerId == me.Id
                && (a.Status == ReviewAssignmentStatus.Pending || a.Status == ReviewAssignmentStatus.Completed)))
            ?? throw new KeyNotFoundException("Este reporte no está asignado a usted.");
    }

    // ---------- Municipal head ----------

    public async Task<PagedResultDto<ReportListItemDto>> GetForMunicipalHeadAsync(PagedRequestDto paged, ReportListFilter filter)
    {
        var me = await CurrentHeadAsync();
        var query = reports.GetAllByItems(ReportRules.InMunicipality(me.MunicipalityId), r => r.Status != ReportStatus.Draft);

        var now = CubaTime.Now;
        query = filter.State switch
        {
            "unassigned" => query.Where(NeedsReviewer),
            "assigned" => query.Where(r => r.MedicalReviewAssignments.Any(a => a.Status == ReviewAssignmentStatus.Pending)),
            "late" => query.Where(IsLateAt(now)),
            "done" => query.Where(r => Closed.Contains(r.Status)),
            "all" => query,
            _ => query.Where(r => !Closed.Contains(r.Status))
        };

        return await ListAsync(query, paged, filter);
    }

    public async Task<ReportDetailDto> GetDetailForMunicipalHeadAsync(Guid reportId)
    {
        var me = await CurrentHeadAsync();
        return await DetailAsync(ReportRules.InMunicipality(me.MunicipalityId), r => r.Id == reportId)
            ?? throw new KeyNotFoundException("Este reporte no es de su municipio.");
    }

    private static readonly Expression<Func<AefiReport, bool>> NeedsReviewer = r =>
        !Closed.Contains(r.Status) && !r.MedicalReviewAssignments.Any(a => a.Status == ReviewAssignmentStatus.Pending);

    /// <summary>Same limits as ReportRules.DueAt and ReportRules.AssignBefore.</summary>
    private static Expression<Func<AefiReport, bool>> IsLateAt(DateTime now)
    {
        DateTime oneDay = now.AddHours(-24), threeDays = now.AddDays(-3), sevenDays = now.AddDays(-7);
        return r => !Closed.Contains(r.Status) && (
            r.MedicalReviewAssignments.Any(a => a.Status == ReviewAssignmentStatus.Pending)
                ? r.MedicalReviewAssignments.Any(a => a.Status == ReviewAssignmentStatus.Pending && (a.AssignedAt < sevenDays
                    || (a.AssignedAt < oneDay && r.AdverseEvents.Any(e => e.IsWarningSign
                        || e.SeverityLevel == SeverityLevel.Serious || e.CurrentStatus == PatientStatus.Fatal))))
                : r.CreatedAt < threeDays || (r.CreatedAt < oneDay && r.AdverseEvents.Any(e => e.IsWarningSign
                        || e.SeverityLevel == SeverityLevel.Serious || e.CurrentStatus == PatientStatus.Fatal)));
    }

    // ---------- Administrator ----------

    public Task<PagedResultDto<ReportListItemDto>> GetUnassignedAsync(PagedRequestDto paged)
    {
        var heads = unitOfWork.GetRepository<SectionResponsible>().GetAll();
        var query = reports.GetAllByItems(r => !Closed.Contains(r.Status)
            && !r.Alerts.Any(a => a.IsActive)
            && !heads.Any(h => h.MunicipalityId == r.VaccinatedSubject.MunicipalityId));
        return ListAsync(query, paged, new ReportListFilter());
    }

    public async Task<PagedResultDto<ReportSummaryAdminDto>> GetFilter(
        PagedRequestDto paged, string? vaccineName, string? provinceName, string? severity, string? reportStatus)
    {
        var query = reports.GetByFilter(vaccineName, provinceName, severity, reportStatus);
        var total = await query.CountAsync();
        var items = await query.OrderByDescending(r => r.CreatedAt)
            .Skip((paged.PageNumber - 1) * paged.PageSize).Take(paged.PageSize)
            .AsNoTracking()
            .ProjectToType<ReportSummaryAdminDto>(mapper.Config)
            .ToListAsync();
        return Page(items, total, paged);
    }

    public async Task<ReportDetailAdminDto> GetReportDetailAdmin(Guid reportId)
    {
        var report = await reports.GetAllByItems(r => r.Id == reportId)
            .AsNoTracking()
            .ProjectToType<ReportDetailAdminDto>(mapper.Config)
            .FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException("Ese reporte no existe.");
        await trail.ViewedAsync(reportId);
        return report;
    }

    public async Task<IReadOnlyList<TrailItemDto>> GetTrailAsync(Guid reportId) =>
        await unitOfWork.GetRepository<AuditLog>().GetAllByItems(a => a.AefiReportId == reportId)
            .OrderByDescending(a => a.CreatedAt).Take(500)
            .Select(a => new TrailItemDto(a.CreatedAt, a.UserName, a.Action, a.EntityName, a.Details))
            .ToListAsync();

    // ---------- Shared ----------

    private static async Task<PagedResultDto<ReportListItemDto>> ListAsync(
        IQueryable<AefiReport> query, PagedRequestDto paged, ReportListFilter filter)
    {
        if (filter.Urgent)
            query = query.Where(ReportRules.IsUrgent);

        if (!string.IsNullOrWhiteSpace(filter.VaccineName))
            query = query.Where(r => r.Vaccinations.Any(v => v.Vaccine!.Name == filter.VaccineName));

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // Names and phones are stored encrypted, so they are compared here. The list is only that of
            // one reviewer or one municipality.
            var text = NameNormalizer.Normalize(filter.Search.Trim());
            var code = NotificationNumberGenerator.Normalize(filter.Search);
            var people = await query
                .Select(r => new { r.Id, r.NotificationNumber, r.VaccinatedSubject.FullName, r.Reporter.PhoneNumber }).ToListAsync();
            var found = people.Where(p => p.NotificationNumber.Contains(code)
                    || (p.FullName is not null && NameNormalizer.Normalize(p.FullName).Contains(text))
                    || (p.PhoneNumber is not null && p.PhoneNumber.Contains(filter.Search.Trim())))
                .Select(p => p.Id).ToList();
            query = query.Where(r => found.Contains(r.Id));
        }

        var total = await query.CountAsync();
        var page = Math.Max(1, paged.PageNumber);

        // The most serious and the oldest first.
        var rows = await query.AsNoTracking()
            .OrderByDescending(r => r.AdverseEvents.Any(e => e.IsWarningSign
                || e.SeverityLevel == SeverityLevel.Serious || e.CurrentStatus == PatientStatus.Fatal))
            .ThenBy(r => r.CreatedAt).ThenBy(r => r.Id)
            .Skip((page - 1) * paged.PageSize).Take(paged.PageSize)
            .AsSplitQuery()
            .Include(r => r.VaccinatedSubject).ThenInclude(s => s.Municipality).ThenInclude(m => m!.Province)
            .Include(r => r.Vaccinations).ThenInclude(v => v.Vaccine)
            .Include(r => r.AdverseEvents).ThenInclude(e => e.Symptom)
            .Include(r => r.MedicalReviewAssignments).ThenInclude(a => a.MedicalReviewer).ThenInclude(m => m.User)
            .ToListAsync();

        return Page(rows.Select(ToListItem).ToList(), total, paged);
    }

    private static ReportListItemDto ToListItem(AefiReport r)
    {
        var urgent = IsUrgent(r);
        var assignment = CurrentAssignment(r);
        var due = assignment is null
            ? ReportRules.AssignBefore(r.CreatedAt, urgent)
            : ReportRules.DueAt(assignment.AssignedAt, urgent);
        var open = !Closed.Contains(r.Status);
        return new ReportListItemDto
        {
            Id = r.Id,
            NotificationNumber = r.NotificationNumber,
            Version = r.Version,
            Status = r.Status,
            Source = r.Source,
            ReceivedAt = r.CreatedAt,
            PatientName = r.VaccinatedSubject.FullName,
            AgeMonths = AgeMonths(r.VaccinatedSubject),
            Gender = r.VaccinatedSubject.Gender,
            MunicipalityName = r.VaccinatedSubject.Municipality?.Name,
            ProvinceName = r.VaccinatedSubject.Municipality?.Province.Name,
            Vaccines = r.Vaccinations.Select(v => v.Vaccine?.Name ?? v.ReportedVaccine).ToList(),
            Events = r.AdverseEvents.Select(e => e.ReportedAs ?? e.Symptom?.Name).ToList(),
            IsUrgent = urgent,
            PrefersCall = r.PrefersCall,
            SenderVerified = r.SenderVerified,
            ReviewerName = assignment?.MedicalReviewer.User.UserName,
            AssignedAt = assignment?.AssignedAt,
            DueAt = open ? due : null,
            IsLate = open && CubaTime.Now > due
        };
    }

    private async Task<ReportDetailDto?> DetailAsync(params Expression<Func<AefiReport, bool>>[] which)
    {
        var r = await reports.GetAllByItems(which)
            .AsNoTracking().AsSplitQuery()
            .Include(x => x.VaccinatedSubject).ThenInclude(s => s.Municipality).ThenInclude(m => m!.Province)
            .Include(x => x.Reporter)
            .Include(x => x.Vaccinations).ThenInclude(v => v.Vaccine)
            .Include(x => x.Vaccinations).ThenInclude(v => v.Lot)
            .Include(x => x.Vaccinations).ThenInclude(v => v.VaccinationCenter)
            .Include(x => x.AdverseEvents).ThenInclude(e => e.Symptom)
            .Include(x => x.MedicalReviewAssignments).ThenInclude(a => a.MedicalReviewer).ThenInclude(m => m.User)
            .Include(x => x.MedicalReviewAssignments).ThenInclude(a => a.MedicalReview)
            .Include(x => x.Contributions)
            .FirstOrDefaultAsync();
        if (r is null)
            return null;

        await trail.ViewedAsync(r.Id);

        var urgent = IsUrgent(r);
        var assignment = CurrentAssignment(r);
        var s = r.VaccinatedSubject;

        return new ReportDetailDto
        {
            Id = r.Id,
            NotificationNumber = r.NotificationNumber,
            Version = r.Version,
            Status = r.Status,
            Source = r.Source,
            ReportDate = r.ReportDate,
            ReceivedAt = r.CreatedAt,
            Narrative = r.Narrative,
            PrefersCall = r.PrefersCall,
            SenderVerified = r.SenderVerified,
            IsUrgent = urgent,
            Subject = new(s.FullName, s.IdentityNumber?.Value, AgeMonths(s), s.Gender, s.IsPregnant, s.MunicipalityId,
                s.Municipality?.Name, s.Municipality?.Province.Name, s.Address, s.PhoneNumber, s.Email,
                s.CurrentMedications, s.Allergies, s.MedicalHistory),
            Reporter = new(r.Reporter.FullName, r.Reporter.ReporterRelationship, r.Reporter.PhoneNumber, r.Reporter.Email,
                r.Reporter.ProfessionalLicense, r.Reporter.Institution),
            Vaccinations = r.Vaccinations.OrderBy(v => v.AdministrationDate).ThenBy(v => v.Id).Select(v =>
                new ReportDetailDto.VaccinationDetail(v.Id, v.VaccineId, v.Vaccine?.Name, v.ReportedVaccine, v.AdministrationDate,
                    v.DatePrecision, v.Lot?.LotNumber ?? v.ReportedLot, v.DoseNumber, v.Site,
                    v.VaccinationCenter?.Name ?? v.ReportedCenter)).ToList(),
            Events = r.AdverseEvents.OrderByDescending(e => e.IsWarningSign).ThenBy(e => e.Id).Select(e =>
                new ReportDetailDto.EventDetail(e.Id, e.ReportedAs, e.IsWarningSign, e.SymptomId, e.Symptom?.Name, e.Description,
                    e.StartDate, e.FinishDate, e.CurrentStatus, e.Intensity, e.SeverityLevel, e.VisitedDoctor,
                    e.WentToEmergencyRoom, e.WasHospitalized, e.PermanentDisability, e.Anomaly, e.ResultedInDeath, e.DeathDate,
                    e.LaboratoryResults, e.MedDRACode, e.RetClassification)).ToList(),
            Contributions = r.Contributions.OrderBy(c => c.CreatedAt).Select(c =>
                new ReportDetailDto.ContributionDto(c.ItemId, c.Field, c.Value, c.Origin, c.ContributorName, c.CreatedAt)).ToList(),
            Assignment = assignment is null ? null : new(assignment.MedicalReviewerId, assignment.MedicalReviewer.User.UserName,
                assignment.AssignedAt, ReportRules.DueAt(assignment.AssignedAt, urgent),
                assignment.Status == ReviewAssignmentStatus.Pending && CubaTime.Now > ReportRules.DueAt(assignment.AssignedAt, urgent),
                assignment.Status),
            Review = assignment?.MedicalReview is { } review
                ? new(review.Causality, review.ClinicalSignificance, review.ReviewedAt) : null
        };
    }

    private static bool IsUrgent(AefiReport r) => r.AdverseEvents.Any(e => e.GetPriority() == ReportPriority.High);

    private static MedicalReviewAssignment? CurrentAssignment(AefiReport r) => r.MedicalReviewAssignments
        .Where(a => a.Status is ReviewAssignmentStatus.Pending or ReviewAssignmentStatus.Completed)
        .MaxBy(a => a.AssignedAt);

    private static int? AgeMonths(VaccinatedSubject s) =>
        s.ReportedAgeMonths ?? (s.IdentityNumber is null ? null : s.IdentityNumber.Age * 12);

    private static PagedResultDto<T> Page<T>(List<T> items, int total, PagedRequestDto paged) => new()
    {
        Items = items,
        TotalCount = total,
        PageNumber = Math.Max(1, paged.PageNumber),
        PageSize = paged.PageSize,
        NextPageUrl = null,
        PreviousPageUrl = null
    };

    private async Task<MedicalReviewer> CurrentReviewerAsync()
    {
        var userId = currentUser.GetUserId();
        return await unitOfWork.GetRepository<MedicalReviewer>().FirstOrDefaultAsync(m => m.UserId == userId)
            ?? throw new UnauthorizedAccessException("User is not a medical reviewer.");
    }

    private async Task<SectionResponsible> CurrentHeadAsync()
    {
        var userId = currentUser.GetUserId();
        return await unitOfWork.GetRepository<SectionResponsible>().FirstOrDefaultAsync(m => m.UserId == userId)
            ?? throw new UnauthorizedAccessException("User is not a section responsible.");
    }
}
