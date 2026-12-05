namespace AroConnex.Adapter.Abstractions;

public sealed record ServiceRequestSearchCriteria(
    string? PatientReference = null,
    string? EncounterReference = null,
    DateSearchCriteria? Authored = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? IntentSystem = null,
    string? IntentCode = null,
    string? CategorySystem = null,
    string? CategoryCode = null,
    string? CodeSystem = null,
    string? Code = null,
    string? RequesterReference = null,
    string? PerformerReference = null,
    string? SpecimenReference = null);
