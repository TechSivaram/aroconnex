namespace AroConnex.Adapter.Abstractions;

public sealed record OrganizationSearchCriteria(
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? Name = null,
    string? TypeSystem = null,
    string? TypeCode = null,
    bool? Active = null);
