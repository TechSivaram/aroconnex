using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IExplanationOfBenefitAdapter
{
    Task<ExplanationOfBenefit?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ExplanationOfBenefit>> SearchAsync(
        ExplanationOfBenefitSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<ExplanationOfBenefit> CreateAsync(
        ExplanationOfBenefit explanationOfBenefit,
        CancellationToken cancellationToken = default);

    Task<ExplanationOfBenefit?> UpdateAsync(
        string id,
        ExplanationOfBenefit explanationOfBenefit,
        CancellationToken cancellationToken = default);
}
