using System.Text;
using AroConnex.Api.Fhir;
using AroConnex.Fhir.Services;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace AroConnex.Api.Controllers;

[ApiController]
[Route("Provenance")]
public sealed class ProvenanceController(ProvenanceService service) : ControllerBase
{
    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Provenance), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(string id, CancellationToken ct)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request)) return Unsupported();
        if (!ValidId(id)) return Invalid("The Provenance ID in the URL is invalid.");
        var resource = await service.GetByIdAsync(id, ct);
        return resource is null
            ? FhirHttpResponses.Outcome(OperationOutcome.IssueType.NotFound, "Provenance not found.", StatusCodes.Status404NotFound)
            : FhirHttpResponses.Resource(resource, request: Request);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] string? target, CancellationToken ct)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request)) return Unsupported();
        if (!FhirHttpResponses.HasOnlySupportedSearchParameters(Request, ["target"]))
            return Invalid("Provenance supports only the target search parameter.");
        if (Request.Query["target"].Count > 1 || (target is not null && string.IsNullOrWhiteSpace(target)))
            return Invalid("The target parameter must be supplied once and must not be empty.");
        if (target is not null && !ValidTarget(target))
            return Invalid("The target parameter must identify a valid FHIR resource reference.");

        var matches = await service.SearchAsync(target, ct);
        var bundle = new Bundle { Type = Bundle.BundleType.Searchset, Total = matches.Count };
        foreach (var item in matches)
            bundle.Entry.Add(new Bundle.EntryComponent { Resource = item, Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match } });
        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request)) return Unsupported();
        var parsed = await ParseBody(ct);
        if (parsed.Error is not null) return parsed.Error;
        if (parsed.Resource is null) return Invalid("The request body must contain a FHIR Provenance resource.");
        var created = await service.CreateAsync(parsed.Resource, ct);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/Provenance/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    public async Task<IActionResult> Update(string id, CancellationToken ct)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request)) return Unsupported();
        if (!ValidId(id)) return Invalid("The Provenance ID in the URL is invalid.");
        var parsed = await ParseBody(ct);
        if (parsed.Error is not null) return parsed.Error;
        if (parsed.Resource is null || !string.Equals(parsed.Resource.Id, id, StringComparison.Ordinal))
            return Invalid("The body must contain a Provenance resource whose ID matches the URL.");
        var updated = await service.UpdateAsync(id, parsed.Resource, ct);
        return updated is null
            ? FhirHttpResponses.Outcome(OperationOutcome.IssueType.NotFound, "Provenance not found.", StatusCodes.Status404NotFound)
            : FhirHttpResponses.Resource(updated, request: Request);
    }

    private async Task<(Provenance? Resource, ContentResult? Error)> ParseBody(CancellationToken ct)
    {
        if (!FhirHttpResponses.HasSupportedRequestContentType(Request))
            return (null, FhirHttpResponses.Outcome(OperationOutcome.IssueType.NotSupported, "Content-Type must be application/fhir+json or application/json.", StatusCodes.Status415UnsupportedMediaType));
        try
        {
            using var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true);
            var json = await reader.ReadToEndAsync(ct);
            return FhirJsonDeserializer.DEFAULT.DeserializeResource(json) is Provenance p
                ? (p, null)
                : (null, FhirHttpResponses.Outcome(OperationOutcome.IssueType.Invalid, "The request body must contain a FHIR Provenance resource.", StatusCodes.Status400BadRequest));
        }
        catch (Exception)
        {
            return (null, FhirHttpResponses.Outcome(OperationOutcome.IssueType.Invalid, "The request body is not valid FHIR Provenance JSON.", StatusCodes.Status400BadRequest));
        }
    }

    private IActionResult Unsupported() => FhirHttpResponses.Outcome(OperationOutcome.IssueType.NotSupported, "The requested response format is not supported.", StatusCodes.Status406NotAcceptable);
    private IActionResult Invalid(string message) => FhirHttpResponses.Outcome(OperationOutcome.IssueType.Invalid, message, StatusCodes.Status400BadRequest);
    private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id.Length <= 64 && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.');
    private static bool ValidTarget(string value)
    {
        string path;
        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute))
        {
            if (absolute.Scheme is not ("http" or "https"))
                return false;
            path = absolute.AbsolutePath;
        }
        else
        {
            if (value.Contains('?') || value.Contains('#'))
                return false;
            path = value;
        }

        var parts = path.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (Uri.TryCreate(value, UriKind.Absolute, out _))
        {
            for (var index = 0; index < parts.Length - 1; index++)
            {
                if (IsResourceIdPair(parts, index))
                    return true;
            }
            return false;
        }

        return (parts.Length == 2 && IsResourceIdPair(parts, 0)) ||
               (parts.Length == 4 && IsResourceIdPair(parts, 0) &&
                parts[2] == "_history" && ValidId(parts[3]));
    }

    private static bool IsResourceIdPair(string[] parts, int index) =>
        Enum.TryParse<ResourceType>(parts[index], ignoreCase: false, out var resourceType) &&
        Enum.IsDefined(resourceType) &&
        ValidId(parts[index + 1]);
}
