using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public sealed class DocumentReferenceService(IDocumentReferenceAdapter adapter)
{
    public Task<DocumentReference?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default) =>
        adapter.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyCollection<DocumentReference>> SearchAsync(
        DocumentReferenceSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default) =>
        adapter.SearchAsync(criteria, cancellationToken);

    public Task<DocumentReference> CreateAsync(
        DocumentReference documentReference,
        CancellationToken cancellationToken = default) =>
        adapter.CreateAsync(documentReference, cancellationToken);

    public Task<DocumentReference?> UpdateAsync(
        string id,
        DocumentReference documentReference,
        CancellationToken cancellationToken = default) =>
        adapter.UpdateAsync(id, documentReference, cancellationToken);
}
