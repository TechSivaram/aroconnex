using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public sealed class CompositionService(ICompositionAdapter adapter)
{
    public Task<Composition?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default) =>
        adapter.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyCollection<Composition>> SearchAsync(
        CompositionSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default) =>
        adapter.SearchAsync(criteria, cancellationToken);

    public Task<Composition> CreateAsync(
        Composition composition,
        CancellationToken cancellationToken = default) =>
        adapter.CreateAsync(composition, cancellationToken);

    public Task<Composition?> UpdateAsync(
        string id,
        Composition composition,
        CancellationToken cancellationToken = default) =>
        adapter.UpdateAsync(id, composition, cancellationToken);
}
