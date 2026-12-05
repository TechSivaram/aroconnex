namespace AroConnex.Adapter.Abstractions;

public sealed record CareTeamSearchCriteria(
    string? PatientReference = null,
    string? SubjectReference = null,
    string? EncounterReference = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? CategorySystem = null,
    string? CategoryCode = null,
    string? ParticipantReference = null,
    DateSearchCriteria? Date = null,
    string? IdentifierSystem = null,
    string? IdentifierValue = null);
