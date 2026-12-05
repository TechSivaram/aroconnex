using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockServiceRequestAdapter : IServiceRequestAdapter
{
    private const string StatusSystem = "http://hl7.org/fhir/request-status";
    private const string IntentSystem = "http://hl7.org/fhir/request-intent";
    private readonly ConcurrentDictionary<string, ServiceRequest> _requests = new();

    public MockServiceRequestAdapter()
    {
        AddSample(
            "servicerequest-001",
            RequestStatus.Active,
            RequestIntent.Order,
            "Patient/patient-001",
            "Encounter/encounter-001",
            "24323-8",
            "Comprehensive metabolic panel",
            "2025-02-01T10:00:00Z",
            "Practitioner/practitioner-001",
            "Specimen/specimen-001");
        AddSample(
            "servicerequest-002",
            RequestStatus.Completed,
            RequestIntent.Order,
            "Patient/patient-001",
            "Encounter/encounter-002",
            "718-7",
            "Hemoglobin",
            "2025-02-02T09:00:00Z",
            "Practitioner/practitioner-001",
            "Specimen/specimen-002");
        AddSample(
            "servicerequest-003",
            RequestStatus.Active,
            RequestIntent.Plan,
            "Patient/patient-001",
            "Encounter/encounter-001",
            "4548-4",
            "Hemoglobin A1c",
            "2025-02-03T08:00:00Z",
            "Organization/organization-001",
            "Specimen/specimen-003");
    }

    public Task<ServiceRequest?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _requests.TryGetValue(id, out var request);
        return Task.FromResult(request);
    }

    public Task<IReadOnlyCollection<ServiceRequest>> SearchAsync(
        ServiceRequestSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _requests.Values
            .Where(request =>
                criteria is null ||
                (MedicationSearchMatcher.MatchesReference(
                     request.Subject?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     request.Encounter?.Reference,
                     criteria.EncounterReference) &&
                 MedicationSearchMatcher.MatchesDate(request.AuthoredOn, criteria.Authored) &&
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
                     request.Code,
                     criteria.CodeSystem,
                     criteria.Code) &&
                 MedicationSearchMatcher.MatchesReference(
                     request.Requester?.Reference,
                     criteria.RequesterReference) &&
                 (criteria.PerformerReference is null ||
                  request.Performer.Any(reference =>
                      MedicationSearchMatcher.MatchesReference(
                          reference.Reference,
                          criteria.PerformerReference))) &&
                 (criteria.SpecimenReference is null ||
                  request.Specimen.Any(reference =>
                      MedicationSearchMatcher.MatchesReference(
                          reference.Reference,
                          criteria.SpecimenReference)))))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<ServiceRequest>>(results);
    }

    public Task<ServiceRequest> CreateAsync(
        ServiceRequest serviceRequest,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        serviceRequest.Id = Guid.NewGuid().ToString();
        _requests[serviceRequest.Id] = serviceRequest;
        return Task.FromResult(serviceRequest);
    }

    public Task<ServiceRequest?> UpdateAsync(
        string id,
        ServiceRequest serviceRequest,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_requests.ContainsKey(id))
            return Task.FromResult<ServiceRequest?>(null);

        serviceRequest.Id = id;
        _requests[id] = serviceRequest;
        return Task.FromResult<ServiceRequest?>(serviceRequest);
    }

    private void AddSample(
        string id,
        RequestStatus status,
        RequestIntent intent,
        string patientReference,
        string encounterReference,
        string code,
        string display,
        string authoredOn,
        string requesterReference,
        string specimenReference)
    {
        _requests.TryAdd(id, new ServiceRequest
        {
            Id = id,
            Status = status,
            Intent = intent,
            Category = [CodedConcept("http://snomed.info/sct", "108252007", "Laboratory procedure")],
            Code = CodedConcept("http://loinc.org", code, display),
            Subject = new ResourceReference(patientReference),
            Encounter = new ResourceReference(encounterReference),
            AuthoredOn = authoredOn,
            Requester = new ResourceReference(requesterReference),
            Performer = [new ResourceReference("Organization/organization-001")],
            Specimen = [new ResourceReference(specimenReference)],
            Note =
            [
                new Annotation
                {
                    Text = $"Fictional service request for {display}."
                }
            ]
        });
    }

    private static CodeableConcept CodedConcept(string system, string code, string display) =>
        new()
        {
            Coding = [new Coding(system, code, display)],
            Text = display
        };
}
