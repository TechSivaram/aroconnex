
using System.Text;
using System.Text.Json;
using AroConnex.Fhir.Services;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using Microsoft.AspNetCore.Mvc;
using AroConnex.Api.Fhir;

namespace AroConnex.Api.Controllers;

[ApiController]
[Route("Patient")]
public class PatientController : ControllerBase
{
    private readonly PatientService _patientService;

    public PatientController(PatientService patientService)
    {
        _patientService = patientService;
    }

    [HttpGet("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Patient), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> GetById(
        string id,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        if (!IsValidFhirId(id))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Patient ID in the URL is invalid.",
                StatusCodes.Status400BadRequest);

        var patient = await _patientService.GetByIdAsync(
            id, cancellationToken);

        if (patient is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Patient not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(patient, request: Request);
    }

    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Bundle), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public async Task<IActionResult> Search(
        [FromQuery] string? identifier,
        [FromQuery] string? name,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        if (!FhirHttpResponses.HasOnlySupportedSearchParameters(
                Request, new[] { "identifier", "name", "name:contains", "gender", "_sort" }))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "One or more search parameters are not supported for this resource.",
                StatusCodes.Status400BadRequest);

        PatientIdentifierSearchCriteria? identifierSearch = null;

        if (Request.Query.ContainsKey("identifier"))
        {
            if (Request.Query["identifier"].Count != 1)
            {
                return FhirHttpResponses.Outcome(
                    OperationOutcome.IssueType.Invalid,
                    "The identifier search parameter must be provided once.",
                    StatusCodes.Status400BadRequest);
            }

            var rawIdentifier = Request.Query["identifier"][0] ?? string.Empty;
            if (rawIdentifier.Length > 0 &&
                !TryParseIdentifierSearch(identifier ?? rawIdentifier, out identifierSearch, out var error))
                return FhirHttpResponses.Outcome(
                    OperationOutcome.IssueType.Invalid,
                    error,
                    StatusCodes.Status400BadRequest);
        }

