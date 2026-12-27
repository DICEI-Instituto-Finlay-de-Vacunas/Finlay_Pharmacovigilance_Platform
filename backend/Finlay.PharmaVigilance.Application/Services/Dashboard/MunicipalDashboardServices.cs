using Finlay.PharmaVigilance.Application.Helpers;
using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.IRepository;
using Finlay.PharmaVigilance.Application.IServices;
using Finlay.PharmaVigilance.Application.IServices.Common;
using Finlay.PharmaVigilance.Application.IUnitOfWorkPattern;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Enum;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Finlay.PharmaVigilance.Application.Services;


public class MunicipalDashboardService : IMunicipalDashboardService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<MunicipalDashboardService> _logger;
    private readonly IUserContextService _userContextService;
    private readonly IMedicalAssignmentRepository _assignmentRepository;
    private readonly IVaccinationRepository _vaccinationRepository;
    private readonly IAdverseEventRepository _adverseEventRepository;

    public MunicipalDashboardService(
        IUnitOfWork unitOfWork,
        ILogger<MunicipalDashboardService> logger,
        IUserContextService userContextService,
        IMedicalAssignmentRepository assignmentRepository,
        IVaccinationRepository vaccinationRepository,
        IAdverseEventRepository adverseEventRepository
    )
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
        _userContextService = userContextService;
        _assignmentRepository = assignmentRepository;
        _vaccinationRepository = vaccinationRepository;
        _adverseEventRepository = adverseEventRepository;
    }
    public async Task<MunicipalDashboardOverviewDto> GetOverviewAsync()
    {

        var user = _userContextService.GetUserId();

        var sectionResponsible = await _unitOfWork.GetRepository<SectionResponsible>()
                                .FirstOrDefaultAsync(sr => sr.UserId == user)
                                ?? throw new UnauthorizedAccessException("Section Responsible not found for the current user.");

        var data = await _unitOfWork.GetRepository<AefiReport>()
                .GetAllByItems(ReportRules.InMunicipality(sectionResponsible.MunicipalityId))
                .GroupBy(r => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Submitted = g.Count(x => x.Status == ReportStatus.Submitted),
                    UnderReview = g.Count(x => x.Status == ReportStatus.UnderReview),
                    Completed = g.Count(x => x.Status == ReportStatus.Approved),
                    Rejected = g.Count(x => x.Status == ReportStatus.Rejected),
                    Reopened = g.Count(x => x.Status == ReportStatus.Reopened)
                })
                .FirstOrDefaultAsync();

        var query = _unitOfWork.GetRepository<MedicalReviewAssignment>()
    .GetAllByItems(a => a.MedicalReview != null);

        var queryData = await query
        .Select(a => new
        {
            a.AssignedAt,
            a.MedicalReview!.ReviewedAt,
            MunicipalityId = a.AefiReport.VaccinatedSubject.MunicipalityId
        })
        .Where(x => x.MunicipalityId == sectionResponsible.MunicipalityId)
        .ToListAsync();


        var avg = queryData.Count() > 0 ? queryData.Average(x => (x.ReviewedAt - x.AssignedAt).TotalHours) : 0;

        return new MunicipalDashboardOverviewDto
        {
            TotalReports = data?.Total ?? 0,
            PendingReports = data?.Submitted ?? 0,
            UnderReviewReports = data?.UnderReview ?? 0,
            CompletedReports = data?.Completed ?? 0,
            RejectedReports = data?.Rejected ?? 0,
            ReopenedReports = data?.Reopened ?? 0,
            AverageReviewTimeHours = avg,

            CompletionRate = (data == null || data.Total == 0)
                ? 0
                : (double)data.Completed * 100 / data.Total
        };
    }






    public async Task<MunicipalDashboardPerformanceDto> GetPerformanceAsync()
    {
        var user = _userContextService.GetUserId();

        var sectionResponsible = await _unitOfWork.GetRepository<SectionResponsible>()
            .FirstOrDefaultAsync(sr => sr.UserId == user)
            ?? throw new UnauthorizedAccessException("Section Responsible not found for the current user.");

        var doctorPerformance = await _assignmentRepository.GetDoctorPerformanceAsync(sectionResponsible.MunicipalityId);

        var totalCompletedReportsByHours = await _assignmentRepository.GetTimeHoursAsync(sectionResponsible.MunicipalityId);

        var municipalMetrics = await _assignmentRepository.GetMetrics(sectionResponsible.Id);

        return new MunicipalDashboardPerformanceDto
        {
            DoctorPerformances = doctorPerformance,
            TimeHours = totalCompletedReportsByHours,
            AverageAssignmentByReport = municipalMetrics.AverageAssignmentByReport,
            AverageReviewTimeHours = municipalMetrics.AverageReviewTimeHours,
            AverageAssignmentTimeHours = municipalMetrics.AverageAssignmentTimeHours

        };
    }

    public async Task<SectionResponsibleMunicipalDashboardDto> GetDashboardAsync(DashboardFilterDto filter)
    {
        var user = _userContextService.GetUserId();

        var sectionResponsible = await _unitOfWork.GetRepository<SectionResponsible>()
                                .FirstOrDefaultAsync(sr => sr.UserId == user)
                                ?? throw new UnauthorizedAccessException("Section Responsible not found for the current user.");

        var municipalityId = sectionResponsible.MunicipalityId;

        var vaccineData = await _vaccinationRepository.GetVaccineByFilter(municipalityId);

        var symptomData = await _adverseEventRepository.GetSymptomFilter(municipalityId);

        var distributionData = await _adverseEventRepository.GetSeverityDistribution(municipalityId);

        var seriousData = await _adverseEventRepository.GetSeriousDataAsync(municipalityId);



        var timeline = await GetTimelineAsync(municipalityId, filter.Period);

        return new SectionResponsibleMunicipalDashboardDto
        {
            TopVaccines = vaccineData,
            TopSymptoms = symptomData,
            SeverityDistribution = distributionData,
            ReportsTimeline = timeline,
            TotalDeaths = seriousData.ResultedInDeath,
            TotalEmergencyRoom = seriousData.WentToEmergencyRoom,
            TotalPermanentDisability = seriousData.PermanentDisability,
            TotalWasHospitalized = seriousData.WasHospitalized,
            TotalVisitedDoctor = seriousData.VisitedDoctor,
            TotalAnomaly = seriousData.Anomaly,
            TotalNoComplications = seriousData.NoComplications
        };

    }


    /// <summary>Reports received per day, week or month, including the periods with none.</summary>
    private async Task<List<ReportsTimelineDto>> GetTimelineAsync(int municipalityId, string? period)
    {
        var today = CubaTime.Today;
        var spanish = System.Globalization.CultureInfo.GetCultureInfo("es-ES");
        var periods = period switch
        {
            "7d" => Enumerable.Range(0, 7).Select(n => today.AddDays(n - 6))
                .Select(d => (From: d, To: d.AddDays(1), Label: d.ToString("ddd d", spanish))),
            "1m" => Enumerable.Range(0, 4).Select(n => today.AddDays(7 * (n - 4) + 1))
                .Select(d => (From: d, To: d.AddDays(7), Label: $"{d:d/M} a {d.AddDays(6):d/M}")),
            _ => Enumerable.Range(0, period switch { "3m" => 3, "1y" => 12, _ => 6 })
                .Select(n => new DateTime(today.Year, today.Month, 1).AddMonths(-n)).Reverse()
                .Select(d => (From: d, To: d.AddMonths(1), Label: d.ToString("MMM yyyy", spanish)))
        };
        var list = periods.ToList();
        var from = list[0].From;

        var received = await _unitOfWork.GetRepository<AefiReport>()
            .GetAllByItems(ReportRules.InMunicipality(municipalityId), r => r.CreatedAt >= from)
            .Select(r => r.CreatedAt)
            .ToListAsync();

        return list.Select(p => new ReportsTimelineDto
        {
            Label = p.Label,
            TotalReports = received.Count(d => d >= p.From && d < p.To)
        }).ToList();
    }
}