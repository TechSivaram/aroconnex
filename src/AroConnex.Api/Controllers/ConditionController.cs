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
[Route("Condition")]
public class ConditionController : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "patient",
        "encounter",
        "clinical-status",
        "verification-status",
        "category",
        "code",
        "onset-date",
        "recorded-date"
    ];

    private readonly ConditionService _conditionService;

    public ConditionController(ConditionService conditionService)
    {
        _conditionService = conditionService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Condition), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var condition = await _conditionService.GetByIdAsync(id, cancellationToken);
        if (condition is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Condition not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(condition);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? patient,
        [FromQuery] string? encounter,
        [FromQuery(Name = "clinical-status")] string? clinicalStatus,
        [FromQuery(Name = "verification-status")] string? verificationStatus,
        [FromQuery] string? category,
        [FromQuery] string? code,
        [FromQuery(Name = "onset-date")] string? onsetDate,
        [FromQuery(Name = "recorded-date")] string? recordedDate,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported Condition search parameter.");
        if (!HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("encounter", encounter) ||
            !HasValidQueryValue("clinical-status", clinicalStatus) ||
            !HasValidQueryValue("verification-status", verificationStatus) ||
            !HasValidQueryValue("category", category) ||
            !HasValidQueryValue("code", code) ||
            !HasValidQueryValue("onset-date", onsetDate) ||
            !HasValidQueryValue("recorded-date", recordedDate))
        {
            return InvalidSearch(
                "Each Condition search parameter must be provided once, must not be empty, and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseReference(patient, "Patient", out var patientReference))
            return InvalidSearch("The patient parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseReference(encounter, "Encounter", out var encounterReference))
            return InvalidSearch("The encounter parameter must identify an Encounter.");
        if (!TryParseToken(clinicalStatus, out var clinicalStatusSystem, out var clinicalStatusCode))
            return InvalidSearch("The clinical-status token is invalid.");
        if (!TryParseToken(
                verificationStatus,
                out var verificationStatusSystem,
                out var verificationStatusCode))
        {
            return InvalidSearch("The verification-status token is invalid.");
        }
        if (!TryParseToken(category, out var categorySystem, out var categoryCode))
            return InvalidSearch("The category token is invalid.");
        if (!TryParseToken(code, out var codeSystem, out var codeValue))
            return InvalidSearch("The code token is invalid.");
        if (!FhirSearchParameterParsing.TryParseDate(onsetDate, out var onsetDateCriteria))
            return InvalidSearch("The onset-date value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseDate(recordedDate, out var recordedDateCriteria))
            return InvalidSearch("The recorded-date value or prefix is invalid or unsupported.");

        var criteria = patient is null &&
                       encounter is null &&
                       clinicalStatus is null &&
                       verificationStatus is null &&
                       category is null &&
                       code is null &&
                       onsetDate is null &&
                       recordedDate is null
            ? null
            : new ConditionSearchCriteria(
                patientReference,
                encounterReference,
                clinicalStatusSystem,
                clinicalStatusCode,
                verificationStatusSystem,
                verificationStatusCode,
                categorySystem,
                categoryCode,
                codeSystem,
                codeValue,
                onsetDateCriteria,
                recordedDateCriteria);

        var conditions = await _conditionService.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = conditions.Count
        };
        foreach (var condition in conditions)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = condition,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Condition), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (condition, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (condition is null)
            return InvalidResource();
        if (condition.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(condition.Id))
            return InvalidId();

        var created = await _conditionService.CreateAsync(condition, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/Condition/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Condition), StatusCodes.Status200OK)]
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

        var (condition, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (condition is null)
            return InvalidResource();
        if (!string.Equals(condition.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Condition resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await _conditionService.UpdateAsync(id, condition, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Condition not found.",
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

    private static bool TryParseToken(
        string? value,
        out string? system,
        out string? code)
    {
        return FhirSearchParameterParsing.TryParseToken(value, out system, out code);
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
            "The Condition ID is invalid.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidResource()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR Condition resource.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidSearch(string diagnostics)
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            diagnostics,
            StatusCodes.Status400BadRequest);
    }

    private async Task<(Condition? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is Condition condition
                ? (condition, null)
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
