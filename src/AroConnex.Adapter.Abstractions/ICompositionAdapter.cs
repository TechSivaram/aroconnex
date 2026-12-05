using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface ICompositionAdapter
{
    Task<Composition?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Composition>> SearchAsync(
        CompositionSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Composition> CreateAsync(
        Composition composition,
        CancellationToken cancellationToken = default);

    Task<Composition?> UpdateAsync(
        string id,
        Composition composition,
        CancellationToken cancellationToken = default);
}
