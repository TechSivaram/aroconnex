using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Fhir.Services;

public class PatientService
{
    private readonly IPatientAdapter _patientAdapter;

    public PatientService(IPatientAdapter patientAdapter)
    {
        _patientAdapter = patientAdapter;
    }

    public Task<Patient?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _patientAdapter.GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyCollection<Patient>> SearchAsync(
        PatientIdentifierSearchCriteria? identifierSearch = null,
        CancellationToken cancellationToken = default)
    {
        return _patientAdapter.SearchAsync(identifierSearch, cancellationToken);
    }

    public Task<Patient> CreateAsync(
        Patient patient,
        CancellationToken cancellationToken = default)
    {
        return _patientAdapter.CreateAsync(patient, cancellationToken);
    }

    public Task<Patient?> UpdateAsync(
        string id,
        Patient patient,
        CancellationToken cancellationToken = default)
    {
        return _patientAdapter.UpdateAsync(id, patient, cancellationToken);
    }
}
