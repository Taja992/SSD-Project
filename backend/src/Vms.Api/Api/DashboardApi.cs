using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Vms.Api.Core.Application.Interfaces;
using Vms.Api.Core.Domain.Dto.Dashboard;

namespace Vms.Api.Api;

public static class DashboardApi
{
    public static RouteGroupBuilder MapDashboardApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/dashboard")
                     .RequireAuthorization("AnyStaff")
                     .WithTags("dashboard");

        api.MapGet("/", GetDashboard)
            .WithName("Get dashboard.")
            .WithDescription("FR-RPT-01/04: open findings by severity and status, overdue count, SLA compliance. Counts only. Any staff role - the spec gives Auditors reports.");

        return api;
    }

    public static async Task<Ok<DashboardDto>> GetDashboard(
        [FromServices] IDashboardService dashboardService,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var dashboard = await dashboardService.GetAsync(clock.GetUtcNow(), cancellationToken);
        return TypedResults.Ok(dashboard);
    }
}
