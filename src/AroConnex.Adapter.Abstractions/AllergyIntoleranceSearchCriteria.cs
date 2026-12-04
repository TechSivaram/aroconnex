namespace AroConnex.Adapter.Abstractions;

public sealed record AllergyIntoleranceSearchCriteria(
    string? PatientReference = null,
    string? ClinicalStatusSystem = null,
    string? ClinicalStatusCode = null,
    string? VerificationStatusSystem = null,
    string? VerificationStatusCode = null,
    string? TypeSystem = null,
    string? Type = null,
    string? CategorySystem = null,
    string? Category = null,
    string? CriticalitySystem = null,
    string? Criticality = null,
    string? CodeSystem = null,
    string? Code = null,
    DateSearchCriteria? Onset = null);
