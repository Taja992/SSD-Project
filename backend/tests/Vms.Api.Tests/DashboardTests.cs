using Vms.Api.Core.Application.Services;
using Vms.Api.Core.Domain.Dto.Dashboard;
using Vms.Domain.Enums;
using Vms.Domain.Models;

namespace Vms.Api.Tests;

public class DashboardTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 20, 12, 0, 0, TimeSpan.Zero);

    private static Task<DashboardDto> Dashboard(params FindingTally[] tallies)
    {
        var repo = new FakeFindingRepository();
        repo.Tallies.AddRange(tallies);
        return new DashboardService(repo).GetAsync(Now);
    }

    // Shorthand: n findings with this status and severity.
    private static FindingTally NoDue(FindingStatus st, Severity sv, int n) => new(st, sv, false, false, n);
    private static FindingTally OnTime(FindingStatus st, Severity sv, int n) => new(st, sv, true, false, n);
    private static FindingTally Late(FindingStatus st, Severity sv, int n) => new(st, sv, true, true, n);

    [Fact]
    public async Task Open_counts_only_new_triaged_and_in_progress()
    {
        var d = await Dashboard(
            NoDue(FindingStatus.New, Severity.Low, 1),
            OnTime(FindingStatus.Triaged, Severity.High, 2),
            OnTime(FindingStatus.InProgress, Severity.High, 3),
            OnTime(FindingStatus.Remediated, Severity.High, 10),
            NoDue(FindingStatus.AcceptedRisk, Severity.Critical, 20));

        Assert.Equal(6, d.Open);
    }

    [Fact]  // a closed finding is never overdue, however old its due date
    public async Task Closed_findings_past_their_due_date_are_not_overdue()
    {
        var d = await Dashboard(
            Late(FindingStatus.InProgress, Severity.Critical, 2),
            Late(FindingStatus.Remediated, Severity.Critical, 5),
            Late(FindingStatus.AcceptedRisk, Severity.Critical, 5));

        Assert.Equal(2, d.Overdue);
        Assert.Equal(2, d.BySeverity.Single(s => s.Severity == "Critical").Overdue);
    }

    [Fact]
    public async Task Sla_compliance_is_on_time_share_of_open_findings_with_a_due_date()
    {
        var d = await Dashboard(
            OnTime(FindingStatus.Triaged, Severity.Medium, 3),
            Late(FindingStatus.Triaged, Severity.Medium, 1),
            NoDue(FindingStatus.New, Severity.Medium, 6));   // no SLA yet - not counted

        Assert.Equal(75, d.SlaCompliancePercent);
        Assert.Equal(6, d.OpenWithoutDueDate);
    }

    [Fact]  // 0% and 100% would both be a lie
    public async Task Sla_compliance_is_null_when_no_open_finding_has_a_due_date() =>
        Assert.Null((await Dashboard(NoDue(FindingStatus.New, Severity.Low, 4))).SlaCompliancePercent);

    [Fact]
    public async Task Every_severity_and_status_is_listed_even_at_zero()
    {
        var d = await Dashboard();

        Assert.Equal(["Critical", "High", "Medium", "Low"], d.BySeverity.Select(s => s.Severity));
        Assert.Equal(
            ["New", "Triaged", "InProgress", "Remediated", "AcceptedRisk"],
            d.ByStatus.Select(s => s.Status));
        Assert.All(d.BySeverity, s => Assert.Equal(0, s.Open));
        Assert.Equal(0, d.Open);
        Assert.Null(d.SlaCompliancePercent);
    }

    [Fact]
    public async Task Status_counts_include_closed_findings_and_say_which_are_open()
    {
        var d = await Dashboard(
            OnTime(FindingStatus.Remediated, Severity.Low, 4),
            NoDue(FindingStatus.New, Severity.Low, 1));

        var remediated = d.ByStatus.Single(s => s.Status == "Remediated");
        Assert.Equal(4, remediated.Count);
        Assert.False(remediated.IsOpen);
        Assert.True(d.ByStatus.Single(s => s.Status == "New").IsOpen);
    }
}
