using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace Finlay.PharmaVigilance.Api.Common;

/// <summary>
/// General limits, so that nobody can take the server down or guess without end. In Cuba many people
/// share one outgoing address, so the limits per address are wide and the narrow ones count per
/// account. Values and reasons: docs/seguridad/limites.md. They can be changed with Limits__*.
/// </summary>
public static class RequestLimits
{
    public const string Accounts = "Accounts";

    public static IServiceCollection AddRequestLimits(this IServiceCollection services, IConfiguration configuration)
    {
        var perUser = configuration.GetValue("Limits:PerUserPerMinute", 300);
        var perAddress = configuration.GetValue("Limits:PerAddressPerMinute", 1200);
        var accounts = configuration.GetValue("Limits:AccountsPerAddressPerMinute", 120);

        return services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                context.User.FindFirstValue(ClaimTypes.NameIdentifier) is { } user
                    ? PerMinute($"user {user}", perUser)
                    : PerMinute(AddressOf(context), perAddress));

            // Signing in, activating and recovering cost the server a slow password check.
            options.AddPolicy(Accounts, context => PerMinute(AddressOf(context), accounts));

            options.OnRejected = async (context, cancellationToken) =>
            {
                var wait = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var after) ? after : TimeSpan.FromMinutes(1);
                await WriteTooManyAsync(context.HttpContext, wait, cancellationToken);
            };
        });
    }

    /// <summary>
    /// The address the proxy saw, never one written by the sender: UseForwardedHeaders already
    /// decided it. A home with IPv6 has a whole /64, so that is what counts.
    /// </summary>
    public static string AddressOf(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address is null)
            return "unknown";
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        if (address.AddressFamily != AddressFamily.InterNetworkV6)
            return address.ToString();
        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return new IPAddress(bytes) + "/64";
    }

    public static Task WriteTooManyAsync(HttpContext context, TimeSpan wait, CancellationToken cancellationToken = default)
    {
        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.Response.Headers.RetryAfter = Seconds(wait);
        return context.Response.WriteAsJsonAsync(TooManyBody, cancellationToken);
    }

    public static readonly object TooManyBody = new
    {
        type = "RateLimitExceeded",
        message = "Hay demasiadas solicitudes desde esta conexión. Espere un momento y vuelva a intentarlo."
    };

    /// <summary>Not the same for everybody: if all the phones came back at once, it would happen again.</summary>
    public static string Seconds(TimeSpan wait) =>
        ((int)Math.Ceiling(Math.Max(1, wait.TotalSeconds) * (1 + Random.Shared.NextDouble() / 2))).ToString();

    private static RateLimitPartition<string> PerMinute(string key, int permits) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new()
        {
            PermitLimit = permits,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
}
