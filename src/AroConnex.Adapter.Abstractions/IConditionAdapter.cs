using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IConditionAdapter
{
    Task<Condition?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Condition>> SearchAsync(
        ConditionSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Condition> CreateAsync(
        Condition condition,
        CancellationToken cancellationToken = default);

    Task<Condition?> UpdateAsync(
        string id,
        Condition condition,
        CancellationToken cancellationToken = default);
}
