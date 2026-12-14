using Vms.Api.Core.Application.Interfaces;
using Vms.Api.Core.Domain.Dto.PublicReport;
using Vms.Domain.Entities;
using Vms.Domain.Enums;
using Vms.Domain.Interfaces;

namespace Vms.Api.Core.Application.Services;

public class PublicReportService(IFindingRepository repo, ILogger<PublicReportService> logger)
    : IPublicReportService
{
    public static readonly ReportAcknowledgementDto Acknowledgement = new(
        "Thank you. Your report has been received and will be reviewed by our " +
        "security team. If we need more information, we will contact you at the " +
        "email address you gave.");

    public async Task<ReportAcknowledgementDto> SubmitAsync(
        SubmitReportDto dto, string? remoteIp, CancellationToken ct = default)
    {
        // Honeypot filled in: a bot. Store nothing, and answer exactly as if
        // it worked - telling a bot it was caught teaches it to stop filling
        // the field in.
        if (!string.IsNullOrEmpty(dto.Website))
        {
            logger.LogWarning("Public report dropped by honeypot. RemoteIp={RemoteIp}", remoteIp);
            return Acknowledgement;
        }

        // Built by hand, not by AutoMapper: five fields from the request,
        // everything else set here. The reporter decides none of it (T-ER-07).
        var finding = new Finding
        {
            Title = dto.Title,
            Description = dto.Description,
            AffectedAsset = dto.AffectedAsset,
            ReporterEmail = dto.ReporterEmail,   // encrypted at rest (FIND-11)
            Source = FindingSource.External,      // the trust signal (T-ER-01)
            Status = FindingStatus.New,           // waits for an Analyst
            Severity = Severity.Low,              // a placeholder; triage sets the real one
            DiscoveredAt = DateTimeOffset.UtcNow,
        };

        await repo.AddAsync(finding, ct);
        await repo.SaveChangesAsync(ct);

        // T-ER-04: an anonymous report cannot be attributed to a person, but
        // the source IP and time can still be recorded. Only values the server
        // produced are logged - never the reporter's text, which could forge
        // log lines.
        logger.LogInformation(
            "Public report accepted. FindingId={FindingId} RemoteIp={RemoteIp}",
            finding.Id, remoteIp);

        return Acknowledgement;
    }
}
