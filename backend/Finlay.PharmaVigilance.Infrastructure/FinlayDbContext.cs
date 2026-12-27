using Finlay.PharmaVigilance.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Finlay.PharmaVigilance.Infrastructure;


public class FinlayDbContext : IdentityDbContext<User, Role, Guid>
{
    public FinlayDbContext(DbContextOptions options) : base(options)
    {
    }

    // public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    // {
    //     var entriesGeneric = ChangeTracker.Entries<BasicEntity>();

    //     foreach (var entry in entriesGeneric)
    //     {
    //         if (entry.State == EntityState.Added)
    //         {
    //             entry.Entity.CreatedAt = CubaTime.Now;
    //             entry.Entity.UpdatedAt = CubaTime.Now;
    //         }

    //         if (entry.State == EntityState.Modified)
    //         {
    //             entry.Entity.UpdatedAt = CubaTime.Now;
    //         }
    //     }

    //     var entriesUser = ChangeTracker.Entries<User>();

    //     foreach (var entry in entriesUser)
    //     {
    //         if (entry.State == EntityState.Added)
    //         {
    //             entry.Entity.CreatedAt = DateTime.UtcNow;
    //             entry.Entity.UpdatedAt = DateTime.UtcNow;
    //         }

    //         if (entry.State == EntityState.Modified)
    //         {
    //             entry.Entity.UpdatedAt = DateTime.UtcNow;
    //         }
    //     }

    //     // Build audit entries for changed entities (skip AuditLog to avoid recursion)
    //     var auditEntries = new List<AuditLog>();

    //     var userIdString = _httpContextAccessor?.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    //     Guid? userId = null;
    //     if (!string.IsNullOrEmpty(userIdString) && Guid.TryParse(userIdString, out var parsed))
    //         userId = parsed;

    //     var ip = _httpContextAccessor?.HttpContext?.Connection?.RemoteIpAddress?.ToString();

    //     var tracked = ChangeTracker.Entries()
    //         .Where(e => e.Entity is BasicEntity && !(e.Entity is AuditLog) && (e.State == EntityState.Added || e.State == EntityState.Modified || e.State == EntityState.Deleted));

    //     foreach (var entry in tracked)
    //     {
    //         var idProperty = entry.Properties.FirstOrDefault(p => string.Equals(p.Metadata.Name, "Id", StringComparison.OrdinalIgnoreCase));
    //         Guid? entityId = null;
    //         if (idProperty?.CurrentValue is Guid g && g != Guid.Empty)
    //             entityId = g;

    //         var oldValues = (entry.State == EntityState.Modified || entry.State == EntityState.Deleted)
    //             ? JsonSerializer.Serialize(entry.Properties.ToDictionary(p => p.Metadata.Name, p => p.OriginalValue))
    //             : null;

    //         var newValues = (entry.State == EntityState.Added || entry.State == EntityState.Modified)
    //             ? JsonSerializer.Serialize(entry.Properties.ToDictionary(p => p.Metadata.Name, p => p.CurrentValue))
    //             : null;

    //         var audit = new AuditLog
    //         {
    //             UserId = userId,
    //             Action = entry.State.ToString(),
    //             EntityName = entry.Entity.GetType().Name,
    //             EntityId = entityId,
    //             OldValues = oldValues,
    //             NewValues = newValues,
    //             IpAddress = ip,
    //             CreatedAt = CubaTime.Now,
    //             UpdatedAt = CubaTime.Now
    //         };

    //         auditEntries.Add(audit);
    //     }

    //     if (auditEntries.Count > 0)
    //         AuditLogs.AddRange(auditEntries);

    //     return await base.SaveChangesAsync(cancellationToken);
    // }

