using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Mock;

/// <summary>In-memory demonstration adapter. Production adapters must persist the complete Provenance resource upstream.</summary>
public sealed class MockProvenanceAdapter : IProvenanceAdapter
{
    private readonly ConcurrentDictionary<string, Provenance> _resources = new();

    public MockProvenanceAdapter()
    {
        // Explicitly synthetic authorization fixture for the demo report. The dedicated role
        // distinguishes the authorizer from the report's resultsInterpreter/reviewer.
        _resources["provenance-report-test-009-100"] = new Provenance
        {
            Id = "provenance-report-test-009-100",
            Target = [new ResourceReference("DiagnosticReport/diagnosticreport-test-009-100")],
            Recorded = DateTimeOffset.Parse("2026-12-10T11:21:00Z", System.Globalization.CultureInfo.InvariantCulture),
            Activity = new CodeableConcept(
                "http://terminology.hl7.org/CodeSystem/v3-DataOperation", "UPDATE", "Report authorization/release"),
            Agent =
            [
                new Provenance.AgentComponent
                {
                    Type = new CodeableConcept("http://terminology.hl7.org/CodeSystem/provenance-participant-type", "verifier", "Authorizer"),
                    Who = new ResourceReference("PractitionerRole/role-report-authorizer-001"),
                    OnBehalfOf = new ResourceReference("Organization/organization-004")
                }
            ]
        };
    }

    public System.Threading.Tasks.Task<Provenance?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _resources.TryGetValue(id, out var resource);
        return System.Threading.Tasks.Task.FromResult(resource);
    }

    public System.Threading.Tasks.Task<IReadOnlyCollection<Provenance>> SearchAsync(string? target = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var hasTarget = !string.IsNullOrWhiteSpace(target);
        var normalizedTarget = hasTarget ? NormalizeTargetReference(target) : null;

        var results = _resources.Values
            .Where(provenance => !hasTarget ||
                (normalizedTarget is not null && provenance.Target.Any(reference =>
                    NormalizeTargetReference(reference.Reference) is { } actual &&
                    string.Equals(actual, normalizedTarget, StringComparison.Ordinal))))
            .OrderBy(provenance => provenance.Id, StringComparer.Ordinal)
            .ToArray();

        return System.Threading.Tasks.Task.FromResult<IReadOnlyCollection<Provenance>>(results);
    }

    private static string? NormalizeTargetReference(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
            return null;

        string path;
        if (Uri.TryCreate(reference, UriKind.Absolute, out var absolute))
        {
            if (absolute.Scheme is not ("http" or "https"))
                return null;
            path = absolute.AbsolutePath;
        }
        else
        {
            // A relative FHIR reference must not contain query or fragment syntax.
            if (reference.Contains('?') || reference.Contains('#'))
                return null;
            path = reference;
        }

        var segments = path.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        for (var index = 0; index < segments.Length - 1; index++)
        {
            if (!Enum.TryParse<ResourceType>(segments[index], ignoreCase: false, out var resourceType) ||
                !Enum.IsDefined(resourceType) ||
                !IsValidFhirId(segments[index + 1]))
                continue;

            // A version-specific reference still identifies the same logical resource.
            if (index + 3 < segments.Length &&
                string.Equals(segments[index + 2], "_history", StringComparison.Ordinal) &&
                !IsValidFhirId(segments[index + 3]))
                return null;

            return $"{resourceType}/{segments[index + 1]}";
        }

        return null;
    }

    private static bool IsValidFhirId(string id) =>
        id.Length is > 0 and <= 64 &&
        id.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '.');

    public System.Threading.Tasks.Task<Provenance> CreateAsync(Provenance provenance, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        provenance.Id ??= Guid.NewGuid().ToString("N");
        _resources[provenance.Id] = provenance;
        return System.Threading.Tasks.Task.FromResult(provenance);
    }

    public System.Threading.Tasks.Task<Provenance?> UpdateAsync(string id, Provenance provenance, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_resources.ContainsKey(id)) return System.Threading.Tasks.Task.FromResult<Provenance?>(null);
        provenance.Id = id;
        _resources[id] = provenance;
        return System.Threading.Tasks.Task.FromResult<Provenance?>(provenance);
    }
}
