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
[Route("Goal")]
public class GoalController(GoalService service) : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "patient", "subject", "lifecycle-status", "achievement-status",
        "category", "target-date", "start-date"
    ];

    private const string LifecycleStatusSystem = "http://hl7.org/fhir/goal-status";

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Goal), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var goal = await service.GetByIdAsync(id, cancellationToken);
        if (goal is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Goal not found.",
                StatusCodes.Status404NotFound);
        return FhirHttpResponses.Resource(goal, request: Request);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? patient,
        [FromQuery] string? subject,
        [FromQuery(Name = "lifecycle-status")] string? lifecycleStatus,
        [FromQuery(Name = "achievement-status")] string? achievementStatus,
        [FromQuery] string? category,
        [FromQuery(Name = "target-date")] string? targetDate,
        [FromQuery(Name = "start-date")] string? startDate,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported Goal search parameter.");
        if (!HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("subject", subject) ||
            !HasValidQueryValue("lifecycle-status", lifecycleStatus) ||
            !HasValidQueryValue("achievement-status", achievementStatus) ||
            !HasValidQueryValue("category", category) ||
            !HasValidQueryValue("target-date", targetDate) ||
            !HasValidQueryValue("start-date", startDate))
        {
            return InvalidSearch(
                "Each Goal search parameter must be provided once and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseReference(patient, "Patient", out var patientReference))
            return InvalidSearch("The patient parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                subject,
                ["Patient", "Group", "Organization"],
                out var subjectReference))
        {
            return InvalidSearch("The subject parameter must identify a Patient, Group, or Organization.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                lifecycleStatus,
                LifecycleStatusSystem,
                out var lifecycleStatusSystem,
                out var lifecycleStatusCode))
        {
            return InvalidSearch("The lifecycle-status token is invalid or uses an unsupported system.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                achievementStatus,
                out var achievementStatusSystem,
                out var achievementStatusCode))
        {
            return InvalidSearch("The achievement-status token is invalid.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                category,
                out var categorySystem,
                out var categoryCode))
        {
            return InvalidSearch("The category token is invalid.");
        }
        if (!FhirSearchParameterParsing.TryParseDate(targetDate, out var targetDateCriteria))
            return InvalidSearch("The target-date value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseDate(startDate, out var startDateCriteria))
            return InvalidSearch("The start-date value or prefix is invalid or unsupported.");

        var criteria = Request.Query.Count == 0
            ? null
            : new GoalSearchCriteria(
                patientReference,
                subjectReference,
                lifecycleStatusSystem,
                lifecycleStatusCode,
                achievementStatusSystem,
                achievementStatusCode,
                categorySystem,
                categoryCode,
                targetDateCriteria,
                startDateCriteria);
        var goals = await service.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle { Type = Bundle.BundleType.Searchset, Total = goals.Count };
        foreach (var goal in goals)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = goal,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Goal), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (goal, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (goal is null)
            return InvalidResource();
        if (goal.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(goal.Id))
            return InvalidId();

        var created = await service.CreateAsync(goal, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/Goal/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Goal), StatusCodes.Status200OK)]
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

        var (goal, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (goal is null)
            return InvalidResource();
        if (!string.Equals(goal.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Goal resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await service.UpdateAsync(id, goal, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Goal not found.",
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
            "The Goal ID is invalid.",
            StatusCodes.Status400BadRequest);

    private ContentResult InvalidResource() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR Goal resource.",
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

    private async Task<(Goal? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is Goal goal
                ? (goal, null)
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
