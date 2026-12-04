namespace AroConnex.Adapter.Abstractions;

public sealed record MedicationAdministrationSearchCriteria(
    string? PatientReference = null,
    string? ContextReference = null,
    DateSearchCriteria? EffectiveTime = null,
    string? MedicationReference = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? SubjectReference = null,
    string? RequestReference = null,
    string? PerformerReference = null,
    string? CodeSystem = null,
    string? Code = null);
