using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockCarePlanAdapter : ICarePlanAdapter
{
    private const string StatusSystem = "http://hl7.org/fhir/request-status";
    private const string IntentSystem = "http://hl7.org/fhir/request-intent";
    private readonly ConcurrentDictionary<string, CarePlan> _carePlans = new();

    public MockCarePlanAdapter()
    {
        AddSample(
            "careplan-001",
            RequestStatus.Active,
            CarePlan.CarePlanIntent.Plan,
            "Patient/patient-001",
            "Encounter/encounter-001",
            "2025-01-01",
            "2025-06-30",
            "goal-001",
            "Disease management",
            "73211009",
            "Diabetes mellitus",
            "Practitioner/practitioner-001");
        AddSample(
            "careplan-002",
            RequestStatus.Active,
            CarePlan.CarePlanIntent.Plan,
            "Patient/patient-001",
            "Encounter/encounter-002",
            "2025-02-01",
            "2025-12-31",
            "goal-002",
            "Wellness",
            "229065009",
            "Exercise therapy",
            "Practitioner/practitioner-002",
            "careplan-001");
        AddSample(
            "careplan-003",
            RequestStatus.OnHold,
            CarePlan.CarePlanIntent.Plan,
            "Patient/patient-001",
            "Encounter/encounter-001",
            "2025-03-01",
            null,
            "goal-003",
            "Treatment",
            "225358003",
            "Patient education",
            "Organization/organization-001");
    }

    public Task<CarePlan?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _carePlans.TryGetValue(id, out var carePlan);
        return Task.FromResult(carePlan);
    }

    public Task<IReadOnlyCollection<CarePlan>> SearchAsync(
        CarePlanSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _carePlans.Values
            .Where(carePlan =>
                criteria is null ||
                (MedicationSearchMatcher.MatchesReference(
                     carePlan.Subject?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     carePlan.Subject?.Reference,
                     criteria.SubjectReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     carePlan.Encounter?.Reference,
                     criteria.EncounterReference) &&
                 MedicationSearchMatcher.MatchesStatus(
                     carePlan.Status?.ToString(),
                     StatusSystem,
                     criteria.StatusSystem,
                     criteria.StatusCode) &&
                 MedicationSearchMatcher.MatchesStatus(
                     carePlan.Intent?.ToString(),
                     IntentSystem,
                     criteria.IntentSystem,
                     criteria.IntentCode) &&
                 MedicationSearchMatcher.MatchesTokens(
                     carePlan.Category,
                     criteria.CategorySystem,
                     criteria.CategoryCode) &&
                 MedicationSearchMatcher.MatchesDate(carePlan.Period, criteria.Date) &&
                 (criteria.GoalReference is null ||
                  carePlan.Goal.Any(goal =>
                      MedicationSearchMatcher.MatchesReference(goal.Reference, criteria.GoalReference))) &&
                 (criteria.ActivityCodeSystem is null && criteria.ActivityCode is null ||
                  carePlan.Activity.Any(activity =>
                      MedicationSearchMatcher.MatchesToken(
                          activity.Detail?.Code,
                          criteria.ActivityCodeSystem,
                          criteria.ActivityCode))) &&
                 (criteria.ActivityDate is null ||
                  carePlan.Activity.Any(activity =>
                      MedicationSearchMatcher.MatchesDate(
                          activity.Detail?.Scheduled,
                          criteria.ActivityDate))) &&
                 (criteria.PerformerReference is null ||
                  carePlan.Activity.Any(activity =>
                      activity.Detail?.Performer.Any(performer =>
                          MedicationSearchMatcher.MatchesReference(
                              performer.Reference,
                              criteria.PerformerReference)) == true)) &&
                 (criteria.PartOfReference is null ||
                  carePlan.PartOf.Any(parent =>
                      MedicationSearchMatcher.MatchesReference(
                          parent.Reference,
                          criteria.PartOfReference)))))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<CarePlan>>(results);
    }

    public Task<CarePlan> CreateAsync(CarePlan carePlan, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        carePlan.Id = Guid.NewGuid().ToString();
        _carePlans[carePlan.Id] = carePlan;
        return Task.FromResult(carePlan);
    }

    public Task<CarePlan?> UpdateAsync(
        string id,
        CarePlan carePlan,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_carePlans.ContainsKey(id))
            return Task.FromResult<CarePlan?>(null);

        carePlan.Id = id;
        _carePlans[id] = carePlan;
        return Task.FromResult<CarePlan?>(carePlan);
    }

    private void AddSample(
        string id,
        RequestStatus status,
        CarePlan.CarePlanIntent intent,
        string subjectReference,
        string encounterReference,
        string periodStart,
        string? periodEnd,
        string goalId,
        string category,
        string activityCode,
        string activityDisplay,
        string performerReference,
        string? partOfId = null)
    {
        _carePlans.TryAdd(id, new CarePlan
        {
            Id = id,
            Status = status,
            Intent = intent,
            Category =
            [
                new CodeableConcept
                {
                    Coding = [new Coding("http://snomed.info/sct", "734163000", "Care plan")],
                    Text = category
                }
            ],
            Subject = new ResourceReference(subjectReference),
            Encounter = new ResourceReference(encounterReference),
            Period = new Period { Start = periodStart, End = periodEnd },
            Goal = [new ResourceReference($"Goal/{goalId}")],
            PartOf = partOfId is null ? [] : [new ResourceReference($"CarePlan/{partOfId}")],
            Activity =
            [
                new CarePlan.ActivityComponent
                {
                    Detail = new CarePlan.DetailComponent
                    {
                        Code = CodedConcept("http://snomed.info/sct", activityCode, activityDisplay),
                        Scheduled = new FhirDateTime(periodStart),
                        Performer = [new ResourceReference(performerReference)],
                        Description = $"Fictional care plan activity: {activityDisplay}."
                    }
                }
            ],
            Title = $"{category} care plan",
            Description = $"Fictional {category.ToLowerInvariant()} care plan."
        });
    }

    private static CodeableConcept CodedConcept(string system, string code, string display) =>
        new()
        {
            Coding = [new Coding(system, code, display)],
            Text = display
        };
}
