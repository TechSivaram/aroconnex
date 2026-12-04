using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IMedicationRequestAdapter
{
    Task<MedicationRequest?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<MedicationRequest>> SearchAsync(
        MedicationRequestSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<MedicationRequest> CreateAsync(
        MedicationRequest medicationRequest,
        CancellationToken cancellationToken = default);

    Task<MedicationRequest?> UpdateAsync(
        string id,
        MedicationRequest medicationRequest,
        CancellationToken cancellationToken = default);
}
