using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace AroConnex.Api.Fhir;

internal static class FhirHttpResponses
{
    private const string FhirJsonContentType = "application/fhir+json; charset=utf-8";

    public static IActionResult Resource(
        Resource resource,
        int statusCode = StatusCodes.Status200OK,
        HttpRequest? request = null)
    {
        if (resource is Bundle { Type: Bundle.BundleType.Searchset } bundle && request is not null)
        {
            var pagingError = ApplySearchPaging(bundle, request);
            if (pagingError is not null)
                return Outcome(OperationOutcome.IssueType.Invalid, pagingError, StatusCodes.Status400BadRequest);
        }

        var json = new FhirJsonSerializer().SerializeToString(resource);
        var response = request?.HttpContext.Response;
        var etag = $"\"{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))).ToLowerInvariant()}\"";

        if (response is not null)
        {
            response.Headers.ETag = etag;
            // Read the FHIR instant from the serialized representation so that
            // culture-sensitive formatting of Firely's Instant.ToString() cannot
            // change the date or time used for the HTTP Last-Modified header.
            DateTimeOffset? lastUpdated = null;
            using (var document = System.Text.Json.JsonDocument.Parse(json))
            {
                if (document.RootElement.TryGetProperty("meta", out var metaElement) &&
                    metaElement.TryGetProperty("lastUpdated", out var lastUpdatedElement) &&
                    lastUpdatedElement.ValueKind == System.Text.Json.JsonValueKind.String &&
                    DateTimeOffset.TryParse(
                        lastUpdatedElement.GetString(),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out var parsedLastUpdated))
                {
                    lastUpdated = parsedLastUpdated;
                    response.Headers.LastModified = parsedLastUpdated
                        .ToUniversalTime()
                        .ToString("R", CultureInfo.InvariantCulture);
                }
            }

            if (statusCode == StatusCodes.Status200OK &&
                request!.Headers["If-None-Match"].Any(value =>
                    value == "*" || string.Equals(value, etag, StringComparison.Ordinal)))
            {
                return new StatusCodeResult(StatusCodes.Status304NotModified);
            }

            if (statusCode == StatusCodes.Status200OK &&
                !request!.Headers.ContainsKey("If-None-Match") &&
                response.Headers.ContainsKey("Last-Modified") &&
                DateTimeOffset.TryParse(request.Headers["If-Modified-Since"].ToString(), out var ifModifiedSince) &&
                lastUpdated.HasValue && lastUpdated.Value <= ifModifiedSince.AddSeconds(1))
            {
                return new StatusCodeResult(StatusCodes.Status304NotModified);
            }
        }

        return Json(json, statusCode);
    }

    public static bool HasOnlySupportedSearchParameters(HttpRequest request, IEnumerable<string> supported)
    {
        var allowed = new HashSet<string>(supported, StringComparer.OrdinalIgnoreCase)
        {
            "_count", "_page", "_format"
        };
        return request.Query.Keys.All(allowed.Contains);
    }

    public static bool HasValidQueryValue(
        IQueryCollection query,
        string parameterName,
        string? boundValue,
        bool rejectComma = false)
    {
        if (!query.TryGetValue(parameterName, out var values) || values.Count != 1)
            return false;

        var rawValue = values[0];
        if (string.IsNullOrWhiteSpace(rawValue) ||
            string.IsNullOrWhiteSpace(boundValue))
            return false;

        if (rejectComma && rawValue.Contains(',', StringComparison.Ordinal))
            return false;

        return true;
    }

    private static string? ApplySearchPaging(Bundle bundle, HttpRequest request)
    {
        const int defaultCount = 20;
        const int maximumCount = 100;

        var countText = request.Query["_count"].FirstOrDefault();
        var count = defaultCount;
        if (countText is not null && (!int.TryParse(countText, NumberStyles.None,
                CultureInfo.InvariantCulture, out count) || count < 1 || count > maximumCount))
            return $"_count must be an integer between 1 and {maximumCount}.";
        if (request.Query["_count"].Count > 1)
            return "_count must be provided once.";

        var pageToken = request.Query["_page"].FirstOrDefault();
        var offset = 0;
        if (pageToken is not null)
        {
            try
            {
                var bytes = WebEncoders.Base64UrlDecode(pageToken);
                if (bytes.Length != sizeof(int)) return "The _page token is invalid.";
                offset = BitConverter.ToInt32(bytes);
                if (offset < 0 || offset % count != 0) return "The _page token is invalid.";
            }
            catch (FormatException) { return "The _page token is invalid."; }
        }
        if (request.Query["_page"].Count > 1)
            return "_page must be provided once.";

        var total = bundle.Total ?? bundle.Entry.Count;
        var entries = bundle.Entry.ToList();
        bundle.Entry.Clear();
        bundle.Entry.AddRange(entries.Skip(offset).Take(count));

        var baseQuery = request.Query.ToDictionary(pair => pair.Key, pair => pair.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        baseQuery.Remove("_page");
        baseQuery["_count"] = count.ToString(CultureInfo.InvariantCulture);

        string BuildUrl(int pageOffset)
        {
            var query = baseQuery.ToDictionary(
                pair => pair.Key,
                pair => (string?)pair.Value,
                StringComparer.OrdinalIgnoreCase);
            if (pageOffset > 0)
                query["_page"] = WebEncoders.Base64UrlEncode(BitConverter.GetBytes(pageOffset));
            var queryString = QueryString.Create(query);
            return $"{request.Scheme}://{request.Host}{request.PathBase}{request.Path}{queryString}";
        }

        bundle.Link.RemoveAll(link => link.Relation is "self" or "first" or "previous" or "next" or "last");
        bundle.Link.Add(new Bundle.LinkComponent { Relation = "self", Url = BuildUrl(offset) });
        bundle.Link.Add(new Bundle.LinkComponent { Relation = "first", Url = BuildUrl(0) });
        if (offset > 0)
            bundle.Link.Add(new Bundle.LinkComponent { Relation = "previous", Url = BuildUrl(Math.Max(0, offset - count)) });
        if (offset + count < total)
            bundle.Link.Add(new Bundle.LinkComponent { Relation = "next", Url = BuildUrl(offset + count) });
        if (total > 0)
        {
            var lastOffset = ((total - 1) / count) * count;
            bundle.Link.Add(new Bundle.LinkComponent { Relation = "last", Url = BuildUrl(lastOffset) });
        }
        return null;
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
        if (request.Query["_format"].Count > 1)
            return false;
        var format = request.Query["_format"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(format) &&
            !format.Equals("application/fhir+json", StringComparison.OrdinalIgnoreCase) &&
            !format.Equals("application/json", StringComparison.OrdinalIgnoreCase) &&
            !format.Equals("json", StringComparison.OrdinalIgnoreCase) &&
            !format.Equals("application/fhir+json; charset=utf-8", StringComparison.OrdinalIgnoreCase))
            return false;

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
