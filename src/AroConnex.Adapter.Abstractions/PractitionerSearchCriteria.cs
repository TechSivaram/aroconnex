namespace AroConnex.Adapter.Abstractions;

public sealed record PractitionerSearchCriteria(
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? Name = null,
    bool? Active = null);
