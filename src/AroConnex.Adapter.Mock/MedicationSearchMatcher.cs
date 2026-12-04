using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Mock;

internal static class MedicationSearchMatcher
{
    public static bool MatchesReference(string? actual, string? search)
    {
        return search is null ||
               string.Equals(NormalizeReference(actual), NormalizeReference(search), StringComparison.Ordinal);
    }

    public static bool MatchesReference(DataType? value, string? search)
    {
        return MatchesReference((value as ResourceReference)?.Reference, search);
    }

    public static bool MatchesToken(
        CodeableConcept? concept,
        string? system,
        string? code)
    {
        if (system is null && code is null)
            return true;

        return concept?.Coding.Any(coding =>
            (system is null || string.Equals(coding.System, system, StringComparison.Ordinal)) &&
            (code is null || string.Equals(coding.Code, code, StringComparison.Ordinal))) == true;
    }

    public static bool MatchesTokens(
        IEnumerable<CodeableConcept> concepts,
        string? system,
        string? code)
    {
        return system is null && code is null ||
               concepts.Any(concept => MatchesToken(concept, system, code));
    }

    public static bool MatchesCode(
        DataType? value,
        string? system,
        string? code)
    {
        return MatchesToken(value as CodeableConcept, system, code);
    }

    public static bool MatchesStatus(
        string? actual,
        string? actualSystem,
        string? searchSystem,
        string? searchCode)
    {
        return (searchSystem is null ||
                string.Equals(actualSystem, searchSystem, StringComparison.Ordinal)) &&
               (searchCode is null ||
                string.Equals(NormalizeCode(actual), NormalizeCode(searchCode), StringComparison.OrdinalIgnoreCase));
    }

    public static bool MatchesDate(DataType? value, DateSearchCriteria? search)
    {
        if (search is null)
            return true;

        return value switch
        {
            FhirDateTime dateTime when DateSearchMatcher.TryParseDate(dateTime.Value, out var date) =>
                DateSearchMatcher.Matches(search, date, date),
            Instant instant when DateSearchMatcher.TryParseDate(
                instant.Value?.ToString(),
                out var instantDate) =>
                DateSearchMatcher.Matches(search, instantDate, instantDate),
            Period period => DateSearchMatcher.Matches(
                search,
                ParseDate(period.Start),
                ParseDate(period.End)),
            Timing timing => timing.Event.Any(eventDate =>
                DateSearchMatcher.TryParseDate(eventDate, out var date) &&
                DateSearchMatcher.Matches(search, date, date)),
            _ => false
        };
    }

    public static bool MatchesDate(string? value, DateSearchCriteria? search)
    {
        if (search is null)
            return true;

        return DateSearchMatcher.TryParseDate(value, out var date) &&
               DateSearchMatcher.Matches(search, date, date);
    }

    private static DateTimeOffset? ParseDate(string? value)
    {
        return DateSearchMatcher.TryParseDate(value, out var date) ? date : null;
    }

    private static string? NormalizeReference(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
            return null;

        var segments = reference.Trim().TrimEnd('/').Split('/');
        return segments.Length >= 2
            ? $"{segments[^2]}/{segments[^1]}"
            : reference;
    }

    private static string NormalizeCode(string? code)
    {
        return code?.Replace("-", string.Empty, StringComparison.Ordinal) ?? string.Empty;
    }
}
