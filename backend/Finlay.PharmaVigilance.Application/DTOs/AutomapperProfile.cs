
using AutoMapper;
using Finlay.PharmaVigilance.Application.DTO.Authentication;
using Finlay.PharmaVigilance.Domain.Entities;

namespace Finlay.PharmaVigilance.Application.DTO;

public class AutomapperProfile : Profile
{
    public AutomapperProfile()
    {
        CreateMap<RegisterUserDto, User>();

        CreateMap<User, UserResponseDTO>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.UserName))
            .ForMember(dest => dest.UserRole, opt => opt.MapFrom(src => src.UserRole));


        CreateMap<User, GetUserDto>()
            .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.UserName))
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email))
            .ForMember(dest => dest.UserRole, opt => opt.MapFrom(src => src.UserRole));

        // Medical Reviewer Registration
        CreateMap<RegisterMedicalReviewerDto, MedicalReviewer>();
        CreateMap<MedicalReviewer, GetMedicalReviewerDto>()
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.User.UserName));

        CreateMap<RegisterMedicalReviewerDto, User>();

        // Section Responsible Registration
        CreateMap<RegisterSectionResponsibleDto, SectionResponsible>();
        CreateMap<RegisterSectionResponsibleDto, User>();
        CreateMap<SectionResponsible, SectionResponsibleResponseDto>()
            .ForMember(dest => dest.PhoneNumber, opt => opt.MapFrom(src => src.User.PhoneNumber))
            .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.User.UserName));

        // Catalog Dtos
        CreateMap<VaccineDto, Vaccine>();
        CreateMap<Vaccine, GetVaccineDto>();
        CreateMap<Vaccine, GetPrivateVaccineDto>();
        CreateMap<Vaccine, VaccineDashboardDto>();

        CreateMap<SymptomDto, Symptom>();
        CreateMap<Symptom, GetSymptomDto>();
        CreateMap<Symptom, GetPrivateSymptomsDto>();

        // Manufacturer
        CreateMap<ManufacturerDto, Manufacturer>();
        CreateMap<Manufacturer, ManufacturerResponseDto>();

        // Lot

        CreateMap<LotDto, Lot>();
        CreateMap<Lot, LotResponseDto>();

        // Vaccination-VaccinatedSubject Dtos
        CreateMap<Vaccination, VaccinationDetailsDto>()
            .ForMember(dest => dest.VaccineName, opt => opt.MapFrom(src => src.Vaccine != null ? src.Vaccine.Name : src.ReportedVaccine))
            .ForMember(dest => dest.VaccinationCenterName, opt => opt.MapFrom(src => src.VaccinationCenter != null ? src.VaccinationCenter.Name : src.ReportedCenter))
            .ForMember(dest => dest.LotNumber, opt => opt.MapFrom(src => src.Lot != null ? src.Lot.LotNumber : src.ReportedLot));

        CreateMap<Vaccination, VaccinationSummaryDto>()
            .ForMember(dest => dest.VaccineName, opt => opt.MapFrom(src => src.Vaccine != null ? src.Vaccine.Name : src.ReportedVaccine))
            .ForMember(dest => dest.VaccinationCenterName, opt => opt.MapFrom(src => src.VaccinationCenter != null ? src.VaccinationCenter.Name : src.ReportedCenter));

        CreateMap<VaccinationCenterDto, VaccinationCenter>();
        CreateMap<VaccinationCenter, VaccinationCenterResponseDto>();

        // VaccinatedSubject

        CreateMap<VaccinatedSubject, VaccinatedSubjectDetailsDto>();
        CreateMap<VaccinatedSubject, VaccinatedSubjectSummaryDto>()
            .ForMember(dest => dest.Age, opt => opt.MapFrom(src => src.ReportedAgeMonths != null ? src.ReportedAgeMonths / 12 : (src.IdentityNumber != null ? (int?)src.IdentityNumber.Age : null)));

        CreateMap<VaccinatedSubject, VaccinatedSubjectAdminDto>()
            .ForMember(dest => dest.ProvinceName, opt => opt.MapFrom(src => src.Province != null ? src.Province.Name : null))
            .ForMember(dest => dest.MunicipalityName, opt => opt.MapFrom(src => src.Municipality != null ? src.Municipality.Name : null))
            .ForMember(dest => dest.Age, opt => opt.MapFrom(src => src.ReportedAgeMonths != null ? src.ReportedAgeMonths / 12 : (src.IdentityNumber != null ? (int?)src.IdentityNumber.Age : null)));


        // AdverseEvent
        // CreateMap<AdverseEventSymptom, GetSymptomDto>()
        //         .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Symptom.Id))
        //         .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Symptom != null ? src.Symptom.Name : src.ReportedAs));

        CreateMap<AdverseEvent, AdverseEventSummaryDto>();

        CreateMap<AdverseEvent, AdverseEventAdminDto>()
            .ForMember(dest => dest.Symptom,
            opt => opt.MapFrom(src => src.Symptom != null ? src.Symptom.Name : src.ReportedAs));


        //


        // Reporter
        CreateMap<Reporter, ReporterDetailsDto>();
        CreateMap<Reporter, ReporterSummaryDto>();

        CreateMap<Reporter, ReporterAdminDto>();



        // AefiReport
        CreateMap<AefiReport, ReportSectionResponsibleDto>()
        .ForMember(
                dest => dest.GlobalSeverityLevel,
                opt => opt.MapFrom(src =>
                    src.AdverseEvents
                        .OrderByDescending(a => a.SeverityLevel)
                        .Select(a => a.SeverityLevel)
                        .FirstOrDefault()
                )
            )
        .ForMember(
            dest => dest.LastDoctorName,
            opt => opt.MapFrom(src =>
                src.MedicalReviewAssignments
                    .OrderByDescending(mra => mra.AssignedAt)
                    .Select(mra => mra.MedicalReviewer.User.UserName)
                    .FirstOrDefault()
            )
        );

        CreateMap<AefiReport, ReportSummaryAdminDto>()
            .ForMember(
                dest => dest.GlobalSeverityLevel,
                opt => opt.MapFrom(src =>
                    src.AdverseEvents
                        .OrderByDescending(a => a.SeverityLevel)
                        .Select(a => a.SeverityLevel)
                        .FirstOrDefault()
                )
            )
            .ForMember(dest => dest.VaccinesName, opt => opt.MapFrom(src => src.Vaccinations.Select(v => v.Vaccine != null ? v.Vaccine.Name : v.ReportedVaccine)))
            .ForMember(dest => dest.AdverseEventsName, opt => opt.MapFrom(src => src.AdverseEvents.Select(a => a.ReportedAs ?? (a.Symptom != null ? a.Symptom.Name : null))));


        CreateMap<AefiReport, ReportDetailAdminDto>()
            .ForMember(
                dest => dest.GlobalSeverityLevel,
                opt => opt.MapFrom(src =>
                    src.AdverseEvents
                        .OrderByDescending(a => a.SeverityLevel)
                        .Select(a => a.SeverityLevel)
                        .FirstOrDefault()
                )
            )
    .ForMember(
        dest => dest.MedicalReview,
        opt => opt.MapFrom(src =>
            src.MedicalReviewAssignments
                .Where(a => a.MedicalReview != null)
                .Select(a => a.MedicalReview)
                .OrderByDescending(r => r!.ReviewedAt)
                .FirstOrDefault()
        )
    );

        // medicalAssignment - Medical Reviews Dtos

        CreateMap<MedicalReview, MedicalReviewResponseDto>();

        


        CreateMap<MedicalReviewAssignment, AssignmentResponse>()
            .ForMember(dest => dest.MedicalReviewerName, opt => opt.MapFrom(src => src.MedicalReviewer.User.UserName))
            .ForMember(dest => dest.SectionResponsibleName, opt => opt.MapFrom(src => src.SectionResponsible.User.UserName));


        CreateMap<AuditLogDto, AuditLog>();


        CreateMap<ReportDuplicate, ReportDuplicateDto>()
            .ForMember(dest => dest.SubjectName, opt => opt.MapFrom(src => src.AefiReportCopy.VaccinatedSubject.FullName))
            .ForMember(dest => dest.OriginalReportDate, opt => opt.MapFrom(src => src.AefiReportOriginal.ReportDate))
            .ForMember(dest => dest.CopyReportDate, opt => opt.MapFrom(src => src.AefiReportCopy.ReportDate))
            .ForMember(dest => dest.OriginalReportStatus, opt => opt.MapFrom(src => src.AefiReportOriginal.Status));


        CreateMap<ReportDuplicate, ReportDuplicateDetailDto>();

    }
}