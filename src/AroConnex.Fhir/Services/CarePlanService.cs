using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public sealed class CarePlanService(ICarePlanAdapter adapter)
{
    public Task<CarePlan?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        adapter.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyCollection<CarePlan>> SearchAsync(
        CarePlanSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default) =>
        adapter.SearchAsync(criteria, cancellationToken);

    public Task<CarePlan> CreateAsync(CarePlan carePlan, CancellationToken cancellationToken = default) =>
        adapter.CreateAsync(carePlan, cancellationToken);

    public Task<CarePlan?> UpdateAsync(
        string id,
        CarePlan carePlan,
        CancellationToken cancellationToken = default) =>
        adapter.UpdateAsync(id, carePlan, cancellationToken);
}
