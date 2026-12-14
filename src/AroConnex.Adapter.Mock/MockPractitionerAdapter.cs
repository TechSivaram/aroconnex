using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockPractitionerAdapter : IPractitionerAdapter
{
    private readonly ConcurrentDictionary<string, Practitioner> _practitioners = new();

    public MockPractitionerAdapter()
    {
        AddSample(
            "practitioner-001",
            "PRAC-1001",
            active: true,
            "Lina",
            "Shah",
            AdministrativeGender.Female,
            "1982-05-14",
            "Family medicine");
        AddSample(
            "practitioner-002",
            "PRAC-1002",
            active: true,
            "Jonah",
            "Reed",
            AdministrativeGender.Male,
            "1976-11-03",
            "Cardiology");
        AddSample(
            "practitioner-003",
            "PRAC-1003",
            active: false,
            "Amara",
            "Nwosu",
            AdministrativeGender.Female,
            "1991-04-22",
            "Pediatrics");
        AddSample(
            "practitioner-004",
            "PRAC-1004",
            active: true,
            "Maya",
            "Chen",
            AdministrativeGender.Female,
            "1988-08-19",
            "Laboratory medicine");
        AddSample(
            "practitioner-005",
            "PRAC-1005",
            active: true,
            "Ethan",
            "Brooks",
            AdministrativeGender.Male,
            "1980-02-11",
            "Pathology");
    }

    public Task<Practitioner?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _practitioners.TryGetValue(id, out var practitioner);
        return Task.FromResult(practitioner);
    }

    public Task<IReadOnlyCollection<Practitioner>> SearchAsync(
        PractitionerSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _practitioners.Values
            .Where(practitioner =>
                criteria is null ||
                (MatchesIdentifier(practitioner, criteria) &&
                 MatchesName(practitioner, criteria.Name) &&
                 (criteria.Active is null || practitioner.Active == criteria.Active)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Practitioner>>(results);
    }

    public Task<Practitioner> CreateAsync(
        Practitioner practitioner,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        practitioner.Id = Guid.NewGuid().ToString();
        _practitioners[practitioner.Id] = practitioner;
        return Task.FromResult(practitioner);
    }

    public Task<Practitioner?> UpdateAsync(
        string id,
        Practitioner practitioner,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_practitioners.ContainsKey(id))
            return Task.FromResult<Practitioner?>(null);

        practitioner.Id = id;
        _practitioners[id] = practitioner;
        return Task.FromResult<Practitioner?>(practitioner);
    }

    private void AddSample(
        string id,
        string identifierValue,
        bool active,
        string given,
        string family,
        AdministrativeGender gender,
        string birthDate,
        string qualification)
    {
        var practitioner = new Practitioner
        {
            Id = id,
            Active = active,
            Gender = gender,
            BirthDate = birthDate,
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/provider-id",
                    Value = identifierValue
                }
            ],
            Name =
            [
                new HumanName
                {
                    Use = HumanName.NameUse.Official,
                    Text = $"Dr. {given} {family}",
                    Family = family,
                    Given = [given]
                }
            ],
            Telecom =
            [
                new ContactPoint
                {
                    System = ContactPoint.ContactPointSystem.Email,
                    Value = $"{given.ToLowerInvariant()}.{family.ToLowerInvariant()}@example.org",
                    Use = ContactPoint.ContactPointUse.Work
                },
                new ContactPoint
                {
                    System = ContactPoint.ContactPointSystem.Phone,
                    Value = "+1-555-0100",
                    Use = ContactPoint.ContactPointUse.Work
                }
            ],
            Qualification =
            [
                new Practitioner.QualificationComponent
                {
                    Identifier =
                    [
                        new Identifier
                        {
                            System = "https://aroconnex.tech/qualification-id",
                            Value = $"{id}-qualification"
                        }
                    ],
                    Code = new CodeableConcept
                    {
                        Coding =
                        [
                            new Coding
                            {
                                System = "http://snomed.info/sct",
                                Code = qualification switch
                                {
                                    "Family medicine" => "394814009",
                                    "Cardiology" => "394579002",
                                    "Laboratory medicine" => "394914008",
                                    "Pathology" => "394593009",
                                    _ => "394806006"
                                },
                                Display = qualification
                            }
                        ],
                        Text = qualification
                    }
                }
            ]
        };

        _practitioners.TryAdd(id, practitioner);
    }

    private static bool MatchesIdentifier(
        Practitioner practitioner,
        PractitionerSearchCriteria criteria)
    {
        if (criteria.IdentifierSystem is null && criteria.IdentifierValue is null)
            return true;

        return practitioner.Identifier.Any(identifier =>
            (criteria.IdentifierSystem is null ||
             string.Equals(identifier.System, criteria.IdentifierSystem, StringComparison.Ordinal)) &&
            (criteria.IdentifierValue is null ||
             string.Equals(identifier.Value, criteria.IdentifierValue, StringComparison.Ordinal)));
    }

    private static bool MatchesName(Practitioner practitioner, string? search)
    {
        if (string.IsNullOrEmpty(search))
            return true;

        return practitioner.Name.Any(name =>
        {
            var fullNameParts = name.Given.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(name.Family))
                fullNameParts = fullNameParts.Append(name.Family);

            var fullName = string.Join(" ", fullNameParts);
            return MatchesString(name.Text, search) ||
                   MatchesString(name.Family, search) ||
                   name.Given.Any(given => MatchesString(given, search)) ||
                   MatchesString(fullName, search);
        });
    }

    private static bool MatchesString(string? value, string search)
    {
        return MedicationSearchMatcher.MatchesString(value, search);
    }
}
