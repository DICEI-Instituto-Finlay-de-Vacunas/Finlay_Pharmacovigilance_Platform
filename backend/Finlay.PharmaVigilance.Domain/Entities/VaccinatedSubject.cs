using Finlay.PharmaVigilance.Domain.Enum;
using Finlay.PharmaVigilance.Domain.ValueObjects;

namespace Finlay.PharmaVigilance.Domain.Entities;

public class VaccinatedSubject : GuidEntity
{
    // A first name or initials are enough.
    public string? FullName { get; set; }
    public IdentityNumber? IdentityNumber { get; set; }

    /// <summary>To find the same number without decrypting it. Filled in on saving.</summary>
    public string? IdentityNumberIndex { get; set; }

    // Age as told by the person, in months, when there is no identity number.
    public int? ReportedAgeMonths { get; set; }


    public Gender Gender { get; set; } = Gender.Unknown;
    public bool? IsPregnant { get; set; }

    public int? ProvinceId { get; set; }
    public Province? Province { get; set; }

    public int? MunicipalityId { get; set; }
    public Municipality? Municipality { get; set; }

    public string? Address { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }


    public string? CurrentMedications { get; set; }
    public string? Allergies { get; set; }
    public string? MedicalHistory { get; set; }

    public ICollection<AefiReport> AefiReports { get; set; } = new List<AefiReport>();

}