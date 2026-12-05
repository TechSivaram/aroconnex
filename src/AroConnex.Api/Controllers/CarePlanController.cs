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
[Route("CarePlan")]
public class CarePlanController(CarePlanService service) : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "patient", "subject", "encounter", "status", "intent", "category", "date",
        "goal", "activity-code", "activity-date", "performer", "part-of"
    ];

    private const string StatusSystem = "http://hl7.org/fhir/request-status";
    private const string IntentSystem = "http://hl7.org/fhir/request-intent";

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(CarePlan), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var carePlan = await service.GetByIdAsync(id, cancellationToken);
        if (carePlan is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "CarePlan not found.",
                StatusCodes.Status404NotFound);
        return FhirHttpResponses.Resource(carePlan, request: Request);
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
        [FromQuery] string? intent,
        [FromQuery] string? category,
        [FromQuery] string? date,
        [FromQuery] string? goal,
        [FromQuery(Name = "activity-code")] string? activityCode,
        [FromQuery(Name = "activity-date")] string? activityDate,
        [FromQuery] string? performer,
        [FromQuery(Name = "part-of")] string? partOf,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported CarePlan search parameter.");
        if (!HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("subject", subject) ||
            !HasValidQueryValue("encounter", encounter) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("intent", intent) ||
            !HasValidQueryValue("category", category) ||
            !HasValidQueryValue("date", date) ||
            !HasValidQueryValue("goal", goal) ||
            !HasValidQueryValue("activity-code", activityCode) ||
            !HasValidQueryValue("activity-date", activityDate) ||
            !HasValidQueryValue("performer", performer) ||
            !HasValidQueryValue("part-of", partOf))
        {
            return InvalidSearch(
                "Each CarePlan search parameter must be provided once and must not contain a comma-separated OR list.");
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
                intent,
                IntentSystem,
                out var intentSystem,
                out var intentCode))
        {
            return InvalidSearch("The intent token is invalid or uses an unsupported system.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                category,
                out var categorySystem,
                out var categoryCode))
        {
            return InvalidSearch("The category token is invalid.");
        }
        if (!FhirSearchParameterParsing.TryParseDate(date, out var dateCriteria))
            return InvalidSearch("The date value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseReference(goal, "Goal", out var goalReference))
            return InvalidSearch("The goal parameter must identify a Goal.");
        if (!FhirSearchParameterParsing.TryParseToken(
                activityCode,
                out var activityCodeSystem,
                out var activityCodeValue))
        {
            return InvalidSearch("The activity-code token is invalid.");
        }
        if (!FhirSearchParameterParsing.TryParseDate(activityDate, out var activityDateCriteria))
            return InvalidSearch("The activity-date value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                performer,
                [
                    "Practitioner", "Organization", "CareTeam", "Device", "Patient",
                    "HealthcareService", "PractitionerRole", "RelatedPerson"
                ],
                out var performerReference))
        {
            return InvalidSearch("The performer parameter must identify a permitted performer.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(partOf, "CarePlan", out var partOfReference))
            return InvalidSearch("The part-of parameter must identify a CarePlan.");

        var criteria = Request.Query.Count == 0
            ? null
            : new CarePlanSearchCriteria(
                patientReference,
                subjectReference,
                encounterReference,
                statusSystem,
                statusCode,
                intentSystem,
                intentCode,
                categorySystem,
                categoryCode,
                dateCriteria,
                goalReference,
                activityCodeSystem,
                activityCodeValue,
                activityDateCriteria,
                performerReference,
                partOfReference);
        var carePlans = await service.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle { Type = Bundle.BundleType.Searchset, Total = carePlans.Count };
        foreach (var carePlan in carePlans)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = carePlan,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(CarePlan), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (carePlan, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (carePlan is null)
            return InvalidResource();
        if (carePlan.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(carePlan.Id))
            return InvalidId();

        var created = await service.CreateAsync(carePlan, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/CarePlan/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(CarePlan), StatusCodes.Status200OK)]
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

        var (carePlan, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (carePlan is null)
            return InvalidResource();
        if (!string.Equals(carePlan.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The CarePlan resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await service.UpdateAsync(id, carePlan, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "CarePlan not found.",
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
            "The CarePlan ID is invalid.",
            StatusCodes.Status400BadRequest);

    private ContentResult InvalidResource() =>
        FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR CarePlan resource.",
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

    private async Task<(CarePlan? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is CarePlan carePlan
                ? (carePlan, null)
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
