using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IEncounterAdapter
{
    Task<Encounter?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Encounter>> SearchAsync(
        EncounterSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Encounter> CreateAsync(
        Encounter encounter,
        CancellationToken cancellationToken = default);

    Task<Encounter?> UpdateAsync(
        string id,
        Encounter encounter,
        CancellationToken cancellationToken = default);
}