        var hasName = Request.Query.ContainsKey("name");
        var hasNameContains = Request.Query.ContainsKey("name:contains");
        if (hasName && hasNameContains)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "Use either 'name' or 'name:contains', not both.",
                StatusCodes.Status400BadRequest);

        var nameSearchValue = hasNameContains
            ? Request.Query["name:contains"].FirstOrDefault()
            : hasName ? Request.Query["name"].FirstOrDefault() : null;

        if ((hasName || hasNameContains) &&
            !FhirHttpResponses.HasValidQueryValue(
                Request.Query,
                hasNameContains ? "name:contains" : "name",
                nameSearchValue,
                rejectComma: true))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The name search parameter must be provided once and contain a single non-empty value.",
                StatusCodes.Status400BadRequest);

        string? genderSearchValue = null;
        if (Request.Query.ContainsKey("gender"))
        {
            if (!FhirHttpResponses.HasValidQueryValue(
                    Request.Query, "gender", Request.Query["gender"].FirstOrDefault(), rejectComma: true) ||
                !Enum.TryParse<AdministrativeGender>(Request.Query["gender"].ToString(), true, out var parsedGender) ||
                !Enum.IsDefined(parsedGender))
            {
                return FhirHttpResponses.Outcome(
                    OperationOutcome.IssueType.Invalid,
                    "The gender search parameter must be one of: male, female, other, unknown.",
                    StatusCodes.Status400BadRequest);
            }
            genderSearchValue = parsedGender.ToString();
        }

        // The adapter receives all supported criteria so filtering happens at the data-provider boundary.
        var searchCriteria = identifierSearch is null && nameSearchValue is null && genderSearchValue is null
            ? null
            : new PatientIdentifierSearchCriteria(
                identifierSearch?.System,
                identifierSearch?.Value,
                nameSearchValue,
                hasNameContains,
                genderSearchValue);

        var patients = (await _patientService.SearchAsync(
            searchCriteria, cancellationToken)).ToList();

        // Patient currently supports sorting by the FHIR "name" search parameter.
        // Apply sorting before FhirHttpResponses applies _count pagination.
        if (Request.Query.ContainsKey("_sort"))
        {
            if (Request.Query["_sort"].Count != 1)
                return FhirHttpResponses.Outcome(
                    OperationOutcome.IssueType.Invalid,
                    "The _sort parameter must be provided once.",
                    StatusCodes.Status400BadRequest);

            var sortValue = Request.Query["_sort"].ToString();
            var descending = sortValue.StartsWith("-", StringComparison.Ordinal);
            var sortField = descending ? sortValue[1..] : sortValue;

            if (!string.Equals(sortField, "name", StringComparison.OrdinalIgnoreCase))
                return FhirHttpResponses.Outcome(
                    OperationOutcome.IssueType.NotSupported,
                    "The Patient _sort parameter supports only 'name' and '-name'.",
                    StatusCodes.Status400BadRequest);

            patients = descending
                ? patients
                    .OrderByDescending(GetPatientFamilyName, StringComparer.OrdinalIgnoreCase)
                    .ThenByDescending(GetPatientGivenNames, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(p => p.Id, StringComparer.Ordinal)
                    .ToList()
                : patients
                    .OrderBy(GetPatientFamilyName, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(GetPatientGivenNames, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(p => p.Id, StringComparer.Ordinal)
                    .ToList();
        }

        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = patients.Count
        };

        foreach (var patient in patients)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = patient,
                Search = new Bundle.SearchComponent
                {
                    Mode = Bundle.SearchEntryMode.Match
                }
            });
        }

        return FhirHttpResponses.Resource(bundle, request: Request);
    }

    private static string GetPatientFamilyName(Patient patient) =>
        patient.Name.FirstOrDefault()?.Family ?? string.Empty;

    private static string GetPatientGivenNames(Patient patient) =>
        string.Join(" ", patient.Name.FirstOrDefault()?.Given ?? new List<string>());

    private static bool TryParseIdentifierSearch(
        string? identifier,
        out PatientIdentifierSearchCriteria? criteria,
        out string error)
    {
        criteria = null;

        if (string.IsNullOrEmpty(identifier))
        {
            error = string.Empty;
            return true;
        }

        if (string.IsNullOrWhiteSpace(identifier))
        {
            error = "The identifier search parameter must contain a value.";
            return false;
        }

        var separatorIndex = identifier.IndexOf('|');
        if (separatorIndex < 0)
        {
            criteria = new PatientIdentifierSearchCriteria(null, identifier);
            error = string.Empty;
            return true;
        }

        if (identifier.IndexOf('|', separatorIndex + 1) >= 0)
        {
            error = "The identifier search parameter must contain at most one '|' separator.";
            return false;
        }

        var system = identifier[..separatorIndex];
        var value = identifier[(separatorIndex + 1)..];

        if (system.Length == 0 && value.Length == 0)
        {
            error = "The identifier search parameter must include a system or value.";
            return false;
        }

        criteria = new PatientIdentifierSearchCriteria(
            string.IsNullOrEmpty(system) ? null : system,
            string.IsNullOrEmpty(value) ? null : value);
        error = string.Empty;
        return true;
    }

    [HttpPost]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Patient), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        var (patient, error) = await ParsePatientBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (patient is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Patient resource.",
                StatusCodes.Status400BadRequest);

        var created = await _patientService.CreateAsync(
            patient, cancellationToken);

        Response.Headers.Location =
            $"{Request.Scheme}://{Request.Host}/Patient/{created.Id}";

        return FhirHttpResponses.Resource(created, StatusCodes.Status201Created, Request);
    }

    [HttpPut("{id}")]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(Patient), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Update(
        string id,
        CancellationToken cancellationToken)
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        if (!IsValidFhirId(id))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Patient ID in the URL is invalid.",
                StatusCodes.Status400BadRequest);

        var (patient, error) = await ParsePatientBodyAsync(cancellationToken);
        if (error is not null)
            return error;
        if (patient is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Patient resource.",
                StatusCodes.Status400BadRequest);

        if (!string.Equals(patient.Id, id, StringComparison.Ordinal))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The Patient resource ID must match the ID in the URL.",
                StatusCodes.Status400BadRequest);

        var updated = await _patientService.UpdateAsync(
            id, patient, cancellationToken);

        if (updated is null)
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotFound,
                "Patient not found.",
                StatusCodes.Status404NotFound);

        return FhirHttpResponses.Resource(updated, request: Request);
    }

    private async Task<(Patient? Patient, ContentResult? Error)> ParsePatientBodyAsync(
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
        {
            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Patient resource.",
                StatusCodes.Status400BadRequest));
        }

        try
        {
            var resource = FhirJsonDeserializer.DEFAULT.DeserializeResource(json);
            if (resource is Patient patient)
                return (patient, null);

            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body must contain a FHIR Patient resource.",
                StatusCodes.Status400BadRequest));
        }
        catch (DeserializationFailedException)
        {
            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body contains malformed or invalid FHIR JSON.",
                StatusCodes.Status400BadRequest));
        }
        catch (FormatException)
        {
            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body contains malformed or invalid FHIR JSON.",
                StatusCodes.Status400BadRequest));
        }
        catch (JsonException)
        {
            return (null, FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Invalid,
                "The request body contains malformed or invalid FHIR JSON.",
                StatusCodes.Status400BadRequest));
        }
    }

    private static bool IsValidFhirId(string id)
    {
        return id.Length is > 0 and <= 64 &&
               id.All(character =>
                   char.IsAsciiLetterOrDigit(character) ||
                   character is '-' or '.');
    }
}
