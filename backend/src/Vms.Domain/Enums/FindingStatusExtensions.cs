namespace Vms.Domain.Enums;

public static class FindingStatusExtensions
{
    /// <summary>
    /// Still needs work. Remediated and AcceptedRisk are closed: they are never
    /// "open", and never overdue however old their due date is. The SPA's
    /// isOverdue() in types.ts uses the same rule.
    /// </summary>
    public static bool IsOpen(this FindingStatus status) =>
        status is FindingStatus.New or FindingStatus.Triaged or FindingStatus.InProgress;
}
