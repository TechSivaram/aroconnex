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
[Route("AllergyIntolerance")]
public class AllergyIntoleranceController : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "patient",
        "clinical-status",
        "verification-status",
        "type",
        "category",
        "criticality",
        "code",
        "onset"
    ];

    private const string TypeSystem = "http://hl7.org/fhir/allergy-intolerance-type";
    private const string CategorySystem = "http://hl7.org/fhir/allergy-intolerance-category";
    private const string CriticalitySystem = "http://hl7.org/fhir/allergy-intolerance-criticality";
    private readonly AllergyIntoleranceService _allergyIntoleranceService;

    public AllergyIntoleranceController(AllergyIntoleranceService allergyIntoleranceService)
    {
        _allergyIntoleranceService = allergyIntoleranceService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(AllergyIntolerance), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var allergy = await _allergyIntoleranceService.GetByIdAsync(id, cancellationToken);
        if (allergy is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "AllergyIntolerance not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(allergy);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? patient,
        [FromQuery(Name = "clinical-status")] string? clinicalStatus,
        [FromQuery(Name = "verification-status")] string? verificationStatus,
        [FromQuery] string? type,
        [FromQuery] string? category,
        [FromQuery] string? criticality,
        [FromQuery] string? code,
        [FromQuery] string? onset,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported AllergyIntolerance search parameter.");
        if (!HasValidQueryValue("patient", patient) ||
            !HasValidQueryValue("clinical-status", clinicalStatus) ||
            !HasValidQueryValue("verification-status", verificationStatus) ||
            !HasValidQueryValue("type", type) ||
            !HasValidQueryValue("category", category) ||
            !HasValidQueryValue("criticality", criticality) ||
            !HasValidQueryValue("code", code) ||
            !HasValidQueryValue("onset", onset))
        {
            return InvalidSearch(
                "Each AllergyIntolerance search parameter must be provided once, must not be empty, and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseReference(patient, "Patient", out var patientReference))
            return InvalidSearch("The patient parameter must identify a Patient.");
        if (!FhirSearchParameterParsing.TryParseToken(
                clinicalStatus,
                out var clinicalStatusSystem,
                out var clinicalStatusCode))
        {
            return InvalidSearch("The clinical-status token is invalid.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                verificationStatus,
                out var verificationStatusSystem,
                out var verificationStatusCode))
        {
            return InvalidSearch("The verification-status token is invalid.");
        }
        if (!TryParseCodeToken(type, TypeSystem, out var typeSystem, out var typeCode))
            return InvalidSearch("The type token is invalid or uses an unsupported system.");
        if (!TryParseCodeToken(category, CategorySystem, out var categorySystem, out var categoryCode))
            return InvalidSearch("The category token is invalid or uses an unsupported system.");
        if (!TryParseCodeToken(
                criticality,
                CriticalitySystem,
                out var criticalitySystem,
                out var criticalityCode))
        {
            return InvalidSearch("The criticality token is invalid or uses an unsupported system.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(code, out var codeSystem, out var codeValue))
            return InvalidSearch("The code token is invalid.");
        if (!FhirSearchParameterParsing.TryParseDate(onset, out var onsetCriteria))
            return InvalidSearch("The onset value or prefix is invalid or unsupported.");

        var criteria = patient is null &&
                       clinicalStatus is null &&
                       verificationStatus is null &&
                       type is null &&
                       category is null &&
                       criticality is null &&
                       code is null &&
                       onset is null
            ? null
            : new AllergyIntoleranceSearchCriteria(
                patientReference,
                clinicalStatusSystem,
                clinicalStatusCode,
                verificationStatusSystem,
                verificationStatusCode,
                typeSystem,
                typeCode,
                categorySystem,
                categoryCode,
                criticalitySystem,
                criticalityCode,
                codeSystem,
                codeValue,
                onsetCriteria);

        var allergies = await _allergyIntoleranceService.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = allergies.Count
        };
        foreach (var allergy in allergies)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = allergy,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(AllergyIntolerance), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (allergy, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (allergy is null)
            return InvalidResource();
        if (allergy.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(allergy.Id))
            return InvalidId();

        var created = await _allergyIntoleranceService.CreateAsync(allergy, cancellationToken);
        Response.Headers.Location =
            $"{Request.Scheme}://{Request.Host}/AllergyIntolerance/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(AllergyIntolerance), StatusCodes.Status200OK)]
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

        var (allergy, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (allergy is null)
            return InvalidResource();
        if (!string.Equals(allergy.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The AllergyIntolerance resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await _allergyIntoleranceService.UpdateAsync(id, allergy, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "AllergyIntolerance not found.",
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

    private static bool TryParseCodeToken(
        string? value,
        string expectedSystem,
        out string? system,
        out string? code)
    {
        if (!FhirSearchParameterParsing.TryParseToken(value, out system, out code))
            return false;
        return system is null || string.Equals(system, expectedSystem, StringComparison.Ordinal);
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
            "The AllergyIntolerance ID is invalid.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidResource()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR AllergyIntolerance resource.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidSearch(string diagnostics)
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            diagnostics,
            StatusCodes.Status400BadRequest);
    }

    private async Task<(AllergyIntolerance? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is AllergyIntolerance allergy
                ? (allergy, null)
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
