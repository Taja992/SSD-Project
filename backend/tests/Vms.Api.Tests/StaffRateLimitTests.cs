using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Vms.Api.Extensions;

namespace Vms.Api.Tests;

/// <summary>
/// Pen-test finding 6 (T-API-10): the per-user limit on staff endpoints,
/// tested against the real limiter, like the public-form limits.
/// </summary>
public class StaffRateLimitTests
{
    private static HttpContext As(string? username, string path = "/api/findings")
    {
        var http = new DefaultHttpContext();
        http.Request.Path = path;
        if (username is not null)
            http.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("preferred_username", username)],
                authenticationType: "Bearer",
                nameType: "preferred_username",
                roleType: ClaimTypes.Role));
        return http;
    }

    private static bool Allowed(PartitionedRateLimiter<HttpContext> limiter, HttpContext http) =>
        limiter.AttemptAcquire(http).IsAcquired;

    [Fact]
    public void One_user_is_cut_off_after_their_limit_while_another_user_still_gets_through()
    {
        using var limiter = RateLimitingExtensions.CreateStaffLimiter(
            perUserLimit: 2, perUserWindow: TimeSpan.FromHours(1));

        Assert.True(Allowed(limiter, As("analyst.test")));
        Assert.True(Allowed(limiter, As("analyst.test")));
        Assert.False(Allowed(limiter, As("analyst.test")));
        Assert.True(Allowed(limiter, As("dev.test")));
    }

    [Fact]  // they stop at a 401 instead - and an unknown caller has no name to count by
    public void Anonymous_requests_to_staff_endpoints_are_not_counted()
    {
        using var limiter = RateLimitingExtensions.CreateStaffLimiter(
            perUserLimit: 1, perUserWindow: TimeSpan.FromHours(1));

        for (var i = 0; i < 50; i++)
            Assert.True(Allowed(limiter, As(null)));
    }

    [Fact]  // the public form keeps its own, stricter, per-IP limits
    public void The_public_form_is_not_counted_against_a_staff_member()
    {
        using var limiter = RateLimitingExtensions.CreateStaffLimiter(
            perUserLimit: 1, perUserWindow: TimeSpan.FromHours(1));

        for (var i = 0; i < 50; i++)
            Assert.True(Allowed(limiter, As("analyst.test", "/api/public/reports")));
        Assert.True(Allowed(limiter, As("analyst.test")));
    }
}
