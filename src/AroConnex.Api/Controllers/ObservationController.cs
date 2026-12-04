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
[Route("Observation")]
public class ObservationController : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "patient",
        "encounter",
        "category",
        "code",
        "status",
        "date",
        "subject"
    ];

    private const string ObservationStatusSystem = "http://hl7.org/fhir/observation-status";
    private readonly ObservationService _observationService;

    public ObservationController(ObservationService observationService)
    {
        _observationService = observationService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Observation), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var observation = await _observationService.GetByIdAsync(id, cancellationToken);
        if (observation is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Observation not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(observation);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? patient,
        [FromQuery] string? encounter,
        [FromQuery] string? category,
        [FromQuery] string? code,
        [FromQuery] string? status,
        [FromQuery] string? date,
        [FromQuery] string? subject,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported Observation search parameter.");
        if (!HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("encounter", encounter) ||
            !HasValidQueryValue("category", category) ||
            !HasValidQueryValue("code", code) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("date", date) ||
            !HasValidQueryValue("subject", subject))
        {
            return InvalidSearch(
                "Each Observation search parameter must be provided once, must not be empty, and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseReference(patient, "Patient", out var patientReference))
            return InvalidSearch("The patient parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseReference(encounter, "Encounter", out var encounterReference))
            return InvalidSearch("The encounter parameter must identify an Encounter.");
        if (!FhirSearchParameterParsing.TryParseToken(category, out var categorySystem, out var categoryCode))
            return InvalidSearch("The category token is invalid.");
        if (!FhirSearchParameterParsing.TryParseToken(code, out var codeSystem, out var codeValue))
            return InvalidSearch("The code token is invalid.");
        if (!FhirSearchParameterParsing.TryParseToken(status, out var statusSystem, out var statusCode))
            return InvalidSearch("The status token is invalid.");
        if (statusSystem is not null &&
            !string.Equals(statusSystem, ObservationStatusSystem, StringComparison.Ordinal))
        {
            return InvalidSearch("The status token system must be the FHIR Observation status code system.");
        }
        if (!FhirSearchParameterParsing.TryParseDate(date, out var dateCriteria))
            return InvalidSearch("The date value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseReference(subject, null, out var subjectReference))
            return InvalidSearch("The subject parameter must identify a valid resource reference.");

        var criteria = patient is null &&
                       encounter is null &&
                       category is null &&
                       code is null &&
                       status is null &&
                       date is null &&
                       subject is null
            ? null
            : new ObservationSearchCriteria(
                patientReference,
                encounterReference,
                categorySystem,
                categoryCode,
                codeSystem,
                codeValue,
                statusSystem,
                statusCode,
                dateCriteria,
                subjectReference);

        var observations = await _observationService.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = observations.Count
        };
        foreach (var observation in observations)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = observation,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Observation), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (observation, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (observation is null)
            return InvalidResource();
        if (observation.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(observation.Id))
            return InvalidId();

        var created = await _observationService.CreateAsync(observation, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/Observation/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Observation), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Update(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var (observation, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (observation is null)
            return InvalidResource();
        if (!string.Equals(observation.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Observation resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await _observationService.UpdateAsync(id, observation, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Observation not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(updated);
    }

    private bool HasOnlySupportedParameters()
    {
        return Request.Query.Keys.All(SupportedSearchParameters.Contains);
    }

    private bool HasValidQueryValue(string name, string? value)
    {
        if (!Request.Query.ContainsKey(name))
            return true;

        return Request.Query[name].Count == 1 &&
               !string.IsNullOrWhiteSpace(value) &&
               !value.Contains(',');
    }

    private ContentResult NotAcceptable()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.NotSupported,
            "The requested response format is not supported.",
            StatusCodes.Status406NotAcceptable);
    }

    private ContentResult InvalidId()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The Observation ID is invalid.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidResource()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR Observation resource.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidSearch(string diagnostics)
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            diagnostics,
            StatusCodes.Status400BadRequest);
    }

    private async Task<(Observation? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is Observation observation
                ? (observation, null)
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
