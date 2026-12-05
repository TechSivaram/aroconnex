using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface ISpecimenAdapter
{
    Task<Specimen?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Specimen>> SearchAsync(
        SpecimenSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<Specimen> CreateAsync(Specimen specimen, CancellationToken cancellationToken = default);

    Task<Specimen?> UpdateAsync(
        string id,
        Specimen specimen,
        CancellationToken cancellationToken = default);
}
