using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockCoverageAdapter : ICoverageAdapter
{
    private const string StatusSystem = "http://hl7.org/fhir/fm-status";
    private readonly ConcurrentDictionary<string, Coverage> _coverages = new();

    public MockCoverageAdapter()
    {
        AddSample(
            "coverage-001",
            "COV-001",
            FinancialResourceStatusCodes.Active,
            "EHCPOL",
            "NORTHSTAR-GROUP",
            "0",
            "Patient/patient-001",
            "Patient/patient-001",
            "Patient/patient-001",
            "Organization/organization-001",
            "2025-01-01",
            "2025-12-31");
        AddSample(
            "coverage-002",
            "COV-002",
            FinancialResourceStatusCodes.Cancelled,
            "DENTAL",
            "WILLOWBEND-EMPLOYEES",
            "1",
            "Patient/patient-001",
            "RelatedPerson/relatedperson-001",
            "Patient/patient-001",
            "Organization/organization-002",
            "2024-01-01",
            "2024-12-31");
        AddSample(
            "coverage-003",
            "COV-003",
            FinancialResourceStatusCodes.Draft,
            "EHCPOL",
            "CLEARBROOK-PLAN",
            "0",
            "Patient/patient-001",
            "Patient/patient-001",
            "Organization/organization-001",
            "Organization/organization-003",
            "2025-06-01",
            null);
    }

    public Task<Coverage?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _coverages.TryGetValue(id, out var coverage);
        return Task.FromResult(coverage);
    }

    public Task<IReadOnlyCollection<Coverage>> SearchAsync(
        CoverageSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _coverages.Values
            .Where(coverage =>
                criteria is null ||
                (MatchesIdentifier(coverage, criteria) &&
                 MedicationSearchMatcher.MatchesReference(
                     coverage.Beneficiary?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     coverage.Beneficiary?.Reference,
                     criteria.BeneficiaryReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     coverage.Subscriber?.Reference,
                     criteria.SubscriberReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     coverage.PolicyHolder?.Reference,
                     criteria.PolicyHolderReference) &&
                 (criteria.PayorReference is null ||
                  coverage.Payor.Any(payor =>
                      MedicationSearchMatcher.MatchesReference(
                          payor.Reference,
                          criteria.PayorReference))) &&
                 MedicationSearchMatcher.MatchesToken(
                     coverage.Type,
                     criteria.TypeSystem,
                     criteria.TypeCode) &&
                 MedicationSearchMatcher.MatchesStatus(
                     coverage.Status?.ToString(),
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 (criteria.ClassTypeSystem is null && criteria.ClassTypeCode is null ||
                  coverage.Class.Any(coverageClass =>
                      MedicationSearchMatcher.MatchesToken(
                          coverageClass.Type,
                          criteria.ClassTypeSystem,
                          criteria.ClassTypeCode))) &&
                 (criteria.ClassValue is null ||
                  coverage.Class.Any(coverageClass =>
                      MatchesString(coverageClass.Value, criteria.ClassValue))) &&
                 MatchesString(coverage.Dependent, criteria.Dependent)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Coverage>>(results);
    }

    public Task<Coverage> CreateAsync(
        Coverage coverage,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        coverage.Id = Guid.NewGuid().ToString();
        _coverages[coverage.Id] = coverage;
        return Task.FromResult(coverage);
    }

    public Task<Coverage?> UpdateAsync(
        string id,
        Coverage coverage,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_coverages.ContainsKey(id))
            return Task.FromResult<Coverage?>(null);

        coverage.Id = id;
        _coverages[id] = coverage;
        return Task.FromResult<Coverage?>(coverage);
    }

    private static bool MatchesIdentifier(Coverage coverage, CoverageSearchCriteria criteria)
    {
        if (criteria.IdentifierSystem is null && criteria.IdentifierValue is null)
            return true;

        return coverage.Identifier.Any(identifier =>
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
        FinancialResourceStatusCodes status,
        string typeCode,
        string groupValue,
        string dependent,
        string beneficiaryReference,
        string subscriberReference,
        string policyHolderReference,
        string payorReference,
        string periodStart,
        string? periodEnd)
    {
        _coverages.TryAdd(id, new Coverage
        {
            Id = id,
            Identifier = [new Identifier("https://aroconnex.tech/coverage-id", identifierValue)],
            Status = status,
            Type = CodedConcept(
                "http://terminology.hl7.org/CodeSystem/v3-ActCode",
                typeCode,
                typeCode == "DENTAL" ? "Dental coverage" : "Health insurance policy"),
            PolicyHolder = new ResourceReference(policyHolderReference),
            Subscriber = new ResourceReference(subscriberReference),
            Beneficiary = new ResourceReference(beneficiaryReference),
            Dependent = dependent,
            Period = new Period { Start = periodStart, End = periodEnd },
            Payor = [new ResourceReference(payorReference)],
            Class = new List<Coverage.ClassComponent>
            {
                new Coverage.ClassComponent
                {
                    Type = CodedConcept(
                        "http://terminology.hl7.org/CodeSystem/coverage-class",
                        "group",
                        "Group"),
                    Value = groupValue,
                    Name = "Fictional employer group"
                },
                new Coverage.ClassComponent
                {
                    Type = CodedConcept(
                        "http://terminology.hl7.org/CodeSystem/coverage-class",
                        "plan",
                        "Plan"),
                    Value = $"{typeCode}-STANDARD",
                    Name = "Standard plan"
                }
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
