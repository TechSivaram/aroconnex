using System.Text;
using System.Text.Json;
using AroConnex.Adapter.Abstractions;
using AroConnex.Api.Fhir;
using AroConnex.Fhir.Services;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using Microsoft.AspNetCore.Mvc;
using FhirEndpoint = Hl7.Fhir.Model.Endpoint;

namespace AroConnex.Api.Controllers;

[ApiController]
[Route("Endpoint")]
public class EndpointController : ControllerBase
{
    private const string StatusSystem = "http://hl7.org/fhir/endpoint-status";

    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "identifier",
        "name",
        "status",
        "connection-type",
        "organization"
    ];

    private readonly EndpointService _endpointService;

    public EndpointController(EndpointService endpointService)
    {
        _endpointService = endpointService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(FhirEndpoint), StatusCodes.Status200OK)]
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
            return InvalidId();

        var endpoint = await _endpointService.GetByIdAsync(id, cancellationToken);
        if (endpoint is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Endpoint not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(endpoint, request: Request);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? identifier,
        [FromQuery] string? name,
        [FromQuery] string? status,
        [FromQuery(Name = "connection-type")] string? connectionType,
        [FromQuery] string? organization,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported Endpoint search parameter.");

        if (!HasValidQueryValue("identifier", identifier) ||
            !HasValidQueryValue("name", name) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("connection-type", connectionType) ||
            !HasValidQueryValue("organization", organization))
        {
            return InvalidSearch(
                "Each Endpoint search parameter must be provided once.");
        }

        if (!TryParseIdentifier(identifier, out var identifierSystem, out var identifierValue))
            return InvalidSearch("The identifier search parameter is invalid.");

        if (!TryParseToken(
                connectionType,
                out var connectionTypeSystem,
                out var connectionTypeCode))
        {
            return InvalidSearch(
                "The connection-type search parameter must be a code or a system|code token.");
        }

        if (!FhirSearchParameterParsing.TryParseToken(
                status,
                StatusSystem,
                out var statusSystem,
                out var statusCode))
        {
            return InvalidSearch("The status token has an invalid format.");
        }

        if (!TryParseReference(organization, "Organization", out var organizationReference))
            return InvalidSearch("The organization parameter must identify an Organization.");

        var normalizedName = name?.Trim();
        var criteria = identifier is null &&
                       normalizedName is null &&
                       statusSystem is null &&
                       statusCode is null &&
                       connectionType is null &&
                       organizationReference is null
            ? null
            : new EndpointSearchCriteria(
                identifierSystem,
                identifierValue,
                normalizedName,
                statusSystem,
                statusCode,
                connectionTypeSystem,
                connectionTypeCode,
                organizationReference);

        var endpoints = await _endpointService.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = endpoints.Count
        };

        foreach (var endpoint in endpoints)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = endpoint,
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
    [ProducesResponseType(typeof(FhirEndpoint), StatusCodes.Status201Created)]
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

        var (endpoint, error) = await ParseEndpointBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (endpoint is null)
            return InvalidResource();

        var created = await _endpointService.CreateAsync(endpoint, cancellationToken);
        Response.Headers.Location =
            $"{Request.Scheme}://{Request.Host}/Endpoint/{created.Id}";

        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(FhirEndpoint), StatusCodes.Status200OK)]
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
            return InvalidId();

        var (endpoint, error) = await ParseEndpointBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (endpoint is null)
            return InvalidResource();

        if (!string.Equals(endpoint.Id, id, StringComparison.Ordinal))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Endpoint resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);

        var updated = await _endpointService.UpdateAsync(id, endpoint, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Endpoint not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(updated, request: Request);
    }

    private bool HasOnlySupportedParameters()
    {
        return FhirHttpResponses.HasOnlySupportedSearchParameters(Request, SupportedSearchParameters);
    }

    private bool HasValidQueryValue(string parameterName, string? value)
    {
        return FhirSearchParameterParsing.HasValidQueryValue(Request.Query, parameterName, value);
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

    private static bool TryParseToken(
        string? token,
        out string? system,
        out string? code)
    {
        return FhirSearchParameterParsing.TryParseToken(token, out system, out code);
    }

    private static bool TryParseReference(
        string? reference,
        string resourceType,
        out string? normalizedReference)
    {
        normalizedReference = null;
        if (string.IsNullOrEmpty(reference))
            return true;

        var value = reference.Trim().TrimEnd('/');
        var marker = $"/{resourceType}/";
        var markerIndex = value.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);

        string id;
        if (markerIndex >= 0)
        {
            id = value[(markerIndex + marker.Length)..];
        }
        else if (value.StartsWith($"{resourceType}/", StringComparison.OrdinalIgnoreCase))
        {
            id = value[(resourceType.Length + 1)..];
        }
        else if (!value.Contains('/'))
        {
            id = value;
        }
        else
        {
            return false;
        }

        if (!IsValidFhirId(id))
            return false;

        normalizedReference = $"{resourceType}/{id}";
        return true;
    }

    private static bool IsValidFhirId(string id)
    {
        return id.Length is > 0 and <= 64 &&
               id.All(character =>
                   char.IsAsciiLetterOrDigit(character) ||
                   character is '-' or '.');
    }

    private ContentResult InvalidSearch(string diagnostics)
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            diagnostics,
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidId()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The Endpoint ID in the URL is invalid.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidResource()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR Endpoint resource.",
            StatusCodes.Status400BadRequest);
    }

    private async Task<(FhirEndpoint? Endpoint, ContentResult? Error)> ParseEndpointBodyAsync(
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
            return (null, InvalidResource());

        try
        {
            var resource = FhirJsonDeserializer.DEFAULT.DeserializeResource(json);
            return resource is FhirEndpoint endpoint
                ? (endpoint, null)
                : (null, InvalidResource());
        }
        catch (DeserializationFailedException)
        {
            return (null, InvalidFhirJson());
        }
        catch (FormatException)
        {
            return (null, InvalidFhirJson());
        }
        catch (JsonException)
        {
            return (null, InvalidFhirJson());
        }
    }

    private ContentResult InvalidFhirJson()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body contains malformed or invalid FHIR JSON.",
            StatusCodes.Status400BadRequest);
    }
}
