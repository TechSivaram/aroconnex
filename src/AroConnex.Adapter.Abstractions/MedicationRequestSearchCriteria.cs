namespace AroConnex.Adapter.Abstractions;

public sealed record MedicationRequestSearchCriteria(
    string? PatientReference = null,
    string? EncounterReference = null,
    DateSearchCriteria? AuthoredOn = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? IntentSystem = null,
    string? IntentCode = null,
    string? CategorySystem = null,
    string? CategoryCode = null,
    string? CodeSystem = null,
    string? Code = null,
    string? RequesterReference = null,
    string? MedicationReference = null,
    string? SubjectReference = null);
