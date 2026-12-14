using Vms.Api.Core.Domain.Dto.PublicReport;

namespace Vms.Api.Core.Application.Interfaces;

public interface IPublicReportService
{
    /// <summary>Always returns the same acknowledgement, whatever happened.</summary>
    Task<ReportAcknowledgementDto> SubmitAsync(
        SubmitReportDto dto, string? remoteIp, CancellationToken ct = default);
}
