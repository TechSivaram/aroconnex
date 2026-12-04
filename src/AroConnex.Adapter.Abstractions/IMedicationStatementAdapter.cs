using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IMedicationStatementAdapter
{
    Task<MedicationStatement?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<MedicationStatement>> SearchAsync(
        MedicationStatementSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<MedicationStatement> CreateAsync(
        MedicationStatement medicationStatement,
        CancellationToken cancellationToken = default);

    Task<MedicationStatement?> UpdateAsync(
        string id,
        MedicationStatement medicationStatement,
        CancellationToken cancellationToken = default);
}
