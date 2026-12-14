using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockPatientAdapter : IPatientAdapter
{
    private readonly ConcurrentDictionary<string, Patient> _patients = new();

    public MockPatientAdapter()
    {
        var patient = new Patient
        {
            Id = "patient-001",
            Active = true,
            Gender = AdministrativeGender.Male,
            BirthDate = "1990-01-15",

            Name =
            [
                new HumanName
                {
                    Use = HumanName.NameUse.Official,
                    Family = "Sharma",
                    Given = ["Aarav"]
                }
            ],

            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/mrn",
                    Value = "MRN-1001"
                }
            ]
        };

        _patients.TryAdd(patient.Id, patient);

        // Add synthetic SMART-on-FHIR test patients without replacing existing fixtures.
        foreach (var testPatient in MockClinicalTestData.CreatePatients())
            _patients.TryAdd(testPatient.Id!, testPatient);
    }

    public Task<Patient?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        _patients.TryGetValue(id, out var patient);

        return Task.FromResult(patient);
    }

    public Task<IReadOnlyCollection<Patient>> SearchAsync(
        PatientIdentifierSearchCriteria? identifierSearch = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _patients.Values
            .Where(p =>
                identifierSearch is null ||
                ((identifierSearch.System is null && identifierSearch.Value is null ||
                  p.Identifier.Any(i =>
                      (identifierSearch.System is null ||
                       string.Equals(i.System, identifierSearch.System, StringComparison.Ordinal)) &&
                      (identifierSearch.Value is null ||
                       string.Equals(i.Value, identifierSearch.Value, StringComparison.Ordinal)))) &&
                 MatchesPatientName(p, identifierSearch.Name, identifierSearch.NameContains)) &&
                (identifierSearch.Gender is null ||
                 string.Equals(p.Gender?.ToString(), identifierSearch.Gender, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Patient>>(results);
    }


    private static bool MatchesPatientName(Patient patient, string? search, bool contains)
    {
        if (string.IsNullOrEmpty(search))
            return true;

        return patient.Name.Any(name =>
            Matches(name.Family, search, contains) ||
            Matches(name.Text, search, contains) ||
            name.Given.Any(given => Matches(given, search, contains)) ||
            name.Prefix.Any(prefix => Matches(prefix, search, contains)) ||
            name.Suffix.Any(suffix => Matches(suffix, search, contains)));
    }

    private static bool Matches(string? value, string search, bool patientSearchContains) =>
        patientSearchContains
            ? value?.Contains(search, StringComparison.OrdinalIgnoreCase) == true
            : value?.StartsWith(search, StringComparison.OrdinalIgnoreCase) == true;

    public Task<Patient> CreateAsync(
        Patient patient,
        CancellationToken cancellationToken = default)
    {
        patient.Id = Guid.NewGuid().ToString();

        _patients[patient.Id] = patient;

        return Task.FromResult(patient);
    }

    public Task<Patient?> UpdateAsync(
        string id,
        Patient patient,
        CancellationToken cancellationToken = default)
    {
        if (!_patients.ContainsKey(id))
            return Task.FromResult<Patient?>(null);

        patient.Id = id;
        _patients[id] = patient;

        return Task.FromResult<Patient?>(patient);
    }
}
