using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockConditionAdapter : IConditionAdapter
{
    private const string ClinicalStatusSystem =
        "http://terminology.hl7.org/CodeSystem/condition-clinical";
    private const string VerificationStatusSystem =
        "http://terminology.hl7.org/CodeSystem/condition-ver-status";
    private const string CategorySystem =
        "http://terminology.hl7.org/CodeSystem/condition-category";
    private readonly ConcurrentDictionary<string, Condition> _conditions = new();

    public MockConditionAdapter()
    {
        AddSample(
            "condition-001",
            "COND-1001",
            "Patient/patient-001",
            "Encounter/encounter-001",
            "active",
            "confirmed",
            "problem-list-item",
            "44054006",
            "Type 2 diabetes mellitus",
            "2024-08-15",
            "2024-08-15");
        AddSample(
            "condition-002",
            "COND-1002",
            "Patient/patient-001",
            "Encounter/encounter-002",
            "active",
            "confirmed",
            "encounter-diagnosis",
            "73211009",
            "Diabetes mellitus",
            "2025-02-02",
            "2025-02-02");
        AddSample(
            "condition-003",
            "COND-1003",
            "Patient/patient-001",
            "Encounter/encounter-001",
            "resolved",
            "confirmed",
            "problem-list-item",
            "38341003",
            "Hypertension",
            "2023-04-10",
            "2023-04-11");
    }

    public Task<Condition?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _conditions.TryGetValue(id, out var condition);
        return Task.FromResult(condition);
    }

    public Task<IReadOnlyCollection<Condition>> SearchAsync(
        ConditionSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _conditions.Values
            .Where(condition =>
                criteria is null ||
                (MatchesReference(condition.Subject?.Reference, criteria.PatientReference) &&
                 MatchesReference(condition.Encounter?.Reference, criteria.EncounterReference) &&
                 MatchesToken(
                     condition.ClinicalStatus,
                     criteria.ClinicalStatusSystem,
                     criteria.ClinicalStatusCode) &&
                 MatchesToken(
                     condition.VerificationStatus,
                     criteria.VerificationStatusSystem,
                     criteria.VerificationStatusCode) &&
                 MatchesAnyToken(
                     condition.Category,
                     criteria.CategorySystem,
                     criteria.CategoryCode) &&
                 MatchesToken(condition.Code, criteria.CodeSystem, criteria.Code) &&
                 MatchesOnsetDate(condition.Onset, criteria.OnsetDate) &&
                 MatchesRecordedDate(condition.RecordedDate, criteria.RecordedDate)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Condition>>(results);
    }

    public Task<Condition> CreateAsync(
        Condition condition,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        condition.Id = Guid.NewGuid().ToString();
        _conditions[condition.Id] = condition;
        return Task.FromResult(condition);
    }

    public Task<Condition?> UpdateAsync(
        string id,
        Condition condition,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_conditions.ContainsKey(id))
            return Task.FromResult<Condition?>(null);

        condition.Id = id;
        _conditions[id] = condition;
        return Task.FromResult<Condition?>(condition);
    }

    private void AddSample(
        string id,
        string identifierValue,
        string patientReference,
        string encounterReference,
        string clinicalStatus,
        string verificationStatus,
        string category,
        string code,
        string display,
        string onset,
        string recordedDate)
    {
        var condition = new Condition
        {
            Id = id,
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/condition-id",
                    Value = identifierValue
                }
            ],
            ClinicalStatus = CodedConcept(ClinicalStatusSystem, clinicalStatus),
            VerificationStatus = CodedConcept(VerificationStatusSystem, verificationStatus),
            Category = [CodedConcept(CategorySystem, category)],
            Code = CodedConcept("http://snomed.info/sct", code, display),
            Subject = new ResourceReference(patientReference),
            Encounter = new ResourceReference(encounterReference),
            Recorder = new ResourceReference("Practitioner/practitioner-001"),
            Asserter = new ResourceReference("Practitioner/practitioner-001"),
            Onset = new FhirDateTime(onset),
            RecordedDate = recordedDate,
            Note =
            [
                new Annotation
                {
                    Text = $"Fictional clinical record for {display}."
                }
            ]
        };

        _conditions.TryAdd(id, condition);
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

    private static bool MatchesAnyToken(
        IEnumerable<CodeableConcept> concepts,
        string? system,
        string? code)
    {
        return system is null && code is null ||
               concepts.Any(concept => MatchesToken(concept, system, code));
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

        var value = reference.Trim().TrimEnd('/');
        var segments = value.Split('/');
        return segments.Length >= 2
            ? $"{segments[^2]}/{segments[^1]}"
            : value;
    }

    private static bool MatchesOnsetDate(
        DataType? onset,
        DateSearchCriteria? search)
    {
        if (search is null)
            return true;

        return onset switch
        {
            FhirDateTime dateTime when DateSearchMatcher.TryParseDate(dateTime.Value, out var date) =>
                DateSearchMatcher.Matches(search, date, date),
            Period period => DateSearchMatcher.Matches(
                search,
                ParseDate(period.Start),
                ParseDate(period.End)),
            _ => false
        };
    }

    private static bool MatchesRecordedDate(
        string? recordedDate,
        DateSearchCriteria? search)
    {
        if (search is null)
            return true;

        var date = ParseDate(recordedDate);
        return DateSearchMatcher.Matches(search, date, date);
    }

    private static DateTimeOffset? ParseDate(string? value)
    {
        return DateSearchMatcher.TryParseDate(value, out var date) ? date : null;
    }
}
