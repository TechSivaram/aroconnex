using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public sealed class ProvenanceService(IProvenanceAdapter adapter)
{
    public Task<Provenance?> GetByIdAsync(string id, CancellationToken ct = default) => adapter.GetByIdAsync(id, ct);
    public Task<IReadOnlyCollection<Provenance>> SearchAsync(string? target = null, CancellationToken ct = default) => adapter.SearchAsync(target, ct);
    public Task<Provenance> CreateAsync(Provenance resource, CancellationToken ct = default) => adapter.CreateAsync(resource, ct);
    public Task<Provenance?> UpdateAsync(string id, Provenance resource, CancellationToken ct = default) => adapter.UpdateAsync(id, resource, ct);
}
