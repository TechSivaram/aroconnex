using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public sealed class GoalService(IGoalAdapter adapter)
{
    public Task<Goal?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        adapter.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyCollection<Goal>> SearchAsync(
        GoalSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default) =>
        adapter.SearchAsync(criteria, cancellationToken);

    public Task<Goal> CreateAsync(Goal goal, CancellationToken cancellationToken = default) =>
        adapter.CreateAsync(goal, cancellationToken);

    public Task<Goal?> UpdateAsync(
        string id,
        Goal goal,
        CancellationToken cancellationToken = default) =>
        adapter.UpdateAsync(id, goal, cancellationToken);
}
