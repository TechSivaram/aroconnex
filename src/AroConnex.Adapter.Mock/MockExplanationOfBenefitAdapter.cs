using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockExplanationOfBenefitAdapter : IExplanationOfBenefitAdapter
{
    private const string StatusSystem = "http://hl7.org/fhir/fm-status";
    private readonly ConcurrentDictionary<string, ExplanationOfBenefit> _explanations = new();

    public MockExplanationOfBenefitAdapter()
    {
        AddSample(
            "explanationofbenefit-001",
            "EOB-001",
            ExplanationOfBenefit.ExplanationOfBenefitStatus.Active,
            ClaimProcessingCodes.Complete,
            "Patient/patient-001",
            "Organization/organization-001",
            "Practitioner/practitioner-001",
            "Location/location-001",
            "Claim/claim-001",
            "Coverage/coverage-001",
            "Encounter/encounter-001",
            "Device/device-001",
            "2025-01-20T10:00:00Z",
            "Processed and paid in full",
            125.00m);
        AddSample(
            "explanationofbenefit-002",
            "EOB-002",
            ExplanationOfBenefit.ExplanationOfBenefitStatus.Draft,
            ClaimProcessingCodes.Queued,
            "Patient/patient-001",
            "Organization/organization-002",
            "Organization/organization-002",
            "Location/location-002",
            "Claim/claim-002",
            "Coverage/coverage-002",
            "Encounter/encounter-002",
            "Device/device-002",
            "2025-02-25T13:15:00Z",
            "Pending additional information",
            0m);
        AddSample(
            "explanationofbenefit-003",
            "EOB-003",
            ExplanationOfBenefit.ExplanationOfBenefitStatus.Cancelled,
            ClaimProcessingCodes.Partial,
            "Patient/patient-001",
            "Organization/organization-003",
            "Practitioner/practitioner-002",
            "Location/location-001",
            "Claim/claim-003",
            "Coverage/coverage-003",
            "Encounter/encounter-001",
            "Device/device-003",
            "2025-03-10T09:45:00Z",
            "Partially adjudicated",
            35.00m);
    }

    public Task<ExplanationOfBenefit?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _explanations.TryGetValue(id, out var explanation);
        return Task.FromResult(explanation);
    }

    public Task<IReadOnlyCollection<ExplanationOfBenefit>> SearchAsync(
        ExplanationOfBenefitSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _explanations.Values
            .Where(explanation =>
                criteria is null ||
                (MatchesIdentifier(explanation, criteria) &&
                 MedicationSearchMatcher.MatchesReference(
                     explanation.Patient?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesStatus(
                     explanation.Status?.ToString(),
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 MedicationSearchMatcher.MatchesDate(explanation.Created, criteria.Created) &&
                 MedicationSearchMatcher.MatchesReference(
                     explanation.Provider?.Reference,
                     criteria.ProviderReference) &&
                 MatchesString(explanation.Disposition, criteria.Disposition) &&
                 (criteria.CareTeamReference is null ||
                  explanation.CareTeam.Any(careTeam =>
                      MedicationSearchMatcher.MatchesReference(
                          careTeam.Provider?.Reference,
                          criteria.CareTeamReference))) &&
                 MedicationSearchMatcher.MatchesReference(
                     explanation.Facility?.Reference,
                     criteria.FacilityReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     explanation.Claim?.Reference,
                     criteria.ClaimReference) &&
                 (criteria.EncounterReference is null ||
                  explanation.Item.Any(item =>
                      item.Encounter.Any(encounter =>
                          MedicationSearchMatcher.MatchesReference(
                              encounter.Reference,
                              criteria.EncounterReference))))))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<ExplanationOfBenefit>>(results);
    }

    public Task<ExplanationOfBenefit> CreateAsync(
        ExplanationOfBenefit explanationOfBenefit,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        explanationOfBenefit.Id = Guid.NewGuid().ToString();
        _explanations[explanationOfBenefit.Id] = explanationOfBenefit;
        return Task.FromResult(explanationOfBenefit);
    }

    public Task<ExplanationOfBenefit?> UpdateAsync(
        string id,
        ExplanationOfBenefit explanationOfBenefit,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_explanations.ContainsKey(id))
            return Task.FromResult<ExplanationOfBenefit?>(null);

        explanationOfBenefit.Id = id;
        _explanations[id] = explanationOfBenefit;
        return Task.FromResult<ExplanationOfBenefit?>(explanationOfBenefit);
    }

    private static bool MatchesIdentifier(
        ExplanationOfBenefit explanation,
        ExplanationOfBenefitSearchCriteria criteria)
    {
        if (criteria.IdentifierSystem is null && criteria.IdentifierValue is null)
            return true;

        return explanation.Identifier.Any(identifier =>
            (criteria.IdentifierSystem is null ||
             string.Equals(identifier.System, criteria.IdentifierSystem, StringComparison.Ordinal)) &&
            (criteria.IdentifierValue is null ||
             string.Equals(identifier.Value, criteria.IdentifierValue, StringComparison.Ordinal)));
    }

    private static bool MatchesString(string? value, string? search) =>
        search is null || value?.StartsWith(search, StringComparison.OrdinalIgnoreCase) == true;

    private void AddSample(
        string id,
        string identifierValue,
        ExplanationOfBenefit.ExplanationOfBenefitStatus status,
        ClaimProcessingCodes outcome,
        string patientReference,
        string insurerReference,
        string providerReference,
        string facilityReference,
        string claimReference,
        string coverageReference,
        string encounterReference,
        string deviceReference,
        string created,
        string disposition,
        decimal paymentAmount)
    {
        _explanations.TryAdd(id, new ExplanationOfBenefit
        {
            Id = id,
            Identifier = [new Identifier("https://aroconnex.tech/eob-id", identifierValue)],
            Status = status,
            Type = CodedConcept(
                "http://terminology.hl7.org/CodeSystem/claim-type",
                "professional",
                "Professional"),
            Use = ClaimUseCode.Claim,
            Patient = new ResourceReference(patientReference),
            Created = created,
            Insurer = new ResourceReference(insurerReference),
            Provider = new ResourceReference(providerReference),
            Facility = new ResourceReference(facilityReference),
            Claim = new ResourceReference(claimReference),
            Outcome = outcome,
            Disposition = disposition,
            CareTeam =
            [
                new ExplanationOfBenefit.CareTeamComponent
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
                new ExplanationOfBenefit.InsuranceComponent
                {
                    Focal = true,
                    Coverage = new ResourceReference(coverageReference)
                }
            ],
            Item =
            [
                new ExplanationOfBenefit.ItemComponent
                {
                    Sequence = 1,
                    ProductOrService = CodedConcept(
                        "http://www.ama-assn.org/go/cpt",
                        "99213",
                        "Office or other outpatient visit"),
                    Serviced = new Date(created[..10]),
                    Net = new Money { Value = paymentAmount, Currency = Money.Currencies.USD },
                    Encounter = [new ResourceReference(encounterReference)],
                    Udi = [new ResourceReference(deviceReference)],
                    Adjudication =
                    [
                        new ExplanationOfBenefit.AdjudicationComponent
                        {
                            Category = CodedConcept(
                                "http://terminology.hl7.org/CodeSystem/adjudication",
                                "benefit",
                                "Benefit amount"),
                            Amount = new Money { Value = paymentAmount, Currency = Money.Currencies.USD }
                        }
                    ]
                }
            ],
            Payment = new ExplanationOfBenefit.PaymentComponent
            {
                Date = created[..10],
                Amount = new Money { Value = paymentAmount, Currency = Money.Currencies.USD }
            }
        });
    }

    private static CodeableConcept CodedConcept(string system, string code, string display) =>
        new()
        {
            Coding = [new Coding(system, code, display)],
            Text = display
        };
}
