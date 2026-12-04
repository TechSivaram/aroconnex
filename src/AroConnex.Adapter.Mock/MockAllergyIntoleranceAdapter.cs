using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockAllergyIntoleranceAdapter : IAllergyIntoleranceAdapter
{
    private const string ClinicalStatusSystem =
        "http://terminology.hl7.org/CodeSystem/allergyintolerance-clinical";
    private const string VerificationStatusSystem =
        "http://terminology.hl7.org/CodeSystem/allergyintolerance-verification";
    private const string CodeSystem = "http://snomed.info/sct";
    private readonly ConcurrentDictionary<string, AllergyIntolerance> _allergies = new();

    public MockAllergyIntoleranceAdapter()
    {
        AddSample(
            "allergyintolerance-001",
            "ALG-1001",
            "Patient/patient-001",
            "Encounter/encounter-001",
            "active",
            "confirmed",
            AllergyIntolerance.AllergyIntoleranceType.Allergy,
            AllergyIntolerance.AllergyIntoleranceCategory.Medication,
            AllergyIntolerance.AllergyIntoleranceCriticality.High,
            "91936005",
            "Allergy to penicillin",
            "2024-06-03");
        AddSample(
            "allergyintolerance-002",
            "ALG-1002",
            "Patient/patient-001",
            "Encounter/encounter-001",
            "active",
            "confirmed",
            AllergyIntolerance.AllergyIntoleranceType.Allergy,
            AllergyIntolerance.AllergyIntoleranceCategory.Food,
            AllergyIntolerance.AllergyIntoleranceCriticality.Low,
            "102263004",
            "Peanut allergy",
            "2022-09-10");
        AddSample(
            "allergyintolerance-003",
            "ALG-1003",
            "Patient/patient-001",
            "Encounter/encounter-002",
            "inactive",
            "confirmed",
            AllergyIntolerance.AllergyIntoleranceType.Intolerance,
            AllergyIntolerance.AllergyIntoleranceCategory.Medication,
            AllergyIntolerance.AllergyIntoleranceCriticality.Low,
            "294505008",
            "Caffeine intolerance",
            "2021-03-14");
    }

    public Task<AllergyIntolerance?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _allergies.TryGetValue(id, out var allergyIntolerance);
        return Task.FromResult(allergyIntolerance);
    }

    public Task<IReadOnlyCollection<AllergyIntolerance>> SearchAsync(
        AllergyIntoleranceSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _allergies.Values
            .Where(allergy =>
                criteria is null ||
                (MatchesReference(allergy.Patient?.Reference, criteria.PatientReference) &&
                 MatchesToken(
                     allergy.ClinicalStatus,
                     criteria.ClinicalStatusSystem,
                     criteria.ClinicalStatusCode) &&
                 MatchesToken(
                     allergy.VerificationStatus,
                     criteria.VerificationStatusSystem,
                     criteria.VerificationStatusCode) &&
                 MatchesPrimitiveCode(
                     allergy.Type?.ToString(),
                     "http://hl7.org/fhir/allergy-intolerance-type",
                     criteria.TypeSystem,
                     criteria.Type) &&
                 MatchesPrimitiveCodes(
                     allergy.Category.Select(category => category?.ToString() ?? string.Empty),
                     "http://hl7.org/fhir/allergy-intolerance-category",
                     criteria.CategorySystem,
                     criteria.Category) &&
                 MatchesPrimitiveCode(
                     allergy.Criticality?.ToString(),
                     "http://hl7.org/fhir/allergy-intolerance-criticality",
                     criteria.CriticalitySystem,
                     criteria.Criticality) &&
                 MatchesToken(allergy.Code, criteria.CodeSystem, criteria.Code) &&
                 MatchesOnset(allergy.Reaction, criteria.Onset)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<AllergyIntolerance>>(results);
    }

    public Task<AllergyIntolerance> CreateAsync(
        AllergyIntolerance allergyIntolerance,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        allergyIntolerance.Id = Guid.NewGuid().ToString();
        _allergies[allergyIntolerance.Id] = allergyIntolerance;
        return Task.FromResult(allergyIntolerance);
    }

    public Task<AllergyIntolerance?> UpdateAsync(
        string id,
        AllergyIntolerance allergyIntolerance,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_allergies.ContainsKey(id))
            return Task.FromResult<AllergyIntolerance?>(null);

        allergyIntolerance.Id = id;
        _allergies[id] = allergyIntolerance;
        return Task.FromResult<AllergyIntolerance?>(allergyIntolerance);
    }

    private void AddSample(
        string id,
        string identifierValue,
        string patientReference,
        string encounterReference,
        string clinicalStatus,
        string verificationStatus,
        AllergyIntolerance.AllergyIntoleranceType type,
        AllergyIntolerance.AllergyIntoleranceCategory category,
        AllergyIntolerance.AllergyIntoleranceCriticality criticality,
        string code,
        string display,
        string onset)
    {
        var allergy = new AllergyIntolerance
        {
            Id = id,
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/allergy-id",
                    Value = identifierValue
                }
            ],
            ClinicalStatus = CodedConcept(ClinicalStatusSystem, clinicalStatus),
            VerificationStatus = CodedConcept(VerificationStatusSystem, verificationStatus),
            Type = type,
            Category = [category],
            Criticality = criticality,
            Code = CodedConcept(CodeSystem, code, display),
            Patient = new ResourceReference(patientReference),
            Encounter = new ResourceReference(encounterReference),
            Recorder = new ResourceReference("Practitioner/practitioner-001"),
            Asserter = new ResourceReference("Practitioner/practitioner-001"),
            Reaction =
            [
                new AllergyIntolerance.ReactionComponent
                {
                    Substance = CodedConcept(CodeSystem, code, display),
                    Manifestation = [CodedConcept(CodeSystem, "39579001", "Anaphylactic reaction")],
                    Onset = onset,
                    Description = $"Fictional reaction associated with {display}."
                }
            ]
        };

        _allergies.TryAdd(id, allergy);
    }

    private static CodeableConcept CodedConcept(
        string system,
        string code,
        string? display = null)
    {
        return new CodeableConcept
        {
            Coding = [new Coding(system, code, display)],
            Text = display
        };
    }

    private static bool MatchesToken(
        CodeableConcept? concept,
        string? system,
        string? code)
    {
        if (system is null && code is null)
            return true;

        return concept?.Coding.Any(coding =>
            (system is null || string.Equals(coding.System, system, StringComparison.Ordinal)) &&
            (code is null || string.Equals(coding.Code, code, StringComparison.Ordinal))) == true;
    }

    private static bool MatchesPrimitiveCode(
        string? actual,
        string actualSystem,
        string? searchSystem,
        string? searchCode)
    {
        return (searchSystem is null ||
                string.Equals(actualSystem, searchSystem, StringComparison.Ordinal)) &&
               (searchCode is null ||
                string.Equals(
                    NormalizeCode(actual),
                    NormalizeCode(searchCode),
                    StringComparison.OrdinalIgnoreCase));
    }

    private static bool MatchesPrimitiveCodes(
        IEnumerable<string> actualValues,
        string actualSystem,
        string? searchSystem,
        string? searchCode)
    {
        return actualValues.Any(actual =>
               (searchSystem is null ||
                string.Equals(actualSystem, searchSystem, StringComparison.Ordinal)) &&
               (searchCode is null ||
                   string.Equals(
                       NormalizeCode(actual),
                       NormalizeCode(searchCode),
                       StringComparison.OrdinalIgnoreCase)));
    }

    private static string? NormalizeCode(string? value)
    {
        return value?.Replace("-", string.Empty, StringComparison.Ordinal);
    }

    private static bool MatchesReference(string? actual, string? search)
    {
        return search is null ||
               string.Equals(NormalizeReference(actual), NormalizeReference(search), StringComparison.Ordinal);
    }

    private static string? NormalizeReference(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
            return null;

        var segments = reference.Trim().TrimEnd('/').Split('/');
        return segments.Length >= 2
            ? $"{segments[^2]}/{segments[^1]}"
            : reference;
    }

    private static bool MatchesOnset(
        IEnumerable<AllergyIntolerance.ReactionComponent> reactions,
        DateSearchCriteria? search)
    {
        if (search is null)
            return true;

        return reactions.Any(reaction =>
            DateSearchMatcher.TryParseDate(reaction.Onset, out var date) &&
            DateSearchMatcher.Matches(search, date, date));
    }
}
