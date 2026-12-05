using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IServiceRequestAdapter
{
    Task<ServiceRequest?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ServiceRequest>> SearchAsync(
        ServiceRequestSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<ServiceRequest> CreateAsync(
        ServiceRequest serviceRequest,
        CancellationToken cancellationToken = default);

    Task<ServiceRequest?> UpdateAsync(
        string id,
        ServiceRequest serviceRequest,
        CancellationToken cancellationToken = default);
}
