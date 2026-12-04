using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IObservationAdapter
{
    Task<Observation?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Observation>> SearchAsync(
        ObservationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Observation> CreateAsync(
        Observation observation,
        CancellationToken cancellationToken = default);

    Task<Observation?> UpdateAsync(
        string id,
        Observation observation,
        CancellationToken cancellationToken = default);
}
