namespace AroConnex.Adapter.Abstractions;

public sealed record CompositionSearchCriteria(
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? PatientReference = null,
    string? SubjectReference = null,
    string? EncounterReference = null,
    DateSearchCriteria? Date = null,
    string? AuthorReference = null,
    string? TypeSystem = null,
    string? TypeCode = null,
    string? CategorySystem = null,
    string? CategoryCode = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? Title = null,
    string? AttesterReference = null,
    string? CustodianReference = null,
    string? SectionSystem = null,
    string? SectionCode = null,
    string? ConfidentialitySystem = null,
    string? ConfidentialityCode = null,
    string? EntryReference = null);
