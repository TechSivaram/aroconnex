using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Abstractions;

public interface IDocumentReferenceAdapter
{
    Task<DocumentReference?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<DocumentReference>> SearchAsync(
        DocumentReferenceSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default);

    Task<DocumentReference> CreateAsync(
        DocumentReference documentReference,
        CancellationToken cancellationToken = default);

    Task<DocumentReference?> UpdateAsync(
        string id,
        DocumentReference documentReference,
        CancellationToken cancellationToken = default);
}
