using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockMedicationRequestAdapter : IMedicationRequestAdapter
{
    private const string StatusSystem = "http://hl7.org/fhir/CodeSystem/medicationrequest-status";
    private const string IntentSystem = "http://hl7.org/fhir/CodeSystem/medicationrequest-intent";
    private const string CategorySystem =
        "http://terminology.hl7.org/CodeSystem/medicationrequest-category";
    private const string RxNorm = "http://www.nlm.nih.gov/research/umls/rxnorm";
    private readonly ConcurrentDictionary<string, MedicationRequest> _medicationRequests = new();

    public MockMedicationRequestAdapter()
    {
        AddSample(
            "medicationrequest-001",
            "MRX-1001",
            MedicationRequest.MedicationrequestStatus.Active,
            MedicationRequest.MedicationRequestIntent.Order,
            "Patient/patient-001",
            "Encounter/encounter-001",
            new ResourceReference("Medication/medication-001"),
            "Practitioner/practitioner-001",
            "outpatient",
            "2025-02-01T10:00:00Z");
        AddSample(
            "medicationrequest-002",
            "MRX-1002",
            MedicationRequest.MedicationrequestStatus.Completed,
            MedicationRequest.MedicationRequestIntent.Order,
            "Patient/patient-001",
            "Encounter/encounter-002",
            new ResourceReference("Medication/medication-002"),
            "Practitioner/practitioner-001",
            "inpatient",
            "2025-02-02T09:00:00Z");
        AddSample(
            "medicationrequest-003",
            "MRX-1003",
            MedicationRequest.MedicationrequestStatus.Active,
            MedicationRequest.MedicationRequestIntent.Plan,
            "Patient/patient-001",
            "Encounter/encounter-002",
            CodedConcept(RxNorm, "197361", "Amoxicillin compounded oral suspension"),
            "Organization/organization-001",
            "outpatient",
            "2025-02-03T08:30:00Z");
    }

    public Task<MedicationRequest?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _medicationRequests.TryGetValue(id, out var medicationRequest);
        return Task.FromResult(medicationRequest);
    }

    public Task<IReadOnlyCollection<MedicationRequest>> SearchAsync(
        MedicationRequestSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _medicationRequests.Values
            .Where(request =>
                criteria is null ||
                (MedicationSearchMatcher.MatchesReference(
                     request.Subject?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     request.Encounter?.Reference,
                     criteria.EncounterReference) &&
                 MedicationSearchMatcher.MatchesDate(request.AuthoredOn, criteria.AuthoredOn) &&
                 MedicationSearchMatcher.MatchesStatus(
                     request.Status?.ToString(),
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 MedicationSearchMatcher.MatchesStatus(
                     request.Intent?.ToString(),
                     IntentSystem,
                     criteria.IntentSystem,
                     criteria.IntentCode) &&
                 MedicationSearchMatcher.MatchesTokens(
                     request.Category,
                     criteria.CategorySystem,
                     criteria.CategoryCode) &&
                 MedicationSearchMatcher.MatchesCode(
                     request.Medication,
                     criteria.CodeSystem,
                     criteria.Code) &&
                 MedicationSearchMatcher.MatchesReference(
                     request.Medication,
                     criteria.MedicationReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     request.Requester?.Reference,
                     criteria.RequesterReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     request.Subject?.Reference,
                     criteria.SubjectReference)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<MedicationRequest>>(results);
    }

    public Task<MedicationRequest> CreateAsync(
        MedicationRequest medicationRequest,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        medicationRequest.Id = Guid.NewGuid().ToString();
        _medicationRequests[medicationRequest.Id] = medicationRequest;
        return Task.FromResult(medicationRequest);
    }

    public Task<MedicationRequest?> UpdateAsync(
        string id,
        MedicationRequest medicationRequest,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_medicationRequests.ContainsKey(id))
            return Task.FromResult<MedicationRequest?>(null);

        medicationRequest.Id = id;
        _medicationRequests[id] = medicationRequest;
        return Task.FromResult<MedicationRequest?>(medicationRequest);
    }

    private void AddSample(
        string id,
        string identifierValue,
        MedicationRequest.MedicationrequestStatus status,
        MedicationRequest.MedicationRequestIntent intent,
        string subjectReference,
        string encounterReference,
        DataType medication,
        string requesterReference,
        string category,
        string authoredOn)
    {
        var request = new MedicationRequest
        {
            Id = id,
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/medication-request-id",
                    Value = identifierValue
                }
            ],
            Status = status,
            Intent = intent,
            Category = [CodedConcept(CategorySystem, category, category)],
            Subject = new ResourceReference(subjectReference),
            Encounter = new ResourceReference(encounterReference),
            Medication = medication,
            AuthoredOn = authoredOn,
            Requester = new ResourceReference(requesterReference),
            DosageInstruction =
            [
                new Dosage
                {
                    Text = "Take as directed by the prescribing clinician."
                }
            ]
        };

        _medicationRequests.TryAdd(id, request);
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
