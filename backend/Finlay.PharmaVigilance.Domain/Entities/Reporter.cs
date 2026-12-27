
using Finlay.PharmaVigilance.Domain.Enum;
using Finlay.PharmaVigilance.Domain.ValueObjects;

namespace Finlay.PharmaVigilance.Domain.Entities;

public class Reporter : GuidEntity
{
    public string? FullName { get; set; }
    public ReporterRelationship ReporterRelationship { get; set; } = ReporterRelationship.NotReported;
    // public IdentityNumber IdentityNumber { get; set; } = null!;
    public string? IdentityNumberEncrypted { get; set; }
    public string? IdentityNumberBlindIndex { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public int? ProvinceId { get; set; }
    public Province? Province { get; set; }
    public int? MunicipalityId { get; set; }
    public Municipality? Municipality { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public Gender Gender { get; set; } = Gender.Unknown;
    public string? ProfessionalLicense { get; set; }
    public string? Institution { get; set; }

    public Guid? UserId { get; set; }
    public User? User { get; set; } = null!;

    public ICollection<AefiReport> AefiReports { get; set; } = new List<AefiReport>();

}