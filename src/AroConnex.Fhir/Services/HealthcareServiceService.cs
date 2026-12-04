using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class HealthcareServiceService
{
    private readonly IHealthcareServiceAdapter _healthcareServiceAdapter;

    public HealthcareServiceService(IHealthcareServiceAdapter healthcareServiceAdapter)
    {
        _healthcareServiceAdapter = healthcareServiceAdapter;
    }

    public Task<HealthcareService?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _healthcareServiceAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<HealthcareService>> SearchAsync(
        HealthcareServiceSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _healthcareServiceAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<HealthcareService> CreateAsync(
        HealthcareService healthcareService,
        CancellationToken cancellationToken = default)
    {
        return _healthcareServiceAdapter.CreateAsync(healthcareService, cancellationToken);
    }

    public Task<HealthcareService?> UpdateAsync(
        string id,
        HealthcareService healthcareService,
        CancellationToken cancellationToken = default)
    {
        return _healthcareServiceAdapter.UpdateAsync(id, healthcareService, cancellationToken);
    }
}
