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
[Route("Specimen")]
public class SpecimenController(SpecimenService service) : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "patient", "subject", "type", "status", "collected", "collector",
        "parent", "identifier", "accession"
    ];

    private const string StatusSystem = "http://hl7.org/fhir/specimen-status";

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Specimen), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var specimen = await service.GetByIdAsync(id, cancellationToken);
        if (specimen is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Specimen not found.",
                StatusCodes.Status404NotFound);
        return FhirHttpResponses.Resource(specimen, request: Request);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? patient,
        [FromQuery] string? subject,
        [FromQuery] string? type,
        [FromQuery] string? status,
        [FromQuery] string? collected,
        [FromQuery] string? collector,
        [FromQuery] string? parent,
        [FromQuery] string? identifier,
        [FromQuery] string? accession,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported Specimen search parameter.");
        if (!HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("subject", subject) ||
            !HasValidQueryValue("type", type) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("collected", collected) ||
            !HasValidQueryValue("collector", collector) ||
            !HasValidQueryValue("parent", parent) ||
            !HasValidQueryValue("identifier", identifier) ||
            !HasValidQueryValue("accession", accession))
        {
            return InvalidSearch(
                "Each Specimen search parameter must be provided once and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseReference(patient, "Patient", out var patientReference))
            return InvalidSearch("The patient parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                subject,
                ["Group", "Device", "Patient", "Substance", "Location"],
                out var subjectReference))
        {
            return InvalidSearch("The subject parameter must identify a permitted subject.");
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
        if (!FhirSearchParameterParsing.TryParseDate(collected, out var collectedCriteria))
            return InvalidSearch("The collected value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                collector,
                ["Practitioner", "PractitionerRole"],
                out var collectorReference))
        {
            return InvalidSearch("The collector parameter must identify a Practitioner or PractitionerRole.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(
                parent,
                "Specimen",
                out var parentReference))
        {
            return InvalidSearch("The parent parameter must identify a Specimen.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                identifier,
                out var identifierSystem,
                out var identifierValue))
        {
            return InvalidSearch("The identifier token is invalid.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                accession,
                out var accessionSystem,
                out var accessionValue))
        {
            return InvalidSearch("The accession token is invalid.");
        }

        var criteria = patient is null && subject is null && type is null && status is null &&
                       collected is null && collector is null && parent is null &&
                       identifier is null && accession is null
            ? null
            : new SpecimenSearchCriteria(
                patientReference,
                subjectReference,
                typeSystem,
                typeCode,
                statusSystem,
                statusCode,
                collectedCriteria,
                collectorReference,
                parentReference,
                identifierSystem,
                identifierValue,
                accessionSystem,
                accessionValue);
        var specimens = await service.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle { Type = Bundle.BundleType.Searchset, Total = specimens.Count };
        foreach (var specimen in specimens)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = specimen,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Specimen), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (specimen, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (specimen is null)
            return InvalidResource();
        if (specimen.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(specimen.Id))
            return InvalidId();

        var created = await service.CreateAsync(specimen, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/Specimen/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Specimen), StatusCodes.Status200OK)]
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

        var (specimen, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (specimen is null)
            return InvalidResource();
        if (!string.Equals(specimen.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Specimen resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await service.UpdateAsync(id, specimen, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Specimen not found.",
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
            "The Specimen ID is invalid.",
            StatusCodes.Status400BadRequest);

    private ContentResult InvalidResource() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR Specimen resource.",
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

    private async Task<(Specimen? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is Specimen specimen
                ? (specimen, null)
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
