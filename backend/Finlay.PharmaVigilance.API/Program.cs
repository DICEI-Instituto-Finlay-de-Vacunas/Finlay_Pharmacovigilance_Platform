using Finlay.PharmaVigilance.Infrastructure.Initializer;
using Finlay.PharmaVigilance.Api;
using Finlay.PharmaVigilance.Api.Common;
using Finlay.PharmaVigilance.Application;
using Finlay.PharmaVigilance.Infrastructure;
using Finlay.PharmaVigilance.Api.Middleware;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

StartupChecks.Validate(builder.Configuration, builder.Environment);

builder.Host.UseSerilog((_, services, log) => log
    .MinimumLevel.Information()
    // The framework logs addresses with what was searched for and failed statements with their data.
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    // Nothing uses those keys: sessions and links have their own.
    .MinimumLevel.Override("Microsoft.AspNetCore.DataProtection", LogEventLevel.Error)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Fatal)
    .MinimumLevel.Override("System.Net.Http", LogEventLevel.Warning)
    .ReadFrom.Services(services)
    .WriteTo.Console(new SafeLogFormatter()), preserveStaticLogger: true);

builder.Services.AddPresentation(builder.Configuration, builder.Environment);
builder.Services.AddAplication();
builder.Services.AddInfrastructure(builder.Configuration);

// The API listens on all network interfaces. The port comes from the PORT variable
// (injected by most hosting platforms) and defaults to 5137 for local development.
var port = int.TryParse(Environment.GetEnvironmentVariable("PORT"), out var parsedPort) ? parsedPort : 5137;
builder.WebHost.ConfigureKestrel(options =>
{
    options.Listen(System.Net.IPAddress.Any, port);
    options.AddServerHeader = false;
    // The longest report the form allows takes about 60 KB.
    options.Limits.MaxRequestBodySize = 256 * 1024;
});

var app = builder.Build();

// Only to go back to an older version, with the server stopped: "descifrar-datos".
if (args is ["descifrar-datos"])
{
    await DatabaseInitializer.DecryptAsync(app.Services);
    return;
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Apply EF Core migrations at startup in Development, or in any environment when Database__AutoMigrate=true.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:AutoMigrate"))
{
    await DatabaseInitializer.InitializeAsync(app.Services);
}

// Invented accounts and catalogs for an empty database (Demo__Seed=true); never for real use.
await DemoDataSeeder.SeedAsync(app.Services);

app.UseForwardedHeaders();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseCors("Frontend");
app.UseMiddleware<ErrorHandlingMiddleware>();

// Opt-in: TLS is normally terminated by the hosting platform, so the redirect is off unless requested.
if (app.Configuration.GetValue<bool>("Https:Redirect"))
{
    app.UseHttpsRedirection();
}
app.UseAuthentication();
// After knowing who asks: each member of staff has their own limit, also behind a shared address.
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();

// Lightweight liveness probe for hosting platforms (does not touch the database).
app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).AllowAnonymous();


app.Run();

// Exposed so that the test project can start the real application.
public partial class Program { }
