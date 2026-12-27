using Finlay.PharmaVigilance.Application.DTO.Authentication;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.ValueObjects;
using Mapster;

namespace Finlay.PharmaVigilance.Application.DTO;

/// <summary>Only what does not follow from the names of the properties.</summary>
public static class MappingRules
{
    public static TypeAdapterConfig Create()
    {
        var config = new TypeAdapterConfig();

        config.NewConfig<string, IdentityNumber>().MapWith(s => new IdentityNumber(s));

        config.NewConfig<MedicalReviewer, GetMedicalReviewerDto>()
            .Map(d => d.FullName, s => s.User.UserName);

        config.NewConfig<SectionResponsible, SectionResponsibleResponseDto>()
            .Map(d => d.PhoneNumber, s => s.User.PhoneNumber)
            .Map(d => d.UserName, s => s.User.UserName);

        config.NewConfig<Vaccination, VaccinationDetailsDto>()
            .Map(d => d.VaccineName, s => s.Vaccine != null ? s.Vaccine.Name : s.ReportedVaccine)
            .Map(d => d.VaccinationCenterName, s => s.VaccinationCenter != null ? s.VaccinationCenter.Name : s.ReportedCenter)
            .Map(d => d.LotNumber, s => s.Lot != null ? s.Lot.LotNumber : s.ReportedLot);
        config.NewConfig<Vaccination, VaccinationSummaryDto>()
            .Map(d => d.VaccineName, s => s.Vaccine != null ? s.Vaccine.Name : s.ReportedVaccine)
            .Map(d => d.VaccinationCenterName, s => s.VaccinationCenter != null ? s.VaccinationCenter.Name : s.ReportedCenter);

        config.NewConfig<VaccinatedSubject, VaccinatedSubjectSummaryDto>()
            .Map(d => d.Age, s => s.ReportedAgeMonths != null ? s.ReportedAgeMonths / 12 : (s.IdentityNumber != null ? (int?)s.IdentityNumber.Age : null));
        config.NewConfig<VaccinatedSubject, VaccinatedSubjectAdminDto>()
            .Map(d => d.ProvinceName, s => s.Province != null ? s.Province.Name : null)
            .Map(d => d.MunicipalityName, s => s.Municipality != null ? s.Municipality.Name : null)
            .Map(d => d.Age, s => s.ReportedAgeMonths != null ? s.ReportedAgeMonths / 12 : (s.IdentityNumber != null ? (int?)s.IdentityNumber.Age : null));

        config.NewConfig<Reporter, ReporterAdminDto>()
            .Map(d => d.reporterRelationship, s => s.ReporterRelationship);

        config.NewConfig<MedicalReviewAssignment, AssignmentResponse>()
            .Map(d => d.MedicalReviewerName, s => s.MedicalReviewer.User.UserName)
            .Map(d => d.SectionResponsibleName, s => s.SectionResponsible.User.UserName);

        config.NewConfig<AdverseEvent, AdverseEventAdminDto>()
            .Map(d => d.Symptom, s => s.Symptom != null ? s.Symptom.Name : s.ReportedAs);

        config.NewConfig<AefiReport, ReportSectionResponsibleDto>()
            .Map(d => d.GlobalSeverityLevel, s => s.AdverseEvents.OrderByDescending(a => a.SeverityLevel).Select(a => a.SeverityLevel).FirstOrDefault())
            .Map(d => d.LastDoctorName, s => s.MedicalReviewAssignments.OrderByDescending(a => a.AssignedAt)
                .Select(a => a.MedicalReviewer.User.UserName).FirstOrDefault());
        config.NewConfig<AefiReport, ReportSummaryAdminDto>()
            .Map(d => d.GlobalSeverityLevel, s => s.AdverseEvents.OrderByDescending(a => a.SeverityLevel).Select(a => a.SeverityLevel).FirstOrDefault())
            .Map(d => d.VaccinesName, s => s.Vaccinations.Select(v => v.Vaccine != null ? v.Vaccine.Name : v.ReportedVaccine))
            .Map(d => d.AdverseEventsName, s => s.AdverseEvents.Select(a => a.ReportedAs ?? (a.Symptom != null ? a.Symptom.Name : null)));
        config.NewConfig<AefiReport, ReportDetailAdminDto>()
            .Map(d => d.GlobalSeverityLevel, s => s.AdverseEvents.OrderByDescending(a => a.SeverityLevel).Select(a => a.SeverityLevel).FirstOrDefault())
            .Map(d => d.MedicalReview, s => s.MedicalReviewAssignments.Where(a => a.MedicalReview != null)
                .Select(a => a.MedicalReview).OrderByDescending(r => r!.ReviewedAt).FirstOrDefault());

        return config;
    }
}
