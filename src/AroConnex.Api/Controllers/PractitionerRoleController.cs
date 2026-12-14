using System.Text;
using AroConnex.Api.Fhir;
using AroConnex.Adapter.Abstractions;
using AroConnex.Fhir.Services;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace AroConnex.Api.Controllers;

[ApiController]
[Route("PractitionerRole")]
public sealed class PractitionerRoleController : ControllerBase
{
    private readonly PractitionerRoleService _service;
    public PractitionerRoleController(PractitionerRoleService service) => _service = service;

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    public async Task<IActionResult> GetById(string id, CancellationToken ct)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request)) return Unsupported();
        if (!ValidId(id)) return Invalid("The PractitionerRole ID in the URL is invalid.");
        var role = await _service.GetByIdAsync(id, ct);
        return role is null ? NotFoundRole() : FhirHttpResponses.Resource(role, request: Request);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    public async Task<IActionResult> Search([FromQuery] string? practitioner, [FromQuery] string? organization,
        [FromQuery] string? specialty, [FromQuery] string? role, [FromQuery] string? active, CancellationToken ct)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request)) return Unsupported();
        var supported = new[] { "practitioner", "organization", "specialty", "role", "active" };
        if (!FhirHttpResponses.HasOnlySupportedSearchParameters(Request, supported))
            return Invalid("One or more search parameters are not supported for PractitionerRole.");
        if (supported.Any(p => Request.Query[p].Count > 1)) return Invalid("Each PractitionerRole search parameter must be supplied once.");
        bool? activeValue = null;
        if (!string.IsNullOrWhiteSpace(active))
        {
            if (!bool.TryParse(active, out var parsed)) return Invalid("The active search parameter must be true or false.");
            activeValue = parsed;
        }
        var criteria = new PractitionerRoleSearchCriteria(
            NormalizeReference(practitioner), NormalizeReference(organization), specialty?.Trim(), role?.Trim(), activeValue);
        if (supported.All(p => string.IsNullOrWhiteSpace(Request.Query[p])) ) criteria = null;
        var matches = await _service.SearchAsync(criteria, ct);
        var bundle = new Bundle { Type = Bundle.BundleType.Searchset, Total = matches.Count };
        foreach (var item in matches) bundle.Entry.Add(new Bundle.EntryComponent { Resource = item, Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match } });
        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request)) return Unsupported();
        var parsed = await ParseBody(ct);
        if (parsed.Error is not null) return parsed.Error;
        if (parsed.Resource is null) return Invalid("The request body must contain a FHIR PractitionerRole resource.");
        var created = await _service.CreateAsync(parsed.Resource, ct);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/PractitionerRole/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    public async Task<IActionResult> Update(string id, CancellationToken ct)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request)) return Unsupported();
        if (!ValidId(id)) return Invalid("The PractitionerRole ID in the URL is invalid.");
        var parsed = await ParseBody(ct);
        if (parsed.Error is not null) return parsed.Error;
        if (parsed.Resource is null) return Invalid("The request body must contain a FHIR PractitionerRole resource.");
        var updated = await _service.UpdateAsync(id, parsed.Resource, ct);
        return updated is null ? NotFoundRole() : FhirHttpResponses.Resource(updated, request: Request);
    }

    private async Task<(PractitionerRole? Resource, ContentResult? Error)> ParseBody(CancellationToken ct)
    {
        if (!FhirHttpResponses.HasSupportedRequestContentType(Request))
            return (null, FhirHttpResponses.Outcome(OperationOutcome.IssueType.Invalid, "Content-Type must be application/fhir+json or application/json.", StatusCodes.Status415UnsupportedMediaType));
        try
        {
            using var reader = new StreamReader(Request.Body, Encoding.UTF8);
            var json = await reader.ReadToEndAsync(ct);
            var resource = FhirJsonDeserializer.DEFAULT.DeserializeResource(json);
            return resource is PractitionerRole role ? (role, null) : (null, FhirHttpResponses.Outcome(OperationOutcome.IssueType.Invalid, "The request body must contain a FHIR PractitionerRole resource.", StatusCodes.Status400BadRequest));
        }
        catch (Exception)
        {
            return (null, FhirHttpResponses.Outcome(OperationOutcome.IssueType.Invalid, "The request body is not a valid FHIR PractitionerRole resource.", StatusCodes.Status400BadRequest));
        }
    }

    private IActionResult Unsupported() => FhirHttpResponses.Outcome(OperationOutcome.IssueType.NotSupported, "The requested response format is not supported.", StatusCodes.Status406NotAcceptable);
    private IActionResult Invalid(string message) => FhirHttpResponses.Outcome(OperationOutcome.IssueType.Invalid, message, StatusCodes.Status400BadRequest);
    private IActionResult NotFoundRole() => FhirHttpResponses.Outcome(OperationOutcome.IssueType.NotFound, "PractitionerRole not found.", StatusCodes.Status404NotFound);
    private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id.Length <= 64 && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.');
    private static string? NormalizeReference(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
