using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class SpecimenService(ISpecimenAdapter adapter)
{
    public Task<Specimen?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        adapter.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyCollection<Specimen>> SearchAsync(
        SpecimenSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default) =>
        adapter.SearchAsync(criteria, cancellationToken);

    public Task<Specimen> CreateAsync(Specimen specimen, CancellationToken cancellationToken = default) =>
        adapter.CreateAsync(specimen, cancellationToken);

    public Task<Specimen?> UpdateAsync(
        string id,
        Specimen specimen,
        CancellationToken cancellationToken = default) =>
        adapter.UpdateAsync(id, specimen, cancellationToken);
}
