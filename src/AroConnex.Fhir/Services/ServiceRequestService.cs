using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class ServiceRequestService(IServiceRequestAdapter adapter)
{
    public Task<ServiceRequest?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        adapter.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyCollection<ServiceRequest>> SearchAsync(
        ServiceRequestSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default) =>
        adapter.SearchAsync(criteria, cancellationToken);

    public Task<ServiceRequest> CreateAsync(
        ServiceRequest serviceRequest,
        CancellationToken cancellationToken = default) =>
        adapter.CreateAsync(serviceRequest, cancellationToken);

    public Task<ServiceRequest?> UpdateAsync(
        string id,
        ServiceRequest serviceRequest,
        CancellationToken cancellationToken = default) =>
        adapter.UpdateAsync(id, serviceRequest, cancellationToken);
}
