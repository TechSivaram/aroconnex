namespace AroConnex.Adapter.Abstractions;

public sealed record CarePlanSearchCriteria(
    string? PatientReference = null,
    string? SubjectReference = null,
    string? EncounterReference = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? IntentSystem = null,
    string? IntentCode = null,
    string? CategorySystem = null,
    string? CategoryCode = null,
    DateSearchCriteria? Date = null,
    string? GoalReference = null,
    string? ActivityCodeSystem = null,
    string? ActivityCode = null,
    DateSearchCriteria? ActivityDate = null,
    string? PerformerReference = null,
    string? PartOfReference = null);
