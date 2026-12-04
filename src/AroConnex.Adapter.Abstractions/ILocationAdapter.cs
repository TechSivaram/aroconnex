using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface ILocationAdapter
{
    Task<Location?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Location>> SearchAsync(
        LocationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Location> CreateAsync(
        Location location,
        CancellationToken cancellationToken = default);

    Task<Location?> UpdateAsync(
        string id,
        Location location,
        CancellationToken cancellationToken = default);
}
