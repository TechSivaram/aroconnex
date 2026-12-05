using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public sealed class ExplanationOfBenefitService(IExplanationOfBenefitAdapter adapter)
{
    public Task<ExplanationOfBenefit?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default) =>
        adapter.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyCollection<ExplanationOfBenefit>> SearchAsync(
        ExplanationOfBenefitSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default) =>
        adapter.SearchAsync(criteria, cancellationToken);

    public Task<ExplanationOfBenefit> CreateAsync(
        ExplanationOfBenefit explanationOfBenefit,
        CancellationToken cancellationToken = default) =>
        adapter.CreateAsync(explanationOfBenefit, cancellationToken);

    public Task<ExplanationOfBenefit?> UpdateAsync(
        string id,
        ExplanationOfBenefit explanationOfBenefit,
        CancellationToken cancellationToken = default) =>
        adapter.UpdateAsync(id, explanationOfBenefit, cancellationToken);
}
