using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public sealed class ClaimService(IClaimAdapter adapter)
{
    public Task<Claim?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        adapter.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyCollection<Claim>> SearchAsync(
        ClaimSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default) =>
        adapter.SearchAsync(criteria, cancellationToken);

    public Task<Claim> CreateAsync(Claim claim, CancellationToken cancellationToken = default) =>
        adapter.CreateAsync(claim, cancellationToken);

    public Task<Claim?> UpdateAsync(
        string id,
        Claim claim,
        CancellationToken cancellationToken = default) =>
        adapter.UpdateAsync(id, claim, cancellationToken);
}
