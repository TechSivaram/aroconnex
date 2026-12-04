using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IHealthcareServiceAdapter
{
    Task<HealthcareService?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<HealthcareService>> SearchAsync(
        HealthcareServiceSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<HealthcareService> CreateAsync(
        HealthcareService healthcareService,
        CancellationToken cancellationToken = default);

    Task<HealthcareService?> UpdateAsync(
        string id,
        HealthcareService healthcareService,
        CancellationToken cancellationToken = default);
}
