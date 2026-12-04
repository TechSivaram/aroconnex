using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockHealthcareServiceAdapter : IHealthcareServiceAdapter
{
    private const string ServiceTypeSystem =
        "http://terminology.hl7.org/CodeSystem/service-type";
    private readonly ConcurrentDictionary<string, HealthcareService> _services = new();

    public MockHealthcareServiceAdapter()
    {
        AddSample(
            "healthcare-service-001",
            "HCS-1001",
            "Emergency Department",
            active: true,
            "Organization/organization-001",
            "Location/location-001",
            "Endpoint/endpoint-001",
            "emergency",
            "Emergency medical care");
        AddSample(
            "healthcare-service-002",
            "HCS-1002",
            "Cardiology Clinic",
            active: true,
            "Organization/organization-001",
            "Location/location-002",
            "Endpoint/endpoint-002",
            "cardiology",
            "Cardiology service");
        AddSample(
            "healthcare-service-003",
            "HCS-1003",
            "Diagnostic Laboratory Services",
            active: false,
            "Organization/organization-001",
            "Location/location-003",
            "Endpoint/endpoint-003",
            "laboratory",
            "Clinical laboratory services");
    }

    public Task<HealthcareService?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _services.TryGetValue(id, out var healthcareService);
        return Task.FromResult(healthcareService);
    }

    public Task<IReadOnlyCollection<HealthcareService>> SearchAsync(
        HealthcareServiceSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _services.Values
            .Where(service =>
                criteria is null ||
                (MatchesIdentifier(service, criteria) &&
                 MatchesName(service, criteria.Name) &&
                 (criteria.Active is null || service.Active == criteria.Active) &&
                 MatchesReference(
                     service.ProvidedBy?.Reference,
                     criteria.OrganizationReference,
                     "Organization") &&
                 MatchesAnyReference(
                     service.Location.Select(reference => reference.Reference),
                     criteria.LocationReference,
                     "Location") &&
                 MatchesAnyReference(
                     service.Endpoint.Select(reference => reference.Reference),
                     criteria.EndpointReference,
                     "Endpoint") &&
                 MatchesType(service, criteria)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<HealthcareService>>(results);
    }

    public Task<HealthcareService> CreateAsync(
        HealthcareService healthcareService,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        healthcareService.Id = Guid.NewGuid().ToString();
        _services[healthcareService.Id] = healthcareService;
        return Task.FromResult(healthcareService);
    }

    public Task<HealthcareService?> UpdateAsync(
        string id,
        HealthcareService healthcareService,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_services.ContainsKey(id))
            return Task.FromResult<HealthcareService?>(null);

        healthcareService.Id = id;
        _services[id] = healthcareService;
        return Task.FromResult<HealthcareService?>(healthcareService);
    }

    private void AddSample(
        string id,
        string identifierValue,
        string name,
        bool active,
        string organizationReference,
        string locationReference,
        string endpointReference,
        string serviceTypeCode,
        string serviceTypeText)
    {
        var service = new HealthcareService
        {
            Id = id,
            Active = active,
            Name = name,
            ProvidedBy = new ResourceReference(organizationReference),
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/healthcare-service-id",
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
                            System = ServiceTypeSystem,
                            Code = serviceTypeCode,
                            Display = serviceTypeText
                        }
                    ],
                    Text = serviceTypeText
                }
            ],
            Location = [new ResourceReference(locationReference)],
            Endpoint = [new ResourceReference(endpointReference)],
            Telecom =
            [
                new ContactPoint
                {
                    System = ContactPoint.ContactPointSystem.Phone,
                    Value = "+1-555-0310",
                    Use = ContactPoint.ContactPointUse.Work
                }
            ],
            Comment = $"{name} at a fictional healthcare provider."
        };

        _services.TryAdd(id, service);
    }

    private static bool MatchesIdentifier(
        HealthcareService service,
        HealthcareServiceSearchCriteria criteria)
    {
        if (criteria.IdentifierSystem is null && criteria.IdentifierValue is null)
            return true;

        return service.Identifier.Any(identifier =>
            (criteria.IdentifierSystem is null ||
             string.Equals(identifier.System, criteria.IdentifierSystem, StringComparison.Ordinal)) &&
            (criteria.IdentifierValue is null ||
             string.Equals(identifier.Value, criteria.IdentifierValue, StringComparison.Ordinal)));
    }

    private static bool MatchesName(HealthcareService service, string? search)
    {
        return search is null ||
               service.Name?.Contains(search, StringComparison.OrdinalIgnoreCase) == true;
    }

    private static bool MatchesType(
        HealthcareService service,
        HealthcareServiceSearchCriteria criteria)
    {
        if (criteria.ServiceTypeSystem is null && criteria.ServiceTypeCode is null)
            return true;

        return service.Type.Any(type =>
            type.Coding.Any(coding =>
                (criteria.ServiceTypeSystem is null ||
                 string.Equals(coding.System, criteria.ServiceTypeSystem, StringComparison.Ordinal)) &&
                (criteria.ServiceTypeCode is null ||
                 string.Equals(coding.Code, criteria.ServiceTypeCode, StringComparison.Ordinal))));
    }

    private static bool MatchesAnyReference(
        IEnumerable<string?> actualReferences,
        string? searchReference,
        string resourceType)
    {
        return searchReference is null ||
               actualReferences.Any(reference =>
                   string.Equals(
                       NormalizeReference(reference, resourceType),
                       NormalizeReference(searchReference, resourceType),
                       StringComparison.Ordinal));
    }

    private static bool MatchesReference(
        string? actualReference,
        string? searchReference,
        string resourceType)
    {
        return searchReference is null ||
               string.Equals(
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
