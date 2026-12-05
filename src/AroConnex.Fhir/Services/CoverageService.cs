using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public sealed class CoverageService(ICoverageAdapter adapter)
{
    public Task<Coverage?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        adapter.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyCollection<Coverage>> SearchAsync(
        CoverageSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default) =>
        adapter.SearchAsync(criteria, cancellationToken);

    public Task<Coverage> CreateAsync(Coverage coverage, CancellationToken cancellationToken = default) =>
        adapter.CreateAsync(coverage, cancellationToken);

    public Task<Coverage?> UpdateAsync(
        string id,
        Coverage coverage,
        CancellationToken cancellationToken = default) =>
        adapter.UpdateAsync(id, coverage, cancellationToken);
}
