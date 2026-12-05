using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IGoalAdapter
{
    Task<Goal?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Goal>> SearchAsync(
        GoalSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Goal> CreateAsync(Goal goal, CancellationToken cancellationToken = default);

    Task<Goal?> UpdateAsync(
        string id,
        Goal goal,
        CancellationToken cancellationToken = default);
}
