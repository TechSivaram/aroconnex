using System.Globalization;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace AroConnex.Api.Fhir;

internal static class FhirHttpResponses
{
    private const string FhirJsonContentType = "application/fhir+json; charset=utf-8";

    public static ContentResult Resource(Resource resource, int statusCode = StatusCodes.Status200OK)
    {
        var json = new FhirJsonSerializer().SerializeToString(resource);
        return Json(json, statusCode);
    }

    public static ContentResult Outcome(
        OperationOutcome.IssueType issueType,
        string diagnostics,
        int statusCode)
    {
        var outcome = new OperationOutcome();
        outcome.Issue.Add(new OperationOutcome.IssueComponent
        {
            Severity = OperationOutcome.IssueSeverity.Error,
            Code = issueType,
            Diagnostics = diagnostics
        });

        var json = new FhirJsonSerializer().SerializeToString(outcome);
        return Json(json, statusCode);
    }

    public static bool AcceptsFhirJson(HttpRequest request)
    {
        var acceptValues = request.Headers["Accept"];
        if (acceptValues.Count == 0)
            return true;

        var supportedRanges = new List<(string MediaType, double Quality)>();

        foreach (var headerValue in acceptValues)
        {
            if (string.IsNullOrWhiteSpace(headerValue))
                continue;

            foreach (var item in headerValue.Split(','))
            {
                var sections = item.Split(';');
                var mediaType = sections[0].Trim();

                if (IsSupportedAcceptType(mediaType))
                    supportedRanges.Add((mediaType, GetQuality(sections)));
            }
        }

        var exactRanges = supportedRanges
            .Where(range =>
                range.MediaType.Equals("application/fhir+json", StringComparison.OrdinalIgnoreCase) ||
                range.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (exactRanges.Count > 0)
            return exactRanges.Any(range => range.Quality > 0);

        var applicationWildcardRanges = supportedRanges
            .Where(range =>
                range.MediaType.Equals("application/*", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (applicationWildcardRanges.Count > 0)
            return applicationWildcardRanges.Any(range => range.Quality > 0);

        return supportedRanges.Any(range =>
            range.MediaType.Equals("*/*", StringComparison.OrdinalIgnoreCase) &&
            range.Quality > 0);
    }

    public static bool HasSupportedRequestContentType(HttpRequest request)
    {
        var contentType = request.ContentType;
        if (string.IsNullOrWhiteSpace(contentType))
            return false;

        var mediaType = contentType.Split(';', 2)[0].Trim();
        return mediaType.Equals("application/fhir+json", StringComparison.OrdinalIgnoreCase) ||
               mediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase);
    }

    private static ContentResult Json(string json, int statusCode)
    {
        return new ContentResult
        {
            Content = json,
            ContentType = FhirJsonContentType,
            StatusCode = statusCode
        };
    }

    private static bool IsSupportedAcceptType(string mediaType)
    {
        return mediaType.Equals("application/fhir+json", StringComparison.OrdinalIgnoreCase) ||
               mediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase) ||
               mediaType.Equals("application/*", StringComparison.OrdinalIgnoreCase) ||
               mediaType.Equals("*/*", StringComparison.OrdinalIgnoreCase);
    }

    private static double GetQuality(string[] sections)
    {
        foreach (var section in sections.Skip(1))
        {
            var separatorIndex = section.IndexOf('=');
            if (separatorIndex < 0 ||
                !section[..separatorIndex].Trim().Equals("q", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var qualityText = section[(separatorIndex + 1)..].Trim();
            if (!double.TryParse(
                    qualityText,
                    NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,
                    out var quality) ||
                quality < 0 ||
                quality > 1)
            {
                return 0;
            }

            return quality;
        }

        return 1;
    }
}
