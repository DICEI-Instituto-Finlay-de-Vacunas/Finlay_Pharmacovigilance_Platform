using Finlay.PharmaVigilance.Infrastructure.Captcha;
using Finlay.PharmaVigilance.Application.Common.EventBus;
using Finlay.PharmaVigilance.Infrastructure.Outbox;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Finlay.PharmaVigilance.Application.IRepository;
using Finlay.PharmaVigilance.Infrastructure.Repository;
using Microsoft.AspNetCore.Identity;
using Finlay.PharmaVigilance.Domain.Entities;
using Finlay.PharmaVigilance.Application.Common.Authentication;
using Finlay.PharmaVigilance.Infrastructure.Authentication;
using Microsoft.Extensions.Options;
using Finlay.PharmaVigilance.Application.Authentication;
using Finlay.PharmaVigilance.Infrastructure.Initializer;
using Finlay.PharmaVigilance.Application.IUnitOfWorkPattern;
using Finlay.PharmaVigilance.Infrastructure.UnitOfWorkPattern;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Http;
using System.Text.Json;
using Finlay.PharmaVigilance.Application.Repository;
using Finlay.PharmaVigilance.Application.IServices;
using Finlay.PharmaVigilance.Application.IServices.Common;
using Finlay.PharmaVigilance.Infrastructure.Email;
using Finlay.PharmaVigilance.Infrastructure.BackgroundServices;
using Finlay.PharmaVigilance.Infrastructure.Encryption;

