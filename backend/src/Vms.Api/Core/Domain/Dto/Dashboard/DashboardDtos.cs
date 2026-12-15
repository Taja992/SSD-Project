namespace Vms.Api.Core.Domain.Dto.Dashboard;

/// <summary>Open findings of one severity, and how many of them are overdue.</summary>
public record SeverityCountDto(string Severity, int Open, int Overdue);

/// <summary>All findings with one status, open or closed.</summary>
public record StatusCountDto(string Status, bool IsOpen, int Count);

/// <summary>
/// FR-RPT-01 (open findings by severity and by status) and FR-RPT-04 (SLA
/// compliance). Counts only: the dashboard never carries a title or a
/// description, so it shows the shape of the risk without the details.
/// </summary>
/// <param name="Open">New, Triaged or In progress.</param>
/// <param name="Overdue">Open and past the due date.</param>
/// <param name="OpenWithoutDueDate">Open with no due date - no SLA(Service Level Agreement) yet.</param>
/// <param name="SlaCompliancePercent">
/// Of the open findings that HAVE a due date, the share not yet overdue.
/// Null when none has one: 0% and 100% would both be a lie.
/// </param>
public record DashboardDto(
    int Open,
    int Overdue,
    int OpenWithoutDueDate,
    int? SlaCompliancePercent,
    IReadOnlyList<SeverityCountDto> BySeverity,
    IReadOnlyList<StatusCountDto> ByStatus,
    DateTimeOffset GeneratedAt);
