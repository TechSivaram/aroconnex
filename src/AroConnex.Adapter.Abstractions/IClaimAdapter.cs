using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IClaimAdapter
{
    Task<Claim?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Claim>> SearchAsync(
        ClaimSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Claim> CreateAsync(Claim claim, CancellationToken cancellationToken = default);

    Task<Claim?> UpdateAsync(
        string id,
        Claim claim,
        CancellationToken cancellationToken = default);
}
