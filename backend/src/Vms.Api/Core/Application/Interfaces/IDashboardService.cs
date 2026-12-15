using Vms.Api.Core.Domain.Dto.Dashboard;

namespace Vms.Api.Core.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(DateTimeOffset now, CancellationToken ct = default);
}
