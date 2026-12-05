
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;

namespace AroConnex.Adapter.Mock;

internal static class DateSearchMatcher
{
    private static readonly long MaxExclusiveUtcTicks = DateTime.MaxValue.Ticks + 1;

    public static bool Matches(DateSearchCriteria? criteria, DateSearchRange? candidate)
    {
        if (criteria is null)
            return true;

        if (candidate is null)
            return false;

        var criteriaStart = criteria.StartUtcTicks ?? criteria.Start.UtcDateTime.Ticks;

        var criteriaEnd = criteria.EndExclusiveUtcTicks ??
                          criteria.EndExclusive?.UtcDateTime.Ticks ??
                          MaxExclusiveUtcTicks;

        var candidateStart = candidate.StartUtcTicks ??
                             candidate.Start?.UtcDateTime.Ticks;

        var candidateEnd = candidate.EndExclusiveUtcTicks ??
                           candidate.EndExclusive?.UtcDateTime.Ticks ??
                           MaxExclusiveUtcTicks;

        var contained =
            candidateStart is not null &&
            candidateStart.Value >= criteriaStart &&
            !candidate.EndIsUnbounded &&
            candidateEnd <= criteriaEnd;

        return criteria.Operator switch
        {
            DateSearchOperator.Equal => contained,

            DateSearchOperator.NotEqual => !contained,

            // Target overlaps the range above the search range.
            DateSearchOperator.GreaterThan =>
                candidate.EndIsUnbounded || candidateEnd > criteriaEnd,

            // GreaterThan, or target fully contained in search range.
            DateSearchOperator.GreaterThanOrEqual =>
                contained ||
                candidate.EndIsUnbounded ||
                candidateEnd > criteriaEnd,

            // Target overlaps the range below the search range.
            DateSearchOperator.LessThan =>
                candidateStart is null || candidateStart.Value < criteriaStart,

            // LessThan, or target fully contained in search range.
            DateSearchOperator.LessThanOrEqual =>
                contained ||
                candidateStart is null ||
                candidateStart.Value < criteriaStart,

            // Target starts at or after the end of search range.
            DateSearchOperator.StartsAfter =>
                candidateStart is not null &&
                candidateStart.Value >= criteriaEnd,

            // Target ends at or before the start of search range.
            DateSearchOperator.EndsBefore =>
                !candidate.EndIsUnbounded &&
                candidateEnd <= criteriaStart,

            _ => false
        };
    }

    public static bool TryParseDateRange(
        string? value,
        out DateSearchRange? range)
    {
        return DateSearchRangeParser.TryParse(value, out range);
    }

    public static DateSearchRange? ParsePeriod(Period period)
    {
        DateTimeOffset? start = null;
        DateTimeOffset? end = null;

        long? startUtcTicks = null;
        long? endExclusiveUtcTicks = null;

        var endIsUnbounded = string.IsNullOrEmpty(period.End);

        if (!string.IsNullOrEmpty(period.Start))
        {
            if (!TryParseDateRange(period.Start, out var startRange) ||
                startRange?.Start is not DateTimeOffset parsedStart)
            {
                return null;
            }

            start = parsedStart;

            startUtcTicks =
                startRange.StartUtcTicks ??
                parsedStart.UtcDateTime.Ticks;
        }

        if (!string.IsNullOrEmpty(period.End))
        {
            if (!TryParseDateRange(period.End, out var endRange) ||
                endRange?.Start is not DateTimeOffset)
            {
                return null;
            }

            end = endRange.EndExclusive;

            endExclusiveUtcTicks =
                endRange.EndExclusiveUtcTicks ??
                endRange.EndExclusive?.UtcDateTime.Ticks ??
                MaxExclusiveUtcTicks;
        }

        if (startUtcTicks is long startTicks &&
            endExclusiveUtcTicks is long endTicks &&
            startTicks >= endTicks)
        {
            return null;
        }

        return new DateSearchRange(start, end, endIsUnbounded)
        {
            StartUtcTicks = startUtcTicks,
            EndExclusiveUtcTicks = endExclusiveUtcTicks
        };
    }
}
