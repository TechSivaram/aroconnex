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
[Route("Encounter")]
public class EncounterController : ControllerBase
{
    private const string StatusSystem = "http://hl7.org/fhir/encounter-status";

    private readonly EncounterService _encounterService;

    public EncounterController(EncounterService encounterService)
    {
        _encounterService = encounterService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Encounter), StatusCodes.Status200OK)]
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
                "The Encounter ID in the URL is invalid.",
                StatusCodes.Status400BadRequest);

        var encounter = await _encounterService.GetByIdAsync(
            id, cancellationToken);

        if (encounter is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Encounter not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(encounter, request: Request);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? identifier,
        [FromQuery] string? patient,
        [FromQuery] string? status,
        [FromQuery] string? date,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        if (!FhirHttpResponses.HasOnlySupportedSearchParameters(
                Request, new[] { "identifier", "patient", "status", "date" }))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "One or more search parameters are not supported for this resource.",
                StatusCodes.Status400BadRequest);

        if (!HasValidQueryValue("identifier", identifier) ||
            !HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("date", date))
        {
            return InvalidSearch(
                "Each Encounter search parameter must be provided once.");
        }

        if (!TryParseIdentifier(identifier, out var identifierSystem, out var identifierValue))
            return InvalidSearch("The identifier search parameter is invalid.");

        if (!TryParsePatientReference(patient, out var patientReference))
            return InvalidSearch("The patient search parameter must identify a Patient.");

        if (!FhirSearchParameterParsing.TryParseToken(
                status,
                StatusSystem,
                out var statusSystem,
                out var statusCode))
        {
            return InvalidSearch("The status token has an invalid format.");
        }

        if (!FhirSearchParameterParsing.TryParseDate(date, out var dateCriteria))
            return InvalidSearch("The date value or prefix is invalid or unsupported.");

        var criteria = identifierSystem is null &&
                       identifierValue is null &&
                       patientReference is null &&
                       statusSystem is null &&
                       statusCode is null &&
                       dateCriteria is null
            ? null
            : new EncounterSearchCriteria(
                identifierSystem,
                identifierValue,
                patientReference,
                statusSystem,
                statusCode,
                dateCriteria);

        var encounters = await _encounterService.SearchAsync(
            criteria, cancellationToken);

        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = encounters.Count
        };

        foreach (var encounter in encounters)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = encounter,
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
    [ProducesResponseType(typeof(Encounter), StatusCodes.Status201Created)]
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

        var (encounter, error) = await ParseEncounterBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (encounter is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Encounter resource.",
                StatusCodes.Status400BadRequest);

        var created = await _encounterService.CreateAsync(
            encounter, cancellationToken);

        Response.Headers.Location =
            $"{Request.Scheme}://{Request.Host}/Encounter/{created.Id}";

        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Encounter), StatusCodes.Status200OK)]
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
                "The Encounter ID in the URL is invalid.",
                StatusCodes.Status400BadRequest);

        var (encounter, error) = await ParseEncounterBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (encounter is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Encounter resource.",
                StatusCodes.Status400BadRequest);

        if (!string.Equals(encounter.Id, id, StringComparison.Ordinal))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Encounter resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);

        var updated = await _encounterService.UpdateAsync(
            id, encounter, cancellationToken);

        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Encounter not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(updated, request: Request);
    }

    private bool HasValidQueryValue(string name, string? value)
    {
        return FhirSearchParameterParsing.HasValidQueryValue(
            Request.Query,
            name,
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

    private static bool TryParsePatientReference(
        string? patient,
        out string? patientReference)
    {
        patientReference = null;
        if (string.IsNullOrEmpty(patient))
            return true;

        var reference = patient.Trim().TrimEnd('/');
        const string patientPath = "/Patient/";
        var patientPathIndex = reference.LastIndexOf(
            patientPath, StringComparison.OrdinalIgnoreCase);

        string patientId;
        if (patientPathIndex >= 0)
        {
            patientId = reference[(patientPathIndex + patientPath.Length)..];
        }
        else if (reference.StartsWith("Patient/", StringComparison.OrdinalIgnoreCase))
        {
            patientId = reference["Patient/".Length..];
        }
        else if (!reference.Contains('/'))
        {
            patientId = reference;
        }
        else
        {
            return false;
        }

        if (!IsValidFhirId(patientId))
            return false;

        patientReference = $"Patient/{patientId}";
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

    private async Task<(Encounter? Encounter, ContentResult? Error)> ParseEncounterBodyAsync(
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
                "The request body must contain a FHIR Encounter resource.",
                StatusCodes.Status400BadRequest));
        }

        try
        {
            var resource = FhirJsonDeserializer.DEFAULT.DeserializeResource(json);
            if (resource is Encounter encounter)
                return (encounter, null);

            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Encounter resource.",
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
