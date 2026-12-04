using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class ObservationService
{
    private readonly IObservationAdapter _observationAdapter;

    public ObservationService(IObservationAdapter observationAdapter)
    {
        _observationAdapter = observationAdapter;
    }

    public Task<Observation?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _observationAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<Observation>> SearchAsync(
        ObservationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _observationAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<Observation> CreateAsync(
        Observation observation,
        CancellationToken cancellationToken = default)
    {
        return _observationAdapter.CreateAsync(observation, cancellationToken);
    }

    public Task<Observation?> UpdateAsync(
        string id,
        Observation observation,
        CancellationToken cancellationToken = default)
    {
        return _observationAdapter.UpdateAsync(id, observation, cancellationToken);
    }
}
