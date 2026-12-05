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
[Route("Composition")]
public class CompositionController(CompositionService service) : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "identifier", "patient", "subject", "encounter", "date", "author", "type",
        "category", "status", "title", "attester", "custodian", "section",
        "confidentiality", "entry"
    ];

    private static readonly string[] AllResourceTypes = Enum.GetNames<ResourceType>();
    private const string StatusSystem = "http://hl7.org/fhir/composition-status";
    private const string ConfidentialitySystem =
        "http://terminology.hl7.org/CodeSystem/v3-Confidentiality";

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Composition), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var composition = await service.GetByIdAsync(id, cancellationToken);
        if (composition is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Composition not found.",
                StatusCodes.Status404NotFound);
        return FhirHttpResponses.Resource(composition, request: Request);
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
        [FromQuery] string? date,
        [FromQuery] string? author,
        [FromQuery] string? type,
        [FromQuery] string? category,
        [FromQuery] string? status,
        [FromQuery] string? title,
        [FromQuery] string? attester,
        [FromQuery] string? custodian,
        [FromQuery] string? section,
        [FromQuery] string? confidentiality,
        [FromQuery] string? entry,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported Composition search parameter.");
        if (!HasValidQueryValue("identifier", identifier) ||
            !HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("subject", subject) ||
            !HasValidQueryValue("encounter", encounter) ||
            !HasValidQueryValue("date", date) ||
            !HasValidQueryValue("author", author) ||
            !HasValidQueryValue("type", type) ||
            !HasValidQueryValue("category", category) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("title", title) ||
            !HasValidQueryValue("attester", attester) ||
            !HasValidQueryValue("custodian", custodian) ||
            !HasValidQueryValue("section", section) ||
            !HasValidQueryValue("confidentiality", confidentiality) ||
            !HasValidQueryValue("entry", entry))
        {
            return InvalidSearch(
                "Each Composition search parameter must be provided once and must not contain a comma-separated OR list.");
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
                AllResourceTypes,
                out var subjectReference))
        {
            return InvalidSearch("The subject parameter must identify a valid FHIR resource.");
        }
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                encounter,
                ["Encounter", "EpisodeOfCare"],
                out var encounterReference))
        {
            return InvalidSearch("The encounter parameter must identify an Encounter or EpisodeOfCare.");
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
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                attester,
                ["Practitioner", "Organization", "Patient", "PractitionerRole", "RelatedPerson"],
                out var attesterReference))
        {
            return InvalidSearch("The attester parameter must identify a permitted attester.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(
                custodian,
                "Organization",
                out var custodianReference))
        {
            return InvalidSearch("The custodian parameter must identify an Organization.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(section, out var sectionSystem, out var sectionCode))
            return InvalidSearch("The section token is invalid.");
        if (!FhirSearchParameterParsing.TryParseToken(
                confidentiality,
                ConfidentialitySystem,
                out var confidentialitySystem,
                out var confidentialityCode))
        {
            return InvalidSearch("The confidentiality token is invalid or uses an unsupported system.");
        }
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                entry,
                AllResourceTypes,
                out var entryReference))
        {
            return InvalidSearch("The entry parameter must identify a valid FHIR resource.");
        }

        var criteria = Request.Query.Count == 0
            ? null
            : new CompositionSearchCriteria(
                identifierSystem,
                identifierValue,
                patientReference,
                subjectReference,
                encounterReference,
                dateCriteria,
                authorReference,
                typeSystem,
                typeCode,
                categorySystem,
                categoryCode,
                statusSystem,
                statusCode,
                title,
                attesterReference,
                custodianReference,
                sectionSystem,
                sectionCode,
                confidentialitySystem,
                confidentialityCode,
                entryReference);
        var compositions = await service.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle { Type = Bundle.BundleType.Searchset, Total = compositions.Count };
        foreach (var composition in compositions)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = composition,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Composition), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (composition, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (composition is null)
            return InvalidResource();
        if (composition.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(composition.Id))
            return InvalidId();

        var created = await service.CreateAsync(composition, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/Composition/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Composition), StatusCodes.Status200OK)]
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

        var (composition, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (composition is null)
            return InvalidResource();
        if (!string.Equals(composition.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Composition resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await service.UpdateAsync(id, composition, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Composition not found.",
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
            "The Composition ID is invalid.",
            StatusCodes.Status400BadRequest);

    private ContentResult InvalidResource() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR Composition resource.",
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

    private async Task<(Composition? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is Composition composition
                ? (composition, null)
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
