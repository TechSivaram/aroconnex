using System.Collections.Concurrent;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Adapter.Mock;

public class MockGoalAdapter : IGoalAdapter
{
    private const string LifecycleStatusSystem = "http://hl7.org/fhir/goal-status";
    private readonly ConcurrentDictionary<string, Goal> _goals = new();

    public MockGoalAdapter()
    {
        AddSample(
            "goal-001",
            Goal.GoalLifecycleStatus.Active,
            "in-progress",
            "Weight management",
            "Patient/patient-001",
            "2025-01-01",
            "2025-06-30",
            "Dietary");
        AddSample(
            "goal-002",
            Goal.GoalLifecycleStatus.Active,
            "improving",
            "Increase weekly physical activity",
            "Patient/patient-001",
            "2025-02-01",
            "2025-12-31",
            "Behavioral");
        AddSample(
            "goal-003",
            Goal.GoalLifecycleStatus.Completed,
            "achieved",
            "Complete an annual wellness review",
            "Patient/patient-001",
            "2024-01-01",
            "2024-12-31",
            "Wellness");
    }

    public Task<Goal?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _goals.TryGetValue(id, out var goal);
        return Task.FromResult(goal);
    }

    public Task<IReadOnlyCollection<Goal>> SearchAsync(
        GoalSearchCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var results = _goals.Values
            .Where(goal =>
                criteria is null ||
                (MedicationSearchMatcher.MatchesReference(
                     goal.Subject?.Reference,
                     criteria.PatientReference) &&
                 MedicationSearchMatcher.MatchesReference(
                     goal.Subject?.Reference,
                     criteria.SubjectReference) &&
                 MedicationSearchMatcher.MatchesStatus(
                     goal.LifecycleStatus?.ToString(),
                     LifecycleStatusSystem,
                     criteria.LifecycleStatusSystem,
                     criteria.LifecycleStatusCode) &&
                 MedicationSearchMatcher.MatchesToken(
                     goal.AchievementStatus,
                     criteria.AchievementStatusSystem,
                     criteria.AchievementStatusCode) &&
                 MedicationSearchMatcher.MatchesTokens(
                     goal.Category,
                     criteria.CategorySystem,
                     criteria.CategoryCode) &&
                 (criteria.TargetDate is null ||
                  goal.Target.Any(target =>
                      MedicationSearchMatcher.MatchesDate(target.Due, criteria.TargetDate))) &&
                 MedicationSearchMatcher.MatchesDate(goal.Start, criteria.StartDate)))
            .ToList();

        return Task.FromResult<IReadOnlyCollection<Goal>>(results);
    }

    public Task<Goal> CreateAsync(Goal goal, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        goal.Id = Guid.NewGuid().ToString();
        _goals[goal.Id] = goal;
        return Task.FromResult(goal);
    }

    public Task<Goal?> UpdateAsync(
        string id,
        Goal goal,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_goals.ContainsKey(id))
            return Task.FromResult<Goal?>(null);

        goal.Id = id;
        _goals[id] = goal;
        return Task.FromResult<Goal?>(goal);
    }

    private void AddSample(
        string id,
        Goal.GoalLifecycleStatus lifecycleStatus,
        string achievementStatus,
        string description,
        string subjectReference,
        string start,
        string targetDate,
        string category)
    {
        _goals.TryAdd(id, new Goal
        {
            Id = id,
            LifecycleStatus = lifecycleStatus,
            AchievementStatus = CodedConcept(
                "http://terminology.hl7.org/CodeSystem/goal-achievement",
                achievementStatus,
                achievementStatus.Replace('-', ' ')),
            Category =
            [
                CodedConcept(
                    "http://terminology.hl7.org/CodeSystem/goal-category",
                    category.ToLowerInvariant(),
                    category)
            ],
            Description = new CodeableConcept { Text = description },
            Subject = new ResourceReference(subjectReference),
            Start = new FhirDateTime(start),
            StatusDate = start,
            Target =
            [
                new Goal.TargetComponent
                {
                    Measure = CodedConcept("http://loinc.org", "29463-7", "Body weight"),
                    Detail = new Quantity { Value = 75, Unit = "kg", System = "http://unitsofmeasure.org", Code = "kg" },
                    Due = new FhirDateTime(targetDate)
                }
            ]
        });
    }

    private static CodeableConcept CodedConcept(string system, string code, string display) =>
        new()
        {
            Coding = [new Coding(system, code, display)],
            Text = display
        };
}
