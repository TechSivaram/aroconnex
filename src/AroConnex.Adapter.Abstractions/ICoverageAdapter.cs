using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface ICoverageAdapter
{
    Task<Coverage?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Coverage>> SearchAsync(
        CoverageSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Coverage> CreateAsync(Coverage coverage, CancellationToken cancellationToken = default);

    Task<Coverage?> UpdateAsync(
        string id,
        Coverage coverage,
        CancellationToken cancellationToken = default);
}
