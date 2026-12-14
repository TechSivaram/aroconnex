namespace AroConnex.Adapter.Abstractions;

public sealed record ObservationSearchCriteria(
    string? PatientReference = null,
    string? EncounterReference = null,
    string? CategorySystem = null,
    string? CategoryCode = null,
    string? CodeSystem = null,
    string? Code = null,
    string? StatusSystem = null,
    string? Status = null,
    DateSearchCriteria? Date = null,
    string? SubjectReference = null,
    string? CodeText = null,
    bool SortByDate = false,
    bool SortByDateDescending = false);
