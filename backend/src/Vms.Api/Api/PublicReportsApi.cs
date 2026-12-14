using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Vms.Api.Core.Application.Interfaces;
using Vms.Api.Core.Domain.Dto.PublicReport;

namespace Vms.Api.Api;

public static class PublicReportsApi
{
    public static RouteGroupBuilder MapPublicReportsApi(this IEndpointRouteBuilder app)
    {
        // The ONLY anonymous write in the system. Everything about it assumes
        // the caller is hostile: narrow DTO, size cap, rate limits
        // (RateLimitingExtensions), and one fixed answer.
        var api = app.MapGroup("/api/public")
                     .AllowAnonymous()
                     .WithTags("public");

        api.MapPost("/reports", SubmitReport)
            // T-ER-06: Kestrel's default limit is 30 MB. The largest valid
            // report is about 32 KB of JSON (10,000 characters of description
            // can be up to 3 bytes each), so 64 KB leaves room and nothing more.
            .WithMetadata(new RequestSizeLimitAttribute(64 * 1024))
            .WithName("Submit public report.")
            .WithDescription("AUTH-03/FIND-02. No login. Returns the same acknowledgement for every accepted report. Rate limited per IP and in total.");

        return api;
    }

    public static async Task<Accepted<ReportAcknowledgementDto>> SubmitReport(
        SubmitReportDto dto,
        [FromServices] IPublicReportService reportService,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var ack = await reportService.SubmitAsync(
            dto, http.Connection.RemoteIpAddress?.ToString(), cancellationToken);

        // 202 Accepted, not 201 Created: "received", with no Location header
        // and no id - nothing the reporter could use to look the finding up.
        return TypedResults.Accepted((string?)null, ack);
    }
}
