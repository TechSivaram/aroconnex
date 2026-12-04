using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IPractitionerAdapter
{
    Task<Practitioner?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Practitioner>> SearchAsync(
        PractitionerSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Practitioner> CreateAsync(
        Practitioner practitioner,
        CancellationToken cancellationToken = default);

    Task<Practitioner?> UpdateAsync(
        string id,
        Practitioner practitioner,
        CancellationToken cancellationToken = default);
}
