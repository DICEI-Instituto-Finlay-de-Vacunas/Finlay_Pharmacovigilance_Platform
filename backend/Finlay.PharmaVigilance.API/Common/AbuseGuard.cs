using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace Finlay.PharmaVigilance.Api.Common;

/// <summary>
/// Protects the actions that anybody can call. With a valid captcha there is nothing else to pass to
/// send a report. If the captcha service does not answer, nobody is turned away for it, but fewer
/// reports are allowed per address and in total: the phone keeps the rest and sends them later.
/// Values and reasons: docs/seguridad/limites.md. They can be changed with Abuse__*.
/// </summary>
public sealed class AbuseGuard(IConfiguration configuration) : IDisposable
{
    private readonly PartitionedRateLimiter<string> _reports = Limiter(configuration.GetValue("Abuse:ReportsPerHour", 120), 60);
    private readonly PartitionedRateLimiter<string> _allReports = Limiter(configuration.GetValue("Abuse:AllReportsPerHour", 1200), 60);
    private readonly PartitionedRateLimiter<string> _logins = Limiter(configuration.GetValue("Abuse:LoginsPerQuarter", 10), 15);
    private readonly PartitionedRateLimiter<string> _lookups = Limiter(configuration.GetValue("Abuse:LookupsPerQuarter", 300), 15);
    private readonly PartitionedRateLimiter<string> _links = Limiter(configuration.GetValue("Abuse:LinksPerHour", 3), 60);

    public bool AllowsReport(HttpContext context) => Take(_reports, RequestLimits.AddressOf(context)) && Take(_allReports, "all");
    public bool AllowsLogin(HttpContext context, string email) => Take(_logins, $"{RequestLimits.AddressOf(context)}|{email.ToLowerInvariant()}");
    public bool AllowsLookup(HttpContext context) => Take(_lookups, RequestLimits.AddressOf(context));

    /// <summary>Per account, wherever it is asked from: nobody can fill the mailbox of somebody else.</summary>
    public bool AllowsLink(string email) => Take(_links, email.ToLowerInvariant());

    public static ObjectResult CaptchaRejected() => new(new
    {
        type = "CaptchaRejected",
        message = "No pudimos comprobar que no es un robot. Vuelva a intentarlo."
    }) { StatusCode = StatusCodes.Status400BadRequest };

    public static ObjectResult TooMany(HttpContext context)
    {
        context.Response.Headers.RetryAfter = RequestLimits.Seconds(TimeSpan.FromMinutes(10));
        return new ObjectResult(RequestLimits.TooManyBody) { StatusCode = StatusCodes.Status429TooManyRequests };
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

    public void Dispose()
    {
        _reports.Dispose();
        _allReports.Dispose();
        _logins.Dispose();
        _lookups.Dispose();
        _links.Dispose();
    }
}
