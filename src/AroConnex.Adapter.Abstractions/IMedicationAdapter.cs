using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IMedicationAdapter
{
    Task<Medication?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Medication>> SearchAsync(
        MedicationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Medication> CreateAsync(
        Medication medication,
        CancellationToken cancellationToken = default);

    Task<Medication?> UpdateAsync(
        string id,
        Medication medication,
        CancellationToken cancellationToken = default);
}
