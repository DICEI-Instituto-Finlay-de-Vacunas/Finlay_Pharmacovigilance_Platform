using Finlay.PharmaVigilance.Domain.Enum;

namespace Finlay.PharmaVigilance.Domain.Entities;


public class Vaccination : GuidEntity
{
    public AdministrationSite Site { get; set; } = AdministrationSite.NotReported;
    public DoseNumber DoseNumber { get; set; } = DoseNumber.NotReported;
    public DateTime? AdministrationDate { get; set; }
    public DatePrecision DatePrecision { get; set; } = DatePrecision.NotReported;
    public Guid? VaccinationCenterId { get; set; }
    public VaccinationCenter? VaccinationCenter { get; set; }
    public Guid? LotId { get; set; }
    public Lot? Lot { get; set; }

    // The vaccine itself: families rarely know the lot. Null means "not reported".
    public Guid? VaccineId { get; set; }
    public Vaccine? Vaccine { get; set; }

    // Exactly what the person chose or wrote.
    public string? ReportedVaccine { get; set; }
    public string? ReportedLot { get; set; }
    public string? ReportedCenter { get; set; }

    public Guid AefiReportId { get; set; }
    public AefiReport AefiReport { get; set; } = null!;

}