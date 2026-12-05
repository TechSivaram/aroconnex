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
[Route("Coverage")]
public class CoverageController(CoverageService service) : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "identifier", "patient", "beneficiary", "subscriber", "policy-holder", "payor",
        "type", "status", "class-type", "class-value", "dependent"
    ];

    private const string StatusSystem = "http://hl7.org/fhir/fm-status";

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Coverage), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var coverage = await service.GetByIdAsync(id, cancellationToken);
        if (coverage is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Coverage not found.",
                StatusCodes.Status404NotFound);
        return FhirHttpResponses.Resource(coverage, request: Request);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? identifier,
        [FromQuery] string? patient,
        [FromQuery] string? beneficiary,
        [FromQuery] string? subscriber,
        [FromQuery(Name = "policy-holder")] string? policyHolder,
        [FromQuery] string? payor,
        [FromQuery] string? type,
        [FromQuery] string? status,
        [FromQuery(Name = "class-type")] string? classType,
        [FromQuery(Name = "class-value")] string? classValue,
        [FromQuery] string? dependent,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported Coverage search parameter.");
        if (!HasValidQueryValue("identifier", identifier) ||
            !HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("beneficiary", beneficiary) ||
            !HasValidQueryValue("subscriber", subscriber) ||
            !HasValidQueryValue("policy-holder", policyHolder) ||
            !HasValidQueryValue("payor", payor) ||
            !HasValidQueryValue("type", type) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("class-type", classType) ||
            !HasValidQueryValue("class-value", classValue) ||
            !HasValidQueryValue("dependent", dependent))
        {
            return InvalidSearch(
                "Each Coverage search parameter must be provided once and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseToken(
                identifier,
                out var identifierSystem,
                out var identifierValue))
            return InvalidSearch("The identifier token is invalid.");
        if (!FhirSearchParameterParsing.TryParseReference(patient, "Patient", out var patientReference))
            return InvalidSearch("The patient parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseReference(beneficiary, "Patient", out var beneficiaryReference))
            return InvalidSearch("The beneficiary parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                subscriber,
                ["Patient", "RelatedPerson"],
                out var subscriberReference))
        {
            return InvalidSearch("The subscriber parameter must identify a Patient or RelatedPerson.");
        }
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                policyHolder,
                ["Organization", "Patient", "RelatedPerson"],
                out var policyHolderReference))
        {
            return InvalidSearch("The policy-holder parameter must identify an Organization, Patient, or RelatedPerson.");
        }
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                payor,
                ["Organization", "Patient", "RelatedPerson"],
                out var payorReference))
        {
            return InvalidSearch("The payor parameter must identify an Organization, Patient, or RelatedPerson.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(type, out var typeSystem, out var typeCode))
            return InvalidSearch("The type token is invalid.");
        if (!FhirSearchParameterParsing.TryParseToken(
                status,
                StatusSystem,
                out var statusSystem,
                out var statusCode))
        {
            return InvalidSearch("The status token is invalid or uses an unsupported system.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                classType,
                out var classTypeSystem,
                out var classTypeCode))
        {
            return InvalidSearch("The class-type token is invalid.");
        }

        var criteria = Request.Query.Count == 0
            ? null
            : new CoverageSearchCriteria(
                identifierSystem,
                identifierValue,
                patientReference,
                beneficiaryReference,
                subscriberReference,
                policyHolderReference,
                payorReference,
                typeSystem,
                typeCode,
                statusSystem,
                statusCode,
                classTypeSystem,
                classTypeCode,
                classValue,
                dependent);
        var coverages = await service.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle { Type = Bundle.BundleType.Searchset, Total = coverages.Count };
        foreach (var coverage in coverages)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = coverage,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Coverage), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (coverage, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (coverage is null)
            return InvalidResource();
        if (coverage.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(coverage.Id))
            return InvalidId();

        var created = await service.CreateAsync(coverage, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/Coverage/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Coverage), StatusCodes.Status200OK)]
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

        var (coverage, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (coverage is null)
            return InvalidResource();
        if (!string.Equals(coverage.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Coverage resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await service.UpdateAsync(id, coverage, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Coverage not found.",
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
            "The Coverage ID is invalid.",
            StatusCodes.Status400BadRequest);

    private ContentResult InvalidResource() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR Coverage resource.",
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

    private async Task<(Coverage? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is Coverage coverage
                ? (coverage, null)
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
