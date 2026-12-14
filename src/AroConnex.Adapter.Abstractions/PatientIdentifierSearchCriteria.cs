namespace AroConnex.Adapter.Abstractions;

// Retains identifier matching and optionally adds the FHIR Patient.name string search.
public sealed record PatientIdentifierSearchCriteria(
    string? System,
    string? Value,
    string? Name = null,
    bool NameContains = false,
    string? Gender = null);
