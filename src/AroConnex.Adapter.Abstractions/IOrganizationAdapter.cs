using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IOrganizationAdapter
{
    Task<Organization?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Organization>> SearchAsync(
        OrganizationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Organization> CreateAsync(
        Organization organization,
        CancellationToken cancellationToken = default);

    Task<Organization?> UpdateAsync(
        string id,
        Organization organization,
        CancellationToken cancellationToken = default);
}
