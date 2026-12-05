using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockEncounterAdapter : IEncounterAdapter
{
    private readonly ConcurrentDictionary<string, Encounter> _encounters = new();

    public MockEncounterAdapter()
    {
        var completedEncounter = new Encounter
        {
            Id = "encounter-001",
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/encounter-id",
                    Value = "ENC-1001"
                }
            ],
            Status = Encounter.EncounterStatus.Finished,
            Class = new Coding
            {
                System = "http://terminology.hl7.org/CodeSystem/v3-ActCode",
                Code = "AMB",
                Display = "ambulatory"
            },
            Type =
            [
                new CodeableConcept
                {
                    Coding =
                    [
                        new Coding
                        {
                            System = "http://snomed.info/sct",
                            Code = "185349003",
                            Display = "Encounter for check up"
                        }
                    ],
                    Text = "Outpatient check-up"
                }
            ],
            Subject = new ResourceReference("Patient/patient-001"),
            Period = new Period
            {
                Start = "2025-02-01T10:00:00Z",
                End = "2025-02-01T10:30:00Z"
            }
        };

        var inProgressEncounter = new Encounter
        {
            Id = "encounter-002",
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/encounter-id",
                    Value = "ENC-1002"
                }
            ],
            Status = Encounter.EncounterStatus.InProgress,
            Class = new Coding
            {
                System = "http://terminology.hl7.org/CodeSystem/v3-ActCode",
                Code = "EMER",
                Display = "emergency"
            },
            Type =
            [
                new CodeableConcept
                {
                    Text = "Emergency assessment"
                }
            ],
            Subject = new ResourceReference("Patient/patient-001"),
            Period = new Period
            {
                Start = "2025-02-02T09:00:00Z"
            }
        };

        _encounters.TryAdd(completedEncounter.Id, completedEncounter);
        _encounters.TryAdd(inProgressEncounter.Id, inProgressEncounter);
    }

    public Task<Encounter?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _encounters.TryGetValue(id, out var encounter);
        return Task.FromResult(encounter);
    }

    public Task<IReadOnlyCollection<Encounter>> SearchAsync(
        EncounterSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _encounters.Values
            .Where(encounter =>
                criteria is null ||
                (MatchesIdentifier(encounter, criteria) &&
                 MatchesPatient(encounter, criteria.PatientReference) &&
                 MatchesStatus(encounter, criteria.StatusSystem, criteria.StatusCode) &&
                 DateSearchMatcher.Matches(
                     criteria.Date,
                     encounter.Period is null
                         ? null
                         : DateSearchMatcher.ParsePeriod(encounter.Period))))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Encounter>>(results);
    }

    public Task<Encounter> CreateAsync(
        Encounter encounter,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        encounter.Id = Guid.NewGuid().ToString();
        _encounters[encounter.Id] = encounter;
        return Task.FromResult(encounter);
    }

    public Task<Encounter?> UpdateAsync(
        string id,
        Encounter encounter,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_encounters.ContainsKey(id))
            return Task.FromResult<Encounter?>(null);

        encounter.Id = id;
        _encounters[id] = encounter;
        return Task.FromResult<Encounter?>(encounter);
    }

    private static bool MatchesIdentifier(
        Encounter encounter,
        EncounterSearchCriteria criteria)
    {
        if (criteria.IdentifierSystem is null && criteria.IdentifierValue is null)
            return true;

        return encounter.Identifier.Any(identifier =>
            (criteria.IdentifierSystem is null ||
             string.Equals(identifier.System, criteria.IdentifierSystem, StringComparison.Ordinal)) &&
            (criteria.IdentifierValue is null ||
             string.Equals(identifier.Value, criteria.IdentifierValue, StringComparison.Ordinal)));
    }

    private static bool MatchesPatient(Encounter encounter, string? patientReference)
    {
        if (patientReference is null)
            return true;

        var encounterReference = NormalizePatientReference(encounter.Subject?.Reference);
        var searchReference = NormalizePatientReference(patientReference);

        return encounterReference is not null &&
               string.Equals(encounterReference, searchReference, StringComparison.Ordinal);
    }

    private static bool MatchesStatus(
        Encounter encounter,
        string? searchSystem,
        string? searchCode)
    {
        return MedicationSearchMatcher.MatchesStatus(
            encounter.Status,
            "http://hl7.org/fhir/encounter-status",
            searchSystem,
            searchCode);
    }

    private static string? NormalizePatientReference(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
            return null;

        var value = reference.Trim().TrimEnd('/');
        const string patientPath = "/Patient/";
        var patientPathIndex = value.LastIndexOf(
            patientPath, StringComparison.OrdinalIgnoreCase);

        if (patientPathIndex >= 0)
            return "Patient/" + value[(patientPathIndex + patientPath.Length)..];

        if (value.StartsWith("Patient/", StringComparison.OrdinalIgnoreCase))
            return "Patient/" + value["Patient/".Length..];

        return value.Contains('/') ? value : "Patient/" + value;
    }

}
