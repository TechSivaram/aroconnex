using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class MedicationStatementService
{
    private readonly IMedicationStatementAdapter _medicationStatementAdapter;

    public MedicationStatementService(IMedicationStatementAdapter medicationStatementAdapter)
    {
        _medicationStatementAdapter = medicationStatementAdapter;
    }

    public Task<MedicationStatement?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _medicationStatementAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<MedicationStatement>> SearchAsync(
        MedicationStatementSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _medicationStatementAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<MedicationStatement> CreateAsync(
        MedicationStatement medicationStatement,
        CancellationToken cancellationToken = default)
    {
        return _medicationStatementAdapter.CreateAsync(medicationStatement, cancellationToken);
    }

    public Task<MedicationStatement?> UpdateAsync(
        string id,
        MedicationStatement medicationStatement,
        CancellationToken cancellationToken = default)
    {
        return _medicationStatementAdapter.UpdateAsync(id, medicationStatement, cancellationToken);
    }
}
