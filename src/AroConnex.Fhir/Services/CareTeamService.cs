using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public sealed class CareTeamService(ICareTeamAdapter adapter)
{
    public Task<CareTeam?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        adapter.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyCollection<CareTeam>> SearchAsync(
        CareTeamSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default) =>
        adapter.SearchAsync(criteria, cancellationToken);

    public Task<CareTeam> CreateAsync(CareTeam careTeam, CancellationToken cancellationToken = default) =>
        adapter.CreateAsync(careTeam, cancellationToken);

    public Task<CareTeam?> UpdateAsync(
        string id,
        CareTeam careTeam,
        CancellationToken cancellationToken = default) =>
        adapter.UpdateAsync(id, careTeam, cancellationToken);
}
