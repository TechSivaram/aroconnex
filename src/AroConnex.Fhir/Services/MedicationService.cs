using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class MedicationService
{
    private readonly IMedicationAdapter _medicationAdapter;

    public MedicationService(IMedicationAdapter medicationAdapter)
    {
        _medicationAdapter = medicationAdapter;
    }

    public Task<Medication?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _medicationAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<Medication>> SearchAsync(
        MedicationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _medicationAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<Medication> CreateAsync(
        Medication medication,
        CancellationToken cancellationToken = default)
    {
        return _medicationAdapter.CreateAsync(medication, cancellationToken);
    }

    public Task<Medication?> UpdateAsync(
        string id,
        Medication medication,
        CancellationToken cancellationToken = default)
    {
        return _medicationAdapter.UpdateAsync(id, medication, cancellationToken);
    }
}
