using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class OrganizationService
{
    private readonly IOrganizationAdapter _organizationAdapter;

    public OrganizationService(IOrganizationAdapter organizationAdapter)
    {
        _organizationAdapter = organizationAdapter;
    }

    public Task<Organization?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _organizationAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<Organization>> SearchAsync(
        OrganizationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _organizationAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<Organization> CreateAsync(
        Organization organization,
        CancellationToken cancellationToken = default)
    {
        return _organizationAdapter.CreateAsync(organization, cancellationToken);
    }

    public Task<Organization?> UpdateAsync(
        string id,
        Organization organization,
        CancellationToken cancellationToken = default)
    {
        return _organizationAdapter.UpdateAsync(id, organization, cancellationToken);
    }
}
