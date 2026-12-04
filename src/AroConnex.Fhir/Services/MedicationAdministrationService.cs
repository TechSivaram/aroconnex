using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class MedicationAdministrationService
{
    private readonly IMedicationAdministrationAdapter _medicationAdministrationAdapter;

    public MedicationAdministrationService(
        IMedicationAdministrationAdapter medicationAdministrationAdapter)
    {
        _medicationAdministrationAdapter = medicationAdministrationAdapter;
    }

    public Task<MedicationAdministration?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _medicationAdministrationAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<MedicationAdministration>> SearchAsync(
        MedicationAdministrationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _medicationAdministrationAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<MedicationAdministration> CreateAsync(
        MedicationAdministration medicationAdministration,
        CancellationToken cancellationToken = default)
    {
        return _medicationAdministrationAdapter.CreateAsync(medicationAdministration, cancellationToken);
    }

    public Task<MedicationAdministration?> UpdateAsync(
        string id,
        MedicationAdministration medicationAdministration,
        CancellationToken cancellationToken = default)
    {
        return _medicationAdministrationAdapter.UpdateAsync(
            id,
            medicationAdministration,
            cancellationToken);
    }
}
