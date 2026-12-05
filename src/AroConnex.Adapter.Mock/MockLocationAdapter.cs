using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockLocationAdapter : ILocationAdapter
{
    private const string IdentifierSystem = "https://aroconnex.tech/location-id";
    private readonly ConcurrentDictionary<string, Location> _locations = new();

    public MockLocationAdapter()
    {
        AddSample(
            "location-001",
            "LOC-1001",
            "Northstar Main Campus",
            Location.LocationStatus.Active,
            "HOSP",
            "Hospital",
            "100 Fictional Way",
            "Fairhaven",
            "organization-001",
            null);
        AddSample(
            "location-002",
            "LOC-1002",
            "Willowbend Clinic",
            Location.LocationStatus.Active,
            "OF",
            "Outpatient facility",
            "24 Juniper Avenue",
            "Fairhaven",
            "organization-001",
            "location-001");
        AddSample(
            "location-003",
            "LOC-1003",
            "Clearbrook Laboratory",
            Location.LocationStatus.Suspended,
            "LAB",
            "Laboratory",
            "8 Meridian Road",
            "Fairhaven",
            "organization-001",
            "location-001");
    }

    public Task<Location?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _locations.TryGetValue(id, out var location);
        return Task.FromResult(location);
    }

    public Task<IReadOnlyCollection<Location>> SearchAsync(
        LocationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _locations.Values
            .Where(location =>
                criteria is null ||
                (MatchesIdentifier(location, criteria) &&
                 MatchesName(location, criteria.Name) &&
                 MatchesStatus(location, criteria.StatusSystem, criteria.StatusCode) &&
                 MatchesReference(
                     location.ManagingOrganization?.Reference,
                     criteria.OrganizationReference,
                     "Organization") &&
                 MatchesReference(
                     location.PartOf?.Reference,
                     criteria.PartOfReference,
                     "Location")))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Location>>(results);
    }

    public Task<Location> CreateAsync(
        Location location,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        location.Id = Guid.NewGuid().ToString();
        _locations[location.Id] = location;
        return Task.FromResult(location);
    }

    public Task<Location?> UpdateAsync(
        string id,
        Location location,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_locations.ContainsKey(id))
            return Task.FromResult<Location?>(null);

        location.Id = id;
        _locations[id] = location;
        return Task.FromResult<Location?>(location);
    }

    private void AddSample(
        string id,
        string identifierValue,
        string name,
        Location.LocationStatus status,
        string typeCode,
        string typeDisplay,
        string addressLine,
        string city,
        string managingOrganizationId,
        string? partOfId)
    {
        var location = new Location
        {
            Id = id,
            Status = status,
            Name = name,
            Description = $"{name}, a fictional healthcare facility.",
            Identifier =
            [
                new Identifier
                {
                    System = IdentifierSystem,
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
                            System = "http://terminology.hl7.org/CodeSystem/v3-RoleCode",
                            Code = typeCode,
                            Display = typeDisplay
                        }
                    ],
                    Text = typeDisplay
                }
            ],
            PhysicalType = new CodeableConcept
            {
                Coding =
                [
                    new Coding
                    {
                        System = "http://terminology.hl7.org/CodeSystem/location-physical-type",
                        Code = "si",
                        Display = "Site"
                    }
                ]
            },
            Telecom =
            [
                new ContactPoint
                {
                    System = ContactPoint.ContactPointSystem.Phone,
                    Value = "+1-555-0300",
                    Use = ContactPoint.ContactPointUse.Work
                }
            ],
            Address = new Address
            {
                Use = Address.AddressUse.Work,
                Type = Address.AddressType.Physical,
                Line = [addressLine],
                City = city,
                State = "CA",
                PostalCode = "90000",
                Country = "US"
            },
            ManagingOrganization = new ResourceReference(
                $"Organization/{managingOrganizationId}"),
            PartOf = partOfId is null
                ? null
                : new ResourceReference($"Location/{partOfId}")
        };

        _locations.TryAdd(id, location);
    }

    private static bool MatchesIdentifier(
        Location location,
        LocationSearchCriteria criteria)
    {
        if (criteria.IdentifierSystem is null && criteria.IdentifierValue is null)
            return true;

        return location.Identifier.Any(identifier =>
            (criteria.IdentifierSystem is null ||
             string.Equals(identifier.System, criteria.IdentifierSystem, StringComparison.Ordinal)) &&
            (criteria.IdentifierValue is null ||
             string.Equals(identifier.Value, criteria.IdentifierValue, StringComparison.Ordinal)));
    }

    private static bool MatchesName(Location location, string? search)
    {
        return MedicationSearchMatcher.MatchesString(location.Name, search);
    }

    private static bool MatchesStatus(
        Location location,
        string? searchSystem,
        string? searchCode)
    {
        return MedicationSearchMatcher.MatchesStatus(
            location.Status,
            "http://hl7.org/fhir/location-status",
            searchSystem,
            searchCode);
    }

    private static bool MatchesReference(
        string? actualReference,
        string? searchReference,
        string resourceType)
    {
        if (searchReference is null)
            return true;

        return string.Equals(
            NormalizeReference(actualReference, resourceType),
            NormalizeReference(searchReference, resourceType),
            StringComparison.Ordinal);
    }

    private static string? NormalizeReference(string? reference, string resourceType)
    {
        if (string.IsNullOrWhiteSpace(reference))
            return null;

        var value = reference.Trim().TrimEnd('/');
        var marker = $"/{resourceType}/";
        var markerIndex = value.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (markerIndex >= 0)
            return $"{resourceType}/{value[(markerIndex + marker.Length)..]}";

        if (value.StartsWith($"{resourceType}/", StringComparison.OrdinalIgnoreCase))
            return $"{resourceType}/{value[(resourceType.Length + 1)..]}";

        return value.Contains('/') ? value : $"{resourceType}/{value}";
    }
}
