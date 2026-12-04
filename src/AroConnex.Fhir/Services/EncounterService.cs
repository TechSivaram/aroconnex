using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class EncounterService
{
    private readonly IEncounterAdapter _encounterAdapter;

    public EncounterService(IEncounterAdapter encounterAdapter)
    {
        _encounterAdapter = encounterAdapter;
    }

    public Task<Encounter?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _encounterAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<Encounter>> SearchAsync(
        EncounterSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _encounterAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<Encounter> CreateAsync(
        Encounter encounter,
        CancellationToken cancellationToken = default)
    {
        return _encounterAdapter.CreateAsync(encounter, cancellationToken);
    }

    public Task<Encounter?> UpdateAsync(
        string id,
        Encounter encounter,
        CancellationToken cancellationToken = default)
    {
        return _encounterAdapter.UpdateAsync(id, encounter, cancellationToken);
    }
}
