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
    /// <summary>
    /// Pen-test finding 6 (T-API-10): every staff endpoint, per signed-in user.
    /// Generous on purpose - a person clicking around never gets near it; a
    /// script looping on the API does. Keyed by username, not IP: staff behind
    /// one office NAT share an IP, and a stolen token must not get a fresh
    /// allowance by changing network.
    /// Anonymous requests to staff endpoints are not counted here: they stop
    /// at a cheap 401 in UseAuthorization.
    /// </summary>
    public static PartitionedRateLimiter<HttpContext> CreateStaffLimiter(
        int perUserLimit, TimeSpan perUserWindow) =>
        PartitionedRateLimiter.Create<HttpContext, string>(http =>
            !IsPublic(http) && http.User.Identity is { IsAuthenticated: true, Name: { } name }
                ? RateLimitPartition.GetFixedWindowLimiter(
                    "user:" + name,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = perUserLimit, Window = perUserWindow, QueueLimit = 0,
                    })
                : RateLimitPartition.GetNoLimiter("not-staff"));


    public static IServiceCollection AddVmsRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            
            // 300 a minute per staff member: five a second, sustained.
            options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                CreatePublicLimiter(
                    perIpLimit: 5, perIpWindow: TimeSpan.FromMinutes(15),
                    totalLimit: 100, totalWindow: TimeSpan.FromHours(1)),
                CreateStaffLimiter(
                    perUserLimit: 300, perUserWindow: TimeSpan.FromMinutes(1)));
        });
        return services;
    }

    private static bool IsPublic(HttpContext http) =>
        http.Request.Path.StartsWithSegments(PublicPath);
}
