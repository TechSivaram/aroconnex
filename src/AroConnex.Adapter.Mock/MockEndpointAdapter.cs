using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockEndpointAdapter : IEndpointAdapter
{
    private const string ConnectionTypeSystem =
        "http://terminology.hl7.org/CodeSystem/endpoint-connection-type";
    private readonly ConcurrentDictionary<string, Endpoint> _endpoints = new();

    public MockEndpointAdapter()
    {
        AddSample(
            "endpoint-001",
            "END-1001",
            "Northstar FHIR R4 API",
            Endpoint.EndpointStatus.Active,
            "hl7-fhir-rest",
            "Organization/organization-001",
            "https://api.northstar.example.org/fhir",
            "Northstar Hospital FHIR API");
        AddSample(
            "endpoint-002",
            "END-1002",
            "Willowbend FHIR R4 API",
            Endpoint.EndpointStatus.Active,
            "hl7-fhir-rest",
            "Organization/organization-001",
            "https://api.willowbend.example.org/fhir",
            "Willowbend Clinic FHIR API");
        AddSample(
            "endpoint-003",
            "END-1003",
            "Clearbrook Laboratory HL7v2 Gateway",
            Endpoint.EndpointStatus.Suspended,
            "hl7v2-mllp",
            "Organization/organization-001",
            "mllp://lab.clearbrook.example.org:2575",
            "Clearbrook Laboratory integration gateway");
    }

    public Task<Endpoint?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _endpoints.TryGetValue(id, out var endpoint);
        return Task.FromResult(endpoint);
    }

    public Task<IReadOnlyCollection<Endpoint>> SearchAsync(
        EndpointSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _endpoints.Values
            .Where(endpoint =>
                criteria is null ||
                (MatchesIdentifier(endpoint, criteria) &&
                 MatchesName(endpoint, criteria.Name) &&
                 MatchesStatus(endpoint, criteria.StatusSystem, criteria.StatusCode) &&
                 MatchesConnectionType(endpoint, criteria) &&
                 MatchesReference(
                     endpoint.ManagingOrganization?.Reference,
                     criteria.OrganizationReference,
                     "Organization")))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Endpoint>>(results);
    }

    public Task<Endpoint> CreateAsync(
        Endpoint endpoint,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        endpoint.Id = Guid.NewGuid().ToString();
        _endpoints[endpoint.Id] = endpoint;
        return Task.FromResult(endpoint);
    }

    public Task<Endpoint?> UpdateAsync(
        string id,
        Endpoint endpoint,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_endpoints.ContainsKey(id))
            return Task.FromResult<Endpoint?>(null);

        endpoint.Id = id;
        _endpoints[id] = endpoint;
        return Task.FromResult<Endpoint?>(endpoint);
    }

    private void AddSample(
        string id,
        string identifierValue,
        string name,
        Endpoint.EndpointStatus status,
        string connectionTypeCode,
        string managingOrganizationReference,
        string address,
        string payloadType)
    {
        var endpoint = new Endpoint
        {
            Id = id,
            Status = status,
            ConnectionType = new Coding
            {
                System = ConnectionTypeSystem,
                Code = connectionTypeCode,
                Display = connectionTypeCode == "hl7-fhir-rest"
                    ? "HL7 FHIR"
                    : "HL7 v2 MLLP"
            },
            Name = name,
            ManagingOrganization = new ResourceReference(managingOrganizationReference),
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/endpoint-id",
                    Value = identifierValue
                }
            ],
            Address = address,
            PayloadType =
            [
                new CodeableConcept
                {
                    Coding =
                    [
                        new Coding
                        {
                            System = "http://hl7.org/fhir/resource-types",
                            Code = payloadType
                        }
                    ],
                    Text = payloadType
                }
            ]
        };

        _endpoints.TryAdd(id, endpoint);
    }

    private static bool MatchesIdentifier(
        Endpoint endpoint,
        EndpointSearchCriteria criteria)
    {
        if (criteria.IdentifierSystem is null && criteria.IdentifierValue is null)
            return true;

        return endpoint.Identifier.Any(identifier =>
            (criteria.IdentifierSystem is null ||
             string.Equals(identifier.System, criteria.IdentifierSystem, StringComparison.Ordinal)) &&
            (criteria.IdentifierValue is null ||
             string.Equals(identifier.Value, criteria.IdentifierValue, StringComparison.Ordinal)));
    }

    private static bool MatchesName(Endpoint endpoint, string? search)
    {
        return MedicationSearchMatcher.MatchesString(endpoint.Name, search);
    }

    private static bool MatchesStatus(
        Endpoint endpoint,
        string? searchSystem,
        string? searchCode)
    {
        return MedicationSearchMatcher.MatchesStatus(
            endpoint.Status,
            "http://hl7.org/fhir/endpoint-status",
            searchSystem,
            searchCode);
    }

    private static bool MatchesConnectionType(
        Endpoint endpoint,
        EndpointSearchCriteria criteria)
    {
        if (criteria.ConnectionTypeSystem is null &&
            criteria.ConnectionTypeCode is null)
        {
            return true;
        }

        return (criteria.ConnectionTypeSystem is null ||
                string.Equals(
                    endpoint.ConnectionType.System,
                    criteria.ConnectionTypeSystem,
                    StringComparison.Ordinal)) &&
               (criteria.ConnectionTypeCode is null ||
                string.Equals(
                    endpoint.ConnectionType.Code,
                    criteria.ConnectionTypeCode,
                    StringComparison.Ordinal));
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
