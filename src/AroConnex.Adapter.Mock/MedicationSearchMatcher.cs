using System.Globalization;
using System.Text;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Hl7.Fhir.Utility;

namespace AroConnex.Adapter.Mock;

internal static class MedicationSearchMatcher
{
    private static readonly long MaxExclusiveUtcTicks = DateTime.MaxValue.Ticks + 1;

    public static bool MatchesReference(string? actual, string? search)
    {
        return search is null ||
               string.Equals(NormalizeReference(actual), NormalizeReference(search), StringComparison.Ordinal);
    }

    public static bool MatchesReference(DataType? value, string? search)
    {
        return MatchesReference((value as ResourceReference)?.Reference, search);
    }

    public static bool MatchesString(string? actual, string? search)
    {
        // FHIR search parameters with an empty value are ignored.
        if (string.IsNullOrEmpty(search))
            return true;
        if (actual is null)
            return false;

        var normalizedSearch = NormalizeString(search);
        return normalizedSearch.Length > 0 &&
               NormalizeString(actual).StartsWith(normalizedSearch, StringComparison.Ordinal);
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
        if (searchSystem is null && searchCode is null)
            return true;

        if (actual is null)
            return false;

        return (searchSystem is null ||
                string.Equals(actualSystem, searchSystem, StringComparison.Ordinal)) &&
               (searchCode is null ||
                string.Equals(actual, searchCode, StringComparison.Ordinal));
    }

    public static bool MatchesStatus<TEnum>(
        TEnum? actual,
        string? actualSystem,
        string? searchSystem,
        string? searchCode)
        where TEnum : struct, Enum
    {
        return MatchesStatus(
            EnumUtility.GetLiteral(actual),
            actualSystem,
            searchSystem,
            searchCode);
    }

    public static bool MatchesDate(DataType? value, DateSearchCriteria? search)
    {
        if (search is null)
            return true;

        return value switch
        {
            FhirDateTime dateTime when DateSearchMatcher.TryParseDateRange(dateTime.Value, out var range) =>
                DateSearchMatcher.Matches(search, range),
            Instant instant when DateSearchMatcher.TryParseDateRange(
                instant.Value?.ToString("O", CultureInfo.InvariantCulture),
                out var instantRange) =>
                DateSearchMatcher.Matches(search, AsInstantRange(instantRange)),
            Period period => DateSearchMatcher.Matches(search, DateSearchMatcher.ParsePeriod(period)),
            Timing timing => DateSearchMatcher.Matches(search, GetTimingRange(timing)),
            _ => false
        };
    }

    public static bool MatchesDate(string? value, DateSearchCriteria? search)
    {
        if (search is null)
            return true;

        return DateSearchMatcher.TryParseDateRange(value, out var range) &&
               DateSearchMatcher.Matches(search, range);
    }

    private static DateSearchRange? GetTimingRange(Timing timing)
    {
        var ranges = new List<DateSearchRange>();

        foreach (var eventValue in timing.Event)
        {
            if (DateSearchMatcher.TryParseDateRange(eventValue, out var range) && range is not null)
                ranges.Add(range);
        }

        if (timing.Repeat?.Bounds is Period bounds)
        {
            var boundsRange = DateSearchMatcher.ParsePeriod(bounds);
            if (boundsRange is not null)
                ranges.Add(boundsRange);
        }

        if (ranges.Count == 0)
            return null;

        var start = ranges.Any(range => range.Start is null)
            ? null
            : ranges.Min(range => range.Start);
        long? startUtcTicks = ranges.Any(range => range.Start is null)
            ? null
            : ranges.Min(range => range.StartUtcTicks ?? range.Start!.Value.UtcDateTime.Ticks);
        var endIsUnbounded = ranges.Any(range => range.EndIsUnbounded);
        var end = ranges.Any(range => range.EndExclusive is null)
            ? null
            : ranges.Max(range => range.EndExclusive);
        long? endExclusiveUtcTicks = endIsUnbounded
            ? null
            : ranges.Max(range =>
                range.EndExclusiveUtcTicks ??
                range.EndExclusive?.UtcDateTime.Ticks ??
                MaxExclusiveUtcTicks);

        return new DateSearchRange(start, end, endIsUnbounded)
        {
            StartUtcTicks = startUtcTicks,
            EndExclusiveUtcTicks = endExclusiveUtcTicks
        };
    }

    private static DateSearchRange? AsInstantRange(DateSearchRange? range)
    {
        if (range?.Start is not DateTimeOffset start)
            return null;

        DateTimeOffset? end;
        try
        {
            end = start.AddTicks(1);
        }
        catch (ArgumentOutOfRangeException)
        {
            end = null;
        }

        var startUtcTicks = range.StartUtcTicks ?? start.UtcDateTime.Ticks;
        var endUtcTicks = startUtcTicks + 1;

        return new DateSearchRange(start, end)
        {
            StartUtcTicks = startUtcTicks,
            EndExclusiveUtcTicks = endUtcTicks
        };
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

    private static string NormalizeString(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormD).ToUpperInvariant();
        var result = new StringBuilder(normalized.Length);
        var pendingSpace = false;

        for (var index = 0; index < normalized.Length; index++)
        {
            var character = normalized[index];
            var category = CharUnicodeInfo.GetUnicodeCategory(normalized, index);
            if (category is UnicodeCategory.NonSpacingMark or
                UnicodeCategory.SpacingCombiningMark or
                UnicodeCategory.EnclosingMark)
            {
                continue;
            }

            if (char.IsPunctuation(character))
                continue;

            if (char.IsWhiteSpace(character))
            {
                pendingSpace = result.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                result.Append(' ');
                pendingSpace = false;
            }

            result.Append(character);
        }

        return result.ToString();
    }
}
