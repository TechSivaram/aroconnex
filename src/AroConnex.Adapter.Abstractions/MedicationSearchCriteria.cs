namespace AroConnex.Adapter.Abstractions;

public sealed record MedicationSearchCriteria(
    string? CodeSystem = null,
    string? Code = null,
    string? FormSystem = null,
    string? FormCode = null,
    string? IngredientReference = null,
    string? IngredientCodeSystem = null,
    string? IngredientCode = null,
    string? ManufacturerReference = null,
    string? StatusSystem = null,
    string? StatusCode = null);
