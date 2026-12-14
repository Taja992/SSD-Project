using System.ComponentModel.DataAnnotations;
using Vms.Api.Core.Application.Validators;

namespace Vms.Api.Core.Domain.Dto.PublicReport;

/// <summary>
/// What a stranger may send (AUTH-03, FIND-02). Five properties and nothing
/// else: no severity, status, assignee, source or id. The absence of those
/// properties is the control (T-ER-07) - extra JSON fields are ignored.
/// Lengths match the entity configuration, like the staff DTOs.
/// </summary>
public record SubmitReportDto(
    [property: Required, MaxLength(200), NoBidiControls] string Title,
    [property: Required, MaxLength(10_000), NoBidiControls] string Description,
    [property: Required, MaxLength(200), NoBidiControls] string AffectedAsset,
    [property: Required, MaxLength(320), EmailAddress] string ReporterEmail,
    // Honeypot. Hidden from people by CSS, so only a bot fills it in.
    // Named like a real field on purpose: bots fill in "website".
    [property: MaxLength(200)] string? Website);

/// <summary>
/// The ONLY thing a reporter ever gets back. The same text for every accepted
/// submission - real, honeypot or duplicate - so the response reveals nothing
/// about what happened inside (T-ER-05). No id, no status, no reference.
/// </summary>
public record ReportAcknowledgementDto(string Message);
