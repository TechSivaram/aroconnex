namespace AroConnex.Adapter.Abstractions;

public sealed record EncounterSearchCriteria(
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? PatientReference = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    DateSearchCriteria? Date = null);
