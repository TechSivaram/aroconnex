using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockMedicationAdministrationAdapter : IMedicationAdministrationAdapter
{
    private const string StatusSystem =
        "http://terminology.hl7.org/CodeSystem/medication-admin-status";
    private const string RxNorm = "http://www.nlm.nih.gov/research/umls/rxnorm";
    private readonly ConcurrentDictionary<string, MedicationAdministration> _administrations = new();

    public MockMedicationAdministrationAdapter()
    {
        AddSample(
            "medicationadministration-001",
            "MAD-1001",
            MedicationAdministration.MedicationAdministrationStatusCodes.Completed,
            "Patient/patient-001",
            "Encounter/encounter-001",
            new ResourceReference("Medication/medication-001"),
            "MedicationRequest/medicationrequest-001",
            "Practitioner/practitioner-001",
            new FhirDateTime("2025-02-01T10:15:00Z"));
        AddSample(
            "medicationadministration-002",
            "MAD-1002",
            MedicationAdministration.MedicationAdministrationStatusCodes.Completed,
            "Patient/patient-001",
            "Encounter/encounter-002",
            new ResourceReference("Medication/medication-002"),
            "MedicationRequest/medicationrequest-002",
            "Practitioner/practitioner-001",
            new Period { Start = "2025-02-02T09:00:00Z", End = "2025-02-02T09:05:00Z" });
        AddSample(
            "medicationadministration-003",
            "MAD-1003",
            MedicationAdministration.MedicationAdministrationStatusCodes.NotDone,
            "Patient/patient-001",
            "Encounter/encounter-002",
            CodedConcept(RxNorm, "197361", "Amoxicillin compounded oral suspension"),
            "MedicationRequest/medicationrequest-003",
            "Organization/organization-001",
            new FhirDateTime("2025-02-03T08:30:00Z"));
    }

    public Task<MedicationAdministration?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _administrations.TryGetValue(id, out var administration);
        return Task.FromResult(administration);
    }

    public Task<IReadOnlyCollection<MedicationAdministration>> SearchAsync(
        MedicationAdministrationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _administrations.Values
            .Where(administration =>
                criteria is null ||
                (MedicationSearchMatcher.MatchesReference(
                     administration.Subject?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     administration.Context?.Reference,
                     criteria.ContextReference) &&
                 MedicationSearchMatcher.MatchesDate(
                     administration.Effective,
                     criteria.EffectiveTime) &&
                 MedicationSearchMatcher.MatchesReference(
                     administration.Medication,
                     criteria.MedicationReference) &&
                 MedicationSearchMatcher.MatchesStatus(
                     administration.Status?.ToString(),
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 MedicationSearchMatcher.MatchesReference(
                     administration.Subject?.Reference,
                     criteria.SubjectReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     administration.Request?.Reference,
                     criteria.RequestReference) &&
                 (criteria.PerformerReference is null ||
                  administration.Performer.Any(performer =>
                      MedicationSearchMatcher.MatchesReference(
                          performer.Actor?.Reference,
                          criteria.PerformerReference))) &&
                 MedicationSearchMatcher.MatchesCode(
                     administration.Medication,
                     criteria.CodeSystem,
                     criteria.Code)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<MedicationAdministration>>(results);
    }

    public Task<MedicationAdministration> CreateAsync(
        MedicationAdministration medicationAdministration,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        medicationAdministration.Id = Guid.NewGuid().ToString();
        _administrations[medicationAdministration.Id] = medicationAdministration;
        return Task.FromResult(medicationAdministration);
    }

    public Task<MedicationAdministration?> UpdateAsync(
        string id,
        MedicationAdministration medicationAdministration,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_administrations.ContainsKey(id))
            return Task.FromResult<MedicationAdministration?>(null);

        medicationAdministration.Id = id;
        _administrations[id] = medicationAdministration;
        return Task.FromResult<MedicationAdministration?>(medicationAdministration);
    }

    private void AddSample(
        string id,
        string identifierValue,
        MedicationAdministration.MedicationAdministrationStatusCodes status,
        string subjectReference,
        string contextReference,
        DataType medication,
        string requestReference,
        string performerReference,
        DataType effective)
    {
        var administration = new MedicationAdministration
        {
            Id = id,
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/medication-administration-id",
                    Value = identifierValue
                }
            ],
            Status = status,
            Medication = medication,
            Subject = new ResourceReference(subjectReference),
            Context = new ResourceReference(contextReference),
            Effective = effective,
            Performer =
            [
                new MedicationAdministration.PerformerComponent
                {
                    Actor = new ResourceReference(performerReference)
                }
            ],
            Request = new ResourceReference(requestReference),
            Dosage = new MedicationAdministration.DosageComponent
            {
                Text = "Administered according to the active medication order.",
                Dose = new Quantity(500, "mg")
            }
        };

        _administrations.TryAdd(id, administration);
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
