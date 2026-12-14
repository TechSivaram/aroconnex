namespace AroConnex.Adapter.Abstractions;

public sealed record PractitionerRoleSearchCriteria(
    string? Practitioner = null,
    string? Organization = null,
    string? Specialty = null,
    string? Role = null,
    bool? Active = null);
