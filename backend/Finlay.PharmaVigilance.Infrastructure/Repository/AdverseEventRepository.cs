using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.IRepository;
using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Infrastructure.Repository;

public class AdverseEventRepository : GenericRepository<AdverseEvent>, IAdverseEventRepository
{
    public AdverseEventRepository(FinlayDbContext context) : base(context) { }



    public async Task<IEnumerable<SymptomStatsDto>> GetSymptomFilter(int municipalityId)
    {
        var result = await _entity
            .Include(ad => ad.AefiReport)
            .Include(ad => ad.Symptom)
            .Where(ad => (ad.AefiReport.VaccinatedSubject.MunicipalityId == municipalityId || ad.AefiReport.Alerts.Any(a => a.IsActive && a.SectionResponsible.MunicipalityId == municipalityId)))
            .GroupBy(ad => ad.Symptom!.Name ?? ad.ReportedAs ?? "No informado")
            .Select(x => new SymptomStatsDto
            {
                SymptomName = x.Key,
                TotalReports = x.Select(vac => vac.AefiReport.Id).Distinct().Count()
            })
            .ToListAsync();


        return result;
    }

    public async Task<IEnumerable<SeverityDistributionDto>> GetSeverityDistribution(int municipalityId)
    {
        var result = await _entity
            .Include(ad => ad.AefiReport)
            .Where(ad => (ad.AefiReport.VaccinatedSubject.MunicipalityId == municipalityId || ad.AefiReport.Alerts.Any(a => a.IsActive && a.SectionResponsible.MunicipalityId == municipalityId)))
            .GroupBy(ad => ad.AefiReport.Id)
            .Select(g => new
            {
                MaxSeverity = g.Max(ad => ad.SeverityLevel)
            })
            .GroupBy(x => x.MaxSeverity)
            .Select(x => new SeverityDistributionDto
            {
                Severity = x.Key.ToString(),
                TotalReports = x.Count()
            })
            .ToListAsync();



        return result;
    }

    public async Task<SeriousDataDto> GetSeriousDataAsync(int municipalityId)
    {
        var result = await _entity
            .Where(ad => (ad.AefiReport.VaccinatedSubject.MunicipalityId == municipalityId || ad.AefiReport.Alerts.Any(a => a.IsActive && a.SectionResponsible.MunicipalityId == municipalityId)))
            .GroupBy(ad => 1)
            .Select(g => new SeriousDataDto
            {
                VisitedDoctor = g.Count(x => x.VisitedDoctor == true),
                WentToEmergencyRoom = g.Count(x => x.WentToEmergencyRoom == true),
                PermanentDisability = g.Count(x => x.PermanentDisability == true),
                Anomaly = g.Count(x => x.Anomaly == true),
                WasHospitalized = g.Count(x => x.WasHospitalized == true),
                ResultedInDeath = g.Count(x => x.ResultedInDeath == true),
                NoComplications = g.Count(x => x.NoComplications == true)
            })
            .FirstOrDefaultAsync() ?? new SeriousDataDto();

        return result;
    }






    public async Task<IEnumerable<SymptomDistributionDto>> GetSymptomDistributionAsync()
    {
        var data = await _entity
            .GroupBy(e => e.Symptom!.Name ?? e.ReportedAs ?? "No informado")
            .Select(g => new
            {
                SymptomName = g.Key,
                Count = g.Count()
            })
            .ToListAsync();

        var total = data.Sum(x => x.Count);

        var result = data
            .Select(x => new SymptomDistributionDto
            {
                SymptomName = x.SymptomName,
                Count = x.Count,
                Percentage = total > 0
                    ? Math.Round((double)x.Count * 100 / total, 2)
                    : 0
            })
            .ToList();

        return result;
    }
}

