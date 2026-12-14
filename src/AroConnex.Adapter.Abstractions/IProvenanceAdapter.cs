using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IProvenanceAdapter
{
    Task<Provenance?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<Provenance>> SearchAsync(string? target = null, CancellationToken cancellationToken = default);
    Task<Provenance> CreateAsync(Provenance provenance, CancellationToken cancellationToken = default);
    Task<Provenance?> UpdateAsync(string id, Provenance provenance, CancellationToken cancellationToken = default);
}
