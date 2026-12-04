using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockObservationAdapter : IObservationAdapter
{
    private const string CategorySystem =
        "http://terminology.hl7.org/CodeSystem/observation-category";
    private readonly ConcurrentDictionary<string, Observation> _observations = new();

    public MockObservationAdapter()
    {
        AddSample(
            "observation-001",
            "OBS-1001",
            "Patient/patient-001",
            "Encounter/encounter-001",
            "vital-signs",
            "8867-4",
            "Heart rate",
            ObservationStatus.Final,
            "2025-02-01T10:15:00Z",
            72,
            "beats/minute");
        AddSample(
            "observation-002",
            "OBS-1002",
            "Patient/patient-001",
            "Encounter/encounter-001",
            "vital-signs",
            "8480-6",
            "Systolic blood pressure",
            ObservationStatus.Final,
            "2025-02-01T10:16:00Z",
            118,
            "mm[Hg]");
        AddSample(
            "observation-003",
            "OBS-1003",
            "Patient/patient-001",
            "Encounter/encounter-002",
            "laboratory",
            "2345-7",
            "Glucose",
            ObservationStatus.Preliminary,
            "2025-02-02T09:30:00Z",
            96,
            "mg/dL");
    }

    public Task<Observation?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _observations.TryGetValue(id, out var observation);
        return Task.FromResult(observation);
    }

    public Task<IReadOnlyCollection<Observation>> SearchAsync(
        ObservationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _observations.Values
            .Where(observation =>
                criteria is null ||
                (MatchesReference(observation.Subject?.Reference, criteria.PatientReference) &&
                 MatchesReference(observation.Encounter?.Reference, criteria.EncounterReference) &&
                 MatchesTokens(
                     observation.Category,
                     criteria.CategorySystem,
                     criteria.CategoryCode) &&
                 MatchesToken(observation.Code, criteria.CodeSystem, criteria.Code) &&
                 MatchesStatus(observation.Status, criteria.StatusSystem, criteria.Status) &&
                 MatchesEffectiveDate(observation.Effective, criteria.Date) &&
                 MatchesReference(observation.Subject?.Reference, criteria.SubjectReference)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Observation>>(results);
    }

    public Task<Observation> CreateAsync(
        Observation observation,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        observation.Id = Guid.NewGuid().ToString();
        _observations[observation.Id] = observation;
        return Task.FromResult(observation);
    }

    public Task<Observation?> UpdateAsync(
        string id,
        Observation observation,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_observations.ContainsKey(id))
            return Task.FromResult<Observation?>(null);

        observation.Id = id;
        _observations[id] = observation;
        return Task.FromResult<Observation?>(observation);
    }

    private void AddSample(
        string id,
        string identifierValue,
        string subjectReference,
        string encounterReference,
        string category,
        string code,
        string display,
        ObservationStatus status,
        string effective,
        decimal value,
        string unit)
    {
        var observation = new Observation
        {
            Id = id,
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/observation-id",
                    Value = identifierValue
                }
            ],
            Status = status,
            Category = [new CodeableConcept(CategorySystem, category)],
            Code = new CodeableConcept("http://loinc.org", code, display),
            Subject = new ResourceReference(subjectReference),
            Encounter = new ResourceReference(encounterReference),
            Performer = [new ResourceReference("Practitioner/practitioner-001")],
            Effective = new FhirDateTime(effective),
            Value = new Quantity(value, unit)
            {
                System = "http://unitsofmeasure.org"
            }
        };

        _observations.TryAdd(id, observation);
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

    private static bool MatchesTokens(
        IEnumerable<CodeableConcept> concepts,
        string? system,
        string? code)
    {
        return system is null && code is null ||
               concepts.Any(concept => MatchesToken(concept, system, code));
    }

    private static bool MatchesStatus(ObservationStatus? status, string? system, string? search)
    {
        if (system is not null &&
            !string.Equals(
                system,
                "http://hl7.org/fhir/observation-status",
                StringComparison.Ordinal))
        {
            return false;
        }

        return search is null ||
               string.Equals(
                   NormalizeCode(status?.ToString() ?? string.Empty),
                   NormalizeCode(search),
                   StringComparison.OrdinalIgnoreCase);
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

    private static string NormalizeCode(string value)
    {
        return value.Replace("-", string.Empty, StringComparison.Ordinal);
    }

    private static bool MatchesEffectiveDate(
        DataType? effective,
        DateSearchCriteria? search)
    {
        if (search is null)
            return true;

        return effective switch
        {
            FhirDateTime dateTime when DateSearchMatcher.TryParseDate(dateTime.Value, out var date) =>
                DateSearchMatcher.Matches(search, date, date),
            Instant instant when DateSearchMatcher.TryParseDate(
                instant.Value?.ToString(),
                out var instantDate) =>
                DateSearchMatcher.Matches(search, instantDate, instantDate),
            Period period => DateSearchMatcher.Matches(
                search,
                ParseDate(period.Start),
                ParseDate(period.End)),
            Timing timing => timing.Event.Any(eventDate =>
                DateSearchMatcher.TryParseDate(eventDate, out var date) &&
                DateSearchMatcher.Matches(search, date, date)),
            _ => false
        };
    }

    private static DateTimeOffset? ParseDate(string? value)
    {
        return DateSearchMatcher.TryParseDate(value, out var date) ? date : null;
    }
}
