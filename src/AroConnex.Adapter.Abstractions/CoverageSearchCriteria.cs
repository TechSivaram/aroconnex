namespace AroConnex.Adapter.Abstractions;

public sealed record CoverageSearchCriteria(
    string? IdentifierSystem = null,
    string? IdentifierValue = null,
    string? PatientReference = null,
    string? BeneficiaryReference = null,
    string? SubscriberReference = null,
    string? PolicyHolderReference = null,
    string? PayorReference = null,
    string? TypeSystem = null,
    string? TypeCode = null,
    string? StatusSystem = null,
    string? StatusCode = null,
    string? ClassTypeSystem = null,
    string? ClassTypeCode = null,
    string? ClassValue = null,
    string? Dependent = null);
