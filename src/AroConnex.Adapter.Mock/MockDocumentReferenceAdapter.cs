using System.Collections.Concurrent;
using System.Text;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockDocumentReferenceAdapter : IDocumentReferenceAdapter
{
    private const string StatusSystem = "http://hl7.org/fhir/document-reference-status";
    private readonly ConcurrentDictionary<string, DocumentReference> _documents = new();

    public MockDocumentReferenceAdapter()
    {
        AddSample(
            "documentreference-001",
            DocumentReferenceStatus.Superseded,
            "DOC-001",
            "34133-9",
            "Summary of episode note",
            "34133-9",
            "Clinical note",
            "Patient/patient-001",
            "Encounter/encounter-001",
            "Practitioner/practitioner-001",
            "Organization/organization-001",
            "2025-01-15T10:30:00Z",
            "2025-01-01",
            "2025-01-31",
            "394802001",
            "General medicine",
            "22232009",
            "Hospital",
            "N",
            "text/plain",
            Encoding.UTF8.GetBytes("Fictional consultation note."));
        AddSample(
            "documentreference-002",
            DocumentReferenceStatus.Current,
            "DOC-002",
            "18842-5",
            "Discharge summary",
            "18842-5",
            "Discharge summary",
            "Patient/patient-001",
            "Encounter/encounter-002",
            "Organization/organization-001",
            "Organization/organization-002",
            "2025-02-20T14:00:00Z",
            "2025-02-18",
            "2025-02-20",
            "394802001",
            "General medicine",
            "22232009",
            "Hospital",
            "R",
            "application/pdf",
            null,
            "DocumentReference/documentreference-001");
        AddSample(
            "documentreference-003",
            DocumentReferenceStatus.EnteredInError,
            "DOC-003",
            "11506-3",
            "Progress note",
            "11506-3",
            "Progress note",
            "Patient/patient-001",
            "Encounter/encounter-001",
            "Practitioner/practitioner-002",
            "Organization/organization-001",
            "2025-03-05T09:00:00Z",
            "2025-03-01",
            "2025-03-10",
            "394802001",
            "General medicine",
            "22232009",
            "Hospital",
            "N",
            "text/html",
            Encoding.UTF8.GetBytes("<p>Fictional follow-up progress note.</p>"));
    }

    public Task<DocumentReference?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _documents.TryGetValue(id, out var document);
        return Task.FromResult(document);
    }

    public Task<IReadOnlyCollection<DocumentReference>> SearchAsync(
        DocumentReferenceSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _documents.Values
            .Where(document =>
                criteria is null ||
                (MatchesIdentifier(document, criteria.IdentifierSystem, criteria.IdentifierValue) &&
                 MedicationSearchMatcher.MatchesReference(
                     document.Subject?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     document.Subject?.Reference,
                     criteria.SubjectReference) &&
                 (criteria.EncounterReference is null ||
                  document.Context?.Encounter.Any(encounter =>
                      MedicationSearchMatcher.MatchesReference(
                          encounter.Reference,
                          criteria.EncounterReference)) == true) &&
                 MedicationSearchMatcher.MatchesToken(
                     document.Type,
                     criteria.TypeSystem,
                     criteria.TypeCode) &&
                 MedicationSearchMatcher.MatchesTokens(
                     document.Category,
                     criteria.CategorySystem,
                     criteria.CategoryCode) &&
                 MedicationSearchMatcher.MatchesStatus(
                     document.Status?.ToString(),
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 MedicationSearchMatcher.MatchesDate(
                     document.Date?.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
                     criteria.Date) &&
                 (criteria.AuthorReference is null ||
                  document.Author.Any(author =>
                      MedicationSearchMatcher.MatchesReference(
                          author.Reference,
                          criteria.AuthorReference))) &&
                 MedicationSearchMatcher.MatchesReference(
                     document.Custodian?.Reference,
                     criteria.CustodianReference) &&
                 MedicationSearchMatcher.MatchesToken(
                     document.Context?.PracticeSetting,
                     criteria.SettingSystem,
                     criteria.SettingCode) &&
                 MedicationSearchMatcher.MatchesDate(document.Context?.Period, criteria.Period) &&
                 MedicationSearchMatcher.MatchesToken(
                     document.Context?.FacilityType,
                     criteria.FacilitySystem,
                     criteria.FacilityCode) &&
                 (criteria.RelatesToReference is null ||
                  document.RelatesTo.Any(related =>
                      MedicationSearchMatcher.MatchesReference(
                          related.Target?.Reference,
                          criteria.RelatesToReference))) &&
                 MedicationSearchMatcher.MatchesTokens(
                     document.SecurityLabel,
                     criteria.SecurityLabelSystem,
                     criteria.SecurityLabelCode)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<DocumentReference>>(results);
    }

    public Task<DocumentReference> CreateAsync(
        DocumentReference documentReference,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        documentReference.Id = Guid.NewGuid().ToString();
        _documents[documentReference.Id] = documentReference;
        return Task.FromResult(documentReference);
    }

    public Task<DocumentReference?> UpdateAsync(
        string id,
        DocumentReference documentReference,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_documents.ContainsKey(id))
            return Task.FromResult<DocumentReference?>(null);

        documentReference.Id = id;
        _documents[id] = documentReference;
        return Task.FromResult<DocumentReference?>(documentReference);
    }

    private static bool MatchesIdentifier(
        DocumentReference document,
        string? system,
        string? value)
    {
        if (system is null && value is null)
            return true;

        return (document.MasterIdentifier is not null &&
                MatchesIdentifier(document.MasterIdentifier, system, value)) ||
               document.Identifier.Any(identifier => MatchesIdentifier(identifier, system, value));
    }

    private static bool MatchesIdentifier(Identifier identifier, string? system, string? value) =>
        (system is null || string.Equals(identifier.System, system, StringComparison.Ordinal)) &&
        (value is null || string.Equals(identifier.Value, value, StringComparison.Ordinal));

    private void AddSample(
        string id,
        DocumentReferenceStatus status,
        string identifierValue,
        string typeCode,
        string typeDisplay,
        string categoryCode,
        string categoryDisplay,
        string subjectReference,
        string encounterReference,
        string authorReference,
        string custodianReference,
        string date,
        string periodStart,
        string periodEnd,
        string settingCode,
        string settingDisplay,
        string facilityCode,
        string facilityDisplay,
        string confidentialityCode,
        string contentType,
        byte[]? contentData,
        string? relatesToReference = null)
    {
        _documents.TryAdd(id, new DocumentReference
        {
            Id = id,
            Status = status,
            MasterIdentifier = new Identifier("https://aroconnex.tech/document-id", identifierValue),
            Identifier = [new Identifier("https://aroconnex.tech/document-id", identifierValue)],
            Type = CodedConcept("http://loinc.org", typeCode, typeDisplay),
            Category = [CodedConcept(
                "http://hl7.org/fhir/us/core/CodeSystem/us-core-documentreference-category",
                categoryCode,
                categoryDisplay)],
            Subject = new ResourceReference(subjectReference),
            Date = DateTimeOffset.Parse(date, System.Globalization.CultureInfo.InvariantCulture),
            Author = [new ResourceReference(authorReference)],
            Custodian = new ResourceReference(custodianReference),
            SecurityLabel =
            [
                CodedConcept(
                    "http://terminology.hl7.org/CodeSystem/v3-Confidentiality",
                    confidentialityCode,
                    confidentialityCode == "R" ? "Restricted" : "Normal")
            ],
            RelatesTo = relatesToReference is null
                ? []
                :
                [
                    new DocumentReference.RelatesToComponent
                    {
                        Code = DocumentRelationshipType.Replaces,
                        Target = new ResourceReference(relatesToReference)
                    }
                ],
            Content =
            [
                new DocumentReference.ContentComponent
                {
                    Attachment = new Attachment
                    {
                        ContentType = contentType,
                        Title = $"{typeDisplay} document",
                        Data = contentData,
                        Url = contentData is null
                            ? $"https://aroconnex.tech/mock-documents/{id}.pdf"
                            : null
                    }
                }
            ],
            Context = new DocumentReference.ContextComponent
            {
                Encounter = [new ResourceReference(encounterReference)],
                Period = new Period { Start = periodStart, End = periodEnd },
                PracticeSetting = CodedConcept(
                    "http://snomed.info/sct",
                    settingCode,
                    settingDisplay),
                FacilityType = CodedConcept(
                    "http://snomed.info/sct",
                    facilityCode,
                    facilityDisplay)
            }
        });
    }

    private static CodeableConcept CodedConcept(string system, string code, string display) =>
        new()
        {
            Coding = [new Coding(system, code, display)],
            Text = display
        };
}
