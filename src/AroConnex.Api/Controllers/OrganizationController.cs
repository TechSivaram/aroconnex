using System.Text;
using System.Text.Json;
using AroConnex.Adapter.Abstractions;
using AroConnex.Api.Fhir;
using AroConnex.Fhir.Services;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace AroConnex.Api.Controllers;

[ApiController]
[Route("Organization")]
public class OrganizationController : ControllerBase
{
    private readonly OrganizationService _organizationService;

    public OrganizationController(OrganizationService organizationService)
    {
        _organizationService = organizationService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Organization), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(
        string id,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        if (!IsValidFhirId(id))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Organization ID in the URL is invalid.",
                StatusCodes.Status400BadRequest);

        var organization = await _organizationService.GetByIdAsync(
            id, cancellationToken);

        if (organization is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Organization not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(organization, request: Request);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? identifier,
        [FromQuery] string? name,
        [FromQuery] string? type,
        [FromQuery] string? active,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        if (!FhirHttpResponses.HasOnlySupportedSearchParameters(
                Request, new[] { "identifier", "name", "type", "active" }))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "One or more search parameters are not supported for this resource.",
                StatusCodes.Status400BadRequest);

        if (!HasValidQueryValue("identifier", identifier) ||
            !HasValidQueryValue("name", name) ||
            !HasValidQueryValue("type", type) ||
            !HasValidQueryValue("active", active))
        {
            return InvalidSearch(
                "Each Organization search parameter must be provided once.");
        }

        if (!TryParseIdentifier(identifier, out var identifierSystem, out var identifierValue))
            return InvalidSearch("The identifier search parameter is invalid.");

        if (!TryParseType(type, out var typeSystem, out var typeCode))
            return InvalidSearch(
                "The type search parameter must be a code or a system|code token.");

        bool? activeValue = null;
        if (!string.IsNullOrEmpty(active))
        {
            if (!bool.TryParse(active, out var parsedActive))
                return InvalidSearch("The active search parameter must be true or false.");

            activeValue = parsedActive;
        }

        var normalizedName = name?.Trim();
        var criteria = identifier is null &&
                       normalizedName is null &&
                       type is null &&
                       activeValue is null
            ? null
            : new OrganizationSearchCriteria(
                identifierSystem,
                identifierValue,
                normalizedName,
                typeSystem,
                typeCode,
                activeValue);

        var organizations = await _organizationService.SearchAsync(
            criteria, cancellationToken);

        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = organizations.Count
        };

        foreach (var organization in organizations)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = organization,
                Search = new Bundle.SearchComponent
                {
                    Mode = Bundle.SearchEntryMode.Match
                }
            });
        }

        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Organization), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        var (organization, error) = await ParseOrganizationBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (organization is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Organization resource.",
                StatusCodes.Status400BadRequest);

        var created = await _organizationService.CreateAsync(
            organization, cancellationToken);

        Response.Headers.Location =
            $"{Request.Scheme}://{Request.Host}/Organization/{created.Id}";

        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Organization), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Update(
        string id,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        if (!IsValidFhirId(id))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Organization ID in the URL is invalid.",
                StatusCodes.Status400BadRequest);

        var (organization, error) = await ParseOrganizationBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (organization is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Organization resource.",
                StatusCodes.Status400BadRequest);

        if (!string.Equals(organization.Id, id, StringComparison.Ordinal))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Organization resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);

        var updated = await _organizationService.UpdateAsync(
            id, organization, cancellationToken);

        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Organization not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(updated, request: Request);
    }

    private bool HasValidQueryValue(string parameterName, string? value)
    {
        return FhirSearchParameterParsing.HasValidQueryValue(
            Request.Query,
            parameterName,
            value,
            rejectComma: false);
    }

    private static bool TryParseIdentifier(
        string? identifier,
        out string? system,
        out string? value)
    {
        system = null;
        value = null;

        if (string.IsNullOrEmpty(identifier))
            return true;

        var separatorIndex = identifier.IndexOf('|');
        if (separatorIndex < 0)
        {
            value = identifier;
            return true;
        }

        if (identifier.IndexOf('|', separatorIndex + 1) >= 0)
            return false;

        var parsedSystem = identifier[..separatorIndex];
        var parsedValue = identifier[(separatorIndex + 1)..];
        if (parsedSystem.Length == 0 && parsedValue.Length == 0)
            return false;

        system = string.IsNullOrEmpty(parsedSystem) ? null : parsedSystem;
        value = string.IsNullOrEmpty(parsedValue) ? null : parsedValue;
        return true;
    }

    private static bool TryParseType(
        string? type,
        out string? system,
        out string? code)
    {
        return FhirSearchParameterParsing.TryParseToken(type, out system, out code);
    }

    private ContentResult InvalidSearch(string diagnostics)
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            diagnostics,
            StatusCodes.Status400BadRequest);
    }

    private static bool IsValidFhirId(string id)
    {
        return id.Length is > 0 and <= 64 &&
               id.All(character =>
                   char.IsAsciiLetterOrDigit(character) ||
                   character is '-' or '.');
    }

    private async Task<(Organization? Organization, ContentResult? Error)> ParseOrganizationBodyAsync(
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.HasSupportedRequestContentType(Request))
        {
            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The request Content-Type must be application/fhir+json or application/json.",
                StatusCodes.Status415UnsupportedMediaType));
        }

        using var reader = new StreamReader(
            Request.Body,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            leaveOpen: true);
        var json = await reader.ReadToEndAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(json))
        {
            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Organization resource.",
                StatusCodes.Status400BadRequest));
        }

        try
        {
            var resource = FhirJsonDeserializer.DEFAULT.DeserializeResource(json);
            if (resource is Organization organization)
                return (organization, null);

            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Organization resource.",
                StatusCodes.Status400BadRequest));
        }
        catch (DeserializationFailedException)
        {
            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body contains malformed or invalid FHIR JSON.",
                StatusCodes.Status400BadRequest));
        }
        catch (FormatException)
        {
            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body contains malformed or invalid FHIR JSON.",
                StatusCodes.Status400BadRequest));
        }
        catch (JsonException)
        {
            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body contains malformed or invalid FHIR JSON.",
                StatusCodes.Status400BadRequest));
        }
    }
}
