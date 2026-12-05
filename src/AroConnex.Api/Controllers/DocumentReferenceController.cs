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
[Route("DocumentReference")]
public class DocumentReferenceController(DocumentReferenceService service) : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "identifier", "patient", "subject", "encounter", "type", "category", "status",
        "date", "author", "custodian", "setting", "period", "facility", "relatesto",
        "security-label"
    ];

    private const string StatusSystem = "http://hl7.org/fhir/document-reference-status";

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(DocumentReference), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var document = await service.GetByIdAsync(id, cancellationToken);
        if (document is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "DocumentReference not found.",
                StatusCodes.Status404NotFound);
        return FhirHttpResponses.Resource(document, request: Request);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? identifier,
        [FromQuery] string? patient,
        [FromQuery] string? subject,
        [FromQuery] string? encounter,
        [FromQuery] string? type,
        [FromQuery] string? category,
        [FromQuery] string? status,
        [FromQuery] string? date,
        [FromQuery] string? author,
        [FromQuery] string? custodian,
        [FromQuery] string? setting,
        [FromQuery] string? period,
        [FromQuery] string? facility,
        [FromQuery] string? relatesto,
        [FromQuery(Name = "security-label")] string? securityLabel,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported DocumentReference search parameter.");
        if (!HasValidQueryValue("identifier", identifier) ||
            !HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("subject", subject) ||
            !HasValidQueryValue("encounter", encounter) ||
            !HasValidQueryValue("type", type) ||
            !HasValidQueryValue("category", category) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("date", date) ||
            !HasValidQueryValue("author", author) ||
            !HasValidQueryValue("custodian", custodian) ||
            !HasValidQueryValue("setting", setting) ||
            !HasValidQueryValue("period", period) ||
            !HasValidQueryValue("facility", facility) ||
            !HasValidQueryValue("relatesto", relatesto) ||
            !HasValidQueryValue("security-label", securityLabel))
        {
            return InvalidSearch(
                "Each DocumentReference search parameter must be provided once and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseToken(
                identifier,
                out var identifierSystem,
                out var identifierValue))
        {
            return InvalidSearch("The identifier token is invalid.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(patient, "Patient", out var patientReference))
            return InvalidSearch("The patient parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                subject,
                ["Practitioner", "Group", "Device", "Patient"],
                out var subjectReference))
        {
            return InvalidSearch("The subject parameter must identify a permitted DocumentReference subject.");
        }
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                encounter,
                ["Encounter", "EpisodeOfCare"],
                out var encounterReference))
        {
            return InvalidSearch("The encounter parameter must identify an Encounter or EpisodeOfCare.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(type, out var typeSystem, out var typeCode))
            return InvalidSearch("The type token is invalid.");
        if (!FhirSearchParameterParsing.TryParseToken(category, out var categorySystem, out var categoryCode))
            return InvalidSearch("The category token is invalid.");
        if (!FhirSearchParameterParsing.TryParseToken(
                status,
                StatusSystem,
                out var statusSystem,
                out var statusCode))
        {
            return InvalidSearch("The status token is invalid or uses an unsupported system.");
        }
        if (!FhirSearchParameterParsing.TryParseDate(date, out var dateCriteria))
            return InvalidSearch("The date value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                author,
                ["Practitioner", "Organization", "Device", "Patient", "PractitionerRole", "RelatedPerson"],
                out var authorReference))
        {
            return InvalidSearch("The author parameter must identify a permitted author.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(
                custodian,
                "Organization",
                out var custodianReference))
        {
            return InvalidSearch("The custodian parameter must identify an Organization.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(setting, out var settingSystem, out var settingCode))
            return InvalidSearch("The setting token is invalid.");
        if (!FhirSearchParameterParsing.TryParseDate(period, out var periodCriteria))
            return InvalidSearch("The period value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseToken(facility, out var facilitySystem, out var facilityCode))
            return InvalidSearch("The facility token is invalid.");
        if (!FhirSearchParameterParsing.TryParseReference(
                relatesto,
                "DocumentReference",
                out var relatesToReference))
        {
            return InvalidSearch("The relatesto parameter must identify a DocumentReference.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                securityLabel,
                out var securityLabelSystem,
                out var securityLabelCode))
        {
            return InvalidSearch("The security-label token is invalid.");
        }

        var criteria = Request.Query.Count == 0
            ? null
            : new DocumentReferenceSearchCriteria(
                identifierSystem,
                identifierValue,
                patientReference,
                subjectReference,
                encounterReference,
                typeSystem,
                typeCode,
                categorySystem,
                categoryCode,
                statusSystem,
                statusCode,
                dateCriteria,
                authorReference,
                custodianReference,
                settingSystem,
                settingCode,
                periodCriteria,
                facilitySystem,
                facilityCode,
                relatesToReference,
                securityLabelSystem,
                securityLabelCode);
        var documents = await service.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle { Type = Bundle.BundleType.Searchset, Total = documents.Count };
        foreach (var document in documents)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = document,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(DocumentReference), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (document, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (document is null)
            return InvalidResource();
        if (document.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(document.Id))
            return InvalidId();

        var created = await service.CreateAsync(document, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/DocumentReference/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(DocumentReference), StatusCodes.Status200OK)]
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

        var (document, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (document is null)
            return InvalidResource();
        if (!string.Equals(document.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The DocumentReference resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await service.UpdateAsync(id, document, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "DocumentReference not found.",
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
            "The DocumentReference ID is invalid.",
            StatusCodes.Status400BadRequest);

    private ContentResult InvalidResource() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR DocumentReference resource.",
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

    private async Task<(DocumentReference? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is DocumentReference document
                ? (document, null)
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
