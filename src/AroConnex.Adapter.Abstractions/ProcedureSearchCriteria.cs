namespace AroConnex.Adapter.Abstractions;

public sealed record ProcedureSearchCriteria(
    string? PatientReference = null,
    string? EncounterReference = null,
    DateSearchCriteria? Date = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? CodeSystem = null,
    string? Code = null,
    string? CategorySystem = null,
    string? CategoryCode = null,
    string? PerformerReference = null);
