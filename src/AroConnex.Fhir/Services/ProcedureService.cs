using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class ProcedureService(IProcedureAdapter adapter)
{
    public Task<Procedure?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        adapter.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyCollection<Procedure>> SearchAsync(
        ProcedureSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default) =>
        adapter.SearchAsync(criteria, cancellationToken);

    public Task<Procedure> CreateAsync(Procedure procedure, CancellationToken cancellationToken = default) =>
        adapter.CreateAsync(procedure, cancellationToken);

    public Task<Procedure?> UpdateAsync(
        string id,
        Procedure procedure,
        CancellationToken cancellationToken = default) =>
        adapter.UpdateAsync(id, procedure, cancellationToken);
}
