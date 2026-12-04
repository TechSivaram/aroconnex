namespace AroConnex.Adapter.Abstractions;

public sealed record ConditionSearchCriteria(
    string? PatientReference = null,
    string? EncounterReference = null,
    string? ClinicalStatusSystem = null,
    string? ClinicalStatusCode = null,
    string? VerificationStatusSystem = null,
    string? VerificationStatusCode = null,
    string? CategorySystem = null,
    string? CategoryCode = null,
    string? CodeSystem = null,
    string? Code = null,
    DateSearchCriteria? OnsetDate = null,
    DateSearchCriteria? RecordedDate = null);
