

using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.IRepository;
using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Infrastructure.Repository;

public class VaccinationRepository : GenericRepository<Vaccination>, IVaccinationRepository
{
    public VaccinationRepository(FinlayDbContext context) : base(context) { }


    public async Task<IEnumerable<VaccineStatsDto>> GetVaccineByFilter(int municipalityId)
    {
        var result = await _entity
            .Include(vac => vac.AefiReport)
            .Where(x => (x.AefiReport.VaccinatedSubject.MunicipalityId == municipalityId || x.AefiReport.Alerts.Any(a => a.IsActive && a.SectionResponsible.MunicipalityId == municipalityId)))
            .GroupBy(vac => vac.Vaccine!.Name ?? "No sabe cuál")
            .Select(g => new VaccineStatsDto
            {
                VaccineName = g.Key,
                TotalReports = g.Select(vac => vac.AefiReport.Id).Distinct().Count()
            })
            .ToListAsync();



        return result;

    }

    public async Task<IEnumerable<VaccineStatusDto>> GetVaccineDistributionAsync()
    {
        // Two flat GROUP BY queries instead of one nested grouping: EF Core translates the nested
        // version to OUTER APPLY, which MySQL/TiDB cannot run. The lots are attached in memory.
        var vaccinations = _context.AefiReport.SelectMany(r => r.Vaccinations);

        var perVaccine = await vaccinations
            .Where(v => v.Vaccine != null)
            .GroupBy(v => new { v.Vaccine!.Id, v.Vaccine.Name })
            .Select(g => new
            {
                g.Key.Id,
                g.Key.Name,
                TotalReports = g.Select(v => v.AefiReportId).Distinct().Count()
            })
            .ToListAsync();

        var perLot = await vaccinations
            .Where(v => v.Lot != null)
            .GroupBy(v => new { v.Lot!.VaccineId, LotId = v.Lot.Id, v.Lot.LotNumber })
            .Select(g => new
            {
                g.Key.VaccineId,
                g.Key.LotNumber,
                TotalReports = g.Select(v => v.AefiReportId).Distinct().Count()
            })
            .ToListAsync();

        var result = perVaccine
            .Select(v => new VaccineStatusDto
            {
                VaccineName = v.Name,
                TotalReports = v.TotalReports,
                Lots = perLot
                    .Where(l => l.VaccineId == v.Id)
                    .Select(l => new LotsStatusDto { LotNumber = l.LotNumber, TotalReports = l.TotalReports })
                    .ToList()
            })
            .ToList();

        return result;
    }


}