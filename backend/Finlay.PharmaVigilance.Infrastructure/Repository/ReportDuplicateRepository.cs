using Finlay.PharmaVigilance.Application.Helpers;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.IRepository;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Enum;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Infrastructure.Repository;

public class ReportDuplicateRepository : GenericRepository<ReportDuplicate>, IReportDuplicateRepository
{
    private readonly IMapper _mapper;
    public ReportDuplicateRepository(FinlayDbContext context, IMapper mapper) : base(context)
    {
        _mapper = mapper;
    }

    public async Task<ReportDuplicateDetailDto> GetDetailByIdAsync(Guid id)
    {
        return await _entity
        .AsNoTracking()
            .Where(x => x.Id == id)
            .ProjectTo<ReportDuplicateDetailDto>(_mapper.ConfigurationProvider)
            .FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException("Duplicate not found.");
    }


    public async Task<PagedResultDto<ReportDuplicateDto>> GetPendingAsync(
    Guid userId,
    PagedRequestDto paged)
    {
        var sectionResponsible = await _context.SectionResponsibles
            .FirstOrDefaultAsync(sr => sr.UserId == userId)
            ?? throw new UnauthorizedAccessException("User is not a section responsible.");

        var query = _context.ReportDuplicates
            .Where(d =>
                d.EnumReportDuplicate == EnumReportDuplicate.IsPossibleDuplicate &&
                (d.AefiReportOriginal.VaccinatedSubject.MunicipalityId == sectionResponsible.MunicipalityId ||
                 d.AefiReportOriginal.Alerts.Any(a => a.IsActive && a.SectionResponsible.MunicipalityId == sectionResponsible.MunicipalityId)));

        var totalCount = await query.CountAsync();

        var items = await GetPaged(query, (paged.PageNumber - 1) * paged.PageSize, paged.PageSize)
            .Select(d => new ReportDuplicateDto
            {
                Id = d.Id,
                AefiReportOriginalId = d.AefiReportOriginalId,
                AefiReportCopyId = d.AefiReportCopyId,
                SubjectName = d.AefiReportOriginal.VaccinatedSubject.FullName,
                OriginalReportDate = d.AefiReportOriginal.ReportDate,
                CopyReportDate = d.AefiReportCopy.ReportDate,
                EnumReportDuplicate = d.EnumReportDuplicate,
                OriginalReportStatus = d.AefiReportOriginal.Status,

                MedicalReviewerName =
                    _context.MedicalReviewAssignments
                        .Where(m => m.AefiReportId == d.AefiReportOriginalId)
                        .Select(m => m.MedicalReviewer.User.UserName)
                        .FirstOrDefault()
            })
            .ToListAsync();

        // 5. Resultado final paginado
        return new PagedResultDto<ReportDuplicateDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            NextPageUrl = paged.PageNumber * paged.PageSize < totalCount
                ? $"{paged.BaseUrl}?pageNumber={paged.PageNumber + 1}&pageSize={paged.PageSize}"
                : null,
            PreviousPageUrl = paged.PageNumber > 1
                ? $"{paged.BaseUrl}?pageNumber={paged.PageNumber - 1}&pageSize={paged.PageSize}"
                : null
        };
    }


    /// <summary>
    /// Same person and same vaccine as an earlier report, or two members of the family telling the
    /// same thing from the same phone. It is only a suspicion: the municipal head decides.
    /// </summary>
    public async Task<AefiReport?> ValidateDuplicate(AefiReport report)
    {
        var identityNumber = report.VaccinatedSubject.IdentityNumber?.Value;
        if (identityNumber is not null)
        {
            var samePerson = await _context.AefiReport
                .Where(r => r.Id != report.Id && r.VaccinatedSubject.IdentityNumber!.Value == identityNumber)
                .Include(r => r.Vaccinations)
                .ToListAsync();

            return samePerson.FirstOrDefault(r => r.Vaccinations.Any(v => report.Vaccinations.Any(n =>
                n.VaccineId != null && n.VaccineId == v.VaccineId
                && n.AdministrationDate != null && n.AdministrationDate == v.AdministrationDate)));
        }

        var (phone, name) = (report.Reporter.PhoneNumber, report.VaccinatedSubject.FullName);
        if (phone is null || name is null)
            return null;

        var since = CubaTime.Now.AddDays(-7);
        return await _context.AefiReport
            .Where(r => r.Id != report.Id && r.CreatedAt >= since
                && r.Reporter.PhoneNumber == phone && r.VaccinatedSubject.FullName == name
                && r.VaccinatedSubject.ReportedAgeMonths == report.VaccinatedSubject.ReportedAgeMonths)
            .OrderBy(r => r.CreatedAt)
            .FirstOrDefaultAsync();
    }
}
