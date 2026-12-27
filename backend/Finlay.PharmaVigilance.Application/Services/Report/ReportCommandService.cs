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
using Finlay.PharmaVigilance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Finlay.PharmaVigilance.Application.Services;

public class ReportCommandService(
    IUnitOfWork unitOfWork,
    INotificationNumberGenerator codes,
    IUserContextService currentUser,
    IEventBus notices,
    IReportDuplicateService duplicates,
    IEncryptionService crypto,
    ReportFields fields,
    ILogger<ReportCommandService> logger) : IReportCommandService
{
    public async Task<CreateReportResponseDto?> FindByKeyAsync(string idempotencyKey)
    {
        ValidateKey(idempotencyKey);
        return await unitOfWork.GetRepository<AefiReport>()
            .GetAllByItems(r => r.IdempotencyKey == idempotencyKey)
            .Select(r => new CreateReportResponseDto { Id = r.Id, NotificationNumber = r.NotificationNumber })
            .FirstOrDefaultAsync();
    }

    public Task<CreateReportResponseDto> CreatePublicReportAsync(PublicAefiReportDto dto, string idempotencyKey, bool senderVerified) =>
        CreateAsync(dto, idempotencyKey, report => report.SenderVerified = senderVerified, fallbackHead: null);

    public async Task<CreateReportResponseDto> CreateStaffReportAsync(StaffReportDto dto, string idempotencyKey)
    {
        if (dto.Source == ReportSource.Web)
            throw new ArgumentException("Indique si el reporte llegó en papel o por teléfono.");

        var userId = currentUser.GetUserId();
        var reviewer = await unitOfWork.GetRepository<MedicalReviewer>()
            .FirstOrDefaultAsync(r => r.UserId == userId, default, r => r.SectionResponsible)
            ?? throw new UnauthorizedAccessException("User is not a medical reviewer.");

        return await CreateAsync(dto, idempotencyKey, report =>
        {
            report.Source = dto.Source;
            report.CreatedByUserId = userId;
            report.isMedicalReport = true;
        }, reviewer.SectionResponsible);
    }

    private async Task<CreateReportResponseDto> CreateAsync(
        PublicAefiReportDto dto, string idempotencyKey, Action<AefiReport> complete, SectionResponsible? fallbackHead)
    {
        if (await FindByKeyAsync(idempotencyKey) is { } existing)
            return existing;

        if (string.IsNullOrWhiteSpace(dto.Reporter?.PhoneNumber) && string.IsNullOrWhiteSpace(dto.Reporter?.Email))
            throw new ArgumentException("Falta un teléfono o un correo para poder contactar.");

        var ids = dto.Vaccinations.OfType<VaccinationDto>().Select(v => v.Id).Concat(dto.AdverseEvents.OfType<AdverseEventDto>().Select(e => e.Id)).OfType<Guid>().ToList();
        if (ids.Distinct().Count() != ids.Count)
            throw new ArgumentException("Hay una vacuna o un síntoma repetido. Vuelva a escribirlo.");

        for (var attempt = 1; ; attempt++)
        {
            var report = await BuildAsync(dto, idempotencyKey);
            complete(report);
            await SendToMunicipalHeadAsync(report, fallbackHead);

            await unitOfWork.GetRepository<AefiReport>().CreateAsync(report);

            // Only a municipal head can resolve a duplicate; without one the report stays visible as it is.
            if (report.Alerts.Count > 0)
                await duplicates.ValidateAndRegisterAsync(report);

            try
            {
                // The report, its alert and the pending notices are saved together or not at all.
                await unitOfWork.CompleteAsync();
                logger.LogInformation("Report {Code} stored", report.NotificationNumber);
                return new CreateReportResponseDto { Id = report.Id, NotificationNumber = report.NotificationNumber };
            }
            catch (DbUpdateException) when (attempt < 3)
            {
                unitOfWork.Discard();

                // The same submission arrived twice at once: answer with the one that got in.
                if (await FindByKeyAsync(idempotencyKey) is { } saved)
                    return saved;
                // Otherwise the short code was already taken: try again with another one.
            }
        }
    }

    public async Task AddDetailsAsync(ComplementDto dto, string idempotencyKey)
    {
        ValidateKey(idempotencyKey);
        var report = await LoadAsync(r => r.IdempotencyKey == idempotencyKey)
            ?? throw new KeyNotFoundException("Ese reporte no está en el sistema.");

        if (report.Status is ReportStatus.Approved or ReportStatus.Closed or ReportStatus.Rejected)
            throw new ConflictException("Un médico ya cerró este reporte y no admite más datos.");

        if (await fields.ApplyAsync(report, dto.Fields, "Family", contributor: null))
        {
            report.Version++;
            await SaveAsync();
        }
    }

    public async Task RouteAsync(Guid reportId, Guid sectionResponsibleId)
    {
        var report = await unitOfWork.GetRepository<AefiReport>()
            .FirstOrDefaultAsync(r => r.Id == reportId, default, r => r.Alerts, r => r.VaccinatedSubject)
            ?? throw new KeyNotFoundException("Ese reporte no existe.");

        var head = await unitOfWork.GetRepository<SectionResponsible>()
            .FirstOrDefaultAsync(s => s.Id == sectionResponsibleId, default, s => s.User)
            ?? throw new KeyNotFoundException("Ese jefe municipal no existe.");

        if (report.Alerts.Any(a => a.IsActive))
            throw new ConflictException("Este reporte ya tiene un jefe municipal.");

        await AddAlertAsync(report, head);
        await unitOfWork.CompleteAsync();
    }

    private async Task<AefiReport> BuildAsync(PublicAefiReportDto dto, string idempotencyKey)
    {
        var now = CubaTime.Now;
        // The clock of a phone may be wrong; that is never a reason to reject a report.
        var written = dto.ReportDate is { } d ? CubaTime.Normalize(d) : now;
        if (written > now || written < now.AddYears(-1))
            written = now;

        var municipality = await FindAsync<Municipality>(dto.VaccinatedSubject.MunicipalityId);

        var report = new AefiReport
        {
            ReportDate = written,
            Status = ReportStatus.Submitted,
            NotificationNumber = codes.Generate(),
            IdempotencyKey = idempotencyKey,
            Narrative = Clean(dto.Narrative),
            PrefersCall = dto.PrefersCall,
            VaccinatedSubject = new VaccinatedSubject
            {
                FullName = Clean(dto.VaccinatedSubject.FullName),
                IdentityNumber = ToIdentityNumber(dto.VaccinatedSubject.IdentityNumber),
                ReportedAgeMonths = dto.VaccinatedSubject.AgeMonths,
                Gender = dto.VaccinatedSubject.Gender ?? Gender.Unknown,
                IsPregnant = dto.VaccinatedSubject.IsPregnant,
                MunicipalityId = municipality?.Id,
                ProvinceId = municipality?.ProvinceId ?? (await FindAsync<Province>(dto.VaccinatedSubject.ProvinceId))?.Id,
                Address = Clean(dto.VaccinatedSubject.Address),
                PhoneNumber = Clean(dto.VaccinatedSubject.PhoneNumber),
                Email = Clean(dto.VaccinatedSubject.Email),
                CurrentMedications = Clean(dto.VaccinatedSubject.CurrentMedications),
                Allergies = Clean(dto.VaccinatedSubject.Allergies),
                MedicalHistory = Clean(dto.VaccinatedSubject.MedicalHistory)
            },
            Reporter = await BuildReporterAsync(dto.Reporter)
        };

        // There is always a vaccination and an event to work on, even if all is still to be found out.
        foreach (var v in dto.Vaccinations.OfType<VaccinationDto>().DefaultIfEmpty(new VaccinationDto()))
            report.Vaccinations.Add(await BuildVaccinationAsync(v));
        foreach (var e in dto.AdverseEvents.OfType<AdverseEventDto>().DefaultIfEmpty(new AdverseEventDto()))
            report.AdverseEvents.Add(await BuildEventAsync(e));

        return report;
    }

    private async Task<Reporter> BuildReporterAsync(ReporterDto dto)
    {
        var identityNumber = ToIdentityNumber(dto.IdentityNumber);
        var municipality = await FindAsync<Municipality>(dto.MunicipalityId);
        return new Reporter
        {
            FullName = Clean(dto.FullName),
            ReporterRelationship = dto.ReporterRelationship ?? ReporterRelationship.NotReported,
            Gender = dto.Gender ?? Gender.Unknown,
            PhoneNumber = Clean(dto.PhoneNumber),
            Email = Clean(dto.Email),
            MunicipalityId = municipality?.Id,
            ProvinceId = municipality?.ProvinceId,
            ProfessionalLicense = Clean(dto.ProfessionalLicense),
            Institution = Clean(dto.Institution),
            IdentityNumberEncrypted = identityNumber is null ? null : crypto.Encrypt(identityNumber.Value),
            IdentityNumberBlindIndex = identityNumber is null ? null : crypto.CreateBlindIndex(identityNumber.Value),
            DateOfBirth = identityNumber?.DateOfBirth
        };
    }

    private async Task<Vaccination> BuildVaccinationAsync(VaccinationDto dto)
    {
        // A draft can be older than the catalog. If something no longer exists, the words remain.
        var lot = await FindAsync<Lot>(dto.LotId);
        var vaccine = await FindAsync<Vaccine>(lot?.VaccineId ?? dto.VaccineId);
        var date = dto.AdministrationDate is { } d ? CubaTime.Normalize(d) : (DateTime?)null;
        if (date?.Date > CubaTime.Today)
            throw new ArgumentException("La fecha de la vacuna no puede ser posterior a hoy.");

        return new Vaccination
        {
            Id = dto.Id ?? Guid.Empty,
            VaccineId = vaccine?.Id,
            ReportedVaccine = Clean(dto.ReportedVaccine),
            AdministrationDate = date,
            // "Some days ago" is kept as approximate, without making up a date for it.
            DatePrecision = date is not null ? dto.DatePrecision ?? DatePrecision.Exact
                : dto.DatePrecision == DatePrecision.Approximate ? DatePrecision.Approximate : DatePrecision.NotReported,
            LotId = lot?.Id,
            ReportedLot = Clean(dto.ReportedLot),
            Site = dto.Site ?? AdministrationSite.NotReported,
            DoseNumber = dto.DoseNumber ?? DoseNumber.NotReported,
            VaccinationCenterId = (await FindAsync<VaccinationCenter>(dto.VaccinationCenterId))?.Id,
            ReportedCenter = Clean(dto.ReportedCenter)
        };
    }

    private async Task<AdverseEvent> BuildEventAsync(AdverseEventDto dto)
    {
        var reportedAs = Clean(dto.ReportedAs);
        var symptom = await FindAsync<Symptom>(dto.SymptomId);
        if (symptom is null && reportedAs is not null)
        {
            // Same words as in the catalog: coded. Anything else is left for the reviewer.
            var normalized = NameNormalizer.Normalize(reportedAs);
            symptom = await unitOfWork.GetRepository<Symptom>().FirstOrDefaultAsync(s => s.NormalizedName == normalized);
        }

        return new AdverseEvent
        {
            Id = dto.Id ?? Guid.Empty,
            SymptomId = symptom?.Id,
            ReportedAs = reportedAs,
            IsWarningSign = dto.IsWarningSign,
            StartDate = dto.StartDate is { } start ? CubaTime.Normalize(start) : null,
            FinishDate = dto.FinishDate is { } finish ? CubaTime.Normalize(finish) : null,
            Description = Clean(dto.Description),
            VisitedDoctor = dto.VisitedDoctor,
            WentToEmergencyRoom = dto.WentToEmergencyRoom,
            PermanentDisability = dto.PermanentDisability,
            WasHospitalized = dto.WasHospitalized,
            Anomaly = dto.Anomaly,
            NoComplications = dto.NoComplications,
            ResultedInDeath = dto.ResultedInDeath,
            DeathDate = dto.DeathDate is { } death ? CubaTime.Normalize(death) : null,
            CurrentStatus = dto.CurrentStatus ?? PatientStatus.Unknown,
            Intensity = dto.Intensity ?? Intensity.NotReported,
            SeverityLevel = dto.SeverityLevel ?? SeverityLevel.NotReported
        };
    }

    /// <summary>
    /// Without a municipal head the report is stored just the same and appears in the
    /// administrator's "unassigned" tray.
    /// </summary>
    private async Task SendToMunicipalHeadAsync(AefiReport report, SectionResponsible? fallback)
    {
        var municipalityId = report.VaccinatedSubject.MunicipalityId;
        var head = municipalityId is null ? null : await unitOfWork.GetRepository<SectionResponsible>()
            .GetAllByItems(s => s.MunicipalityId == municipalityId)
            .Include(s => s.User)
            .OrderBy(s => s.CreatedAt)
            .FirstOrDefaultAsync();

        head ??= fallback;
        if (head is not null)
            await AddAlertAsync(report, head);
        else
            logger.LogWarning("Report {Code} has no municipal head", report.NotificationNumber);
    }

    private async Task AddAlertAsync(AefiReport report, SectionResponsible head)
    {
        var alert = new Alert
        {
            Description = "New AEFI report submitted",
            SectionResponsibleId = head.Id,
            AefiReportId = report.Id
        };
        if (report.Id == Guid.Empty)
            report.Alerts.Add(alert);
        else
            await unitOfWork.GetRepository<Alert>().CreateAsync(alert);

        await notices.PublishAsync(new ReportReceivedEvent
        {
            SectionResponsibleId = head.Id,
            ReportNumber = report.NotificationNumber
        });
    }

    private Task<AefiReport?> LoadAsync(System.Linq.Expressions.Expression<Func<AefiReport, bool>> which) =>
        unitOfWork.GetRepository<AefiReport>().FirstOrDefaultAsync(which, default,
            r => r.VaccinatedSubject, r => r.Reporter, r => r.Vaccinations, r => r.AdverseEvents);

    private async Task SaveAsync()
    {
        try
        {
            await unitOfWork.CompleteAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Otra persona cambió el reporte a la vez. Vuelva a intentarlo.");
        }
    }

    private async Task<T?> FindAsync<T>(object? id) where T : BasicEntity => id switch
    {
        null => null,
        Guid guid when guid == Guid.Empty => null,
        Guid guid => await unitOfWork.GetRepository<T>().FirstOrDefaultAsync(e => EF.Property<Guid>(e, "Id") == guid),
        int number => await unitOfWork.GetRepository<T>().FirstOrDefaultAsync(e => EF.Property<int>(e, "Id") == number),
        _ => throw new NotSupportedException()
    };

    private static void ValidateKey(string idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length is < 16 or > 50)
            throw new ArgumentException("Falta la clave que evita enviar dos veces el mismo reporte.");
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static IdentityNumber? ToIdentityNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        try
        {
            return new IdentityNumber(value.Trim());
        }
        catch (ArgumentException)
        {
            throw new ArgumentException("Revise el carné de identidad: deben ser 11 cifras válidas.");
        }
    }
}
