using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IProcedureAdapter
{
    Task<Procedure?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Procedure>> SearchAsync(
        ProcedureSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Procedure> CreateAsync(Procedure procedure, CancellationToken cancellationToken = default);

    Task<Procedure?> UpdateAsync(
        string id,
        Procedure procedure,
        CancellationToken cancellationToken = default);
}
