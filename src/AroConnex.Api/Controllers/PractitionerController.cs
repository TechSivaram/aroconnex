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
[Route("Practitioner")]
public class PractitionerController : ControllerBase
{
    private readonly PractitionerService _practitionerService;

    public PractitionerController(PractitionerService practitionerService)
    {
        _practitionerService = practitionerService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Practitioner), StatusCodes.Status200OK)]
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
                "The Practitioner ID in the URL is invalid.",
                StatusCodes.Status400BadRequest);

        var practitioner = await _practitionerService.GetByIdAsync(
            id, cancellationToken);

        if (practitioner is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Practitioner not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(practitioner, request: Request);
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
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        if (!FhirHttpResponses.HasOnlySupportedSearchParameters(
                Request, new[] { "identifier", "name", "active" }))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "One or more search parameters are not supported for this resource.",
                StatusCodes.Status400BadRequest);

        if (!HasValidQueryValue("identifier", identifier) ||
            !HasValidQueryValue("name", name) ||
            !HasValidQueryValue("active", active))
        {
            return InvalidSearch(
                "Each Practitioner search parameter must be provided once.");
        }

        if (!TryParseIdentifier(identifier, out var identifierSystem, out var identifierValue))
            return InvalidSearch("The identifier search parameter is invalid.");

        if (!string.IsNullOrEmpty(active) && !bool.TryParse(active, out _))
            return InvalidSearch("The active search parameter must be true or false.");

        bool? activeValue = string.IsNullOrEmpty(active) ? null : bool.Parse(active);
        var criteria = identifier is null && name is null && activeValue is null
            ? null
            : new PractitionerSearchCriteria(
                identifierSystem,
                identifierValue,
                name?.Trim(),
                activeValue);

        var practitioners = await _practitionerService.SearchAsync(
            criteria, cancellationToken);

        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = practitioners.Count
        };

        foreach (var practitioner in practitioners)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = practitioner,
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
    [ProducesResponseType(typeof(Practitioner), StatusCodes.Status201Created)]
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

        var (practitioner, error) = await ParsePractitionerBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (practitioner is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Practitioner resource.",
                StatusCodes.Status400BadRequest);

        var created = await _practitionerService.CreateAsync(
            practitioner, cancellationToken);

        Response.Headers.Location =
            $"{Request.Scheme}://{Request.Host}/Practitioner/{created.Id}";

        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Practitioner), StatusCodes.Status200OK)]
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
                "The Practitioner ID in the URL is invalid.",
                StatusCodes.Status400BadRequest);

        var (practitioner, error) = await ParsePractitionerBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (practitioner is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Practitioner resource.",
                StatusCodes.Status400BadRequest);

        if (!string.Equals(practitioner.Id, id, StringComparison.Ordinal))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Practitioner resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);

        var updated = await _practitionerService.UpdateAsync(
            id, practitioner, cancellationToken);

        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Practitioner not found.",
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

    private async Task<(Practitioner? Practitioner, ContentResult? Error)> ParsePractitionerBodyAsync(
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
                "The request body must contain a FHIR Practitioner resource.",
                StatusCodes.Status400BadRequest));
        }

        try
        {
            var resource = FhirJsonDeserializer.DEFAULT.DeserializeResource(json);
            if (resource is Practitioner practitioner)
                return (practitioner, null);

            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Practitioner resource.",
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
