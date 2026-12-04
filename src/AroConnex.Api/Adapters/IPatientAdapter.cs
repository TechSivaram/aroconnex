
using Hl7.Fhir.Model;

namespace AroConnex.Api.Adapters;

public interface IPatientAdapter
{
    Task<Patient?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Patient>> SearchAsync(
        string? identifier,
        CancellationToken cancellationToken = default);

    Task<Patient> CreateAsync(
        Patient patient,
        CancellationToken cancellationToken = default);

    Task<Patient?> UpdateAsync(
        string id,
        Patient patient,
        CancellationToken cancellationToken = default);
}
