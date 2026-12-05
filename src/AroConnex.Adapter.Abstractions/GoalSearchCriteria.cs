namespace AroConnex.Adapter.Abstractions;

public sealed record GoalSearchCriteria(
    string? PatientReference = null,
    string? SubjectReference = null,
    string? LifecycleStatusSystem = null,
    string? LifecycleStatusCode = null,
    string? AchievementStatusSystem = null,
    string? AchievementStatusCode = null,
    string? CategorySystem = null,
    string? CategoryCode = null,
    DateSearchCriteria? TargetDate = null,
    DateSearchCriteria? StartDate = null);
