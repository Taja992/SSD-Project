using Vms.Api.Core.Application.Interfaces;
using Vms.Api.Core.Domain.Dto.Dashboard;
using Vms.Domain.Enums;
using Vms.Domain.Interfaces;

namespace Vms.Api.Core.Application.Services;

public class DashboardService(IFindingRepository repo) : IDashboardService
{
    public async Task<DashboardDto> GetAsync(DateTimeOffset now, CancellationToken ct = default)
    {
        // The repository only counts. What "open" and "overdue" MEAN is decided
        // here, in one place, so the dashboard and the list cannot disagree.
        var tallies = await repo.TallyAsync(now, ct);
        var open = tallies.Where(t => t.Status.IsOpen()).ToList();

        var overdue = open.Where(t => t.PastDueDate).Sum(t => t.Count);
        var withDueDate = open.Where(t => t.HasDueDate).Sum(t => t.Count);

        // Every severity and every status appears, even at zero. A chart that
        // silently drops the "Critical" row when it is empty looks the same as
        // one that forgot it.
        var bySeverity = Enum.GetValues<Severity>()
            .OrderByDescending(s => s)                       // Critical first
            .Select(s => new SeverityCountDto(
                s.ToString(),
                open.Where(t => t.Severity == s).Sum(t => t.Count),
                open.Where(t => t.Severity == s && t.PastDueDate).Sum(t => t.Count)))
            .ToList();

        var byStatus = Enum.GetValues<FindingStatus>()      // workflow order
            .Select(s => new StatusCountDto(
                s.ToString(),
                s.IsOpen(),
                tallies.Where(t => t.Status == s).Sum(t => t.Count)))
            .ToList();

        return new DashboardDto(
            Open: open.Sum(t => t.Count),
            Overdue: overdue,
            OpenWithoutDueDate: open.Where(t => !t.HasDueDate).Sum(t => t.Count),
            SlaCompliancePercent: withDueDate == 0
                ? null
                : (int)Math.Floor(100.0 * (withDueDate - overdue) / withDueDate),
            BySeverity: bySeverity,
            ByStatus: byStatus,
            GeneratedAt: now);
    }
}
