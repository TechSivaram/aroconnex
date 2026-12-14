using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public sealed class PractitionerRoleService
{
    private readonly IPractitionerRoleAdapter _adapter;
    public PractitionerRoleService(IPractitionerRoleAdapter adapter) => _adapter = adapter;
    public Task<PractitionerRole?> GetByIdAsync(string id, CancellationToken ct = default) => _adapter.GetByIdAsync(id, ct);
    public Task<IReadOnlyCollection<PractitionerRole>> SearchAsync(PractitionerRoleSearchCriteria? criteria = null, CancellationToken ct = default) => _adapter.SearchAsync(criteria, ct);
    public Task<PractitionerRole> CreateAsync(PractitionerRole role, CancellationToken ct = default) => _adapter.CreateAsync(role, ct);
    public Task<PractitionerRole?> UpdateAsync(string id, PractitionerRole role, CancellationToken ct = default) => _adapter.UpdateAsync(id, role, ct);
}
