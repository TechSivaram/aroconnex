using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockOrganizationAdapter : IOrganizationAdapter
{
    private const string StandardTypeSystem =
        "http://terminology.hl7.org/CodeSystem/organization-type";
    private const string LocalTypeSystem =
        "https://aroconnex.tech/CodeSystem/organization-type";

    private readonly ConcurrentDictionary<string, Organization> _organizations = new();

    public MockOrganizationAdapter()
    {
        AddSample(
            "organization-001",
            "ORG-1001",
            "Northstar Community Hospital",
            "Northstar Hospital",
            "hospital",
            "General hospital",
            active: true,
            "100 Fictional Way",
            "Fairhaven",
            "CA",
            null);
        AddSample(
            "organization-002",
            "ORG-1002",
            "Willowbend Multispecialty Clinic",
            "Willowbend Clinic",
            "clinic",
            "Multispecialty clinic",
            active: true,
            "24 Juniper Avenue",
            "Fairhaven",
            "CA",
            "organization-001");
        AddSample(
            "organization-003",
            "ORG-1003",
            "Clearbrook Diagnostic Laboratory",
            "Clearbrook Labs",
            "laboratory",
            "Diagnostic laboratory",
            active: true,
            "8 Meridian Road",
            "Fairhaven",
            "CA",
            "organization-001");
        AddSample(
            "organization-004",
            "ORG-1004",
            "Riverside Reference Laboratory",
            "Riverside Labs",
            "laboratory",
            "Reference laboratory",
            active: true,
            "42 River Park Drive",
            "Fairhaven",
            "CA",
            "organization-001");
    }

    public Task<Organization?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _organizations.TryGetValue(id, out var organization);
        return Task.FromResult(organization);
    }

    public Task<IReadOnlyCollection<Organization>> SearchAsync(
        OrganizationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _organizations.Values
            .Where(organization =>
                criteria is null ||
                (MatchesIdentifier(organization, criteria) &&
                 MatchesName(organization, criteria.Name) &&
                 MatchesType(organization, criteria) &&
                 (criteria.Active is null || organization.Active == criteria.Active)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Organization>>(results);
    }

    public Task<Organization> CreateAsync(
        Organization organization,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        organization.Id = Guid.NewGuid().ToString();
        _organizations[organization.Id] = organization;
        return Task.FromResult(organization);
    }

    public Task<Organization?> UpdateAsync(
        string id,
        Organization organization,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_organizations.ContainsKey(id))
            return Task.FromResult<Organization?>(null);

        organization.Id = id;
        _organizations[id] = organization;
        return Task.FromResult<Organization?>(organization);
    }

    private void AddSample(
        string id,
        string identifierValue,
        string name,
        string alias,
        string typeCode,
        string typeText,
        bool active,
        string addressLine,
        string city,
        string state,
        string? partOfId)
    {
        var organization = new Organization
        {
            Id = id,
            Active = active,
            Name = name,
            Alias = [alias],
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/organization-id",
                    Value = identifierValue
                }
            ],
            Type =
            [
                new CodeableConcept
                {
                    Coding =
                    [
                        new Coding
                        {
                            System = StandardTypeSystem,
                            Code = "prov",
                            Display = "Healthcare Provider"
                        },
                        new Coding
                        {
                            System = LocalTypeSystem,
                            Code = typeCode,
                            Display = typeText
                        }
                    ],
                    Text = typeText
                }
            ],
            Telecom =
            [
                new ContactPoint
                {
                    System = ContactPoint.ContactPointSystem.Phone,
                    Value = "+1-555-0200",
                    Use = ContactPoint.ContactPointUse.Work
                },
                new ContactPoint
                {
                    System = ContactPoint.ContactPointSystem.Email,
                    Value = $"contact-{id}@example.org",
                    Use = ContactPoint.ContactPointUse.Work
                }
            ],
            Address =
            [
                new Address
                {
                    Use = Address.AddressUse.Work,
                    Type = Address.AddressType.Physical,
                    Line = [addressLine],
                    City = city,
                    State = state,
                    PostalCode = "90000",
                    Country = "US"
                }
            ],
            PartOf = partOfId is null
                ? null
                : new ResourceReference($"Organization/{partOfId}")
        };

        _organizations.TryAdd(id, organization);
    }

    private static bool MatchesIdentifier(
        Organization organization,
        OrganizationSearchCriteria criteria)
    {
        if (criteria.IdentifierSystem is null && criteria.IdentifierValue is null)
            return true;

        return organization.Identifier.Any(identifier =>
            (criteria.IdentifierSystem is null ||
             string.Equals(identifier.System, criteria.IdentifierSystem, StringComparison.Ordinal)) &&
            (criteria.IdentifierValue is null ||
             string.Equals(identifier.Value, criteria.IdentifierValue, StringComparison.Ordinal)));
    }

    private static bool MatchesName(Organization organization, string? search)
    {
        return MedicationSearchMatcher.MatchesString(organization.Name, search);
    }

    private static bool MatchesType(
        Organization organization,
        OrganizationSearchCriteria criteria)
    {
        if (criteria.TypeSystem is null && criteria.TypeCode is null)
            return true;

        return organization.Type.Any(type =>
            type.Coding.Any(coding =>
                (criteria.TypeSystem is null ||
                 string.Equals(coding.System, criteria.TypeSystem, StringComparison.Ordinal)) &&
                (criteria.TypeCode is null ||
                 string.Equals(coding.Code, criteria.TypeCode, StringComparison.Ordinal))));
    }
}
