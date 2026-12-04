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
[Route("HealthcareService")]
public class HealthcareServiceController : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "identifier",
        "name",
        "active",
        "organization",
        "location",
        "endpoint",
        "service-type"
    ];

    private readonly HealthcareServiceService _healthcareService;

    public HealthcareServiceController(HealthcareServiceService healthcareService)
    {
        _healthcareService = healthcareService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(HealthcareService), StatusCodes.Status200OK)]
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

        var service = await _healthcareService.GetByIdAsync(id, cancellationToken);
        if (service is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "HealthcareService not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(service);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? identifier,
        [FromQuery] string? name,
        [FromQuery] string? active,
        [FromQuery] string? organization,
        [FromQuery] string? location,
        [FromQuery] string? endpoint,
        [FromQuery(Name = "service-type")] string? serviceType,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        if (!HasOnlySupportedParameters())
            return InvalidSearch(
                "The request contains an unsupported HealthcareService search parameter.");

        if (!HasValidQueryValue("identifier", identifier) ||
            !HasValidQueryValue("name", name) ||
            !HasValidQueryValue("active", active) ||
            !HasValidQueryValue("organization", organization) ||
            !HasValidQueryValue("location", location) ||
            !HasValidQueryValue("endpoint", endpoint) ||
            !HasValidQueryValue("service-type", serviceType))
        {
            return InvalidSearch(
                "Each HealthcareService search parameter must be provided once and must not be empty.");
        }

        if (!TryParseIdentifier(identifier, out var identifierSystem, out var identifierValue))
            return InvalidSearch("The identifier search parameter is invalid.");

        if (!TryParseToken(serviceType, out var serviceTypeSystem, out var serviceTypeCode))
            return InvalidSearch(
                "The service-type search parameter must be a code or a system|code token.");

        bool? activeValue = null;
        if (active is not null)
        {
            if (!bool.TryParse(active, out var parsedActive))
                return InvalidSearch("The active search parameter must be true or false.");

            activeValue = parsedActive;
        }

        if (!TryParseReference(organization, "Organization", out var organizationReference))
            return InvalidSearch("The organization parameter must identify an Organization.");

        if (!TryParseReference(location, "Location", out var locationReference))
            return InvalidSearch("The location parameter must identify a Location.");

        if (!TryParseReference(endpoint, "Endpoint", out var endpointReference))
            return InvalidSearch("The endpoint parameter must identify an Endpoint.");

        var normalizedName = name?.Trim();
        var criteria = identifier is null &&
                       normalizedName is null &&
                       activeValue is null &&
                       organizationReference is null &&
                       locationReference is null &&
                       endpointReference is null &&
                       serviceType is null
            ? null
            : new HealthcareServiceSearchCriteria(
                identifierSystem,
                identifierValue,
                normalizedName,
                activeValue,
                organizationReference,
                locationReference,
                endpointReference,
                serviceTypeSystem,
                serviceTypeCode);

        var services = await _healthcareService.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = services.Count
        };

        foreach (var service in services)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = service,
                Search = new Bundle.SearchComponent
                {
                    Mode = Bundle.SearchEntryMode.Match
                }
            });
        }

        return FhirHttpResponses.Resource(bundle);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(HealthcareService), StatusCodes.Status201Created)]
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

        var (service, error) = await ParseHealthcareServiceBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (service is null)
            return InvalidResource();

        var created = await _healthcareService.CreateAsync(service, cancellationToken);
        Response.Headers.Location =
            $"{Request.Scheme}://{Request.Host}/HealthcareService/{created.Id}";

        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(HealthcareService), StatusCodes.Status200OK)]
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

        var (service, error) = await ParseHealthcareServiceBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (service is null)
            return InvalidResource();

        if (!string.Equals(service.Id, id, StringComparison.Ordinal))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The HealthcareService resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);

        var updated = await _healthcareService.UpdateAsync(id, service, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "HealthcareService not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(updated);
    }

    private bool HasOnlySupportedParameters()
    {
        return Request.Query.Keys.All(
            parameter => SupportedSearchParameters.Contains(parameter));
    }

    private bool HasValidQueryValue(string parameterName, string? value)
    {
        if (!Request.Query.ContainsKey(parameterName))
            return true;

        var values = Request.Query[parameterName];
        return values.Count == 1 &&
               !string.IsNullOrWhiteSpace(value) &&
               !value.Contains(',');
    }

    private static bool TryParseIdentifier(
        string? identifier,
        out string? system,
        out string? value)
    {
        system = null;
        value = null;

        if (identifier is null)
            return true;
        if (identifier.Length == 0)
            return false;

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
        if (string.IsNullOrWhiteSpace(parsedSystem) ||
            string.IsNullOrWhiteSpace(parsedCode))
        {
            return false;
        }

        system = parsedSystem;
        code = parsedCode;
        return true;
    }

    private static bool TryParseReference(
        string? reference,
        string resourceType,
        out string? normalizedReference)
    {
        normalizedReference = null;
        if (reference is null)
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
            "The HealthcareService ID in the URL is invalid.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidResource()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR HealthcareService resource.",
            StatusCodes.Status400BadRequest);
    }

    private async Task<(HealthcareService? Service, ContentResult? Error)> ParseHealthcareServiceBodyAsync(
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
            return resource is HealthcareService service
                ? (service, null)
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
