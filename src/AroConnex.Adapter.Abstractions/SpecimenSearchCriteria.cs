namespace AroConnex.Adapter.Abstractions;

public sealed record SpecimenSearchCriteria(
    string? PatientReference = null,
    string? SubjectReference = null,
    string? TypeSystem = null,
    string? TypeCode = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    DateSearchCriteria? Collected = null,
    string? CollectorReference = null,
    string? ParentReference = null,
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? AccessionSystem = null,
    string? AccessionValue = null);
