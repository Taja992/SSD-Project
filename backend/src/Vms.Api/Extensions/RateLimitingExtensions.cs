using System.Threading.RateLimiting;

namespace Vms.Api.Extensions;

public static class RateLimitingExtensions
{
    /// <summary>Every anonymous endpoint lives under this path.</summary>
    public static readonly PathString PublicPath = "/api/public";

    /// <summary>
    /// T-ER-06: the public form is the one endpoint anyone on the internet can
    /// write to. Two limits, checked in this order:
    ///   1. per IP  - one sender cannot flood it;
    ///   2. in total - many senders together cannot either.
    /// Chained, so a request refused by (1) never reaches (2): a single noisy
    /// IP cannot use up the shared budget and lock everyone else out.
    /// </summary>
    public static PartitionedRateLimiter<HttpContext> CreatePublicLimiter(
        int perIpLimit, TimeSpan perIpWindow, int totalLimit, TimeSpan totalWindow)
    {
        var perIp = PartitionedRateLimiter.Create<HttpContext, string>(http =>
            IsPublic(http)
                ? RateLimitPartition.GetFixedWindowLimiter(
                    // RemoteIpAddress is the TCP peer. X-Forwarded-For is NOT
                    // read: the sender controls that header, so trusting it
                    // would let every request claim a fresh IP.
                    "ip:" + (http.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = perIpLimit, Window = perIpWindow, QueueLimit = 0,
                    })
                : RateLimitPartition.GetNoLimiter("not-public"));

        var total = PartitionedRateLimiter.Create<HttpContext, string>(http =>
            IsPublic(http)
                ? RateLimitPartition.GetFixedWindowLimiter(
                    "total",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = totalLimit, Window = totalWindow, QueueLimit = 0,
                    })
                : RateLimitPartition.GetNoLimiter("not-public"));

        return PartitionedRateLimiter.CreateChained(perIp, total);
    }

    public static IServiceCollection AddVmsRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // 5 reports per IP per 15 minutes is plenty for a person. 100 per
            // hour in total caps how fast the table can be filled at all.
            options.GlobalLimiter = CreatePublicLimiter(
                perIpLimit: 5, perIpWindow: TimeSpan.FromMinutes(15),
                totalLimit: 100, totalWindow: TimeSpan.FromHours(1));
        });
        return services;
    }

    private static bool IsPublic(HttpContext http) =>
        http.Request.Path.StartsWithSegments(PublicPath);
}
