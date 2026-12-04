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
[Route("MedicationRequest")]
public class MedicationRequestController : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "patient",
        "encounter",
        "authoredon",
        "status",
        "intent",
        "category",
        "code",
        "requester",
        "medication",
        "subject"
    ];

    private const string StatusSystem = "http://hl7.org/fhir/CodeSystem/medicationrequest-status";
    private const string IntentSystem = "http://hl7.org/fhir/CodeSystem/medicationrequest-intent";
    private readonly MedicationRequestService _medicationRequestService;

    public MedicationRequestController(MedicationRequestService medicationRequestService)
    {
        _medicationRequestService = medicationRequestService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(MedicationRequest), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var medicationRequest = await _medicationRequestService.GetByIdAsync(id, cancellationToken);
        if (medicationRequest is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "MedicationRequest not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(medicationRequest);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? patient,
        [FromQuery] string? encounter,
        [FromQuery] string? authoredon,
        [FromQuery] string? status,
        [FromQuery] string? intent,
        [FromQuery] string? category,
        [FromQuery] string? code,
        [FromQuery] string? requester,
        [FromQuery] string? medication,
        [FromQuery] string? subject,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported MedicationRequest search parameter.");
        if (!HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("encounter", encounter) ||
            !HasValidQueryValue("authoredon", authoredon) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("intent", intent) ||
            !HasValidQueryValue("category", category) ||
            !HasValidQueryValue("code", code) ||
            !HasValidQueryValue("requester", requester) ||
            !HasValidQueryValue("medication", medication) ||
            !HasValidQueryValue("subject", subject))
        {
            return InvalidSearch(
                "Each MedicationRequest search parameter must be provided once, must not be empty, and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseReference(patient, "Patient", out var patientReference))
            return InvalidSearch("The patient parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseReference(encounter, "Encounter", out var encounterReference))
            return InvalidSearch("The encounter parameter must identify an Encounter.");
        if (!FhirSearchParameterParsing.TryParseDate(authoredon, out var authoredOnCriteria))
            return InvalidSearch("The authoredon value or prefix is invalid or unsupported.");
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
        if (!FhirSearchParameterParsing.TryParseToken(category, out var categorySystem, out var categoryCode))
            return InvalidSearch("The category token is invalid.");
        if (!FhirSearchParameterParsing.TryParseToken(code, out var codeSystem, out var codeValue))
            return InvalidSearch("The code token is invalid.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                requester,
                ["Device", "Organization", "Patient", "Practitioner", "PractitionerRole", "RelatedPerson"],
                out var requesterReference))
        {
            return InvalidSearch("The requester parameter must identify a permitted FHIR requester.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(
                medication,
                "Medication",
                out var medicationReference))
        {
            return InvalidSearch("The medication parameter must identify a Medication.");
        }
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                subject,
                ["Group", "Patient"],
                out var subjectReference))
        {
            return InvalidSearch("The subject parameter must identify a Patient or Group.");
        }

        var criteria = patient is null &&
                       encounter is null &&
                       authoredon is null &&
                       status is null &&
                       intent is null &&
                       category is null &&
                       code is null &&
                       requester is null &&
                       medication is null &&
                       subject is null
            ? null
            : new MedicationRequestSearchCriteria(
                patientReference,
                encounterReference,
                authoredOnCriteria,
                statusSystem,
                statusCode,
                intentSystem,
                intentCode,
                categorySystem,
                categoryCode,
                codeSystem,
                codeValue,
                requesterReference,
                medicationReference,
                subjectReference);

        var medicationRequests = await _medicationRequestService.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = medicationRequests.Count
        };
        foreach (var request in medicationRequests)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = request,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(MedicationRequest), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (medicationRequest, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (medicationRequest is null)
            return InvalidResource();
        if (medicationRequest.Id is not null &&
            !FhirSearchParameterParsing.IsValidFhirId(medicationRequest.Id))
        {
            return InvalidId();
        }

        var created = await _medicationRequestService.CreateAsync(medicationRequest, cancellationToken);
        Response.Headers.Location =
            $"{Request.Scheme}://{Request.Host}/MedicationRequest/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(MedicationRequest), StatusCodes.Status200OK)]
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

        var (medicationRequest, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (medicationRequest is null)
            return InvalidResource();
        if (!string.Equals(medicationRequest.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The MedicationRequest resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await _medicationRequestService.UpdateAsync(id, medicationRequest, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "MedicationRequest not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(updated);
    }

    private bool HasOnlySupportedParameters()
    {
        return Request.Query.Keys.All(SupportedSearchParameters.Contains);
    }

    private bool HasValidQueryValue(string name, string? value)
    {
        if (!Request.Query.ContainsKey(name))
            return true;

        return Request.Query[name].Count == 1 &&
               !string.IsNullOrWhiteSpace(value) &&
               !value.Contains(',');
    }

    private ContentResult NotAcceptable()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.NotSupported,
            "The requested response format is not supported.",
            StatusCodes.Status406NotAcceptable);
    }

    private ContentResult InvalidId()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The MedicationRequest ID is invalid.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidResource()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR MedicationRequest resource.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidSearch(string diagnostics)
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            diagnostics,
            StatusCodes.Status400BadRequest);
    }

    private async Task<(MedicationRequest? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is MedicationRequest medicationRequest
                ? (medicationRequest, null)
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

    private ContentResult InvalidFhirJson()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body contains malformed or invalid FHIR JSON.",
            StatusCodes.Status400BadRequest);
    }
}
