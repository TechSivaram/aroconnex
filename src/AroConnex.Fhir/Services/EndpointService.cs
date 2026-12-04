using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class EndpointService
{
    private readonly IEndpointAdapter _endpointAdapter;

    public EndpointService(IEndpointAdapter endpointAdapter)
    {
        _endpointAdapter = endpointAdapter;
    }

    public Task<Endpoint?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _endpointAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<Endpoint>> SearchAsync(
        EndpointSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _endpointAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<Endpoint> CreateAsync(
        Endpoint endpoint,
        CancellationToken cancellationToken = default)
    {
        return _endpointAdapter.CreateAsync(endpoint, cancellationToken);
    }

    public Task<Endpoint?> UpdateAsync(
        string id,
        Endpoint endpoint,
        CancellationToken cancellationToken = default)
    {
        return _endpointAdapter.UpdateAsync(id, endpoint, cancellationToken);
    }
}
