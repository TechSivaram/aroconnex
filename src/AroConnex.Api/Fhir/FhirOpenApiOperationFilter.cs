using AroConnex.Api.Controllers;
using Hl7.Fhir.Model;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json.Nodes;

namespace AroConnex.Api.Fhir;

internal sealed class FhirOpenApiOperationFilter : IOperationFilter
{
    private const string FhirJson = "application/fhir+json";
    private const string Json = "application/json";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var actionName = context.ApiDescription.ActionDescriptor is
            Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor action
                ? action.ActionName
                : string.Empty;

        switch (actionName)
        {
            case nameof(PatientController.GetById):
                operation.Summary = "Read a Patient";
                operation.Description = "Returns a Patient by its FHIR logical ID.";
                break;
            case nameof(PatientController.Search):
                operation.Summary = "Search Patients";
                operation.Description = "Search Patients by the FHIR identifier token.";
                SetIdentifierDescription(operation);
                break;
            case nameof(PatientController.Create):
                operation.Summary = "Create a Patient";
                operation.Description = "Creates a Patient from a FHIR R4 JSON resource.";
                SetPatientRequestBody(operation, context);
                break;
            case nameof(PatientController.Update):
                operation.Summary = "Update a Patient";
                operation.Description = "Updates a Patient; the resource ID must match the URL ID.";
                SetPatientRequestBody(operation, context);
                break;
            case nameof(FhirMetadataController.GetMetadata):
                operation.Summary = "Get FHIR capability metadata";
                operation.Description = "Returns the server's FHIR R4 CapabilityStatement.";
                break;
        }

        SetOperationOutcomeExample(operation, "400");
        SetOperationOutcomeExample(operation, "404");
        SetOperationOutcomeExample(operation, "406");
        SetOperationOutcomeExample(operation, "415");
    }

    private static void SetIdentifierDescription(OpenApiOperation operation)
    {
        var identifier = operation.Parameters?.FirstOrDefault(parameter =>
            string.Equals(parameter.Name, "identifier", StringComparison.OrdinalIgnoreCase));

        if (identifier is not null)
        {
            identifier.Description =
                "FHIR token search. Supported formats: value (any system), " +
                "system|value, system| (any value from a system), and |value (value without a system).";
        }
    }

    private static void SetPatientRequestBody(
        OpenApiOperation operation,
        OperationFilterContext context)
    {
        var schema = context.SchemaGenerator.GenerateSchema(
            typeof(Patient),
            context.SchemaRepository);
        operation.RequestBody = new OpenApiRequestBody
        {
            Required = true,
            Description = "FHIR R4 Patient resource.",
            Content = new Dictionary<string, OpenApiMediaType>
            {
                [FhirJson] = new()
                {
                    Schema = schema,
                    Example = PatientExample()
                },
                [Json] = new()
                {
                    Schema = schema,
                    Example = PatientExample()
                }
            }
        };
    }

    private static void SetOperationOutcomeExample(
        OpenApiOperation operation,
        string statusCode)
    {
        var responses = operation.Responses;
        if (responses is null ||
            !responses.TryGetValue(statusCode, out var response) ||
            response is null)
            return;

        var responseContent = response.Content;
        if (responseContent is null)
            return;

        foreach (var content in responseContent.Values)
        {
            if (content is not null)
                content.Example = OperationOutcomeExample();
        }
    }

    private static JsonNode PatientExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Patient",
              "id": "patient-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/mrn",
                  "value": "MRN-1001"
                }
              ],
              "active": true
            }
            """)!;
    }

    private static JsonNode OperationOutcomeExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "OperationOutcome",
              "issue": [
                {
                  "severity": "error",
                  "code": "invalid",
                  "diagnostics": "The request is invalid."
                }
              ]
            }
            """)!;
    }
}