namespace Finlay.PharmaVigilance.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Adds application-specific services to the dependency injection container 
    /// </summary>
    /// <param name="services">The IServiceCollection to add services to.</param>
    /// <returns>The modified IServiceCollection.</returns>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, ConfigurationManager configuration)

    {

        // Database Configuration
        var connection = new MySqlConnector.MySqlConnectionStringBuilder(configuration.GetConnectionString("AppDbConnectionString") ?? "");
        // To a database on another site, always encrypted: the default would accept going without it.
        if (connection.SslMode == MySqlConnector.MySqlSslMode.Preferred && connection.Server.Contains('.') && connection.Server != "127.0.0.1")
            connection.SslMode = MySqlConnector.MySqlSslMode.Required;
        var connectionString = connection.ConnectionString;

        // Fixed on purpose: asking the server would need it to be up before the API, and the lowest
        // version keeps the queries valid both on MySQL 8 and on TiDB.
        var serverVersion = ServerVersion.Parse(configuration["Database:ServerVersion"] ?? "8.0.11-mysql");

        services.AddScoped<AuditInterceptor>();
        services.AddScoped<IAuditTrail, AuditTrail>();

        services.AddDbContext<FinlayDbContext>((serviceProvider, options) =>
                {
                    options.UseMySql(
                        connectionString,
                        serverVersion,
                        mysql => mysql.EnableRetryOnFailure(3));

                    options.AddInterceptors(
                        serviceProvider.GetRequiredService<AuditInterceptor>());
                });


        // Add HttpContextAccessor for accessing the current HTTP context
        services.AddHttpContextAccessor();

        //Identity configuration
        services.AddIdentity<User, Role>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                    options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
                    options.Password.RequiredLength = 10;
                    options.Password.RequiredUniqueChars = 5;
                    options.Lockout.MaxFailedAccessAttempts = 10;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                    options.Tokens.PasswordResetTokenProvider = AccountLinkTokenProvider.Name;
                })
               .AddEntityFrameworkStores<FinlayDbContext>()
               .AddErrorDescriber<SpanishIdentityErrors>()
               .AddPasswordValidator<PasswordRules>()
               .AddTokenProvider<AccountLinkTokenProvider>(AccountLinkTokenProvider.Name);

        services.Configure<PasswordHasherOptions>(options => options.IterationCount = 600_000);


        // Authentication and Authorization
        services.AddAuth(configuration);

        services.Configure<EncryptionOptions>(
            configuration.GetSection("Encryption")
        );


        //services.AddScoped<ICaptchaService, CaptchaService>();
        services.AddHttpClient<ICaptchaService, FriendlyCaptchaService>(client => client.Timeout = TimeSpan.FromSeconds(8));


        // Add custom repositories and services       
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        // services.AddSingleton<IConverter>(new SynchronizedConverter(new PdfTools()));
        // services.AddScoped<IPdfService, PdfService>();

        // Message


        // Notices are stored in the database and sent from there (see Outbox).
        if (!string.IsNullOrWhiteSpace(configuration["Email:Smtp:Host"]))
            services.AddScoped<IEmailService, SmtpEmailService>();
        else
            services.AddHttpClient<IEmailService, EmailJsService>();
        services.AddScoped<IEventBus, OutboxEventBus>();
        services.AddScoped<NoticeSender>();
        services.AddScoped<IActivationLinks>(p => p.GetRequiredService<NoticeSender>());
        services.AddHostedService<OutboxWorker>();

        services.AddHostedService<AssignmentExpirationBackgroundService>();
        services.AddHostedService<SessionCleanup>();

        services.AddScoped<IIdentityManager, IdentityManager>();
        services.AddScoped<IAdverseEventRepository, AdverseEventRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<ISymptomRepository, SymptomRepository>();
        services.AddScoped<IVaccinationRepository, VaccinationRepository>();
        services.AddScoped<IVaccineRepository, VaccineRepository>();
        services.AddScoped<ISectionResponsibleRepository, SectionResponsibleRepository>();
        services.AddScoped<IMedicalReviewerRepository, MedicalReviewerRepository>();
        services.AddScoped<IMedicalReviewRepository, MedicalReviewRepository>();
        services.AddScoped<IVaccinationCenterRepository, VaccinationCenterRepository>();
        services.AddScoped<ILotRepository, LotRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IMedicalAssignmentRepository, MedicalAssignmentRepository>();
        services.AddScoped<IReportDuplicateRepository, ReportDuplicateRepository>();
        services.AddSingleton<EncryptionService>();
        services.AddSingleton<IEncryptionService>(p => p.GetRequiredService<EncryptionService>());


        //Register a service of type IHostedService in the dependency container
        services.AddHostedService<RoleInitializer>();


        return services;

    }


    /// <summary>
    /// Configures JWT authentication services for the application.
    /// </summary>
    /// <param name="services">The IServiceCollection to add services to.</param>
    /// <param name="configuration">The configuration object for accessing application settings.</param>
    /// <returns>The updated IServiceCollection.</returns>
    public static IServiceCollection AddAuth(this IServiceCollection services,
                                              ConfigurationManager configuration)
    {
        var jwtSettings = new JwtSettings();
        configuration.Bind(JwtSettings.SECTION_NAME, jwtSettings);

        services.AddSingleton(jwtSettings); // Registro directo para dependencias que lo necesiten como instancia

        services.AddSingleton(Options.Create(jwtSettings));

        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        // Configuración de autenticación JWT
        services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSettings.Issuer,
                        ValidAudience = jwtSettings.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            System.Text.Encoding.UTF8.GetBytes(jwtSettings.Secret)),
                        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                        ClockSkew = TimeSpan.FromMinutes(1)
                    };

                    options.Events = new JwtBearerEvents
                    {
                        // Signing out, a new password or deleting the account take effect at once.
                        OnTokenValidated = async context =>
                        {
                            var open = Guid.TryParse(context.Principal?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sid)?.Value
                                    ?? context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.Sid)?.Value, out var session)
                                && await context.HttpContext.RequestServices.GetRequiredService<FinlayDbContext>()
                                    .RefreshTokens.AnyAsync(t => t.FamilyId == session && !t.Revoked);
                            if (!open)
                                context.Fail("The session is over.");
                        },

                        OnChallenge = async context =>
                        {
                            context.HandleResponse(); // evita el comportamiento default (302 redirect)
                            context.Response.StatusCode = 401;
                            context.Response.ContentType = "application/json";

                            await context.Response.WriteAsync(JsonSerializer.Serialize(new
                            {
                                success = false,
                                status = 401,
                                message = "Unauthorized. A valid JWT token is required."
                            }));
                        },

                        OnForbidden = async context =>
                        {
                            context.Response.StatusCode = 403;
                            context.Response.ContentType = "application/json";

                            await context.Response.WriteAsync(JsonSerializer.Serialize(new
                            {
                                success = false,
                                status = 403,
                                message = "Forbidden. You do not have permission to access this resource."
                            }));
                        }
                    };
                });

        // Everything requires a signed-in user unless the action is explicitly marked [AllowAnonymous].
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        return services;
    }

}


//scoped : se crea una nueva instacnia por solicitud HTTP.Se
//utiliza para servicios que necesitan tener estados dentro de una
// solicitud, como el accede a la BD

//singleton: viven durante toda la vida de la app
// servicios que no tienen estado o que son costosos de crear, como configuracion o cache


