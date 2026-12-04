using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IMedicationAdministrationAdapter
{
    Task<MedicationAdministration?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<MedicationAdministration>> SearchAsync(
        MedicationAdministrationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<MedicationAdministration> CreateAsync(
        MedicationAdministration medicationAdministration,
        CancellationToken cancellationToken = default);

    Task<MedicationAdministration?> UpdateAsync(
        string id,
        MedicationAdministration medicationAdministration,
        CancellationToken cancellationToken = default);
}
