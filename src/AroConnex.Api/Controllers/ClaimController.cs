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
[Route("Claim")]
public class ClaimController(ClaimService service) : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "identifier", "patient", "status", "use", "created", "insurer", "provider",
        "priority", "encounter", "care-team", "facility", "item-udi"
    ];

    private const string StatusSystem = "http://hl7.org/fhir/fm-status";
    private const string UseSystem = "http://hl7.org/fhir/claim-use";

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Claim), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var claim = await service.GetByIdAsync(id, cancellationToken);
        if (claim is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Claim not found.",
                StatusCodes.Status404NotFound);
        return FhirHttpResponses.Resource(claim, request: Request);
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
        [FromQuery] string? use,
        [FromQuery] string? created,
        [FromQuery] string? insurer,
        [FromQuery] string? provider,
        [FromQuery] string? priority,
        [FromQuery] string? encounter,
        [FromQuery(Name = "care-team")] string? careTeam,
        [FromQuery] string? facility,
        [FromQuery(Name = "item-udi")] string? itemUdi,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported Claim search parameter.");
        if (!HasValidQueryValue("identifier", identifier) ||
            !HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("use", use) ||
            !HasValidQueryValue("created", created) ||
            !HasValidQueryValue("insurer", insurer) ||
            !HasValidQueryValue("provider", provider) ||
            !HasValidQueryValue("priority", priority) ||
            !HasValidQueryValue("encounter", encounter) ||
            !HasValidQueryValue("care-team", careTeam) ||
            !HasValidQueryValue("facility", facility) ||
            !HasValidQueryValue("item-udi", itemUdi))
        {
            return InvalidSearch(
                "Each Claim search parameter must be provided once and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseToken(
                identifier,
                out var identifierSystem,
                out var identifierValue))
            return InvalidSearch("The identifier token is invalid.");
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
        if (!FhirSearchParameterParsing.TryParseToken(
                use,
                UseSystem,
                out var useSystem,
                out var useCode))
        {
            return InvalidSearch("The use token is invalid or uses an unsupported system.");
        }
        if (!FhirSearchParameterParsing.TryParseDate(created, out var createdCriteria))
            return InvalidSearch("The created date or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseReference(insurer, "Organization", out var insurerReference))
            return InvalidSearch("The insurer parameter must identify an Organization.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                provider,
                ["Practitioner", "Organization", "PractitionerRole"],
                out var providerReference))
        {
            return InvalidSearch("The provider parameter must identify a permitted Claim provider.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                priority,
                out var prioritySystem,
                out var priorityCode))
        {
            return InvalidSearch("The priority token is invalid.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(encounter, "Encounter", out var encounterReference))
            return InvalidSearch("The encounter parameter must identify an Encounter.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                careTeam,
                ["Practitioner", "Organization", "PractitionerRole"],
                out var careTeamReference))
        {
            return InvalidSearch("The care-team parameter must identify a permitted provider.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(facility, "Location", out var facilityReference))
            return InvalidSearch("The facility parameter must identify a Location.");
        if (!FhirSearchParameterParsing.TryParseReference(itemUdi, "Device", out var itemUdiReference))
            return InvalidSearch("The item-udi parameter must identify a Device.");

        var criteria = Request.Query.Count == 0
            ? null
            : new ClaimSearchCriteria(
                identifierSystem,
                identifierValue,
                patientReference,
                statusSystem,
                statusCode,
                useSystem,
                useCode,
                createdCriteria,
                insurerReference,
                providerReference,
                prioritySystem,
                priorityCode,
                encounterReference,
                careTeamReference,
                facilityReference,
                itemUdiReference);
        var claims = await service.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle { Type = Bundle.BundleType.Searchset, Total = claims.Count };
        foreach (var claim in claims)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = claim,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Claim), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (claim, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (claim is null)
            return InvalidResource();
        if (claim.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(claim.Id))
            return InvalidId();

        var created = await service.CreateAsync(claim, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/Claim/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Claim), StatusCodes.Status200OK)]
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

        var (claim, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (claim is null)
            return InvalidResource();
        if (!string.Equals(claim.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Claim resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await service.UpdateAsync(id, claim, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Claim not found.",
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
            "The Claim ID is invalid.",
            StatusCodes.Status400BadRequest);

    private ContentResult InvalidResource() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR Claim resource.",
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

    private async Task<(Claim? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is Claim claim
                ? (claim, null)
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
