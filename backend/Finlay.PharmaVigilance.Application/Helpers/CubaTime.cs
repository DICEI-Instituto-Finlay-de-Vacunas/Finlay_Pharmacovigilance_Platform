namespace Finlay.PharmaVigilance.Application.Helpers;

/// <summary>
/// The only place that knows the time in Cuba. It is not the time in New York: from November 2026
/// to November 2027, for example, Cuba keeps daylight saving time and they differ by one hour.
/// The offset comes from the time zone data of the system, so a new decision needs an update there,
/// not in the code. If it arrives before the update, set CUBA_TIME_ZONE (for example "Etc/GMT+4").
/// Dates are stored as Cuban local time.
/// </summary>
public static class CubaTime
{
    public static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(
        Environment.GetEnvironmentVariable("CUBA_TIME_ZONE") is { Length: > 0 } zone ? zone : "America/Havana");

    public static DateTime Now => FromUtc(DateTime.UtcNow);

    public static DateTime Today => Now.Date;

    public static DateTime FromUtc(DateTime utc) =>
        DateTime.SpecifyKind(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone),
            DateTimeKind.Unspecified);

    /// <summary>Accepts a moment with or without offset; without it, it is already Cuban time.</summary>
    public static DateTime Normalize(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => FromUtc(value),
        DateTimeKind.Local => FromUtc(value.ToUniversalTime()),
        _ => value
    };
}
