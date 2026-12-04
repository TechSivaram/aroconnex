using System.Globalization;
using System.Text.RegularExpressions;
using AroConnex.Adapter.Abstractions;

namespace AroConnex.Api.Fhir;

internal static class FhirSearchParameterParsing
{
    private static readonly Regex DateTimePattern = new(
        @"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool TryParseToken(
        string? token,
        out string? system,
        out string? code)
    {
        system = null;
        code = null;

        if (token is null)
            return true;
        if (token.Length == 0)
            return false;

        var separatorIndex = token.IndexOf('|');
        if (separatorIndex < 0)
        {
            code = token;
            return true;
        }

        if (token.IndexOf('|', separatorIndex + 1) >= 0)
            return false;

        var parsedSystem = token[..separatorIndex];
        var parsedCode = token[(separatorIndex + 1)..];
        if (parsedSystem.Length == 0 && parsedCode.Length == 0)
            return false;

        system = string.IsNullOrEmpty(parsedSystem) ? null : parsedSystem;
        code = string.IsNullOrEmpty(parsedCode) ? null : parsedCode;
        return true;
    }

    public static bool TryParseToken(
        string? token,
        string expectedSystem,
        out string? system,
        out string? code)
    {
        return TryParseToken(token, out system, out code) &&
               (system is null || string.Equals(system, expectedSystem, StringComparison.Ordinal));
    }

    public static bool TryParseReference(
        string? reference,
        string? expectedResourceType,
        out string? normalizedReference)
    {
        normalizedReference = null;
        if (reference is null)
            return true;

        var value = reference.Trim().TrimEnd('/');
        if (value.Length == 0)
            return false;

        var segments = value.Split('/');
        string resourceType;
        string id;

        if (expectedResourceType is not null)
        {
            var marker = $"/{expectedResourceType}/";
            var markerIndex = value.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (markerIndex >= 0)
            {
                id = value[(markerIndex + marker.Length)..];
                resourceType = expectedResourceType;
            }
            else if (value.StartsWith($"{expectedResourceType}/", StringComparison.OrdinalIgnoreCase))
            {
                id = value[(expectedResourceType.Length + 1)..];
                resourceType = expectedResourceType;
            }
            else if (!value.Contains('/'))
            {
                id = value;
                resourceType = expectedResourceType;
            }
            else
            {
                return false;
            }
        }
        else if (segments.Length >= 2)
        {
            resourceType = segments[^2];
            id = segments[^1];
            if (!IsValidResourceType(resourceType))
                return false;
        }
        else
        {
            resourceType = "Patient";
            id = value;
        }

        if (!IsValidFhirId(id))
            return false;

        normalizedReference = $"{resourceType}/{id}";
        return true;
    }

    public static bool TryParseReferenceToAny(
        string? reference,
        IReadOnlyCollection<string> expectedResourceTypes,
        out string? normalizedReference)
    {
        if (!TryParseReference(reference, null, out normalizedReference))
            return false;
        if (normalizedReference is null)
            return true;

        var resourceType = normalizedReference.Split('/')[0];
        return expectedResourceTypes.Any(expected =>
            string.Equals(resourceType, expected, StringComparison.OrdinalIgnoreCase));
    }

    public static bool TryParseDate(
        string? search,
        out DateSearchCriteria? criteria)
    {
        criteria = null;
        if (search is null)
            return true;

        var prefix = "eq";
        var value = search;
        if (search.Length >= 2 &&
            search[..2] is "eq" or "ne" or "gt" or "ge" or "lt" or "le" or "sa" or "eb")
        {
            prefix = search[..2];
            value = search[2..];
        }

        if (!TryParseDateInterval(value, out var start, out var endExclusive))
            return false;

        var searchOperator = prefix switch
        {
            "eq" => DateSearchOperator.Equal,
            "ne" => DateSearchOperator.NotEqual,
            "gt" => DateSearchOperator.GreaterThan,
            "ge" => DateSearchOperator.GreaterThanOrEqual,
            "lt" => DateSearchOperator.LessThan,
            "le" => DateSearchOperator.LessThanOrEqual,
            "sa" => DateSearchOperator.StartsAfter,
            "eb" => DateSearchOperator.EndsBefore,
            _ => (DateSearchOperator?)null
        };

        if (searchOperator is null)
            return false;

        criteria = new DateSearchCriteria(start, endExclusive, searchOperator.Value);
        return true;
    }

    public static bool IsValidFhirId(string id)
    {
        return id.Length is > 0 and <= 64 &&
               id.All(character =>
                   char.IsAsciiLetterOrDigit(character) ||
                   character is '-' or '.');
    }

    private static bool TryParseDateInterval(
        string value,
        out DateTimeOffset start,
        out DateTimeOffset endExclusive)
    {
        start = default;
        endExclusive = default;

        if (value.Length == 4 &&
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var year) &&
            year is >= 1 and <= 9998)
        {
            start = new DateTimeOffset(year, 1, 1, 0, 0, 0, TimeSpan.Zero);
            endExclusive = start.AddYears(1);
            return true;
        }

        if (DateTime.TryParseExact(
                value,
                "yyyy-MM",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var monthDate))
        {
            start = new DateTimeOffset(monthDate.Year, monthDate.Month, 1, 0, 0, 0, TimeSpan.Zero);
            endExclusive = start.AddMonths(1);
            return true;
        }

        if (DateTime.TryParseExact(
                value,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var dayDate))
        {
            start = new DateTimeOffset(dayDate.Year, dayDate.Month, dayDate.Day, 0, 0, 0, TimeSpan.Zero);
            endExclusive = start.AddDays(1);
            return true;
        }

        if (!DateTimePattern.IsMatch(value) ||
            !DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var dateTime))
        {
            return false;
        }

        start = dateTime.ToUniversalTime();
        var fractionIndex = value.IndexOf('.');
        var precision = fractionIndex < 0
            ? TimeSpan.TicksPerSecond
            : (long)Math.Pow(10, 7 - (value.IndexOfAny(['Z', '+', '-'], fractionIndex) - fractionIndex - 1));
        endExclusive = start.AddTicks(precision);
        return true;
    }

    private static bool IsValidResourceType(string value)
    {
        return value.Length > 0 &&
               char.IsAsciiLetterUpper(value[0]) &&
               value.All(character => char.IsAsciiLetterOrDigit(character));
    }
}
