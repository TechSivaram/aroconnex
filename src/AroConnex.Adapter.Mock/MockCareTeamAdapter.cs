using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockCareTeamAdapter : ICareTeamAdapter
{
    private const string StatusSystem = "http://hl7.org/fhir/care-team-status";
    private readonly ConcurrentDictionary<string, CareTeam> _careTeams = new();

    public MockCareTeamAdapter()
    {
        AddSample(
            "careteam-001",
            CareTeam.CareTeamStatus.Active,
            "Northstar primary care team",
            "Patient/patient-001",
            "Encounter/encounter-001",
            "2025-01-01",
            "2025-06-30",
            "LA28865-6",
            "Longitudinal care-coordination focused care team",
            "careteam-001",
            ["Practitioner/practitioner-001", "Organization/organization-001"]);
        AddSample(
            "careteam-002",
            CareTeam.CareTeamStatus.Active,
            "Diabetes care coordination team",
            "Patient/patient-001",
            "Encounter/encounter-002",
            "2025-02-01",
            null,
            "LA27978-8",
            "Condition-focused care team",
            "careteam-002",
            ["Practitioner/practitioner-002", "Organization/organization-002"]);
        AddSample(
            "careteam-003",
            CareTeam.CareTeamStatus.Inactive,
            "Transitional care team",
            "Patient/patient-001",
            "Encounter/encounter-001",
            "2024-01-01",
            "2024-12-31",
            "LA27977-0",
            "Episode of care-focused care team",
            "careteam-003",
            ["Practitioner/practitioner-003", "Organization/organization-001"]);
    }

    public Task<CareTeam?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _careTeams.TryGetValue(id, out var careTeam);
        return Task.FromResult(careTeam);
    }

    public Task<IReadOnlyCollection<CareTeam>> SearchAsync(
        CareTeamSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _careTeams.Values
            .Where(careTeam =>
                criteria is null ||
                (MedicationSearchMatcher.MatchesReference(
                     careTeam.Subject?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     careTeam.Subject?.Reference,
                     criteria.SubjectReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     careTeam.Encounter?.Reference,
                     criteria.EncounterReference) &&
                 MedicationSearchMatcher.MatchesStatus(
                     careTeam.Status?.ToString(),
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 MedicationSearchMatcher.MatchesTokens(
                     careTeam.Category,
                     criteria.CategorySystem,
                     criteria.CategoryCode) &&
                 (criteria.ParticipantReference is null ||
                  careTeam.Participant.Any(participant =>
                      MedicationSearchMatcher.MatchesReference(
                          participant.Member?.Reference,
                          criteria.ParticipantReference))) &&
                 MedicationSearchMatcher.MatchesDate(careTeam.Period, criteria.Date) &&
                 MatchesIdentifier(
                     careTeam.Identifier,
                     criteria.IdentifierSystem,
                     criteria.IdentifierValue)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<CareTeam>>(results);
    }

    public Task<CareTeam> CreateAsync(CareTeam careTeam, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        careTeam.Id = Guid.NewGuid().ToString();
        _careTeams[careTeam.Id] = careTeam;
        return Task.FromResult(careTeam);
    }

    public Task<CareTeam?> UpdateAsync(
        string id,
        CareTeam careTeam,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_careTeams.ContainsKey(id))
            return Task.FromResult<CareTeam?>(null);

        careTeam.Id = id;
        _careTeams[id] = careTeam;
        return Task.FromResult<CareTeam?>(careTeam);
    }

    private static bool MatchesIdentifier(
        IEnumerable<Identifier> identifiers,
        string? system,
        string? value)
    {
        if (system is null && value is null)
            return true;

        return identifiers.Any(identifier =>
            (system is null || string.Equals(identifier.System, system, StringComparison.Ordinal)) &&
            (value is null || string.Equals(identifier.Value, value, StringComparison.Ordinal)));
    }

    private void AddSample(
        string id,
        CareTeam.CareTeamStatus status,
        string name,
        string subjectReference,
        string encounterReference,
        string periodStart,
        string? periodEnd,
        string categoryCode,
        string categoryDisplay,
        string identifierValue,
        IReadOnlyCollection<string> participants)
    {
        _careTeams.TryAdd(id, new CareTeam
        {
            Id = id,
            Status = status,
            Name = name,
            Subject = new ResourceReference(subjectReference),
            Encounter = new ResourceReference(encounterReference),
            Period = new Period { Start = periodStart, End = periodEnd },
            Identifier =
            [
                new Identifier
                {
                    System = "https://aroconnex.tech/care-team-id",
                    Value = identifierValue
                }
            ],
            Category =
            [
                new CodeableConcept
                {
                    Coding = [new Coding("http://loinc.org", categoryCode, categoryDisplay)],
                    Text = categoryDisplay
                }
            ],
            Participant = participants.Select((reference, index) =>
                new CareTeam.ParticipantComponent
                {
                    Role =
                    [
                        new CodeableConcept
                        {
                            Text = index == 0 ? "Care coordinator" : "Care team organization"
                        }
                    ],
                    Member = new ResourceReference(reference)
                }).ToList()
        });
    }
}
