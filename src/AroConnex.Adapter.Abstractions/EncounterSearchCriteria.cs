namespace AroConnex.Adapter.Abstractions;

public sealed record EncounterSearchCriteria(
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? PatientReference = null,
    string? Status = null);
