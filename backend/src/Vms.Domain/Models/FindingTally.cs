using Vms.Domain.Enums;

namespace Vms.Domain.Models;

/// <summary>
/// One row of a GROUP BY over the findings table: how many findings share this
/// status, severity and due-date state. Counts only - no titles, no
/// descriptions, nothing that needs decrypting.
/// </summary>
public record FindingTally(
    FindingStatus Status,
    Severity Severity,
    bool HasDueDate,
    bool PastDueDate,
    int Count);
