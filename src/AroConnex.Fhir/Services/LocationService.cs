using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class LocationService
{
    private readonly ILocationAdapter _locationAdapter;

    public LocationService(ILocationAdapter locationAdapter)
    {
        _locationAdapter = locationAdapter;
    }

    public Task<Location?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _locationAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<Location>> SearchAsync(
        LocationSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        return _locationAdapter.SearchAsync(criteria, cancellationToken);
    }

    public Task<Location> CreateAsync(
        Location location,
        CancellationToken cancellationToken = default)
    {
        return _locationAdapter.CreateAsync(location, cancellationToken);
    }

    public Task<Location?> UpdateAsync(
        string id,
        Location location,
        CancellationToken cancellationToken = default)
    {
        return _locationAdapter.UpdateAsync(id, location, cancellationToken);
    }
}
