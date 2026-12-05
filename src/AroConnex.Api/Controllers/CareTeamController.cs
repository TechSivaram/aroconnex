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
[Route("CareTeam")]
public class CareTeamController(CareTeamService service) : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "patient", "subject", "encounter", "status", "category",
        "participant", "date", "identifier"
    ];

    private const string StatusSystem = "http://hl7.org/fhir/care-team-status";

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(CareTeam), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var careTeam = await service.GetByIdAsync(id, cancellationToken);
        if (careTeam is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "CareTeam not found.",
                StatusCodes.Status404NotFound);
        return FhirHttpResponses.Resource(careTeam, request: Request);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? patient,
        [FromQuery] string? subject,
        [FromQuery] string? encounter,
        [FromQuery] string? status,
        [FromQuery] string? category,
        [FromQuery] string? participant,
        [FromQuery] string? date,
        [FromQuery] string? identifier,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported CareTeam search parameter.");
        if (!HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("subject", subject) ||
            !HasValidQueryValue("encounter", encounter) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("category", category) ||
            !HasValidQueryValue("participant", participant) ||
            !HasValidQueryValue("date", date) ||
            !HasValidQueryValue("identifier", identifier))
        {
            return InvalidSearch(
                "Each CareTeam search parameter must be provided once and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseReference(patient, "Patient", out var patientReference))
            return InvalidSearch("The patient parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                subject,
                ["Patient", "Group"],
                out var subjectReference))
        {
            return InvalidSearch("The subject parameter must identify a Patient or Group.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(encounter, "Encounter", out var encounterReference))
            return InvalidSearch("The encounter parameter must identify an Encounter.");
        if (!FhirSearchParameterParsing.TryParseToken(
                status,
                StatusSystem,
                out var statusSystem,
                out var statusCode))
        {
            return InvalidSearch("The status token is invalid or uses an unsupported system.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                category,
                out var categorySystem,
                out var categoryCode))
        {
            return InvalidSearch("The category token is invalid.");
        }
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                participant,
                ["Practitioner", "Organization", "CareTeam", "Patient", "PractitionerRole", "RelatedPerson"],
                out var participantReference))
        {
            return InvalidSearch("The participant parameter must identify a permitted participant.");
        }
        if (!FhirSearchParameterParsing.TryParseDate(date, out var dateCriteria))
            return InvalidSearch("The date value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseToken(
                identifier,
                out var identifierSystem,
                out var identifierValue))
        {
            return InvalidSearch("The identifier token is invalid.");
        }

        var criteria = Request.Query.Count == 0
            ? null
            : new CareTeamSearchCriteria(
                patientReference,
                subjectReference,
                encounterReference,
                statusSystem,
                statusCode,
                categorySystem,
                categoryCode,
                participantReference,
                dateCriteria,
                identifierSystem,
                identifierValue);
        var careTeams = await service.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle { Type = Bundle.BundleType.Searchset, Total = careTeams.Count };
        foreach (var careTeam in careTeams)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = careTeam,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(CareTeam), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (careTeam, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (careTeam is null)
            return InvalidResource();
        if (careTeam.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(careTeam.Id))
            return InvalidId();

        var created = await service.CreateAsync(careTeam, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/CareTeam/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(CareTeam), StatusCodes.Status200OK)]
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

        var (careTeam, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (careTeam is null)
            return InvalidResource();
        if (!string.Equals(careTeam.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The CareTeam resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await service.UpdateAsync(id, careTeam, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "CareTeam not found.",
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
            "The CareTeam ID is invalid.",
            StatusCodes.Status400BadRequest);

    private ContentResult InvalidResource() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR CareTeam resource.",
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

    private async Task<(CareTeam? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is CareTeam careTeam
                ? (careTeam, null)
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
