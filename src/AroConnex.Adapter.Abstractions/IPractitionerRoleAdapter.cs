using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IPractitionerRoleAdapter
{
    Task<PractitionerRole?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<PractitionerRole>> SearchAsync(PractitionerRoleSearchCriteria? criteria = null, CancellationToken cancellationToken = default);
    Task<PractitionerRole> CreateAsync(PractitionerRole role, CancellationToken cancellationToken = default);
    Task<PractitionerRole?> UpdateAsync(string id, PractitionerRole role, CancellationToken cancellationToken = default);
}
