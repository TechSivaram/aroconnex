namespace AroConnex.Adapter.Abstractions;

public sealed record MedicationStatementSearchCriteria(
    string? PatientReference = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? MedicationReference = null,
    DateSearchCriteria? Effective = null,
    string? SourceReference = null,
    string? SubjectReference = null,
    string? CategorySystem = null,
    string? CategoryCode = null,
    string? CodeSystem = null,
    string? Code = null);
