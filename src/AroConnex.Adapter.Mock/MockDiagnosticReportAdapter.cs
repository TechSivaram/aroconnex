using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockDiagnosticReportAdapter : IDiagnosticReportAdapter
{
    private const string StatusSystem = "http://hl7.org/fhir/diagnostic-report-status";
    private const string CategorySystem = "http://terminology.hl7.org/CodeSystem/v2-0074";
    private readonly ConcurrentDictionary<string, DiagnosticReport> _reports = new();

    public MockDiagnosticReportAdapter()
    {
        AddSample(
            "diagnosticreport-001",
            DiagnosticReport.DiagnosticReportStatus.Final,
            "Patient/patient-001",
            "Encounter/encounter-001",
            "24323-8",
            "Comprehensive metabolic panel",
            "2025-02-01T10:15:00Z",
            "2025-02-01T10:30:00Z",
            "Specimen/specimen-001",
            "Observation/observation-001");
        AddSample(
            "diagnosticreport-002",
            DiagnosticReport.DiagnosticReportStatus.Preliminary,
            "Patient/patient-001",
            "Encounter/encounter-002",
            "718-7",
            "Hemoglobin",
            "2025-02-02T09:00:00Z",
            "2025-02-02T09:20:00Z",
            "Specimen/specimen-002",
            "Observation/observation-002");
        AddSample(
            "diagnosticreport-003",
            DiagnosticReport.DiagnosticReportStatus.Amended,
            "Patient/patient-001",
            "Encounter/encounter-001",
            "4548-4",
            "Hemoglobin A1c",
            "2025-02-03T08:30:00Z",
            "2025-02-03T08:45:00Z",
            "Specimen/specimen-003",
            "Observation/observation-003");

        // Deterministic synthetic reports reference the Observation fixtures
        // created by MockObservationAdapter. TryAdd preserves all existing data.
        foreach (var report in MockClinicalTestData.CreateDiagnosticReports())
            _reports.TryAdd(report.Id!, report);
    }

    public Task<DiagnosticReport?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _reports.TryGetValue(id, out var report);
        return Task.FromResult(report);
    }

    public Task<IReadOnlyCollection<DiagnosticReport>> SearchAsync(
        DiagnosticReportSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _reports.Values
            .Where(report =>
                criteria is null ||
                (MedicationSearchMatcher.MatchesReference(
                     report.Subject?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     report.Encounter?.Reference,
                     criteria.EncounterReference) &&
                 MedicationSearchMatcher.MatchesTokens(
                     report.Category,
                     criteria.CategorySystem,
                     criteria.CategoryCode) &&
                 MedicationSearchMatcher.MatchesCode(
                     report.Code,
                     criteria.CodeSystem,
                     criteria.Code) &&
                 MatchesCodeText(report.Code, criteria.CodeText) &&
                 MedicationSearchMatcher.MatchesDate(report.Effective, criteria.Date) &&
                 MedicationSearchMatcher.MatchesDate(
                     report.Issued?.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
                     criteria.Issued) &&
                 MedicationSearchMatcher.MatchesStatus(
                     report.Status,
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 (criteria.PerformerReference is null ||
                  report.Performer.Any(reference =>
                      MedicationSearchMatcher.MatchesReference(
                          reference.Reference,
                          criteria.PerformerReference))) &&
                 (criteria.ResultReference is null ||
                  report.Result.Any(reference =>
                      MedicationSearchMatcher.MatchesReference(
                          reference.Reference,
                          criteria.ResultReference))) &&
                 (criteria.SpecimenReference is null ||
                  report.Specimen.Any(reference =>
                      MedicationSearchMatcher.MatchesReference(
                          reference.Reference,
                          criteria.SpecimenReference)))))
            .ToList();

        if (criteria?.SortByDate == true)
        {
            results = criteria.SortByDateDescending
                ? results.OrderBy(report => GetReportSortDate(report).HasValue ? 0 : 1)
                    .ThenByDescending(GetReportSortDate)
                    .ThenBy(report => report.Id, StringComparer.Ordinal).ToList()
                : results.OrderBy(report => GetReportSortDate(report).HasValue ? 0 : 1)
                    .ThenBy(GetReportSortDate)
                    .ThenBy(report => report.Id, StringComparer.Ordinal).ToList();
        }

        return Task.FromResult<IReadOnlyCollection<DiagnosticReport>>(results);
    }

    public Task<DiagnosticReport> CreateAsync(
        DiagnosticReport report,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        report.Id = Guid.NewGuid().ToString();
        _reports[report.Id] = report;
        return Task.FromResult(report);
    }

    public Task<DiagnosticReport?> UpdateAsync(
        string id,
        DiagnosticReport report,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_reports.ContainsKey(id))
            return Task.FromResult<DiagnosticReport?>(null);

        report.Id = id;
        _reports[id] = report;
        return Task.FromResult<DiagnosticReport?>(report);
    }

    private void AddSample(
        string id,
        DiagnosticReport.DiagnosticReportStatus status,
        string patientReference,
        string encounterReference,
        string code,
        string display,
        string effective,
        string issued,
        string specimenReference,
        string resultReference)
    {
        _reports.TryAdd(id, new DiagnosticReport
        {
            Id = id,
            Status = status,
            Category = [CodedConcept(CategorySystem, "LAB", "Laboratory")],
            Code = CodedConcept("http://loinc.org", code, display),
            Subject = new ResourceReference(patientReference),
            Encounter = new ResourceReference(encounterReference),
            Effective = new FhirDateTime(effective),
            Issued = DateTimeOffset.Parse(issued, System.Globalization.CultureInfo.InvariantCulture),
            Performer = [new ResourceReference("Organization/organization-003")],
            ResultsInterpreter = [new ResourceReference("PractitionerRole/role-pathologist-001")],
            BasedOn = [new ResourceReference("ServiceRequest/servicerequest-001")],
            Specimen = [new ResourceReference(specimenReference)],
            Result = [new ResourceReference(resultReference)],
            Conclusion = "Fictional diagnostic report for demonstration."
        });
    }

    private static DateTimeOffset? GetReportSortDate(DiagnosticReport report)
    {
        DateTimeOffset? effective = null;
        if (report.Effective is FhirDateTime dateTime)
            effective = ParseReportDate(dateTime.Value);
        else if (report.Effective is Period period)
            effective = ParseReportDate(period.Start) ?? ParseReportDate(period.End);
        else if (report.Effective is Instant instant)
            effective = instant.Value;

        return effective ?? report.Issued;
    }

    private static DateTimeOffset? ParseReportDate(string? value)
    {
        return DateTimeOffset.TryParse(
            value,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal |
            System.Globalization.DateTimeStyles.AdjustToUniversal,
            out var parsed) ? parsed : null;
    }

    private static bool MatchesCodeText(CodeableConcept? concept, string? search)
    {
        if (search is null)
            return true;

        return concept?.Text?.Contains(search, StringComparison.OrdinalIgnoreCase) == true ||
               concept?.Coding.Any(coding =>
                   coding.Display?.Contains(search, StringComparison.OrdinalIgnoreCase) == true) == true;
    }

    private static CodeableConcept CodedConcept(string system, string code, string display) =>
        new()
        {
            Coding = [new Coding(system, code, display)],
            Text = display
        };
}
