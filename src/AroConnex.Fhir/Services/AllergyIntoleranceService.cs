using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class AllergyIntoleranceService
{
    private readonly IAllergyIntoleranceAdapter _allergyIntoleranceAdapter;

    public AllergyIntoleranceService(IAllergyIntoleranceAdapter allergyIntoleranceAdapter)
    {
        _allergyIntoleranceAdapter = allergyIntoleranceAdapter;
    }

    public Task<AllergyIntolerance?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _allergyIntoleranceAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<AllergyIntolerance>> SearchAsync(
        AllergyIntoleranceSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _allergyIntoleranceAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<AllergyIntolerance> CreateAsync(
        AllergyIntolerance allergyIntolerance,
        CancellationToken cancellationToken = default)
    {
        return _allergyIntoleranceAdapter.CreateAsync(allergyIntolerance, cancellationToken);
    }

    public Task<AllergyIntolerance?> UpdateAsync(
        string id,
        AllergyIntolerance allergyIntolerance,
        CancellationToken cancellationToken = default)
    {
        return _allergyIntoleranceAdapter.UpdateAsync(id, allergyIntolerance, cancellationToken);
    }
}
