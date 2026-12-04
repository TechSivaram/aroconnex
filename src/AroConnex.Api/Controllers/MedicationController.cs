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
[Route("Medication")]
public class MedicationController : ControllerBase
{
    private static readonly HashSet<string> SupportedSearchParameters =
    [
        "code",
        "form",
        "ingredient",
        "ingredient-code",
        "manufacturer",
        "status"
    ];

    private const string StatusSystem = "http://hl7.org/fhir/CodeSystem/medication-status";
    private readonly MedicationService _medicationService;

    public MedicationController(MedicationService medicationService)
    {
        _medicationService = medicationService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Medication), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!FhirSearchParameterParsing.IsValidFhirId(id))
            return InvalidId();

        var medication = await _medicationService.GetByIdAsync(id, cancellationToken);
        if (medication is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Medication not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(medication);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? code,
        [FromQuery] string? form,
        [FromQuery] string? ingredient,
        [FromQuery(Name = "ingredient-code")] string? ingredientCode,
        [FromQuery] string? manufacturer,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();
        if (!HasOnlySupportedParameters())
            return InvalidSearch("The request contains an unsupported Medication search parameter.");
        if (!HasValidQueryValue("code", code) ||
            !HasValidQueryValue("form", form) ||
            !HasValidQueryValue("ingredient", ingredient) ||
            !HasValidQueryValue("ingredient-code", ingredientCode) ||
            !HasValidQueryValue("manufacturer", manufacturer) ||
            !HasValidQueryValue("status", status))
        {
            return InvalidSearch(
                "Each Medication search parameter must be provided once, must not be empty, and must not contain a comma-separated OR list.");
        }

        if (!FhirSearchParameterParsing.TryParseToken(code, out var codeSystem, out var codeValue))
            return InvalidSearch("The code token is invalid.");
        if (!FhirSearchParameterParsing.TryParseToken(form, out var formSystem, out var formCode))
            return InvalidSearch("The form token is invalid.");
        if (!TryParseIngredientReference(ingredient, out var ingredientReference))
            return InvalidSearch("The ingredient parameter must identify a Medication or Substance.");
        if (!FhirSearchParameterParsing.TryParseToken(
                ingredientCode,
                out var ingredientCodeSystem,
                out var ingredientCodeValue))
        {
            return InvalidSearch("The ingredient-code token is invalid.");
        }
        if (!FhirSearchParameterParsing.TryParseReference(
                manufacturer,
                "Organization",
                out var manufacturerReference))
        {
            return InvalidSearch("The manufacturer parameter must identify an Organization.");
        }
        if (!FhirSearchParameterParsing.TryParseToken(
                status,
                StatusSystem,
                out var statusSystem,
                out var statusCode))
        {
            return InvalidSearch("The status token is invalid or uses an unsupported system.");
        }

        var criteria = code is null &&
                       form is null &&
                       ingredient is null &&
                       ingredientCode is null &&
                       manufacturer is null &&
                       status is null
            ? null
            : new MedicationSearchCriteria(
                codeSystem,
                codeValue,
                formSystem,
                formCode,
                ingredientReference,
                ingredientCodeSystem,
                ingredientCodeValue,
                manufacturerReference,
                statusSystem,
                statusCode);

        var medications = await _medicationService.SearchAsync(criteria, cancellationToken);
        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = medications.Count
        };
        foreach (var medication in medications)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = medication,
                Search = new Bundle.SearchComponent { Mode = Bundle.SearchEntryMode.Match }
            });
        }

        return FhirHttpResponses.Resource(bundle);
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Medication), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return NotAcceptable();

        var (medication, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (medication is null)
            return InvalidResource();
        if (medication.Id is not null && !FhirSearchParameterParsing.IsValidFhirId(medication.Id))
            return InvalidId();

        var created = await _medicationService.CreateAsync(medication, cancellationToken);
        Response.Headers.Location = $"{Request.Scheme}://{Request.Host}/Medication/{created.Id}";
        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Medication), StatusCodes.Status200OK)]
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

        var (medication, error) = await ParseBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (medication is null)
            return InvalidResource();
        if (!string.Equals(medication.Id, id, StringComparison.Ordinal))
        {
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Medication resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);
        }

        var updated = await _medicationService.UpdateAsync(id, medication, cancellationToken);
        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Medication not found.",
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

    private static bool TryParseIngredientReference(string? value, out string? reference)
    {
        return FhirSearchParameterParsing.TryParseReferenceToAny(
            value,
            ["Medication", "Substance"],
            out reference);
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
            "The Medication ID is invalid.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidResource()
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            "The request body must contain a FHIR Medication resource.",
            StatusCodes.Status400BadRequest);
    }

    private ContentResult InvalidSearch(string diagnostics)
    {
        return FhirHttpResponses.Outcome(
            OperationOutcome.IssueType.Invalid,
            diagnostics,
            StatusCodes.Status400BadRequest);
    }

    private async Task<(Medication? Resource, ContentResult? Error)> ParseBodyAsync(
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
            return resource is Medication medication
                ? (medication, null)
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
