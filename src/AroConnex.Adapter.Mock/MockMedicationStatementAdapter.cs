using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockMedicationStatementAdapter : IMedicationStatementAdapter
{
    private const string StatusSystem =
        "http://hl7.org/fhir/CodeSystem/medication-statement-status";
    private const string CategorySystem =
        "http://terminology.hl7.org/CodeSystem/medication-statement-category";
    private const string RxNorm = "http://www.nlm.nih.gov/research/umls/rxnorm";
    private readonly ConcurrentDictionary<string, MedicationStatement> _medicationStatements = new();

    public MockMedicationStatementAdapter()
    {
        AddSample(
            "medicationstatement-001",
            "MST-1001",
            MedicationStatement.MedicationStatusCodes.Active,
            "Patient/patient-001",
            new ResourceReference("Medication/medication-001"),
            new FhirDateTime("2025-02-01"),
            "Practitioner/practitioner-001",
            "community");
        AddSample(
            "medicationstatement-002",
            "MST-1002",
            MedicationStatement.MedicationStatusCodes.Completed,
            "Patient/patient-001",
            new ResourceReference("Medication/medication-002"),
            new Period { Start = "2024-11-01", End = "2024-12-01" },
            "Patient/patient-001",
            "outpatient");
        AddSample(
            "medicationstatement-003",
            "MST-1003",
            MedicationStatement.MedicationStatusCodes.Intended,
            "Patient/patient-001",
            CodedConcept(RxNorm, "197361", "Amoxicillin compounded oral suspension"),
            new FhirDateTime("2025-02-03"),
            "Practitioner/practitioner-001",
            "community");
    }

    public Task<MedicationStatement?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _medicationStatements.TryGetValue(id, out var medicationStatement);
        return Task.FromResult(medicationStatement);
    }

    public Task<IReadOnlyCollection<MedicationStatement>> SearchAsync(
        MedicationStatementSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _medicationStatements.Values
            .Where(statement =>
                criteria is null ||
                (MedicationSearchMatcher.MatchesReference(
                     statement.Subject?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesStatus(
                     statement.Status?.ToString(),
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 MedicationSearchMatcher.MatchesReference(
                     statement.Medication,
                     criteria.MedicationReference) &&
                 MedicationSearchMatcher.MatchesDate(statement.Effective, criteria.Effective) &&
                 MedicationSearchMatcher.MatchesReference(
                     statement.InformationSource?.Reference,
                     criteria.SourceReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     statement.Subject?.Reference,
                     criteria.SubjectReference) &&
                 MedicationSearchMatcher.MatchesToken(
                     statement.Category,
                     criteria.CategorySystem,
                     criteria.CategoryCode) &&
                 MedicationSearchMatcher.MatchesCode(
                     statement.Medication,
                     criteria.CodeSystem,
                     criteria.Code)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<MedicationStatement>>(results);
    }

    public Task<MedicationStatement> CreateAsync(
        MedicationStatement medicationStatement,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        medicationStatement.Id = Guid.NewGuid().ToString();
        _medicationStatements[medicationStatement.Id] = medicationStatement;
        return Task.FromResult(medicationStatement);
    }

    public Task<MedicationStatement?> UpdateAsync(
        string id,
        MedicationStatement medicationStatement,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_medicationStatements.ContainsKey(id))
            return Task.FromResult<MedicationStatement?>(null);

        medicationStatement.Id = id;
        _medicationStatements[id] = medicationStatement;
        return Task.FromResult<MedicationStatement?>(medicationStatement);
    }

    private void AddSample(
        string id,
        string identifierValue,
        MedicationStatement.MedicationStatusCodes status,
        string subjectReference,
        DataType medication,
        DataType effective,
        string sourceReference,
        string category)
    {
        var statement = new MedicationStatement
        {
            Id = id,
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/medication-statement-id",
                    Value = identifierValue
                }
            ],
            Status = status,
            Category = CodedConcept(CategorySystem, category, category),
            Subject = new ResourceReference(subjectReference),
            Medication = medication,
            Effective = effective,
            InformationSource = new ResourceReference(sourceReference),
            Dosage =
            [
                new Dosage
                {
                    Text = "Patient-reported use; details reviewed during medication reconciliation."
                }
            ]
        };

        _medicationStatements.TryAdd(id, statement);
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
