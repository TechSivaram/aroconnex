using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IAllergyIntoleranceAdapter
{
    Task<AllergyIntolerance?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AllergyIntolerance>> SearchAsync(
        AllergyIntoleranceSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<AllergyIntolerance> CreateAsync(
        AllergyIntolerance allergyIntolerance,
        CancellationToken cancellationToken = default);

    Task<AllergyIntolerance?> UpdateAsync(
        string id,
        AllergyIntolerance allergyIntolerance,
        CancellationToken cancellationToken = default);
}
