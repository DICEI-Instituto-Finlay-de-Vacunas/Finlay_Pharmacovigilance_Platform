using Finlay.PharmaVigilance.Application.IServices;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Domain.Enum;
using Finlay.PharmaVigilance.Domain.ValueObjects;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Finlay.PharmaVigilance.Infrastructure.Initializer;

/// <summary>
/// Fills an EMPTY database with invented accounts and catalogs, for local work and for the pilot
/// with fictitious data. It only runs with Demo__Seed=true and Demo__Password set, and it does
/// nothing if the database already has any account. With Demo__PracticePairs it also creates the
/// accounts and the invented reports of the workshop, one set for each pair of participants.
/// </summary>
public static class DemoDataSeeder
{
    public const string EmailDomain = "ejemplo.test";

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var configuration = services.GetRequiredService<IConfiguration>();

        if (!configuration.GetValue<bool>("Demo:Seed"))
            return;

        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DemoDataSeeder));
        var password = configuration["Demo:Password"];

        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Demo:Seed is on but Demo:Password is empty: no demo data was created.");
            return;
        }

        var context = services.GetRequiredService<FinlayDbContext>();

        if (await context.Users.AnyAsync())
        {
            logger.LogInformation("The database already has accounts: no demo data was created.");
            return;
        }

        var users = services.GetRequiredService<UserManager<User>>();
        var roles = services.GetRequiredService<RoleManager<Role>>();

        foreach (var role in UserRoleHelper.AllRoles())
        {
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new Role { Name = role });
        }

        var admin = new Admin { User = await CreateUserAsync(users, "admin.ficticio", UserRole.Admin, password) };
        context.Admins.Add(admin);

        // Playa (10) and Matanzas (11) have a municipal head; the rest are left without one on purpose.
        var playa = await CreateHeadAsync(context, users, admin, "jefe.playa", 5, 10, password);
        var matanzas = await CreateHeadAsync(context, users, admin, "jefe.matanzas", 6, 11, password);

        await CreateReviewerAsync(context, users, playa, "medico1.playa", "80010100001", "FICT-001", "Pediatría", password);
        await CreateReviewerAsync(context, users, playa, "medico2.playa", "81020200002", "FICT-002", "Medicina General", password);
        await CreateReviewerAsync(context, users, matanzas, "medico1.matanzas", "82030300003", "FICT-003", "Pediatría", password);

        var manufacturer = new Manufacturer { Name = "Fabricante ficticio", Country = "Cuba" };
        context.Manufacturers.Add(manufacturer);

        foreach (var (name, pathology, lot) in new[]
        {
            ("Vacuna ficticia A", "Meningitis", "FICT-A-01"),
            ("Vacuna ficticia B", "Neumonía", "FICT-B-01"),
            ("Vacuna ficticia C", "Tétanos", "FICT-C-01"),
        })
        {
            var vaccine = new Vaccine
            {
                Name = name,
                Type = VaccineType.Conjugate,
                TargetPathology = pathology,
                Description = "Dato de prueba, no es una vacuna real.",
                IsActive = true,
                Manufacturer = manufacturer
            };
            vaccine.Lots.Add(new Lot { LotNumber = lot });
            context.Vaccines.Add(vaccine);
        }

        foreach (var (name, category) in new[]
        {
            ("Fiebre", "General"), ("Dolor en el lugar de la inyección", "Local"),
            ("Hinchazón en el lugar de la inyección", "Local"), ("Ronchas o picazón", "Piel"),
            ("Vómitos", "Digestivo"), ("Diarrea", "Digestivo"), ("Llanto que no para", "General"),
            ("Decaimiento o sueño", "General"), ("Dolor de cabeza", "Neurológico"),
            ("Dificultad para respirar", "Respiratorio"), ("Convulsión", "Neurológico"),
            ("Desmayo", "Neurológico"), ("Hinchazón de la cara", "Piel"),
        })
        {
            context.Symptoms.Add(new Symptom { Name = name, Category = category, IsActive = true });
        }

        context.VaccinationCenters.AddRange(
            new VaccinationCenter { Name = "Policlínico ficticio Playa", Address = "Calle inventada 1", ProvinceId = 5, MunicipalityId = 10 },
            new VaccinationCenter { Name = "Policlínico ficticio Matanzas", Address = "Calle inventada 2", ProvinceId = 6, MunicipalityId = 11 });

        await context.SaveChangesAsync();

        var pairs = Math.Clamp(configuration.GetValue<int>("Demo:PracticePairs"), 0, PracticeCases.MaxPairs);
        for (var pair = 1; pair <= pairs; pair++)
            await CreatePairAsync(context, users, admin, services.GetRequiredService<IReportCommandService>(), pair, password);

        logger.LogInformation("Demo data created (all of it fictitious). Pairs for the workshop: {Pairs}", pairs);
    }

    /// <summary>A municipal head and two doctors: "jefe1", "medico1" and "colega1".</summary>
    private static async Task CreatePairAsync(
        FinlayDbContext context, UserManager<User> users, Admin admin, IReportCommandService reports, int pair, string password)
    {
        var practice = PracticeCases.Read();
        var municipality = await context.Municipalities.FirstAsync(m => m.Id == practice.FirstMunicipality + pair - 1);
        var head = await CreateHeadAsync(context, users, admin, $"jefe{pair}", municipality.ProvinceId, municipality.Id, password);
        var doctors = new Dictionary<string, MedicalReviewer>
        {
            ["medico"] = await CreateReviewerAsync(context, users, head, $"medico{pair}", $"830404{pair:00000}", $"FICT-M{pair:00}", "Pediatría", password),
            ["colega"] = await CreateReviewerAsync(context, users, head, $"colega{pair}", $"840505{pair:00000}", $"FICT-C{pair:00}", "Medicina General", password),
        };
        await context.SaveChangesAsync();
        await practice.CreateAsync(context, reports, pair, head, doctors);
    }

    private static async Task<User> CreateUserAsync(UserManager<User> users, string userName, UserRole role, string password)
    {
        var user = new User
        {
            UserName = userName,
            Email = $"{userName}@{EmailDomain}",
            EmailConfirmed = true,
            PhoneNumber = "50000000",
            UserRole = role.ToString()
        };

        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Demo account {userName}: {string.Join(", ", result.Errors.Select(e => e.Description))}");

        await users.AddToRoleAsync(user, role.ToString());
        return user;
    }

    private static async Task<SectionResponsible> CreateHeadAsync(
        FinlayDbContext context, UserManager<User> users, Admin admin,
        string userName, int provinceId, int municipalityId, string password)
    {
        var head = new SectionResponsible
        {
            User = await CreateUserAsync(users, userName, UserRole.SectionResponsible, password),
            Admin = admin,
            ProvinceId = provinceId,
            MunicipalityId = municipalityId
        };
        context.SectionResponsibles.Add(head);
        return head;
    }

    private static async Task<MedicalReviewer> CreateReviewerAsync(
        FinlayDbContext context, UserManager<User> users, SectionResponsible head,
        string userName, string identityNumber, string license, string specialty, string password)
    {
        var reviewer = new MedicalReviewer
        {
            User = await CreateUserAsync(users, userName, UserRole.MedicalReviewer, password),
            SectionResponsible = head,
            ProvinceId = head.ProvinceId,
            MunicipalityId = head.MunicipalityId,
            IdentityNumber = new IdentityNumber(identityNumber),
            ProfessionalLicense = license,
            Specialty = specialty,
            Institution = "Policlínico ficticio"
        };
        context.MedicalReviewers.Add(reviewer);
        return reviewer;
    }
}
