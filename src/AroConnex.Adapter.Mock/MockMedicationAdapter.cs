using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockMedicationAdapter : IMedicationAdapter
{
    private const string RxNorm = "http://www.nlm.nih.gov/research/umls/rxnorm";
    private const string FormSystem = "http://snomed.info/sct";
    private const string StatusSystem = "http://hl7.org/fhir/CodeSystem/medication-status";
    private readonly ConcurrentDictionary<string, Medication> _medications = new();

    public MockMedicationAdapter()
    {
        AddSample(
            "medication-001",
            "MED-1001",
            "308191",
            "Amoxicillin 500 mg oral capsule",
            "385055001",
            "Capsule",
            Medication.MedicationStatusCodes.Active,
            "723",
            "Amoxicillin",
            "Organization/organization-001");
        AddSample(
            "medication-002",
            "MED-1002",
            "314076",
            "Lisinopril 10 mg oral tablet",
            "385055001",
            "Tablet",
            Medication.MedicationStatusCodes.Active,
            "29046",
            "Lisinopril",
            "Organization/organization-002");
        AddSample(
            "medication-003",
            "MED-1003",
            "197361",
            "Amoxicillin compounded oral suspension",
            "385023001",
            "Oral solution",
            Medication.MedicationStatusCodes.Inactive,
            "medication-001",
            "Amoxicillin ingredient product",
            "Organization/organization-001");
    }

    public Task<Medication?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _medications.TryGetValue(id, out var medication);
        return Task.FromResult(medication);
    }

    public Task<IReadOnlyCollection<Medication>> SearchAsync(
        MedicationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _medications.Values
            .Where(medication =>
                criteria is null ||
                (MedicationSearchMatcher.MatchesCode(
                     medication.Code,
                     criteria.CodeSystem,
                     criteria.Code) &&
                 MedicationSearchMatcher.MatchesToken(
                     medication.Form,
                     criteria.FormSystem,
                     criteria.FormCode) &&
                 (criteria.IngredientReference is null ||
                  medication.Ingredient.Any(ingredient =>
                      MedicationSearchMatcher.MatchesReference(
                          ingredient.Item,
                          criteria.IngredientReference))) &&
                 (criteria.IngredientCodeSystem is null && criteria.IngredientCode is null ||
                  medication.Ingredient.Any(ingredient =>
                      MedicationSearchMatcher.MatchesCode(
                          ingredient.Item,
                          criteria.IngredientCodeSystem,
                          criteria.IngredientCode))) &&
                 MedicationSearchMatcher.MatchesReference(
                     medication.Manufacturer?.Reference,
                     criteria.ManufacturerReference) &&
                 MedicationSearchMatcher.MatchesStatus(
                     medication.Status?.ToString(),
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Medication>>(results);
    }

    public Task<Medication> CreateAsync(
        Medication medication,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        medication.Id = Guid.NewGuid().ToString();
        _medications[medication.Id] = medication;
        return Task.FromResult(medication);
    }

    public Task<Medication?> UpdateAsync(
        string id,
        Medication medication,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_medications.ContainsKey(id))
            return Task.FromResult<Medication?>(null);

        medication.Id = id;
        _medications[id] = medication;
        return Task.FromResult<Medication?>(medication);
    }

    private void AddSample(
        string id,
        string identifierValue,
        string code,
        string display,
        string formCode,
        string formDisplay,
        Medication.MedicationStatusCodes status,
        string ingredientCode,
        string ingredientDisplay,
        string manufacturerReference)
    {
        var ingredientItem = ingredientCode.StartsWith("medication-", StringComparison.Ordinal)
            ? (DataType)new ResourceReference($"Medication/{ingredientCode}")
            : CodedConcept(RxNorm, ingredientCode, ingredientDisplay);

        var medication = new Medication
        {
            Id = id,
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/medication-id",
                    Value = identifierValue
                }
            ],
            Code = CodedConcept(RxNorm, code, display),
            Status = status,
            Form = CodedConcept(FormSystem, formCode, formDisplay),
            Manufacturer = new ResourceReference(manufacturerReference),
            Ingredient =
            [
                new Medication.IngredientComponent
                {
                    IsActive = true,
                    Item = ingredientItem,
                    Strength = new Ratio
                    {
                        Numerator = new Quantity(500, "mg"),
                        Denominator = new Quantity(1, "capsule")
                    }
                }
            ]
        };

        _medications.TryAdd(id, medication);
    }

    private static CodeableConcept CodedConcept(
        string system,
        string code,
        string display)
    {
        return new CodeableConcept
        {
            Coding = [new Coding(system, code, display)],
            Text = display
        };
    }
}