    public DbSet<Admin> Admins { get; set; }
    public DbSet<AdverseEvent> AdverseEvents { get; set; }
    public DbSet<AefiReport> AefiReport { get; set; }
    public DbSet<Alert> Alerts { get; set; }
    public DbSet<MedicalReview> MedicalReviews { get; set; }
    public DbSet<MedicalReviewer> MedicalReviewers { get; set; }
    public DbSet<Municipality> Municipalities { get; set; }
    public DbSet<Province> Provinces { get; set; }
    public DbSet<Reporter> Reporters { get; set; }
    public DbSet<SectionResponsible> SectionResponsibles { get; set; }
    public DbSet<Symptom> Symptoms { get; set; }
    public DbSet<VaccinatedSubject> VaccinatedSubjects { get; set; }
    public DbSet<Vaccination> Vaccinations { get; set; }
    public DbSet<Vaccine> Vaccines { get; set; }
    public DbSet<MedicalReviewAssignment> MedicalReviewAssignments { get; set; }
    public DbSet<VaccinationCenter> VaccinationCenters { get; set; }
    public DbSet<Lot> Lots { get; set; }
    public DbSet<Manufacturer> Manufacturers { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<ReportDuplicate> ReportDuplicates { get; set; }
    public DbSet<DataContribution> DataContributions { get; set; }
    public DbSet<OutboxMessage> OutboxMessages { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // TiDB rejects the default collation of Pomelo for GUID columns; this one works on both.
        builder.UseGuidCollation("ascii_bin");

        builder.Entity<Province>().HasData(
                    new Province { Id = 1, Name = "Pinar del Río" },
                    new Province { Id = 2, Name = "Artemisa" },
                    new Province { Id = 3, Name = "Mayabeque" },
                    new Province { Id = 4, Name = "Isla de la Juventud" },
                    new Province { Id = 5, Name = "La Habana" },
                    new Province { Id = 6, Name = "Matanzas" },
                    new Province { Id = 7, Name = "Cienfuegos" },
                    new Province { Id = 8, Name = "Villa Clara" },
                    new Province { Id = 9, Name = "Sancti Spíritus" },
                    new Province { Id = 10, Name = "Ciego de Ávila" },
                    new Province { Id = 11, Name = "Camagüey" },
                    new Province { Id = 12, Name = "Las Tunas" },
                    new Province { Id = 13, Name = "Granma" },
                    new Province { Id = 14, Name = "Holguín" },
                    new Province { Id = 15, Name = "Santiago de Cuba" },
                    new Province { Id = 16, Name = "Guantánamo" }
                );

        builder.Entity<Municipality>().HasData(
            // Pinar del Río
            new Municipality { Id = 1, Name = "Pinar del Río", ProvinceId = 1 },
            new Municipality { Id = 2, Name = "Viñales", ProvinceId = 1 },

            // Artemisa
            new Municipality { Id = 3, Name = "Artemisa", ProvinceId = 2 },
            new Municipality { Id = 4, Name = "Mariel", ProvinceId = 2 },

            // Mayabeque
            new Municipality { Id = 5, Name = "San José de las Lajas", ProvinceId = 3 },
            new Municipality { Id = 6, Name = "Güines", ProvinceId = 3 },

            // Isla de la Juventud
            new Municipality { Id = 7, Name = "Nueva Gerona", ProvinceId = 4 },
            new Municipality { Id = 8, Name = "Isla de la Juventud rural", ProvinceId = 4 },

            // La Habana
            new Municipality { Id = 9, Name = "Plaza de la Revolución", ProvinceId = 5 },
            new Municipality { Id = 10, Name = "Playa", ProvinceId = 5 },

            // Matanzas
            new Municipality { Id = 11, Name = "Matanzas", ProvinceId = 6 },
            new Municipality { Id = 12, Name = "Varadero", ProvinceId = 6 },

            // Cienfuegos
            new Municipality { Id = 13, Name = "Cienfuegos", ProvinceId = 7 },
            new Municipality { Id = 14, Name = "Cruces", ProvinceId = 7 },

            // Villa Clara
            new Municipality { Id = 15, Name = "Santa Clara", ProvinceId = 8 },
            new Municipality { Id = 16, Name = "Caibarién", ProvinceId = 8 },

            // Sancti Spíritus
            new Municipality { Id = 17, Name = "Sancti Spíritus", ProvinceId = 9 },
            new Municipality { Id = 18, Name = "Trinidad", ProvinceId = 9 },

            // Ciego de Ávila
            new Municipality { Id = 19, Name = "Ciego de Ávila", ProvinceId = 10 },
            new Municipality { Id = 20, Name = "Morón", ProvinceId = 10 },

            // Camagüey
            new Municipality { Id = 21, Name = "Camagüey", ProvinceId = 11 },
            new Municipality { Id = 22, Name = "Florida", ProvinceId = 11 },

            // Las Tunas
            new Municipality { Id = 23, Name = "Las Tunas", ProvinceId = 12 },
            new Municipality { Id = 24, Name = "Puerto Padre", ProvinceId = 12 },

            // Granma
            new Municipality { Id = 25, Name = "Bayamo", ProvinceId = 13 },
            new Municipality { Id = 26, Name = "Manzanillo", ProvinceId = 13 },

            // Holguín
            new Municipality { Id = 27, Name = "Holguín", ProvinceId = 14 },
            new Municipality { Id = 28, Name = "Banes", ProvinceId = 14 },

            // Santiago de Cuba
            new Municipality { Id = 29, Name = "Santiago de Cuba", ProvinceId = 15 },
            new Municipality { Id = 30, Name = "Contramaestre", ProvinceId = 15 },

            // Guantánamo
            new Municipality { Id = 31, Name = "Guantánamo", ProvinceId = 16 },
            new Municipality { Id = 32, Name = "Baracoa", ProvinceId = 16 },

            // The rest of the 168 municipalities of the country.
            new Municipality { Id = 33, Name = "Sandino", ProvinceId = 1 },
            new Municipality { Id = 34, Name = "Mantua", ProvinceId = 1 },
            new Municipality { Id = 35, Name = "Minas de Matahambre", ProvinceId = 1 },
            new Municipality { Id = 36, Name = "La Palma", ProvinceId = 1 },
            new Municipality { Id = 37, Name = "Los Palacios", ProvinceId = 1 },
            new Municipality { Id = 38, Name = "Consolación del Sur", ProvinceId = 1 },
            new Municipality { Id = 39, Name = "San Luis", ProvinceId = 1 },
            new Municipality { Id = 40, Name = "San Juan y Martínez", ProvinceId = 1 },
            new Municipality { Id = 41, Name = "Guane", ProvinceId = 1 },
            new Municipality { Id = 42, Name = "Bahía Honda", ProvinceId = 2 },
            new Municipality { Id = 43, Name = "Guanajay", ProvinceId = 2 },
            new Municipality { Id = 44, Name = "Caimito", ProvinceId = 2 },
            new Municipality { Id = 45, Name = "Bauta", ProvinceId = 2 },
            new Municipality { Id = 46, Name = "San Antonio de los Baños", ProvinceId = 2 },
            new Municipality { Id = 47, Name = "Güira de Melena", ProvinceId = 2 },
            new Municipality { Id = 48, Name = "Alquízar", ProvinceId = 2 },
            new Municipality { Id = 49, Name = "Candelaria", ProvinceId = 2 },
            new Municipality { Id = 50, Name = "San Cristóbal", ProvinceId = 2 },
            new Municipality { Id = 51, Name = "Bejucal", ProvinceId = 3 },
            new Municipality { Id = 52, Name = "Jaruco", ProvinceId = 3 },
            new Municipality { Id = 53, Name = "Santa Cruz del Norte", ProvinceId = 3 },
            new Municipality { Id = 54, Name = "Madruga", ProvinceId = 3 },
            new Municipality { Id = 55, Name = "Nueva Paz", ProvinceId = 3 },
            new Municipality { Id = 56, Name = "San Nicolás", ProvinceId = 3 },
            new Municipality { Id = 57, Name = "Melena del Sur", ProvinceId = 3 },
            new Municipality { Id = 58, Name = "Batabanó", ProvinceId = 3 },
            new Municipality { Id = 59, Name = "Quivicán", ProvinceId = 3 },
            new Municipality { Id = 60, Name = "Centro Habana", ProvinceId = 5 },
            new Municipality { Id = 61, Name = "La Habana Vieja", ProvinceId = 5 },
            new Municipality { Id = 62, Name = "Regla", ProvinceId = 5 },
            new Municipality { Id = 63, Name = "La Habana del Este", ProvinceId = 5 },
            new Municipality { Id = 64, Name = "Guanabacoa", ProvinceId = 5 },
            new Municipality { Id = 65, Name = "San Miguel del Padrón", ProvinceId = 5 },
            new Municipality { Id = 66, Name = "Diez de Octubre", ProvinceId = 5 },
            new Municipality { Id = 67, Name = "Cerro", ProvinceId = 5 },
            new Municipality { Id = 68, Name = "Marianao", ProvinceId = 5 },
            new Municipality { Id = 69, Name = "La Lisa", ProvinceId = 5 },
            new Municipality { Id = 70, Name = "Boyeros", ProvinceId = 5 },
            new Municipality { Id = 71, Name = "Arroyo Naranjo", ProvinceId = 5 },
            new Municipality { Id = 72, Name = "Cotorro", ProvinceId = 5 },
            new Municipality { Id = 73, Name = "Cárdenas", ProvinceId = 6 },
            new Municipality { Id = 74, Name = "Martí", ProvinceId = 6 },
            new Municipality { Id = 75, Name = "Colón", ProvinceId = 6 },
            new Municipality { Id = 76, Name = "Perico", ProvinceId = 6 },
            new Municipality { Id = 77, Name = "Jovellanos", ProvinceId = 6 },
            new Municipality { Id = 78, Name = "Pedro Betancourt", ProvinceId = 6 },
            new Municipality { Id = 79, Name = "Limonar", ProvinceId = 6 },
            new Municipality { Id = 80, Name = "Unión de Reyes", ProvinceId = 6 },
            new Municipality { Id = 81, Name = "Ciénaga de Zapata", ProvinceId = 6 },
            new Municipality { Id = 82, Name = "Jagüey Grande", ProvinceId = 6 },
            new Municipality { Id = 83, Name = "Calimete", ProvinceId = 6 },
            new Municipality { Id = 84, Name = "Los Arabos", ProvinceId = 6 },
            new Municipality { Id = 85, Name = "Aguada de Pasajeros", ProvinceId = 7 },
            new Municipality { Id = 86, Name = "Rodas", ProvinceId = 7 },
            new Municipality { Id = 87, Name = "Palmira", ProvinceId = 7 },
            new Municipality { Id = 88, Name = "Lajas", ProvinceId = 7 },
            new Municipality { Id = 89, Name = "Cumanayagua", ProvinceId = 7 },
            new Municipality { Id = 90, Name = "Abreus", ProvinceId = 7 },
            new Municipality { Id = 91, Name = "Corralillo", ProvinceId = 8 },
            new Municipality { Id = 92, Name = "Quemado de Güines", ProvinceId = 8 },
            new Municipality { Id = 93, Name = "Sagua la Grande", ProvinceId = 8 },
            new Municipality { Id = 94, Name = "Encrucijada", ProvinceId = 8 },
            new Municipality { Id = 95, Name = "Camajuaní", ProvinceId = 8 },
            new Municipality { Id = 96, Name = "Remedios", ProvinceId = 8 },
            new Municipality { Id = 97, Name = "Placetas", ProvinceId = 8 },
            new Municipality { Id = 98, Name = "Cifuentes", ProvinceId = 8 },
            new Municipality { Id = 99, Name = "Santo Domingo", ProvinceId = 8 },
            new Municipality { Id = 100, Name = "Ranchuelo", ProvinceId = 8 },
            new Municipality { Id = 101, Name = "Manicaragua", ProvinceId = 8 },
            new Municipality { Id = 102, Name = "Yaguajay", ProvinceId = 9 },
            new Municipality { Id = 103, Name = "Jatibonico", ProvinceId = 9 },
            new Municipality { Id = 104, Name = "Taguasco", ProvinceId = 9 },
            new Municipality { Id = 105, Name = "Cabaiguán", ProvinceId = 9 },
            new Municipality { Id = 106, Name = "Fomento", ProvinceId = 9 },
            new Municipality { Id = 107, Name = "La Sierpe", ProvinceId = 9 },
            new Municipality { Id = 108, Name = "Chambas", ProvinceId = 10 },
            new Municipality { Id = 109, Name = "Bolivia", ProvinceId = 10 },
            new Municipality { Id = 110, Name = "Primero de Enero", ProvinceId = 10 },
            new Municipality { Id = 111, Name = "Ciro Redondo", ProvinceId = 10 },
            new Municipality { Id = 112, Name = "Florencia", ProvinceId = 10 },
            new Municipality { Id = 113, Name = "Majagua", ProvinceId = 10 },
            new Municipality { Id = 114, Name = "Venezuela", ProvinceId = 10 },
            new Municipality { Id = 115, Name = "Baraguá", ProvinceId = 10 },
            new Municipality { Id = 116, Name = "Carlos Manuel de Céspedes", ProvinceId = 11 },
            new Municipality { Id = 117, Name = "Esmeralda", ProvinceId = 11 },
            new Municipality { Id = 118, Name = "Sierra de Cubitas", ProvinceId = 11 },
            new Municipality { Id = 119, Name = "Minas", ProvinceId = 11 },
            new Municipality { Id = 120, Name = "Nuevitas", ProvinceId = 11 },
            new Municipality { Id = 121, Name = "Guáimaro", ProvinceId = 11 },
            new Municipality { Id = 122, Name = "Sibanicú", ProvinceId = 11 },
            new Municipality { Id = 123, Name = "Vertientes", ProvinceId = 11 },
            new Municipality { Id = 124, Name = "Jimaguayú", ProvinceId = 11 },
            new Municipality { Id = 125, Name = "Najasa", ProvinceId = 11 },
            new Municipality { Id = 126, Name = "Santa Cruz del Sur", ProvinceId = 11 },
            new Municipality { Id = 127, Name = "Manatí", ProvinceId = 12 },
            new Municipality { Id = 128, Name = "Jesús Menéndez", ProvinceId = 12 },
            new Municipality { Id = 129, Name = "Majibacoa", ProvinceId = 12 },
            new Municipality { Id = 130, Name = "Jobabo", ProvinceId = 12 },
            new Municipality { Id = 131, Name = "Colombia", ProvinceId = 12 },
            new Municipality { Id = 132, Name = "Amancio", ProvinceId = 12 },
            new Municipality { Id = 133, Name = "Río Cauto", ProvinceId = 13 },
            new Municipality { Id = 134, Name = "Cauto Cristo", ProvinceId = 13 },
            new Municipality { Id = 135, Name = "Jiguaní", ProvinceId = 13 },
            new Municipality { Id = 136, Name = "Yara", ProvinceId = 13 },
            new Municipality { Id = 137, Name = "Campechuela", ProvinceId = 13 },
            new Municipality { Id = 138, Name = "Media Luna", ProvinceId = 13 },
            new Municipality { Id = 139, Name = "Niquero", ProvinceId = 13 },
            new Municipality { Id = 140, Name = "Pilón", ProvinceId = 13 },
            new Municipality { Id = 141, Name = "Bartolomé Masó", ProvinceId = 13 },
            new Municipality { Id = 142, Name = "Buey Arriba", ProvinceId = 13 },
            new Municipality { Id = 143, Name = "Guisa", ProvinceId = 13 },
            new Municipality { Id = 144, Name = "Gibara", ProvinceId = 14 },
            new Municipality { Id = 145, Name = "Rafael Freyre", ProvinceId = 14 },
            new Municipality { Id = 146, Name = "Antilla", ProvinceId = 14 },
            new Municipality { Id = 147, Name = "Báguanos", ProvinceId = 14 },
            new Municipality { Id = 148, Name = "Calixto García", ProvinceId = 14 },
            new Municipality { Id = 149, Name = "Cacocum", ProvinceId = 14 },
            new Municipality { Id = 150, Name = "Urbano Noris", ProvinceId = 14 },
            new Municipality { Id = 151, Name = "Cueto", ProvinceId = 14 },
            new Municipality { Id = 152, Name = "Mayarí", ProvinceId = 14 },
            new Municipality { Id = 153, Name = "Frank País", ProvinceId = 14 },
            new Municipality { Id = 154, Name = "Sagua de Tánamo", ProvinceId = 14 },
            new Municipality { Id = 155, Name = "Moa", ProvinceId = 14 },
            new Municipality { Id = 156, Name = "Mella", ProvinceId = 15 },
            new Municipality { Id = 157, Name = "San Luis", ProvinceId = 15 },
            new Municipality { Id = 158, Name = "Segundo Frente", ProvinceId = 15 },
            new Municipality { Id = 159, Name = "Songo-La Maya", ProvinceId = 15 },
            new Municipality { Id = 160, Name = "Palma Soriano", ProvinceId = 15 },
            new Municipality { Id = 161, Name = "Tercer Frente", ProvinceId = 15 },
            new Municipality { Id = 162, Name = "Guamá", ProvinceId = 15 },
            new Municipality { Id = 163, Name = "El Salvador", ProvinceId = 16 },
            new Municipality { Id = 164, Name = "Manuel Tames", ProvinceId = 16 },
            new Municipality { Id = 165, Name = "Yateras", ProvinceId = 16 },
            new Municipality { Id = 166, Name = "Maisí", ProvinceId = 16 },
            new Municipality { Id = 167, Name = "Imías", ProvinceId = 16 },
            new Municipality { Id = 168, Name = "San Antonio del Sur", ProvinceId = 16 },
            new Municipality { Id = 169, Name = "Caimanera", ProvinceId = 16 },
            new Municipality { Id = 170, Name = "Niceto Pérez", ProvinceId = 16 }
        );

        builder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserRole)
                  .IsRequired();
            entity.Property(e => e.CreatedAt)
                  .IsRequired();
            entity.Property(e => e.UpdatedAt)
                  .IsRequired();
            // entity.Property(e=> e.RefreshToken)
            //       .IsRequired();
        });


        builder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id);

        });

        builder.Entity<MedicalReviewer>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasOne(mr => mr.User)
              .WithOne()
              .HasForeignKey<MedicalReviewer>(mr => mr.UserId)
              .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(mr => mr.SectionResponsible)
                .WithMany(sr => sr.MedicalReviewers)
                .HasForeignKey(mr => mr.SectionResponsibleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(mr => mr.Province)
              .WithMany()
              .HasForeignKey(mr => mr.ProvinceId)
              .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(mr => mr.Municipality)
              .WithMany()
              .HasForeignKey(mr => mr.MunicipalityId)
              .OnDelete(DeleteBehavior.Restrict);

            entity.Property(e => e.Institution)
                 .IsRequired()
                 .HasMaxLength(100);

            entity.Property(e => e.ProfessionalLicense)
                      .IsRequired()
                      .HasMaxLength(20);

            entity.Property(e => e.Specialty)
                      .IsRequired(false)
                      .HasMaxLength(100);

            entity.OwnsOne(e => e.IdentityNumber, id =>
                    {
                        id.Property(p => p.Value)
                                .HasColumnName("IdentityNumber")
                                .IsRequired()
                                .HasMaxLength(20);

                        // Age es propiedad calculada, no se guarda en BD
                        id.Ignore(v => v.Age);

                        id.HasIndex(p => p.Value)
                                .IsUnique();
                    });



        });

        builder.Entity<SectionResponsible>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasOne(sr => sr.User)
              .WithOne()
              .HasForeignKey<SectionResponsible>(sr => sr.UserId)
              .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(sr => sr.Province)
                .WithMany()
                .HasForeignKey(sr => sr.ProvinceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(sr => sr.Municipality)
              .WithMany()
              .HasForeignKey(sr => sr.MunicipalityId)
              .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(sr => sr.Admin)
                .WithMany(ad => ad.RegisteredResponsibles)
                .HasForeignKey(sr => sr.AdminId)
                .OnDelete(DeleteBehavior.Restrict);

        });


        // Report DbContext configurations for relationships and constraints
        builder.Entity<AdverseEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.StartDate)
                  .IsRequired(false);

            entity.Property(e => e.FinishDate)
                    .IsRequired(false);

            entity.Property(e => e.Description)
                  .IsRequired(false)
                  .HasMaxLength(800);
            entity.Property(e => e.CurrentStatus)
                  .IsRequired()
                  .HasConversion<string>();
            entity.Property(e => e.Intensity)
                  .IsRequired()
                  .HasConversion<string>();
            entity.Property(e => e.SeverityLevel)
                  .IsRequired()
                  .HasConversion<string>();
            entity.Property(e => e.VisitedDoctor)
                .IsRequired(false);

            entity.Property(e => e.WentToEmergencyRoom)
                .IsRequired(false);

            entity.Property(e => e.PermanentDisability)
                .IsRequired(false);

            entity.Property(e => e.WasHospitalized)
                .IsRequired(false);

            entity.Property(e => e.Anomaly)
                .IsRequired(false);

            entity.Property(e => e.NoComplications)
                .IsRequired(false);

            entity.Property(e => e.ResultedInDeath)
                .IsRequired(false);

            entity.Property(e => e.LaboratoryResults)
                .IsRequired(false)
                .HasMaxLength(300);

            entity.Property(e => e.MedDRACode)
                .IsRequired(false)
                .HasMaxLength(200);

            entity.Property(e => e.RetClassification)
                .IsRequired(false)
                .HasMaxLength(200);



            entity.HasOne(e => e.AefiReport)
              .WithMany(r => r.AdverseEvents)
              .HasForeignKey(e => e.AefiReportId)
              .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Symptom)
              .WithMany(s => s.AdverseEvents)
              .HasForeignKey(e => e.SymptomId)
              .OnDelete(DeleteBehavior.Restrict);

        
            entity.Property(e => e.ReportedAs)
                .HasMaxLength(150);
        });

        builder.Entity<AefiReport>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ReportDate)
                  .IsRequired();

            entity.Property(e => e.Status)
              .HasConversion<string>()
              .IsRequired()
              .HasMaxLength(50);

            entity.Property(e => e.NotificationNumber)
                  .IsRequired()
                  .HasMaxLength(100);

            entity.Property(e => e.IdempotencyKey)
                .IsRequired()
                .HasMaxLength(50);

            entity.HasIndex(e => e.IdempotencyKey)
            .IsUnique();

            entity.HasIndex(e => e.NotificationNumber)
            .IsUnique();

            entity.Property(e => e.isMedicalReport)
                .IsRequired();

            entity.HasOne(r => r.VaccinatedSubject)
              .WithMany(p => p.AefiReports)
              .HasForeignKey(r => r.VaccinatedSubjectId)
              .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Reporter)
            .WithMany(p => p.AefiReports)
            .HasForeignKey(r => r.ReporterId)
            .OnDelete(DeleteBehavior.Restrict);

        
            entity.Property(e => e.Narrative).HasMaxLength(2000);
            entity.Property(e => e.Source).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.Version).IsConcurrencyToken();
        });

        builder.Entity<Symptom>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(120);

            entity.Property(p => p.NormalizedName)
            .IsRequired(false)
            .HasMaxLength(120);

            entity.HasIndex(p => p.NormalizedName)
            .IsUnique()
            .HasFilter("`NormalizedName` IS NOT NULL");

            entity.Property(e => e.Description)
                    .IsRequired(false)
                    .HasMaxLength(300);

            entity.Property(p => p.Category)
            .IsRequired()
            .HasMaxLength(30);

            entity.Property(p => p.IsActive)
                .IsRequired();

        });

        builder.Entity<Vaccination>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Site)
              .IsRequired()
              .HasConversion<string>();

            entity.Property(e => e.DoseNumber)
              .IsRequired()
              .HasConversion<string>();

            entity.Property(e => e.AdministrationDate)
              .IsRequired(false);


            entity.HasOne(v => v.Lot)
              .WithMany()
              .HasForeignKey(v => v.LotId)
              .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.AefiReport)
                .WithMany(ar => ar.Vaccinations)
                .HasForeignKey(v => v.AefiReportId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.VaccinationCenter)
                .WithMany()
                .HasForeignKey(v => v.VaccinationCenterId)
                .OnDelete(DeleteBehavior.Restrict);

        
            entity.Property(e => e.DatePrecision)
                .HasConversion<string>()
                .HasMaxLength(20);
            entity.Property(e => e.ReportedVaccine).HasMaxLength(150);
            entity.Property(e => e.ReportedLot).HasMaxLength(50);
            entity.Property(e => e.ReportedCenter).HasMaxLength(150);
            entity.HasOne(v => v.Vaccine)
                .WithMany(v => v.Vaccinations)
                .HasForeignKey(v => v.VaccineId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Vaccine>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name)
              .IsRequired()
              .HasMaxLength(150);

            entity.Property(e => e.NormalizedName)
              .IsRequired(false)
              .HasMaxLength(150);

            entity.HasIndex(e => e.NormalizedName)
              .IsUnique()
              .HasFilter("`NormalizedName` IS NOT NULL");

            entity.Property(e => e.Type)
              .IsRequired()
              .HasConversion<string>();

            entity.HasOne(e => e.Manufacturer)
            .WithMany()
            .HasForeignKey(e => e.ManufacturerId)
            .OnDelete(DeleteBehavior.Restrict);


            entity.Property(e => e.TargetPathology)
                  .IsRequired()
                  .HasMaxLength(130);

            entity.Property(e => e.Description)
              .IsRequired(false)
              .HasMaxLength(500);

            entity.Property(e => e.IsActive)
              .IsRequired();
        });

        builder.Entity<VaccinatedSubject>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.FullName)
            .IsRequired(false)
            .HasMaxLength(150);

            entity.OwnsOne(e => e.IdentityNumber, id =>
                    {
                        id.Property(p => p.Value)
                                .HasColumnName("IdentityNumber")
                                .IsRequired(false)
                                .HasMaxLength(20);

                        id.HasIndex(p => p.Value);
                    });

            entity.Property(e => e.Gender)
            .IsRequired()
            .HasConversion<string>();

            entity.Property(e => e.IsPregnant)
            .IsRequired(false);

            entity.Property(e => e.Address)
            .HasMaxLength(250);

            entity.Property(e => e.PhoneNumber)
            .HasMaxLength(20);

            entity.Property(e => e.Email)
            .HasMaxLength(100);

            entity.Property(e => e.CurrentMedications)
                .HasMaxLength(250);

            entity.Property(e => e.Allergies)
            .HasMaxLength(250);

            entity.Property(e => e.MedicalHistory)
                .HasMaxLength(400);

            entity.HasOne(e => e.Province)
            .WithMany()
            .HasForeignKey(e => e.ProvinceId)
            .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Municipality)
            .WithMany()
            .HasForeignKey(e => e.MunicipalityId)
            .OnDelete(DeleteBehavior.Restrict);

        });

        builder.Entity<Reporter>(entity =>
       {
           entity.HasKey(e => e.Id);

           entity.Property(e => e.FullName)
          .IsRequired(false)
          .HasMaxLength(150);

           entity.Property(e => e.Gender)
                     .IsRequired()
                     .HasConversion<string>();

           //    entity.OwnsOne(e => e.IdentityNumber, id =>
           //              {
           //                  id.Property(p => p.Value)
           //                          .HasColumnName("IdentityNumber")
           //                          .IsRequired()
           //                          .HasMaxLength(20);

           //                  id.HasIndex(p => p.Value)
           //                          .IsUnique();
           //              });
           entity.Property(x => x.IdentityNumberEncrypted)
                   .HasMaxLength(500)
                   .IsRequired(false);

           entity.Property(x => x.IdentityNumberBlindIndex)
               .HasMaxLength(64)
               .IsRequired(false);

           entity.HasIndex(x => x.IdentityNumberBlindIndex);

           entity.Property(x => x.DateOfBirth)
               .IsRequired(false);

           entity.Property(e => e.ReporterRelationship)
          .IsRequired()
          .HasConversion<string>();


           entity.Property(e => e.PhoneNumber)
          .IsRequired(false)
          .HasMaxLength(20);

           entity.Property(e => e.Email)
          .IsRequired(false)
          .HasMaxLength(100);

           entity.Property(e => e.ProfessionalLicense)
               .IsRequired(false)
               .HasMaxLength(30);

           entity.Property(e => e.Institution)
          .IsRequired(false)
          .HasMaxLength(100);

           entity.HasOne(e => e.Province)
          .WithMany()
          .HasForeignKey(e => e.ProvinceId)
          .OnDelete(DeleteBehavior.Restrict);

           entity.HasOne(e => e.Municipality)
          .WithMany()
          .HasForeignKey(e => e.MunicipalityId)
          .OnDelete(DeleteBehavior.Restrict);



       });

        builder.Entity<MedicalReview>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.ClinicalSignificance)
           .IsRequired()
           .HasConversion<string>();

            entity.Property(e => e.Causality)
           .IsRequired()
           .HasConversion<string>();

            entity.Property(e => e.ReviewedAt)
           .IsRequired();

            entity.HasOne(mr => mr.MedicalReviewAssignment)
            .WithOne(mra => mra.MedicalReview)
            .HasForeignKey<MedicalReview>(mr => mr.MedicalReviewAssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        
            entity.Property(e => e.IdempotencyKey).HasMaxLength(50);
            entity.HasIndex(e => e.IdempotencyKey).IsUnique();
        });


        builder.Entity<Admin>(entity =>
        {
            entity.HasKey(e => e.Id);


            entity.HasOne(sr => sr.User)
            .WithOne()
            .HasForeignKey<Admin>(sr => sr.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        });


        builder.Entity<Alert>(entity =>
       {
           entity.HasKey(e => e.Id);

           entity.Property(a => a.ReadAt)
               .IsRequired(false);

           entity.Property(a => a.IsActive)
               .IsRequired();

           entity.Property(a => a.IsRead)
               .IsRequired();


           entity.HasOne(a => a.SectionResponsible)
               .WithMany(sr => sr.ReceivedAlerts)
               .HasForeignKey(a => a.SectionResponsibleId)
               .OnDelete(DeleteBehavior.Restrict);


           entity.HasOne(a => a.AefiReport)
               .WithMany(ar => ar.Alerts)
               .HasForeignKey(a => a.AefiReportId)
               .OnDelete(DeleteBehavior.Restrict);

       });


        builder.Entity<MedicalReviewAssignment>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(a => a.AssignedAt)
                .IsRequired();

            entity.Property(a => a.Status)
                .IsRequired()
                .HasConversion<string>();

            entity.Property(a => a.RejectionReason)
                .IsRequired(false)
                .HasMaxLength(300);

            entity.Property(a => a.RowVersion)
                .IsRowVersion();


            entity.HasOne(a => a.SectionResponsible)
                .WithMany(sr => sr.ManagedReviews)
                .HasForeignKey(a => a.SectionResponsibleId)
                .OnDelete(DeleteBehavior.Restrict);


            entity.HasOne(a => a.AefiReport)
                .WithMany(ar => ar.MedicalReviewAssignments)
                .HasForeignKey(a => a.AefiReportId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.MedicalReviewer)
               .WithMany(ar => ar.MedicalReviews)
               .HasForeignKey(a => a.MedicalReviewerId)
               .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(a => new
            {
                a.Status,
                a.AssignedAt
            });

        });

        builder.Entity<VaccinationCenter>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(a => a.Name)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(a => a.Address)
               .IsRequired()
               .HasMaxLength(300);

            entity.HasOne(vc => vc.Municipality)
                .WithMany()
                .HasForeignKey(vc => vc.MunicipalityId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(vc => vc.Province)
                .WithMany()
                .HasForeignKey(vc => vc.ProvinceId)
                .OnDelete(DeleteBehavior.Restrict);

        });

        builder.Entity<Lot>(entity =>
       {
           entity.HasKey(e => e.Id);

           entity.Property(l => l.LotNumber)
               .IsRequired()
               .HasMaxLength(50);

           entity.HasOne(l => l.Vaccine)
               .WithMany(v => v.Lots)
               .HasForeignKey(vc => vc.VaccineId)
               .OnDelete(DeleteBehavior.Restrict);

       });


        builder.Entity<Manufacturer>(entity =>
       {
           entity.HasKey(e => e.Id);

           entity.Property(e => e.Name)
               .IsRequired()
               .HasMaxLength(150);

           entity.HasIndex(e => e.Name);

           entity.Property(e => e.Country)
            .IsRequired(false)
            .HasMaxLength(150);

           //        entity.HasData(
           //                new Manufacturer { Name = "Instituto Finlay de Vacunas (IFV)", Country = "Cuba" }
           //        );

       });


        builder.Entity<RefreshToken>(entity =>
     {
         entity.HasKey(e => e.Id);

         entity.HasOne(l => l.User)
             .WithMany()
             .HasForeignKey(vc => vc.UserId)
             .OnDelete(DeleteBehavior.Cascade);

     });

        builder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.EntityName)
            .IsRequired();

            entity.Property(e => e.Action)
            .IsRequired();


        });

        builder.Entity<ReportDuplicate>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.EnumReportDuplicate)
            .HasConversion<string>()
            .IsRequired();

            entity.HasOne(e => e.AefiReportOriginal)
            .WithMany()
            .HasForeignKey(e => e.AefiReportOriginalId)
            .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.AefiReportCopy)
            .WithMany()
            .HasForeignKey(e => e.AefiReportCopyId)
            .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<DataContribution>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Field).IsRequired().HasMaxLength(60);
            entity.Property(e => e.Value).IsRequired().HasMaxLength(2000);
            entity.Property(e => e.Origin).IsRequired().HasMaxLength(30);
            entity.Property(e => e.ContributorName).HasMaxLength(256);
            entity.HasOne(e => e.AefiReport)
                .WithMany(r => r.Contributions)
                .HasForeignKey(e => e.AefiReportId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Type).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Payload).IsRequired();
            entity.Property(e => e.LastError).HasMaxLength(500);
            entity.HasIndex(e => new { e.ProcessedAtUtc, e.NextAttemptAtUtc });
        });


    }
}