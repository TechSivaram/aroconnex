using AroConnex.Adapter.Abstractions;
using Microsoft.AspNetCore.Http;

namespace AroConnex.Api.Fhir;

internal static class FhirSearchParameterParsing
{
    public static bool TryParseToken(
        string? token,
        out string? system,
        out string? code)
    {
        system = null;
        code = null;

        if (string.IsNullOrEmpty(token))
            return true;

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
        if (string.IsNullOrEmpty(reference))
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
        if (string.IsNullOrEmpty(search))
            return true;

        var prefix = "eq";
        var value = search;
        if (search.Length >= 2 &&
            search[..2] is "eq" or "ne" or "gt" or "ge" or "lt" or "le" or "sa" or "eb")
        {
            prefix = search[..2];
            value = search[2..];
        }

        if (!DateSearchRangeParser.TryParse(value, out var range) ||
            range?.Start is not DateTimeOffset start)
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

        criteria = new DateSearchCriteria(start, range.EndExclusive, searchOperator.Value)
        {
            StartUtcTicks = range.StartUtcTicks,
            EndExclusiveUtcTicks = range.EndExclusiveUtcTicks
        };
        return true;
    }

    public static bool HasValidQueryValue(
        IQueryCollection query,
        string name,
        string? value,
        bool rejectComma = true)
    {
        if (!query.TryGetValue(name, out var values))
            return true;
        if (values.Count != 1)
            return false;

        var rawValue = values[0] ?? string.Empty;
        if (rawValue.Length == 0)
            return true;

        var normalizedValue = value ?? rawValue;
        return !string.IsNullOrWhiteSpace(normalizedValue) &&
               (!rejectComma || !rawValue.Contains(','));
    }

    public static bool IsValidFhirId(string id)
    {
        return id.Length is > 0 and <= 64 &&
               id.All(character =>
                   char.IsAsciiLetterOrDigit(character) ||
                   character is '-' or '.');
    }

    private static bool IsValidResourceType(string value)
    {
        return value.Length > 0 &&
               char.IsAsciiLetterUpper(value[0]) &&
               value.All(character => char.IsAsciiLetterOrDigit(character));
    }
}
