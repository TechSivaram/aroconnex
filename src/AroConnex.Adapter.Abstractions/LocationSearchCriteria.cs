namespace AroConnex.Adapter.Abstractions;

public sealed record LocationSearchCriteria(
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? Name = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? OrganizationReference = null,
    string? PartOfReference = null);
