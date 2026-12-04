using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IEndpointAdapter
{
    Task<Endpoint?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Endpoint>> SearchAsync(
        EndpointSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Endpoint> CreateAsync(
        Endpoint endpoint,
        CancellationToken cancellationToken = default);

    Task<Endpoint?> UpdateAsync(
        string id,
        Endpoint endpoint,
        CancellationToken cancellationToken = default);
}
