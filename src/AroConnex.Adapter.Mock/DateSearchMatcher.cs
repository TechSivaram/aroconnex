using System.Globalization;
using AroConnex.Adapter.Abstractions;

namespace AroConnex.Adapter.Mock;

internal static class DateSearchMatcher
{
    public static bool Matches(
        DateSearchCriteria? criteria,
        DateTimeOffset? candidateStart,
        DateTimeOffset? candidateEnd)
    {
        if (criteria is null)
            return true;
        if (candidateStart is null && candidateEnd is null)
            return false;

        var overlaps =
            (candidateEnd is null || candidateEnd.Value >= criteria.Start) &&
            (candidateStart is null || candidateStart.Value < criteria.EndExclusive);

        return criteria.Operator switch
        {
            DateSearchOperator.Equal => overlaps,
            DateSearchOperator.NotEqual => !overlaps,
            DateSearchOperator.GreaterThan =>
                candidateStart is not null && candidateStart.Value >= criteria.EndExclusive,
            DateSearchOperator.GreaterThanOrEqual =>
                candidateEnd is null || candidateEnd.Value >= criteria.Start,
            DateSearchOperator.LessThan =>
                candidateEnd is not null && candidateEnd.Value < criteria.Start,
            DateSearchOperator.LessThanOrEqual =>
                candidateStart is null || candidateStart.Value < criteria.EndExclusive,
            DateSearchOperator.StartsAfter =>
                candidateStart is not null && candidateStart.Value >= criteria.EndExclusive,
            DateSearchOperator.EndsBefore =>
                candidateEnd is not null && candidateEnd.Value < criteria.Start,
            _ => false
        };
    }

    public static bool TryParseDate(
        string? value,
        out DateTimeOffset? date)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            !DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            date = null;
            return false;
        }

        date = parsed;
        return true;
    }
}
