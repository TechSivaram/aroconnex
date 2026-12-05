using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface ICareTeamAdapter
{
    Task<CareTeam?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CareTeam>> SearchAsync(
        CareTeamSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<CareTeam> CreateAsync(CareTeam careTeam, CancellationToken cancellationToken = default);

    Task<CareTeam?> UpdateAsync(
        string id,
        CareTeam careTeam,
        CancellationToken cancellationToken = default);
}
