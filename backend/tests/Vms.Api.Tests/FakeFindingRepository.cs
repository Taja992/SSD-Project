using Vms.Domain.Entities;
using Vms.Domain.Enums;
using Vms.Domain.Interfaces;
using Vms.Domain.Models;

namespace Vms.Api.Tests;

/// <summary>
/// An in-memory stand-in for the real repository, so service tests need no
/// database. Methods a test does not use throw, so a test cannot pass by
/// accidentally depending on one.
/// </summary>
public sealed class FakeFindingRepository : IFindingRepository
{
    /// <summary>Everything a service saved, in order.</summary>
    public List<Finding> Added { get; } = [];

    public Task AddAsync(Finding finding, CancellationToken ct = default)
    {
        Added.Add(finding);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;

    /// <summary>What TallyAsync returns. Set by the dashboard tests.</summary>
    public List<FindingTally> Tallies { get; } = [];

    public Task<IReadOnlyList<FindingTally>> TallyAsync(DateTimeOffset now, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<FindingTally>>(Tallies);

    public Task<Finding?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<Finding?> GetByIdForUpdateAsync(Guid id, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<(IReadOnlyList<Finding> Items, int Total)> SearchAsync(
        FindingStatus? status, Severity? severity, string? assignee, string? asset,
        int page, int pageSize, CancellationToken ct = default) =>
        throw new NotSupportedException();
}
