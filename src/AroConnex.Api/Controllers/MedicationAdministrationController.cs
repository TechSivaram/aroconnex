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
[Route("MedicationAdministration")]
public class MedicationAdministrationController : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "patient",
        "context",
        "effective-time",
        "medication",
        "status",
        "subject",
        "request",
        "performer",
        "code"
    ];

    private const string StatusSystem =
        "http://terminology.hl7.org/CodeSystem/medication-admin-status";
    private readonly MedicationAdministrationService _medicationAdministrationService;

    public MedicationAdministrationController(
        MedicationAdministrationService medicationAdministrationService)
    {
        _medicationAdministrationService = medicationAdministrationService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(MedicationAdministration), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var administration = await _medicationAdministrationService.GetByIdAsync(id, cancellationToken);
        if (administration is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "MedicationAdministration not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(administration);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? patient,
        [FromQuery] string? context,
        [FromQuery(Name = "effective-time")] string? effectiveTime,
        [FromQuery] string? medication,
        [FromQuery] string? status,
        [FromQuery] string? subject,
        [FromQuery] string? request,
        [FromQuery] string? performer,
        [FromQuery] string? code,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch(
                "The request contains an unsupported MedicationAdministration search parameter.");
        if (!HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("context", context) ||
            !HasValidQueryValue("effective-time", effectiveTime) ||
            !HasValidQueryValue("medication", medication) ||
            !HasValidQueryValue("status", status) ||
            !HasValidQueryValue("subject", subject) ||
            !HasValidQueryValue("request", request) ||
            !HasValidQueryValue("performer", performer) ||
            !HasValidQueryValue("code", code))
        {
            return InvalidSearch(
                "Each MedicationAdministration search parameter must be provided once, must not be empty, and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseReference(patient, "Patient", out var patientReference))
            return InvalidSearch("The patient parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                context,
                ["Encounter", "EpisodeOfCare"],
                out var contextReference))
        {
            return InvalidSearch(
                "The context parameter must identify an Encounter or EpisodeOfCare.");
        }
        if (!FhirSearchParameterParsing.TryParseDate(effectiveTime, out var effectiveCriteria))
            return InvalidSearch("The effective-time value or prefix is invalid or unsupported.");
        if (!FhirSearchParameterParsing.TryParseReference(
                medication,
                "Medication",
                out var medicationReference))
        {
            return InvalidSearch("The medication parameter must identify a Medication.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                status,
                StatusSystem,
                out var statusSystem,
                out var statusCode))
        {
            return InvalidSearch("The status token is invalid or uses an unsupported system.");
        }
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                subject,
                ["Group", "Patient"],
                out var subjectReference))
        {
            return InvalidSearch("The subject parameter must identify a Patient or Group.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(
                request,
                "MedicationRequest",
                out var requestReference))
        {
            return InvalidSearch("The request parameter must identify a MedicationRequest.");
        }
        if (!FhirSearchParameterParsing.TryParseReferenceToAny(
                performer,
                ["Device", "Organization", "Patient", "Practitioner", "PractitionerRole", "RelatedPerson"],
                out var performerReference))
        {
            return InvalidSearch("The performer parameter must identify a permitted performer.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(code, out var codeSystem, out var codeValue))
            return InvalidSearch("The code token is invalid.");

        var criteria = patient is null &&
                       context is null &&
                       effectiveTime is null &&
                       medication is null &&
                       status is null &&
                       subject is null &&
                       request is null &&
                       performer is null &&
                       code is null
            ? null
            : new MedicationAdministrationSearchCriteria(
                patientReference,
                contextReference,
                effectiveCriteria,
                medicationReference,
                statusSystem,
                statusCode,
                subjectReference,
                requestReference,
                performerReference,
                codeSystem,
                codeValue);

        var administrations = await _medicationAdministrationService.SearchAsync(
            criteria,
            cancellationToken);
        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = administrations.Count
        };
        foreach (var administration in administrations)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = administration,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(MedicationAdministration), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (administration, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (administration is null)
            return InvalidResource();
        if (administration.Id is not null &&
            !FhirSearchParameterParsing.IsValidFhirId(administration.Id))
        {
            return InvalidId();
        }

        var created = await _medicationAdministrationService.CreateAsync(administration, cancellationToken);
        Response.Headers.Location =
            $"{Request.Scheme}://{Request.Host}/MedicationAdministration/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(MedicationAdministration), StatusCodes.Status200OK)]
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

        var (administration, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (administration is null)
            return InvalidResource();
        if (!string.Equals(administration.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The MedicationAdministration resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await _medicationAdministrationService.UpdateAsync(id, administration, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "MedicationAdministration not found.",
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
            "The MedicationAdministration ID is invalid.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidResource()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR MedicationAdministration resource.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidSearch(string diagnostics)
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            diagnostics,
            StatusCodes.Status400BadRequest);
    }

    private async Task<(MedicationAdministration? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is MedicationAdministration administration
                ? (administration, null)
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
