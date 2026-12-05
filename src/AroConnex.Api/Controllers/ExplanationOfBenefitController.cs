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
[Route("ExplanationOfBenefit")]
public class ExplanationOfBenefitController(ExplanationOfBenefitService service) : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "identifier", "patient", "status", "created", "provider", "disposition",
        "care-team", "facility", "claim", "encounter"
    ];

    private const string StatusSystem = "http://hl7.org/fhir/fm-status";

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(ExplanationOfBenefit), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var explanation = await service.GetByIdAsync(id, cancellationToken);
        if (explanation is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "ExplanationOfBenefit not found.",
                StatusCodes.Status404NotFound);
        return FhirHttpResponses.Resource(explanation, request: Request);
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
        [FromQuery] string? created,
        [FromQuery] string? provider,
        [FromQuery] string? disposition,
        [FromQuery(Name = "care-team")] string? careTeam,
        [FromQuery] string? facility,
        [FromQuery] string? claim,
        [FromQuery] string? encounter,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported ExplanationOfBenefit search parameter.");
        if (!HasValidQueryValue("identifier", identifier) ||
            !HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("created", created) ||
            !HasValidQueryValue("provider", provider) ||
            !HasValidQueryValue("disposition", disposition) ||
            !HasValidQueryValue("care-team", careTeam) ||
            !HasValidQueryValue("facility", facility) ||
            !HasValidQueryValue("claim", claim) ||
            !HasValidQueryValue("encounter", encounter))
        {
            return InvalidSearch(
                "Each ExplanationOfBenefit search parameter must be provided once and must not contain a comma-separated OR list.");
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
        if (!FhirSearchParameterParsing.TryParseDate(created, out var createdCriteria))
            return InvalidSearch("The created date or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                provider,
                ["Practitioner", "Organization", "PractitionerRole"],
                out var providerReference))
        {
            return InvalidSearch("The provider parameter must identify a permitted provider.");
        }
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                careTeam,
                ["Practitioner", "Organization", "PractitionerRole"],
                out var careTeamReference))
        {
            return InvalidSearch("The care-team parameter must identify a permitted provider.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(facility, "Location", out var facilityReference))
            return InvalidSearch("The facility parameter must identify a Location.");
        if (!FhirSearchParameterParsing.TryParseReference(claim, "Claim", out var claimReference))
            return InvalidSearch("The claim parameter must identify a Claim.");
        if (!FhirSearchParameterParsing.TryParseReference(encounter, "Encounter", out var encounterReference))
            return InvalidSearch("The encounter parameter must identify an Encounter.");

        var criteria = Request.Query.Count == 0
            ? null
            : new ExplanationOfBenefitSearchCriteria(
                identifierSystem,
                identifierValue,
                patientReference,
                statusSystem,
                statusCode,
                createdCriteria,
                providerReference,
                disposition,
                careTeamReference,
                facilityReference,
                claimReference,
                encounterReference);
        var explanations = await service.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle { Type = Bundle.BundleType.Searchset, Total = explanations.Count };
        foreach (var explanation in explanations)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = explanation,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(ExplanationOfBenefit), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (explanation, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (explanation is null)
            return InvalidResource();
        if (explanation.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(explanation.Id))
            return InvalidId();

        var created = await service.CreateAsync(explanation, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/ExplanationOfBenefit/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(ExplanationOfBenefit), StatusCodes.Status200OK)]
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

        var (explanation, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (explanation is null)
            return InvalidResource();
        if (!string.Equals(explanation.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The ExplanationOfBenefit resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await service.UpdateAsync(id, explanation, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "ExplanationOfBenefit not found.",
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
            "The ExplanationOfBenefit ID is invalid.",
            StatusCodes.Status400BadRequest);

    private ContentResult InvalidResource() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR ExplanationOfBenefit resource.",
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

    private async Task<(ExplanationOfBenefit? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is ExplanationOfBenefit explanation
                ? (explanation, null)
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
