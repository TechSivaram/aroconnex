using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockProcedureAdapter : IProcedureAdapter
{
    private const string StatusSystem = "http://hl7.org/fhir/event-status";
    private const string Snomed = "http://snomed.info/sct";
    private readonly ConcurrentDictionary<string, Procedure> _procedures = new();

    public MockProcedureAdapter()
    {
        AddSample(
            "procedure-001",
            EventStatus.Completed,
            "Patient/patient-001",
            "Encounter/encounter-001",
            "80146002",
            "Appendectomy",
            "2025-02-01T10:20:00Z",
            "Practitioner/practitioner-001");
        AddSample(
            "procedure-002",
            EventStatus.InProgress,
            "Patient/patient-001",
            "Encounter/encounter-002",
            "73761001",
            "Colonoscopy",
            "2025-02-02T09:10:00Z",
            "Practitioner/practitioner-001");
        AddSample(
            "procedure-003",
            EventStatus.Completed,
            "Patient/patient-001",
            "Encounter/encounter-001",
            "174041007",
            "Laparoscopic cholecystectomy",
            "2025-02-03T08:30:00Z",
            "Organization/organization-001");
    }

    public Task<Procedure?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _procedures.TryGetValue(id, out var procedure);
        return Task.FromResult(procedure);
    }

    public Task<IReadOnlyCollection<Procedure>> SearchAsync(
        ProcedureSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _procedures.Values
            .Where(procedure =>
                criteria is null ||
                (MedicationSearchMatcher.MatchesReference(
                     procedure.Subject?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     procedure.Encounter?.Reference,
                     criteria.EncounterReference) &&
                 MedicationSearchMatcher.MatchesDate(procedure.Performed, criteria.Date) &&
                 MedicationSearchMatcher.MatchesStatus(
                     procedure.Status?.ToString(),
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 MedicationSearchMatcher.MatchesCode(
                     procedure.Code,
                     criteria.CodeSystem,
                     criteria.Code) &&
                 MedicationSearchMatcher.MatchesToken(
                     procedure.Category,
                     criteria.CategorySystem,
                     criteria.CategoryCode) &&
                 (criteria.PerformerReference is null ||
                  procedure.Performer.Any(performer =>
                      MedicationSearchMatcher.MatchesReference(
                          performer.Actor?.Reference,
                          criteria.PerformerReference)))))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Procedure>>(results);
    }

    public Task<Procedure> CreateAsync(Procedure procedure, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        procedure.Id = Guid.NewGuid().ToString();
        _procedures[procedure.Id] = procedure;
        return Task.FromResult(procedure);
    }

    public Task<Procedure?> UpdateAsync(
        string id,
        Procedure procedure,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_procedures.ContainsKey(id))
            return Task.FromResult<Procedure?>(null);

        procedure.Id = id;
        _procedures[id] = procedure;
        return Task.FromResult<Procedure?>(procedure);
    }

    private void AddSample(
        string id,
        EventStatus status,
        string patientReference,
        string encounterReference,
        string code,
        string display,
        string performed,
        string performerReference)
    {
        _procedures.TryAdd(id, new Procedure
        {
            Id = id,
            Status = status,
            Category = CodedConcept(Snomed, "387713003", "Surgical procedure"),
            Code = CodedConcept(Snomed, code, display),
            Subject = new ResourceReference(patientReference),
            Encounter = new ResourceReference(encounterReference),
            Performed = new FhirDateTime(performed),
            Performer =
            [
                new Procedure.PerformerComponent
                {
                    Actor = new ResourceReference(performerReference)
                }
            ],
            Location = new ResourceReference("Location/location-001")
        });
    }

    private static CodeableConcept CodedConcept(string system, string code, string display) =>
        new()
        {
            Coding = [new Coding(system, code, display)],
            Text = display
        };
}
