using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockSpecimenAdapter : ISpecimenAdapter
{
    private const string StatusSystem = "http://hl7.org/fhir/specimen-status";
    private const string Snomed = "http://snomed.info/sct";
    private readonly ConcurrentDictionary<string, Specimen> _specimens = new();

    public MockSpecimenAdapter()
    {
        AddSample(
            "specimen-001",
            "SP-1001",
            Specimen.SpecimenStatus.Available,
            "Patient/patient-001",
            "119297000",
            "Blood specimen",
            "2025-02-01T09:45:00Z",
            "Practitioner/practitioner-001",
            "SP-ACC-1001",
            null);
        AddSample(
            "specimen-002",
            "SP-1002",
            Specimen.SpecimenStatus.Available,
            "Patient/patient-001",
            "122555007",
            "Venous blood specimen",
            "2025-02-02T08:40:00Z",
            "Practitioner/practitioner-001",
            "SP-ACC-1002",
            "Specimen/specimen-001");
        AddSample(
            "specimen-003",
            "SP-1003",
            Specimen.SpecimenStatus.Unsatisfactory,
            "Patient/patient-001",
            "119297000",
            "Blood specimen",
            "2025-02-03T07:45:00Z",
            "Practitioner/practitioner-001",
            "SP-ACC-1003",
            "Specimen/specimen-002");

        for (var index = 1; index <= 10; index++)
        {
            AddSample(
                $"specimen-test-{index:000}",
                $"TEST-SP-{index:000}",
                Specimen.SpecimenStatus.Available,
                $"Patient/patient-test-{index:000}",
                "119297000",
                "Blood specimen",
                "2026-01-15T09:00:00Z",
                "Practitioner/practitioner-004",
                $"TEST-ACC-{index:000}",
                null);
        }
    }

    public Task<Specimen?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _specimens.TryGetValue(id, out var specimen);
        return Task.FromResult(specimen);
    }

    public Task<IReadOnlyCollection<Specimen>> SearchAsync(
        SpecimenSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _specimens.Values
            .Where(specimen =>
                criteria is null ||
                (MedicationSearchMatcher.MatchesReference(
                     specimen.Subject?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     specimen.Subject?.Reference,
                     criteria.SubjectReference) &&
                 MedicationSearchMatcher.MatchesToken(
                     specimen.Type,
                     criteria.TypeSystem,
                     criteria.TypeCode) &&
                 MedicationSearchMatcher.MatchesStatus(
                     specimen.Status,
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 MedicationSearchMatcher.MatchesDate(
                     specimen.Collection?.Collected,
                     criteria.Collected) &&
                 MedicationSearchMatcher.MatchesReference(
                     specimen.Collection?.Collector?.Reference,
                     criteria.CollectorReference) &&
                 (criteria.ParentReference is null ||
                  specimen.Parent.Any(reference =>
                      MedicationSearchMatcher.MatchesReference(
                          reference.Reference,
                          criteria.ParentReference))) &&
                 MatchesIdentifier(
                     specimen.Identifier,
                     criteria.IdentifierSystem,
                     criteria.IdentifierValue) &&
                 MatchesIdentifier(
                     specimen.AccessionIdentifier,
                     criteria.AccessionSystem,
                     criteria.AccessionValue)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Specimen>>(results);
    }

    public Task<Specimen> CreateAsync(Specimen specimen, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        specimen.Id = Guid.NewGuid().ToString();
        _specimens[specimen.Id] = specimen;
        return Task.FromResult(specimen);
    }

    public Task<Specimen?> UpdateAsync(
        string id,
        Specimen specimen,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_specimens.ContainsKey(id))
            return Task.FromResult<Specimen?>(null);

        specimen.Id = id;
        _specimens[id] = specimen;
        return Task.FromResult<Specimen?>(specimen);
    }

    private void AddSample(
        string id,
        string identifierValue,
        Specimen.SpecimenStatus status,
        string subjectReference,
        string typeCode,
        string typeDisplay,
        string collected,
        string collectorReference,
        string accessionValue,
        string? parentReference)
    {
        _specimens.TryAdd(id, new Specimen
        {
            Id = id,
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/specimen-id",
                    Value = identifierValue
                }
            ],
            AccessionIdentifier = new Identifier
            {
                System = "https://aroconnex.tech/specimen-accession",
                Value = accessionValue
            },
            Status = status,
            Type = CodedConcept(Snomed, typeCode, typeDisplay),
            Subject = new ResourceReference(subjectReference),
            Collection = new Specimen.CollectionComponent
            {
                Collected = new FhirDateTime(collected),
                Collector = new ResourceReference(collectorReference),
                Method = CodedConcept(Snomed, "129316008", "Venipuncture")
            },
            Parent = parentReference is null ? [] : [new ResourceReference(parentReference)]
        });
    }

    private static bool MatchesIdentifier(
        IEnumerable<Identifier> identifiers,
        string? system,
        string? value)
    {
        if (system is null && value is null)
            return true;

        return identifiers.Any(identifier =>
            (system is null || string.Equals(identifier.System, system, StringComparison.Ordinal)) &&
            (value is null || string.Equals(identifier.Value, value, StringComparison.Ordinal)));
    }

    private static bool MatchesIdentifier(Identifier? identifier, string? system, string? value)
    {
        return (system is null && value is null) ||
               identifier is not null &&
               (system is null || string.Equals(identifier.System, system, StringComparison.Ordinal)) &&
               (value is null || string.Equals(identifier.Value, value, StringComparison.Ordinal));
    }

    private static CodeableConcept CodedConcept(string system, string code, string display) =>
        new()
        {
            Coding = [new Coding(system, code, display)],
            Text = display
        };
}
