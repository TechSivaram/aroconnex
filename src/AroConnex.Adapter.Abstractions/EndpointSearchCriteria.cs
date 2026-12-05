namespace AroConnex.Adapter.Abstractions;

public sealed record EndpointSearchCriteria(
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? Name = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? ConnectionTypeSystem = null,
    string? ConnectionTypeCode = null,
    string? OrganizationReference = null);
