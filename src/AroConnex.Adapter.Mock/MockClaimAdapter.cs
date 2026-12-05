using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockClaimAdapter : IClaimAdapter
{
    private const string StatusSystem = "http://hl7.org/fhir/fm-status";
    private const string UseSystem = "http://hl7.org/fhir/claim-use";
    private readonly ConcurrentDictionary<string, Claim> _claims = new();

    public MockClaimAdapter()
    {
        AddSample(
            "claim-001",
            "CLM-001",
            FinancialResourceStatusCodes.Active,
            ClaimUseCode.Claim,
            "professional",
            "Patient/patient-001",
            "Organization/organization-001",
            "Practitioner/practitioner-001",
            "normal",
            "Encounter/encounter-001",
            "Location/location-001",
            "Device/device-001",
            "Coverage/coverage-001",
            "Procedure/procedure-001",
            "2025-01-15T12:00:00Z",
            125.00m);
        AddSample(
            "claim-002",
            "CLM-002",
            FinancialResourceStatusCodes.Draft,
            ClaimUseCode.Preauthorization,
            "institutional",
            "Patient/patient-001",
            "Organization/organization-002",
            "Organization/organization-002",
            "stat",
            "Encounter/encounter-002",
            "Location/location-002",
            "Device/device-002",
            "Coverage/coverage-002",
            "Procedure/procedure-002",
            "2025-02-20T14:00:00Z",
            480.00m);
        AddSample(
            "claim-003",
            "CLM-003",
            FinancialResourceStatusCodes.Cancelled,
            ClaimUseCode.Predetermination,
            "pharmacy",
            "Patient/patient-001",
            "Organization/organization-003",
            "Practitioner/practitioner-002",
            "normal",
            "Encounter/encounter-001",
            "Location/location-001",
            "Device/device-003",
            "Coverage/coverage-003",
            "Procedure/procedure-003",
            "2025-03-05T09:30:00Z",
            42.50m);
    }

    public Task<Claim?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _claims.TryGetValue(id, out var claim);
        return Task.FromResult(claim);
    }

    public Task<IReadOnlyCollection<Claim>> SearchAsync(
        ClaimSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _claims.Values
            .Where(claim =>
                criteria is null ||
                (MatchesIdentifier(claim, criteria) &&
                 MedicationSearchMatcher.MatchesReference(
                     claim.Patient?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesStatus(
                     claim.Status?.ToString(),
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 MedicationSearchMatcher.MatchesStatus(
                     claim.Use?.ToString(),
                     UseSystem,
                     criteria.UseSystem,
                     criteria.UseCode) &&
                 MedicationSearchMatcher.MatchesDate(claim.Created, criteria.Created) &&
                 MedicationSearchMatcher.MatchesReference(
                     claim.Insurer?.Reference,
                     criteria.InsurerReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     claim.Provider?.Reference,
                     criteria.ProviderReference) &&
                 MedicationSearchMatcher.MatchesToken(
                     claim.Priority,
                     criteria.PrioritySystem,
                     criteria.PriorityCode) &&
                 (criteria.EncounterReference is null ||
                  claim.Item.Any(item =>
                      item.Encounter.Any(encounter =>
                          MedicationSearchMatcher.MatchesReference(
                              encounter.Reference,
                              criteria.EncounterReference)))) &&
                 (criteria.CareTeamReference is null ||
                  claim.CareTeam.Any(careTeam =>
                      MedicationSearchMatcher.MatchesReference(
                          careTeam.Provider?.Reference,
                          criteria.CareTeamReference))) &&
                 MedicationSearchMatcher.MatchesReference(
                     claim.Facility?.Reference,
                     criteria.FacilityReference) &&
                 (criteria.ItemUdiReference is null ||
                  claim.Item.Any(item =>
                      item.Udi.Any(udi =>
                          MedicationSearchMatcher.MatchesReference(
                              udi.Reference,
                              criteria.ItemUdiReference))))))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Claim>>(results);
    }

    public Task<Claim> CreateAsync(
        Claim claim,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        claim.Id = Guid.NewGuid().ToString();
        _claims[claim.Id] = claim;
        return Task.FromResult(claim);
    }

    public Task<Claim?> UpdateAsync(
        string id,
        Claim claim,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_claims.ContainsKey(id))
            return Task.FromResult<Claim?>(null);

        claim.Id = id;
        _claims[id] = claim;
        return Task.FromResult<Claim?>(claim);
    }

    private static bool MatchesIdentifier(Claim claim, ClaimSearchCriteria criteria)
    {
        if (criteria.IdentifierSystem is null && criteria.IdentifierValue is null)
            return true;

        return claim.Identifier.Any(identifier =>
            (criteria.IdentifierSystem is null ||
             string.Equals(identifier.System, criteria.IdentifierSystem, StringComparison.Ordinal)) &&
            (criteria.IdentifierValue is null ||
             string.Equals(identifier.Value, criteria.IdentifierValue, StringComparison.Ordinal)));
    }

    private void AddSample(
        string id,
        string identifierValue,
        FinancialResourceStatusCodes status,
        ClaimUseCode use,
        string claimType,
        string patientReference,
        string insurerReference,
        string providerReference,
        string priority,
        string encounterReference,
        string facilityReference,
        string deviceReference,
        string coverageReference,
        string procedureReference,
        string created,
        decimal total)
    {
        _claims.TryAdd(id, new Claim
        {
            Id = id,
            Identifier = [new Identifier("https://aroconnex.tech/claim-id", identifierValue)],
            Status = status,
            Type = CodedConcept(
                "http://terminology.hl7.org/CodeSystem/claim-type",
                claimType,
                $"{claimType} claim"),
            Use = use,
            Patient = new ResourceReference(patientReference),
            BillablePeriod = new Period { Start = created[..10], End = created[..10] },
            Created = created,
            Insurer = new ResourceReference(insurerReference),
            Provider = new ResourceReference(providerReference),
            Priority = CodedConcept(
                "http://terminology.hl7.org/CodeSystem/processpriority",
                priority,
                priority == "stat" ? "Urgent" : "Normal"),
            Facility = new ResourceReference(facilityReference),
            CareTeam =
            [
                new Claim.CareTeamComponent
                {
                    Sequence = 1,
                    Provider = new ResourceReference(providerReference),
                    Role = CodedConcept(
                        "http://terminology.hl7.org/CodeSystem/claimcareteamrole",
                        "primary",
                        "Primary provider")
                }
            ],
            Insurance =
            [
                new Claim.InsuranceComponent
                {
                    Sequence = 1,
                    Focal = true,
                    Coverage = new ResourceReference(coverageReference)
                }
            ],
            Diagnosis =
            [
                new Claim.DiagnosisComponent
                {
                    Sequence = 1,
                    Diagnosis = CodedConcept(
                        "http://snomed.info/sct",
                        "44054006",
                        "Diabetes mellitus type 2")
                }
            ],
            Procedure =
            [
                new Claim.ProcedureComponent
                {
                    Sequence = 1,
                    Date = created[..10],
                    Procedure = new ResourceReference(procedureReference)
                }
            ],
            Item =
            [
                new Claim.ItemComponent
                {
                    Sequence = 1,
                    ProductOrService = CodedConcept(
                        "http://www.ama-assn.org/go/cpt",
                        "99213",
                        "Office or other outpatient visit"),
                    Serviced = new Date(created[..10]),
                    UnitPrice = new Money { Value = total, Currency = Money.Currencies.USD },
                    Net = new Money { Value = total, Currency = Money.Currencies.USD },
                    Encounter = [new ResourceReference(encounterReference)],
                    Udi = [new ResourceReference(deviceReference)]
                }
            ],
            Total = new Money { Value = total, Currency = Money.Currencies.USD }
        });
    }

    private static CodeableConcept CodedConcept(string system, string code, string display) =>
        new()
        {
            Coding = [new Coding(system, code, display)],
            Text = display
        };
}
