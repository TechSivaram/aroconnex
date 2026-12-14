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
[Route("DiagnosticReport")]
public class DiagnosticReportController(DiagnosticReportService service) : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "patient", "encounter", "category", "code", "code:text", "date", "issued",
        "status", "performer", "result", "specimen", "_sort"
    ];

    private const string StatusSystem = "http://hl7.org/fhir/diagnostic-report-status";

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(DiagnosticReport), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var report = await service.GetByIdAsync(id, cancellationToken);
        if (report is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "DiagnosticReport not found.",
                StatusCodes.Status404NotFound);
        return FhirHttpResponses.Resource(report, request: Request);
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
        [FromQuery] string? date,
        [FromQuery] string? issued,
        [FromQuery] string? status,
        [FromQuery] string? performer,
        [FromQuery] string? result,
        [FromQuery] string? specimen,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported DiagnosticReport search parameter.");
        if (!HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("encounter", encounter) ||
            !HasValidQueryValue("category", category) ||
            !HasValidQueryValue("code", code) ||
            !HasValidQueryValue("code:text", Request.Query["code:text"].FirstOrDefault()) ||
            !HasValidQueryValue("date", date) ||
            !HasValidQueryValue("issued", issued) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("performer", performer) ||
            !HasValidQueryValue("result", result) ||
            !HasValidQueryValue("specimen", specimen))
        {
            return InvalidSearch(
                "Each DiagnosticReport search parameter must be provided once and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseReference(patient, "Patient", out var patientReference))
            return InvalidSearch("The patient parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                encounter,
                ["Encounter", "EpisodeOfCare"],
                out var encounterReference))
        {
            return InvalidSearch("The encounter parameter must identify an Encounter or EpisodeOfCare.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                category,
                out var categorySystem,
                out var categoryCode))
        {
            return InvalidSearch("The category token is invalid.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(code, out var codeSystem, out var codeValue))
            return InvalidSearch("The code token is invalid.");

        var codeText = Request.Query["code:text"].FirstOrDefault();
        if (codeText is not null && string.IsNullOrWhiteSpace(codeText))
            return InvalidSearch("The code:text modifier requires a non-empty search value.");
        if (!FhirSearchParameterParsing.TryParseDate(date, out var dateCriteria))
            return InvalidSearch("The date value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseDate(issued, out var issuedCriteria))
            return InvalidSearch("The issued value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseToken(
                status,
                StatusSystem,
                out var statusSystem,
                out var statusCode))
        {
            return InvalidSearch("The status token is invalid or uses an unsupported system.");
        }
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                performer,
                ["Practitioner", "Organization", "CareTeam", "PractitionerRole"],
                out var performerReference))
        {
            return InvalidSearch("The performer parameter must identify a permitted performer.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(
                result,
                "Observation",
                out var resultReference))
        {
            return InvalidSearch("The result parameter must identify an Observation.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(
                specimen,
                "Specimen",
                out var specimenReference))
        {
            return InvalidSearch("The specimen parameter must identify a Specimen.");
        }

        var sortValues = Request.Query["_sort"];
        if (sortValues.Count > 1 ||
            (sortValues.Count == 1 && sortValues[0] is not ("date" or "-date")))
        {
            return InvalidSearch("DiagnosticReport supports only _sort=date or _sort=-date, provided once.");
        }
        var sortByDateDescending = sortValues.FirstOrDefault() == "-date";

        var criteria = patient is null && encounter is null && category is null && code is null &&
                       date is null && issued is null && status is null && performer is null &&
                       result is null && specimen is null && codeText is null && sortValues.Count == 0
            ? null
            : new DiagnosticReportSearchCriteria(
                patientReference,
                encounterReference,
                categorySystem,
                categoryCode,
                codeSystem,
                codeValue,
                dateCriteria,
                issuedCriteria,
                statusSystem,
                statusCode,
                performerReference,
                resultReference,
                specimenReference,
                sortValues.Count == 1,
                sortByDateDescending,
                codeText);
        var reports = await service.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle { Type = Bundle.BundleType.Searchset, Total = reports.Count };
        foreach (var report in reports)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = report,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(DiagnosticReport), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (report, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (report is null)
            return InvalidResource();
        if (report.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(report.Id))
            return InvalidId();

        var created = await service.CreateAsync(report, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/DiagnosticReport/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(DiagnosticReport), StatusCodes.Status200OK)]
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

        var (report, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (report is null)
            return InvalidResource();
        if (!string.Equals(report.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The DiagnosticReport resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await service.UpdateAsync(id, report, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "DiagnosticReport not found.",
                StatusCodes.Status404NotFound);
        return FhirHttpResponses.Resource(updated, request: Request);
    }

    private bool HasOnlySupportedParameters() =>
        FhirHttpResponses.HasOnlySupportedSearchParameters(Request, SupportedSearchParameters);

    private bool HasValidQueryValue(string name, string? value) =>
        FhirSearchParameterParsing.HasValidQueryValue(Request.Query, name, value);

    private ContentResult NotAcceptable() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.NotSupported,
            "The requested response format is not supported.",
            StatusCodes.Status406NotAcceptable);

    private ContentResult InvalidId() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The DiagnosticReport ID is invalid.",
            StatusCodes.Status400BadRequest);

    private ContentResult InvalidResource() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR DiagnosticReport resource.",
            StatusCodes.Status400BadRequest);

    private ContentResult InvalidSearch(string diagnostics) =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            diagnostics,
            StatusCodes.Status400BadRequest);

    private ContentResult InvalidFhirJson() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body contains malformed or invalid FHIR JSON.",
            StatusCodes.Status400BadRequest);

    private async Task<(DiagnosticReport? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is DiagnosticReport report
                ? (report, null)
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
}
