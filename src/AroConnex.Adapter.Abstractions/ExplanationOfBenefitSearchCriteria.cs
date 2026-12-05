namespace AroConnex.Adapter.Abstractions;

public sealed record ExplanationOfBenefitSearchCriteria(
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? PatientReference = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    DateSearchCriteria? Created = null,
    string? ProviderReference = null,
    string? Disposition = null,
    string? CareTeamReference = null,
    string? FacilityReference = null,
    string? ClaimReference = null,
    string? EncounterReference = null);
