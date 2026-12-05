using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class DiagnosticReportService(IDiagnosticReportAdapter adapter)
{
    public Task<DiagnosticReport?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        adapter.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyCollection<DiagnosticReport>> SearchAsync(
        DiagnosticReportSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default) =>
        adapter.SearchAsync(criteria, cancellationToken);

    public Task<DiagnosticReport> CreateAsync(
        DiagnosticReport report,
        CancellationToken cancellationToken = default) =>
        adapter.CreateAsync(report, cancellationToken);

    public Task<DiagnosticReport?> UpdateAsync(
        string id,
        DiagnosticReport report,
        CancellationToken cancellationToken = default) =>
        adapter.UpdateAsync(id, report, cancellationToken);
}
