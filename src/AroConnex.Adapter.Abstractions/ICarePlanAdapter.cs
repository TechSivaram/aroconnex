using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface ICarePlanAdapter
{
    Task<CarePlan?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CarePlan>> SearchAsync(
        CarePlanSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<CarePlan> CreateAsync(CarePlan carePlan, CancellationToken cancellationToken = default);

    Task<CarePlan?> UpdateAsync(
        string id,
        CarePlan carePlan,
        CancellationToken cancellationToken = default);
}
