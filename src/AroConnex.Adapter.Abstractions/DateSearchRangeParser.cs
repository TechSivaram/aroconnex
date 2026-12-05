using System.Globalization;
using System.Text.RegularExpressions;

namespace AroConnex.Adapter.Abstractions;

public sealed record DateSearchRange(
    DateTimeOffset? Start,
    DateTimeOffset? EndExclusive,
    bool EndIsUnbounded = false)
{
    public long? StartUtcTicks { get; init; }
    public long? EndExclusiveUtcTicks { get; init; }
}

public static class DateSearchRangeParser
{
    private static readonly Regex YearMonthPattern = new(
        @"^(?<year>\d{4})-(?<month>\d{2})$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex DatePattern = new(
        @"^(?<year>\d{4})-(?<month>\d{2})-(?<day>\d{2})$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex DateTimePattern = new(
        @"^(?<year>\d{4})-(?<month>\d{2})-(?<day>\d{2})T(?<hour>\d{2}):(?<minute>\d{2})(?::(?<second>\d{2})(?:\.(?<fraction>\d{1,7}))?)?(?<zone>Z|[+-]\d{2}:\d{2})?$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool TryParse(string? value, out DateSearchRange? range)
    {
        range = null;
        if (string.IsNullOrEmpty(value))
            return false;

        if (value.Length == 4 &&
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var year) &&
            year is >= 1 and <= 9999)
        {
            var daysInYear = DateTime.IsLeapYear(year) ? 366 : 365;
            return TryCreateDateRange(year, 1, 1, daysInYear, out range);
        }

        var monthMatch = YearMonthPattern.Match(value);
        if (monthMatch.Success &&
            TryGetInt(monthMatch, "year", out year) &&
            TryGetInt(monthMatch, "month", out var month) &&
            year is >= 1 and <= 9999 &&
            month is >= 1 and <= 12)
        {
            var daysInMonth = DateTime.DaysInMonth(year, month);
            return TryCreateDateRange(year, month, 1, daysInMonth, out range);
        }

        var dateMatch = DatePattern.Match(value);
        if (dateMatch.Success &&
            TryGetDateComponents(dateMatch, out var dateYear, out var dateMonth, out var day))
        {
            return TryCreateDateRange(dateYear, dateMonth, day, 1, out range);
        }

        var dateTimeMatch = DateTimePattern.Match(value);
        if (!dateTimeMatch.Success ||
            !TryGetDateComponents(dateTimeMatch, out dateYear, out dateMonth, out day) ||
            !TryGetInt(dateTimeMatch, "hour", out var hour) ||
            !TryGetInt(dateTimeMatch, "minute", out var minute))
        {
            return false;
        }

        var hasSeconds = TryGetInt(dateTimeMatch, "second", out var second);
        if (!hasSeconds)
            second = 0;

        DateTime localDateTime;
        try
        {
            localDateTime = new DateTime(
                dateYear,
                dateMonth,
                day,
                hour,
                minute,
                second,
                DateTimeKind.Unspecified);
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }

        var zone = dateTimeMatch.Groups["zone"].Value;
        if (!TryGetOffset(zone, localDateTime, out var offset))
            return false;

        var fraction = dateTimeMatch.Groups["fraction"].Value;
        var fractionTicks = ParseFractionTicks(fraction);
        var startLocal = localDateTime.AddTicks(fractionTicks);
        var startUtcTicks = startLocal.Ticks - offset.Ticks;

        var precisionTicks = !string.IsNullOrEmpty(fraction)
            ? GetFractionPrecisionTicks(fraction.Length)
            : hasSeconds
                ? TimeSpan.TicksPerSecond
                : TimeSpan.TicksPerMinute;
        var endUtcTicks = startUtcTicks + precisionTicks;
        range = new DateSearchRange(
            ToDateTimeOffset(startUtcTicks),
            ToDateTimeOffset(endUtcTicks))
        {
            StartUtcTicks = startUtcTicks,
            EndExclusiveUtcTicks = endUtcTicks
        };
        return true;
    }

    private static bool TryCreateDateRange(
        int year,
        int month,
        int day,
        int days,
        out DateSearchRange? range)
    {
        try
        {
            var localStart = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);
            var startOffset = TimeZoneInfo.Local.GetUtcOffset(localStart);
            var endTicks = TimeSpan.TicksPerDay * days;
            var localEndTicks = localStart.Ticks + endTicks;
            var endOffset = localStart.Ticks <= DateTime.MaxValue.Ticks - endTicks
                ? TimeZoneInfo.Local.GetUtcOffset(new DateTime(localEndTicks, DateTimeKind.Unspecified))
                : startOffset;
            var startUtcTicks = localStart.Ticks - startOffset.Ticks;
            var endUtcTicks = localEndTicks - endOffset.Ticks;

            range = new DateSearchRange(
                ToDateTimeOffset(startUtcTicks),
                ToDateTimeOffset(endUtcTicks))
            {
                StartUtcTicks = startUtcTicks,
                EndExclusiveUtcTicks = endUtcTicks
            };
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            range = null;
            return false;
        }
    }

    private static DateTimeOffset ToDateTimeOffset(long utcTicks)
    {
        if (utcTicks < DateTime.MinValue.Ticks)
            return DateTimeOffset.MinValue;
        if (utcTicks > DateTime.MaxValue.Ticks)
            return DateTimeOffset.MaxValue;

        return new DateTimeOffset(utcTicks, TimeSpan.Zero);
    }

    private static bool TryGetDateComponents(
        Match match,
        out int year,
        out int month,
        out int day)
    {
        year = month = day = 0;
        return TryGetInt(match, "year", out year) &&
               TryGetInt(match, "month", out month) &&
               TryGetInt(match, "day", out day) &&
               year is >= 1 and <= 9999 &&
               month is >= 1 and <= 12 &&
               day >= 1 &&
               day <= DateTime.DaysInMonth(year, month);
    }

    private static bool TryGetInt(Match match, string groupName, out int value)
    {
        return int.TryParse(
            match.Groups[groupName].Value,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out value);
    }

    private static bool TryGetOffset(
        string zone,
        DateTime localDateTime,
        out TimeSpan offset)
    {
        if (zone.Length == 0)
        {
            offset = TimeZoneInfo.Local.GetUtcOffset(localDateTime);
            return true;
        }

        if (zone == "Z")
        {
            offset = TimeSpan.Zero;
            return true;
        }

        var hours = int.Parse(zone.AsSpan(1, 2), CultureInfo.InvariantCulture);
        var minutes = int.Parse(zone.AsSpan(4, 2), CultureInfo.InvariantCulture);
        if (hours > 14 || minutes > 59 || hours == 14 && minutes != 0)
        {
            offset = default;
            return false;
        }

        offset = new TimeSpan(hours, minutes, 0);
        if (zone[0] == '-')
            offset = -offset;
        return true;
    }

    private static long ParseFractionTicks(string fraction)
    {
        if (fraction.Length == 0)
            return 0;

        var retained = fraction[..Math.Min(fraction.Length, 7)];
        var digits = int.Parse(
            retained.PadRight(7, '0'),
            NumberStyles.None,
            CultureInfo.InvariantCulture);
        return digits;
    }

    private static long GetFractionPrecisionTicks(int fractionLength)
    {
        var ticks = TimeSpan.TicksPerSecond;
        for (var index = 0; index < fractionLength && ticks > 1; index++)
            ticks /= 10;

        return ticks;
    }
}
