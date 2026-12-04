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
[Route("MedicationStatement")]
public class MedicationStatementController : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "patient",
        "status",
        "medication",
        "effective",
        "source",
        "subject",
        "category",
        "code"
    ];

    private const string StatusSystem =
        "http://hl7.org/fhir/CodeSystem/medication-statement-status";
    private readonly MedicationStatementService _medicationStatementService;

    public MedicationStatementController(MedicationStatementService medicationStatementService)
    {
        _medicationStatementService = medicationStatementService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(MedicationStatement), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var statement = await _medicationStatementService.GetByIdAsync(id, cancellationToken);
        if (statement is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "MedicationStatement not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(statement);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? patient,
        [FromQuery] string? status,
        [FromQuery] string? medication,
        [FromQuery] string? effective,
        [FromQuery] string? source,
        [FromQuery] string? subject,
        [FromQuery] string? category,
        [FromQuery] string? code,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported MedicationStatement search parameter.");
        if (!HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("medication", medication) ||
            !HasValidQueryValue("effective", effective) ||
            !HasValidQueryValue("source", source) ||
            !HasValidQueryValue("subject", subject) ||
            !HasValidQueryValue("category", category) ||
            !HasValidQueryValue("code", code))
        {
            return InvalidSearch(
                "Each MedicationStatement search parameter must be provided once, must not be empty, and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseReference(patient, "Patient", out var patientReference))
            return InvalidSearch("The patient parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseToken(
                status,
                StatusSystem,
                out var statusSystem,
                out var statusCode))
        {
            return InvalidSearch("The status token is invalid or uses an unsupported system.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(
                medication,
                "Medication",
                out var medicationReference))
        {
            return InvalidSearch("The medication parameter must identify a Medication.");
        }
        if (!FhirSearchParameterParsing.TryParseDate(effective, out var effectiveCriteria))
            return InvalidSearch("The effective value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                source,
                ["Organization", "Patient", "Practitioner", "PractitionerRole", "RelatedPerson"],
                out var sourceReference))
        {
            return InvalidSearch("The source parameter must identify a permitted information source.");
        }
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                subject,
                ["Group", "Patient"],
                out var subjectReference))
        {
            return InvalidSearch("The subject parameter must identify a Patient or Group.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(category, out var categorySystem, out var categoryCode))
            return InvalidSearch("The category token is invalid.");
        if (!FhirSearchParameterParsing.TryParseToken(code, out var codeSystem, out var codeValue))
            return InvalidSearch("The code token is invalid.");

        var criteria = patient is null &&
                       status is null &&
                       medication is null &&
                       effective is null &&
                       source is null &&
                       subject is null &&
                       category is null &&
                       code is null
            ? null
            : new MedicationStatementSearchCriteria(
                patientReference,
                statusSystem,
                statusCode,
                medicationReference,
                effectiveCriteria,
                sourceReference,
                subjectReference,
                categorySystem,
                categoryCode,
                codeSystem,
                codeValue);

        var statements = await _medicationStatementService.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = statements.Count
        };
        foreach (var statement in statements)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = statement,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(MedicationStatement), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (statement, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (statement is null)
            return InvalidResource();
        if (statement.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(statement.Id))
            return InvalidId();

        var created = await _medicationStatementService.CreateAsync(statement, cancellationToken);
        Response.Headers.Location =
            $"{Request.Scheme}://{Request.Host}/MedicationStatement/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(MedicationStatement), StatusCodes.Status200OK)]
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

        var (statement, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (statement is null)
            return InvalidResource();
        if (!string.Equals(statement.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The MedicationStatement resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await _medicationStatementService.UpdateAsync(id, statement, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "MedicationStatement not found.",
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
            "The MedicationStatement ID is invalid.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidResource()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR MedicationStatement resource.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidSearch(string diagnostics)
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            diagnostics,
            StatusCodes.Status400BadRequest);
    }

    private async Task<(MedicationStatement? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is MedicationStatement statement
                ? (statement, null)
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
