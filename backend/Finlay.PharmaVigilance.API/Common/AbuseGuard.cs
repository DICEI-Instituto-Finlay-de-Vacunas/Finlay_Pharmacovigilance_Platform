using System.Threading.RateLimiting;
using Finlay.PharmaVigilance.Application.IServices;
using Microsoft.AspNetCore.Mvc;

namespace Finlay.PharmaVigilance.Api.Common;

/// <summary>
/// Protects the actions that anybody can call. With a valid captcha there is nothing else to pass.
/// If the captcha service does not answer, nobody is turned away for it, but fewer requests are
/// allowed per address and in total. The limits can be changed with Abuse__*.
/// </summary>
public sealed class AbuseGuard(IConfiguration configuration) : IDisposable
{
    private readonly PartitionedRateLimiter<string> _reports = Limiter(configuration.GetValue("Abuse:ReportsPerHour", 30), 60);
    private readonly PartitionedRateLimiter<string> _allReports = Limiter(configuration.GetValue("Abuse:AllReportsPerHour", 600), 60);
    private readonly PartitionedRateLimiter<string> _logins = Limiter(configuration.GetValue("Abuse:LoginsPerQuarter", 10), 15);
    private readonly PartitionedRateLimiter<string> _lookups = Limiter(configuration.GetValue("Abuse:LookupsPerQuarter", 60), 15);

    public bool AllowsReport(HttpContext context) => Take(_allReports, "all") && Take(_reports, Address(context));
    public bool AllowsLogin(HttpContext context, string email) => Take(_logins, $"{Address(context)}|{email.ToLowerInvariant()}");
    public bool AllowsLookup(HttpContext context) => Take(_lookups, Address(context));

    public static ObjectResult CaptchaRejected() => new(new
    {
        type = "CaptchaRejected",
        message = "No pudimos comprobar que no es un robot. Vuelva a intentarlo."
    }) { StatusCode = StatusCodes.Status400BadRequest };

    public static ObjectResult TooMany(HttpContext context)
    {
        context.Response.Headers.RetryAfter = "600";
        return new ObjectResult(new
        {
            type = "RateLimitExceeded",
            message = "Hay demasiadas solicitudes desde esta conexión. Espere unos minutos."
        }) { StatusCode = StatusCodes.Status429TooManyRequests };
    }

    private static PartitionedRateLimiter<string> Limiter(int permits, int minutes) =>
        PartitionedRateLimiter.Create<string, string>(key => RateLimitPartition.GetSlidingWindowLimiter(key, _ => new()
        {
            PermitLimit = permits,
            Window = TimeSpan.FromMinutes(minutes),
            SegmentsPerWindow = 5,
            QueueLimit = 0
        }));

    private static bool Take(PartitionedRateLimiter<string> limiter, string key)
    {
        using var lease = limiter.AttemptAcquire(key);
        return lease.IsAcquired;
    }

    // The real address: UseForwardedHeaders already took it from the proxy.
    private static string Address(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    public void Dispose()
    {
        _reports.Dispose();
        _allReports.Dispose();
        _logins.Dispose();
        _lookups.Dispose();
    }
}
