using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IDiagnosticReportAdapter
{
    Task<DiagnosticReport?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<DiagnosticReport>> SearchAsync(
        DiagnosticReportSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<DiagnosticReport> CreateAsync(
        DiagnosticReport report,
        CancellationToken cancellationToken = default);

    Task<DiagnosticReport?> UpdateAsync(
        string id,
        DiagnosticReport report,
        CancellationToken cancellationToken = default);
}
