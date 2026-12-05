using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockCompositionAdapter : ICompositionAdapter
{
    private const string StatusSystem = "http://hl7.org/fhir/composition-status";
    private const string ConfidentialitySystem =
        "http://terminology.hl7.org/CodeSystem/v3-Confidentiality";
    private readonly ConcurrentDictionary<string, Composition> _compositions = new();

    public MockCompositionAdapter()
    {
        AddSample(
            "composition-001",
            CompositionStatus.Final,
            "COMP-001",
            "34133-9",
            "Summary of episode note",
            "Patient/patient-001",
            "Encounter/encounter-001",
            "Practitioner/practitioner-001",
            "Organization/organization-001",
            "2025-01-15T10:30:00Z",
            "N",
            "48765-2",
            "Allergies and adverse reactions",
            "Condition/condition-001");
        AddSample(
            "composition-002",
            CompositionStatus.Preliminary,
            "COMP-002",
            "11506-3",
            "Progress note",
            "Patient/patient-001",
            "Encounter/encounter-002",
            "Practitioner/practitioner-002",
            "Organization/organization-002",
            "2025-02-20T14:00:00Z",
            "R",
            "8716-3",
            "Vital signs",
            "Observation/observation-001");
        AddSample(
            "composition-003",
            CompositionStatus.Amended,
            "COMP-003",
            "18842-5",
            "Discharge summary",
            "Patient/patient-001",
            "Encounter/encounter-001",
            "Organization/organization-001",
            "Organization/organization-001",
            "2025-03-05T09:00:00Z",
            "N",
            "10164-2",
            "History of Present illness",
            "DiagnosticReport/diagnosticreport-001");
    }

    public Task<Composition?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _compositions.TryGetValue(id, out var composition);
        return Task.FromResult(composition);
    }

    public Task<IReadOnlyCollection<Composition>> SearchAsync(
        CompositionSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _compositions.Values
            .Where(composition =>
                criteria is null ||
                (MatchesIdentifier(composition.Identifier, criteria.IdentifierSystem, criteria.IdentifierValue) &&
                 MedicationSearchMatcher.MatchesReference(
                     composition.Subject?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     composition.Subject?.Reference,
                     criteria.SubjectReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     composition.Encounter?.Reference,
                     criteria.EncounterReference) &&
                 MedicationSearchMatcher.MatchesDate(composition.Date, criteria.Date) &&
                 (criteria.AuthorReference is null ||
                  composition.Author.Any(author =>
                      MedicationSearchMatcher.MatchesReference(
                          author.Reference,
                          criteria.AuthorReference))) &&
                 MedicationSearchMatcher.MatchesToken(
                     composition.Type,
                     criteria.TypeSystem,
                     criteria.TypeCode) &&
                 MedicationSearchMatcher.MatchesTokens(
                     composition.Category,
                     criteria.CategorySystem,
                     criteria.CategoryCode) &&
                 MedicationSearchMatcher.MatchesStatus(
                     composition.Status?.ToString(),
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 MatchesTitle(composition.Title, criteria.Title) &&
                 (criteria.AttesterReference is null ||
                  composition.Attester.Any(attester =>
                      MedicationSearchMatcher.MatchesReference(
                          attester.Party?.Reference,
                          criteria.AttesterReference))) &&
                 MedicationSearchMatcher.MatchesReference(
                     composition.Custodian?.Reference,
                     criteria.CustodianReference) &&
                 (criteria.SectionSystem is null && criteria.SectionCode is null ||
                  composition.Section.Any(section =>
                      MedicationSearchMatcher.MatchesToken(
                          section.Code,
                          criteria.SectionSystem,
                          criteria.SectionCode))) &&
                 MedicationSearchMatcher.MatchesStatus(
                     composition.Confidentiality?.ToString(),
                     ConfidentialitySystem,
                     criteria.ConfidentialitySystem,
                     criteria.ConfidentialityCode) &&
                 (criteria.EntryReference is null ||
                  composition.Section.Any(section =>
                      section.Entry.Any(entry =>
                          MedicationSearchMatcher.MatchesReference(
                              entry.Reference,
                              criteria.EntryReference))))))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Composition>>(results);
    }

    public Task<Composition> CreateAsync(
        Composition composition,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        composition.Id = Guid.NewGuid().ToString();
        _compositions[composition.Id] = composition;
        return Task.FromResult(composition);
    }

    public Task<Composition?> UpdateAsync(
        string id,
        Composition composition,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_compositions.ContainsKey(id))
            return Task.FromResult<Composition?>(null);

        composition.Id = id;
        _compositions[id] = composition;
        return Task.FromResult<Composition?>(composition);
    }

    private static bool MatchesIdentifier(Identifier? identifier, string? system, string? value)
    {
        if (system is null && value is null)
            return true;
        return identifier is not null &&
               (system is null || string.Equals(identifier.System, system, StringComparison.Ordinal)) &&
               (value is null || string.Equals(identifier.Value, value, StringComparison.Ordinal));
    }

    private static bool MatchesTitle(string? title, string? search) =>
        search is null ||
        title?.StartsWith(search, StringComparison.OrdinalIgnoreCase) == true;

    private void AddSample(
        string id,
        CompositionStatus status,
        string identifierValue,
        string typeCode,
        string typeDisplay,
        string subjectReference,
        string encounterReference,
        string authorReference,
        string custodianReference,
        string date,
        string confidentialityCode,
        string sectionCode,
        string sectionDisplay,
        string entryReference)
    {
        _compositions.TryAdd(id, new Composition
        {
            Id = id,
            Status = status,
            Identifier = new Identifier("https://aroconnex.tech/composition-id", identifierValue),
            Type = CodedConcept("http://loinc.org", typeCode, typeDisplay),
            Category =
            [
                CodedConcept(
                    "http://loinc.org",
                    "34133-9",
                    "Summarization of episode note")
            ],
            Subject = new ResourceReference(subjectReference),
            Encounter = new ResourceReference(encounterReference),
            Date = date,
            Author = [new ResourceReference(authorReference)],
            Title = typeDisplay,
            Attester =
            [
                new Composition.AttesterComponent
                {
                    Mode = Composition.CompositionAttestationMode.Professional,
                    Party = new ResourceReference(authorReference),
                    Time = date
                }
            ],
            Custodian = new ResourceReference(custodianReference),
            Confidentiality = Enum.Parse<Composition.V3ConfidentialityClassification>(
                confidentialityCode,
                ignoreCase: false),
            Section =
            [
                new Composition.SectionComponent
                {
                    Title = sectionDisplay,
                    Code = CodedConcept("http://loinc.org", sectionCode, sectionDisplay),
                    Text = new Narrative
                    {
                        Status = Narrative.NarrativeStatus.Generated,
                        Div = $"<div xmlns=\"http://www.w3.org/1999/xhtml\">Fictional {sectionDisplay.ToLowerInvariant()} section.</div>"
                    },
                    Entry = [new ResourceReference(entryReference)]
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
