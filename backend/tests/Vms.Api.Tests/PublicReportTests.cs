using System.ComponentModel.DataAnnotations;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Vms.Api.Core.Application.Services;
using Vms.Api.Core.Domain.Dto.PublicReport;
using Vms.Api.Extensions;
using Vms.Domain.Enums;

namespace Vms.Api.Tests;

public class PublicReportTests
{
    private static SubmitReportDto Report(string? website = null, string title = "XSS in search") =>
        new(title, "Steps to reproduce...", "www.example.com", "researcher@example.org", website);

    private static (PublicReportService Service, FakeFindingRepository Repo) NewService()
    {
        var repo = new FakeFindingRepository();
        return (new PublicReportService(repo, NullLogger<PublicReportService>.Instance), repo);
    }

    // ---- The service ------------------------------------------------------

    [Fact]  // T-ER-07 — the server decides everything the reporter did not type
    public async Task Report_is_stored_as_external_new_and_unassigned()
    {
        var (service, repo) = NewService();
        await service.SubmitAsync(Report(), "203.0.113.7");

        var f = Assert.Single(repo.Added);
        Assert.Equal(FindingSource.External, f.Source);
        Assert.Equal(FindingStatus.New, f.Status);
        Assert.Null(f.AssigneeUsername);
        Assert.Null(f.DueDate);
        Assert.Null(f.CreatedByUsername);
        Assert.Equal("researcher@example.org", f.ReporterEmail);
    }

    [Fact]
    public async Task Honeypot_report_is_not_stored()
    {
        var (service, repo) = NewService();
        await service.SubmitAsync(Report(website: "http://spam.example"), "203.0.113.7");
        Assert.Empty(repo.Added);
    }

    [Fact]  // T-ER-05 — a bot cannot tell it was caught
    public async Task Honeypot_and_real_report_get_the_same_answer()
    {
        var (service, _) = NewService();
        var real = await service.SubmitAsync(Report(), "203.0.113.7");
        var bot = await service.SubmitAsync(Report(website: "x"), "203.0.113.7");
        Assert.Equal(real, bot);
    }

    // ---- The DTO ----------------------------------------------------------

    private static List<ValidationResult> Validate(object dto)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void A_normal_report_is_valid() =>
        Assert.Empty(Validate(Report(title: "Ünïcødé and emoji 🔓 are fine")));

    [Theory]  // T-ER-10 — text that displays differently from what it is
    [InlineData("invoice\u202Efdp.exe")]   // RIGHT-TO-LEFT OVERRIDE
    [InlineData("a\u2066b")]                // LEFT-TO-RIGHT ISOLATE
    [InlineData("a\u202Ab")]                // LEFT-TO-RIGHT EMBEDDING
    public void Bidi_control_characters_are_rejected(string title) =>
        Assert.Contains(Validate(Report(title: title)), r => r.MemberNames.Contains("Title"));

    [Fact]
    public void An_invalid_email_is_rejected() =>
        Assert.Contains(
            Validate(Report() with { ReporterEmail = "not-an-email" }),
            r => r.MemberNames.Contains("ReporterEmail"));

    // ---- The rate limiter (T-ER-06) ---------------------------------------

    private static HttpContext From(string ip, string path = "/api/public/reports")
    {
        var http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        http.Request.Path = path;
        return http;
    }

    private static bool Allowed(System.Threading.RateLimiting.PartitionedRateLimiter<HttpContext> limiter, HttpContext http) =>
        limiter.AttemptAcquire(http).IsAcquired;

    [Fact]
    public void One_IP_is_cut_off_after_its_limit_while_another_IP_still_gets_through()
    {
        using var limiter = RateLimitingExtensions.CreatePublicLimiter(
            perIpLimit: 2, perIpWindow: TimeSpan.FromHours(1),
            totalLimit: 100, totalWindow: TimeSpan.FromHours(1));

        Assert.True(Allowed(limiter, From("203.0.113.7")));
        Assert.True(Allowed(limiter, From("203.0.113.7")));
        Assert.False(Allowed(limiter, From("203.0.113.7")));
        Assert.True(Allowed(limiter, From("198.51.100.9")));
    }

    [Fact]  // the property that makes the chain worth having
    public void Requests_refused_per_IP_do_not_use_up_the_total()
    {
        using var limiter = RateLimitingExtensions.CreatePublicLimiter(
            perIpLimit: 1, perIpWindow: TimeSpan.FromHours(1),
            totalLimit: 2, totalWindow: TimeSpan.FromHours(1));

        Assert.True(Allowed(limiter, From("203.0.113.7")));      // total: 1 of 2 used
        for (var i = 0; i < 50; i++)
            Assert.False(Allowed(limiter, From("203.0.113.7"))); // refused per IP
        Assert.True(Allowed(limiter, From("198.51.100.9")));     // total: 2 of 2 - still there
        Assert.False(Allowed(limiter, From("192.0.2.1")));       // total exhausted
    }

    [Fact]
    public void Staff_endpoints_are_not_limited()
    {
        using var limiter = RateLimitingExtensions.CreatePublicLimiter(
            perIpLimit: 1, perIpWindow: TimeSpan.FromHours(1),
            totalLimit: 1, totalWindow: TimeSpan.FromHours(1));

        for (var i = 0; i < 50; i++)
            Assert.True(Allowed(limiter, From("203.0.113.7", "/api/findings")));
    }
}
