using System.Text.Json.Serialization;
using Finlay.PharmaVigilance.Api.Common;
using Finlay.PharmaVigilance.Application.IServices.Common;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Finlay.PharmaVigilance.Api;

public static class DependencyInjection
{
    /// <summary>Controllers, who may call from a browser, limits and the real address of the caller.</summary>
    public static IServiceCollection AddPresentation(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddControllers()
            .AddJsonOptions(options =>
            {
                // By name only: a number that is not in the list would be stored as it comes.
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
                // Those messages name the classes of the server.
                options.AllowInputFormatterExceptionMessages = false;
            });

        services.Configure<ApiBehaviorOptions>(options => options.InvalidModelStateResponseFactory = context =>
            new BadRequestObjectResult(new
            {
                success = false,
                status = 400,
                message = "Validation failed",
                errors = context.ModelState.Where(x => x.Value!.Errors.Count > 0)
                    .Select(x => new { Field = x.Key, Errors = x.Value!.Errors.Select(Explain) })
            }));

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        // Which pages may call the API from a browser. When the page is on the same domain, none is
        // needed. Others: Cors__AllowedOrigins="https://a.example.com,https://b.example.com"
        var allowedOrigins = (configuration["Cors:AllowedOrigins"] ?? "")
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(origin => origin.TrimEnd('/'))
            .Where(origin => origin != "*")
            .ToList();
        if (environment.IsDevelopment())
            allowedOrigins.Add("http://localhost:5173");

        services.AddCors(options => options.AddPolicy("Frontend", policy => policy
            .WithOrigins([.. allowedOrigins.Distinct()])
            .WithHeaders("Authorization", "Content-Type", "Idempotency-Key")
            .WithExposedHeaders("Retry-After")
            .WithMethods("GET", "POST", "DELETE")
            .AllowCredentials()));

        // The address of the person comes in X-Forwarded-For, but only if it was written by the proxy
        // that is next to the server. Anybody can send that header from outside.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = configuration.GetValue("Proxy:Hops", 1);
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            foreach (var network in (configuration["Proxy:Networks"] ?? "127.0.0.0/8,::1/128,10.0.0.0/8,172.16.0.0/12,192.168.0.0/16,100.64.0.0/10,fc00::/7").Split(','))
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network.Trim()));
        });

        services.AddRequestLimits(configuration);
        services.AddScoped<IUserContextService, UserContextService>();
        services.AddSingleton<AbuseGuard>();

        return services;
    }

    /// <summary>Our own messages pass as they are; those of the framework are in English and technical.</summary>
    private static string Explain(ModelError error) =>
        error.Exception is not null || string.IsNullOrEmpty(error.ErrorMessage)
        || error.ErrorMessage.EndsWith("field is required.") || error.ErrorMessage.EndsWith("is not valid.") || error.ErrorMessage.EndsWith("is invalid.")
        || error.ErrorMessage.StartsWith("The input")
            ? "Hay un dato que falta o que no se entiende."
            : error.ErrorMessage;
}
