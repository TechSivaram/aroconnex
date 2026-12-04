using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class ConditionService
{
    private readonly IConditionAdapter _conditionAdapter;

    public ConditionService(IConditionAdapter conditionAdapter)
    {
        _conditionAdapter = conditionAdapter;
    }

    public Task<Condition?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _conditionAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<Condition>> SearchAsync(
        ConditionSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _conditionAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<Condition> CreateAsync(
        Condition condition,
        CancellationToken cancellationToken = default)
    {
        return _conditionAdapter.CreateAsync(condition, cancellationToken);
    }

    public Task<Condition?> UpdateAsync(
        string id,
        Condition condition,
        CancellationToken cancellationToken = default)
    {
        return _conditionAdapter.UpdateAsync(id, condition, cancellationToken);
    }
}
