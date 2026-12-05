namespace AroConnex.Adapter.Abstractions;

public sealed record ClaimSearchCriteria(
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? PatientReference = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? UseSystem = null,
    string? UseCode = null,
    DateSearchCriteria? Created = null,
    string? InsurerReference = null,
    string? ProviderReference = null,
    string? PrioritySystem = null,
    string? PriorityCode = null,
    string? EncounterReference = null,
    string? CareTeamReference = null,
    string? FacilityReference = null,
    string? ItemUdiReference = null);
