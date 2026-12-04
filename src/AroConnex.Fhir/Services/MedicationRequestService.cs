using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class MedicationRequestService
{
    private readonly IMedicationRequestAdapter _medicationRequestAdapter;

    public MedicationRequestService(IMedicationRequestAdapter medicationRequestAdapter)
    {
        _medicationRequestAdapter = medicationRequestAdapter;
    }

    public Task<MedicationRequest?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _medicationRequestAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<MedicationRequest>> SearchAsync(
        MedicationRequestSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _medicationRequestAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<MedicationRequest> CreateAsync(
        MedicationRequest medicationRequest,
        CancellationToken cancellationToken = default)
    {
        return _medicationRequestAdapter.CreateAsync(medicationRequest, cancellationToken);
    }

    public Task<MedicationRequest?> UpdateAsync(
        string id,
        MedicationRequest medicationRequest,
        CancellationToken cancellationToken = default)
    {
        return _medicationRequestAdapter.UpdateAsync(id, medicationRequest, cancellationToken);
    }
}
