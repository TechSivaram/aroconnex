namespace AroConnex.Adapter.Abstractions;

public sealed record EndpointSearchCriteria(
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? Name = null,
    string? Status = null,
    string? ConnectionTypeSystem = null,
    string? ConnectionTypeCode = null,
    string? OrganizationReference = null);
