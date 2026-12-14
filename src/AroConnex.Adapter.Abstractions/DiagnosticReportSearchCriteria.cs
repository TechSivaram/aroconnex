namespace AroConnex.Adapter.Abstractions;

public sealed record DiagnosticReportSearchCriteria(
    string? PatientReference = null,
    string? EncounterReference = null,
    string? CategorySystem = null,
    string? CategoryCode = null,
    string? CodeSystem = null,
    string? Code = null,
    DateSearchCriteria? Date = null,
    DateSearchCriteria? Issued = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? PerformerReference = null,
    string? ResultReference = null,
    string? SpecimenReference = null,
    bool SortByDate = false,
    bool SortByDateDescending = false,
    string? CodeText = null);
