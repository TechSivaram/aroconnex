namespace AroConnex.Adapter.Abstractions;

public sealed record HealthcareServiceSearchCriteria(
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? Name = null,
    bool? Active = null,
    string? OrganizationReference = null,
    string? LocationReference = null,
    string? EndpointReference = null,
    string? ServiceTypeSystem = null,
    string? ServiceTypeCode = null);
