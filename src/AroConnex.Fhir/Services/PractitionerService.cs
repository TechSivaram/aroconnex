using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class PractitionerService
{
    private readonly IPractitionerAdapter _practitionerAdapter;

    public PractitionerService(IPractitionerAdapter practitionerAdapter)
    {
        _practitionerAdapter = practitionerAdapter;
    }

    public Task<Practitioner?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _practitionerAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<Practitioner>> SearchAsync(
        PractitionerSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _practitionerAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<Practitioner> CreateAsync(
        Practitioner practitioner,
        CancellationToken cancellationToken = default)
    {
        return _practitionerAdapter.CreateAsync(practitioner, cancellationToken);
    }

    public Task<Practitioner?> UpdateAsync(
        string id,
        Practitioner practitioner,
        CancellationToken cancellationToken = default)
    {
        return _practitionerAdapter.UpdateAsync(id, practitioner, cancellationToken);
    }
}
