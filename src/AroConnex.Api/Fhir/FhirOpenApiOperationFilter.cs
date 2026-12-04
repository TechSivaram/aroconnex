using AroConnex.Api.Controllers;
using Hl7.Fhir.Model;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json.Nodes;
using FhirEndpoint = Hl7.Fhir.Model.Endpoint;

namespace AroConnex.Api.Fhir;

internal sealed class FhirOpenApiOperationFilter : IOperationFilter
{
    private const string FhirJson = "application/fhir+json";
    private const string Json = "application/json";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.ApiDescription.ActionDescriptor is not
            Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor action)
            return;

        var actionName = action.ActionName;
        var controllerType = action.ControllerTypeInfo.AsType();

        if (controllerType == typeof(PatientController))
        {
            SetPatientOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(EncounterController))
        {
            SetEncounterOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(PractitionerController))
        {
            SetPractitionerOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(OrganizationController))
        {
            SetOrganizationOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(LocationController))
        {
            SetLocationOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(HealthcareServiceController))
        {
            SetHealthcareServiceOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(EndpointController))
        {
            SetEndpointOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(FhirMetadataController))
        {
            operation.Summary = "Get FHIR capability metadata";
            operation.Description = "Returns the server's FHIR R4 CapabilityStatement.";
        }

        SetOperationOutcomeExample(operation, "400");
        SetOperationOutcomeExample(operation, "404");
        SetOperationOutcomeExample(operation, "406");
        SetOperationOutcomeExample(operation, "415");
    }

    private static void SetPatientOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(PatientController.GetById):
                operation.Summary = "Read a Patient";
                operation.Description = "Returns a Patient by its FHIR logical ID.";
                break;
            case nameof(PatientController.Search):
                operation.Summary = "Search Patients";
                operation.Description = "Search Patients by the FHIR identifier token.";
                SetParameterDescription(
                    operation,
                    "identifier",
                    "FHIR token search. Supported formats: value (any system), " +
                    "system|value, system| (any value from a system), and |value (value without a system).");
                break;
            case nameof(PatientController.Create):
                operation.Summary = "Create a Patient";
                operation.Description = "Creates a Patient from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation, context, typeof(Patient), "FHIR R4 Patient resource.", PatientExample);
                break;
            case nameof(PatientController.Update):
                operation.Summary = "Update a Patient";
                operation.Description = "Updates a Patient; the resource ID must match the URL ID.";
                SetResourceRequestBody(
                    operation, context, typeof(Patient), "FHIR R4 Patient resource.", PatientExample);
                break;
        }
    }

    private static void SetEncounterOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(EncounterController.GetById):
                operation.Summary = "Read an Encounter";
                operation.Description = "Returns an Encounter by its FHIR logical ID.";
                break;
            case nameof(EncounterController.Search):
                operation.Summary = "Search Encounters";
                operation.Description =
                    "Search Encounters by identifier, Patient reference and/or status. " +
                    "Multiple supplied parameters are combined.";
                SetParameterDescription(
                    operation,
                    "identifier",
                    "FHIR token search. Supported formats: value (any system), " +
                    "system|value, system| (any value from a system), and |value (value without a system).");
                SetParameterDescription(
                    operation,
                    "patient",
                    "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(
                    operation,
                    "status",
                    "FHIR Encounter status: planned, arrived, triaged, in-progress, onleave, " +
                    "finished, cancelled, entered-in-error, or unknown.");
                SetEncounterSearchExample(operation);
                break;
            case nameof(EncounterController.Create):
                operation.Summary = "Create an Encounter";
                operation.Description = "Creates an Encounter from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation, context, typeof(Encounter), "FHIR R4 Encounter resource.", EncounterExample);
                break;
            case nameof(EncounterController.Update):
                operation.Summary = "Update an Encounter";
                operation.Description = "Updates an Encounter; the resource ID must match the URL ID.";
                SetResourceRequestBody(
                    operation, context, typeof(Encounter), "FHIR R4 Encounter resource.", EncounterExample);
                break;
        }
    }

    private static void SetPractitionerOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(PractitionerController.GetById):
                operation.Summary = "Read a Practitioner";
                operation.Description = "Returns a Practitioner by its FHIR logical ID.";
                break;
            case nameof(PractitionerController.Search):
                operation.Summary = "Search Practitioners";
                operation.Description =
                    "Search Practitioners by identifier, name and/or active status. " +
                    "Multiple supplied parameters are combined.";
                SetParameterDescription(
                    operation,
                    "identifier",
                    "FHIR token search. Supported formats: value (any system), " +
                    "system|value, system| (any value from a system), and |value (value without a system).");
                SetParameterDescription(
                    operation,
                    "name",
                    "Partial, case-insensitive match across Practitioner given name, family name and name text.");
                SetParameterDescription(
                    operation,
                    "active",
                    "FHIR token search for true or false.");
                SetPractitionerSearchExample(operation);
                break;
            case nameof(PractitionerController.Create):
                operation.Summary = "Create a Practitioner";
                operation.Description = "Creates a Practitioner from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Practitioner),
                    "FHIR R4 Practitioner resource.",
                    PractitionerExample);
                break;
            case nameof(PractitionerController.Update):
                operation.Summary = "Update a Practitioner";
                operation.Description =
                    "Updates a Practitioner; the resource ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Practitioner),
                    "FHIR R4 Practitioner resource.",
                    PractitionerExample);
                break;
        }
    }

    private static void SetOrganizationOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(OrganizationController.GetById):
                operation.Summary = "Read an Organization";
                operation.Description = "Returns an Organization by its FHIR logical ID.";
                break;
            case nameof(OrganizationController.Search):
                operation.Summary = "Search Organizations";
                operation.Description =
                    "Search Organizations by identifier, name, type and/or active status. " +
                    "Multiple supplied parameters are combined.";
                SetParameterDescription(
                    operation,
                    "identifier",
                    "FHIR token search. Supported formats: value (any system), " +
                    "system|value, system| (any value from a system), and |value (value without a system).");
                SetParameterDescription(
                    operation,
                    "name",
                    "Case-insensitive partial match against Organization.name.");
                SetParameterDescription(
                    operation,
                    "type",
                    "FHIR token search by code or system|code.");
                SetParameterDescription(
                    operation,
                    "active",
                    "FHIR token search for true or false.");
                SetOrganizationSearchExample(operation);
                break;
            case nameof(OrganizationController.Create):
                operation.Summary = "Create an Organization";
                operation.Description = "Creates an Organization from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Organization),
                    "FHIR R4 Organization resource.",
                    OrganizationExample);
                break;
            case nameof(OrganizationController.Update):
                operation.Summary = "Update an Organization";
                operation.Description =
                    "Updates an Organization; the resource ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Organization),
                    "FHIR R4 Organization resource.",
                    OrganizationExample);
                break;
        }
    }

    private static void SetLocationOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(LocationController.GetById):
                operation.Summary = "Read a Location";
                operation.Description = "Returns a Location by its FHIR logical ID.";
                break;
            case nameof(LocationController.Search):
                operation.Summary = "Search Locations";
                operation.Description =
                    "Search Locations by identifier, name, status, managing Organization and/or parent Location.";
                SetParameterDescription(operation, "identifier", "FHIR token: value, system|value, system|, or |value.");
                SetParameterDescription(operation, "name", "Case-insensitive partial match against Location.name.");
                SetParameterDescription(operation, "status", "Location status: active, suspended, or inactive.");
                SetParameterDescription(operation, "organization", "Organization reference or logical ID.");
                SetParameterDescription(operation, "partof", "Parent Location reference or logical ID.");
                SetLocationSearchExample(operation);
                break;
            case nameof(LocationController.Create):
                operation.Summary = "Create a Location";
                operation.Description = "Creates a Location from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation, context, typeof(Location), "FHIR R4 Location resource.", LocationExample);
                break;
            case nameof(LocationController.Update):
                operation.Summary = "Update a Location";
                operation.Description = "Updates a Location; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation, context, typeof(Location), "FHIR R4 Location resource.", LocationExample);
                break;
        }
    }

    private static void SetHealthcareServiceOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(HealthcareServiceController.GetById):
                operation.Summary = "Read a HealthcareService";
                operation.Description = "Returns a HealthcareService by its FHIR logical ID.";
                break;
            case nameof(HealthcareServiceController.Search):
                operation.Summary = "Search HealthcareServices";
                operation.Description =
                    "Search HealthcareServices by identifier, name, active status, organization, " +
                    "location, endpoint and/or service type.";
                SetParameterDescription(operation, "identifier", "FHIR token: value, system|value, system|, or |value.");
                SetParameterDescription(operation, "name", "Case-insensitive partial match against HealthcareService.name.");
                SetParameterDescription(operation, "active", "FHIR token search for true or false.");
                SetParameterDescription(operation, "organization", "Providing Organization reference or logical ID.");
                SetParameterDescription(operation, "location", "Location reference or logical ID.");
                SetParameterDescription(operation, "endpoint", "Endpoint reference or logical ID.");
                SetParameterDescription(operation, "service-type", "FHIR token search by code or system|code.");
                SetHealthcareServiceSearchExample(operation);
                break;
            case nameof(HealthcareServiceController.Create):
                operation.Summary = "Create a HealthcareService";
                operation.Description = "Creates a HealthcareService from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(HealthcareService),
                    "FHIR R4 HealthcareService resource.",
                    HealthcareServiceExample);
                break;
            case nameof(HealthcareServiceController.Update):
                operation.Summary = "Update a HealthcareService";
                operation.Description = "Updates a HealthcareService; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(HealthcareService),
                    "FHIR R4 HealthcareService resource.",
                    HealthcareServiceExample);
                break;
        }
    }

    private static void SetEndpointOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(EndpointController.GetById):
                operation.Summary = "Read an Endpoint";
                operation.Description = "Returns an Endpoint by its FHIR logical ID.";
                break;
            case nameof(EndpointController.Search):
                operation.Summary = "Search Endpoints";
                operation.Description =
                    "Search Endpoints by identifier, name, status, connection type and/or managing Organization.";
                SetParameterDescription(operation, "identifier", "FHIR token: value, system|value, system|, or |value.");
                SetParameterDescription(operation, "name", "Case-insensitive partial match against Endpoint.name.");
                SetParameterDescription(operation, "status", "Endpoint status: active, suspended, error, off, or test.");
                SetParameterDescription(operation, "connection-type", "FHIR token search by code or system|code.");
                SetParameterDescription(operation, "organization", "Organization reference or logical ID.");
                SetEndpointSearchExample(operation);
                break;
            case nameof(EndpointController.Create):
                operation.Summary = "Create an Endpoint";
                operation.Description = "Creates an Endpoint from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation, context, typeof(FhirEndpoint), "FHIR R4 Endpoint resource.", EndpointExample);
                break;
            case nameof(EndpointController.Update):
                operation.Summary = "Update an Endpoint";
                operation.Description = "Updates an Endpoint; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation, context, typeof(FhirEndpoint), "FHIR R4 Endpoint resource.", EndpointExample);
                break;
        }
    }

    private static void SetParameterDescription(
        OpenApiOperation operation,
        string name,
        string description)
    {
        var parameter = operation.Parameters?.FirstOrDefault(candidate =>
            string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase));

        if (parameter is not null)
            parameter.Description = description;
    }

    private static void SetResourceRequestBody(
        OpenApiOperation operation,
        OperationFilterContext context,
        Type resourceType,
        string description,
        Func<JsonNode> exampleFactory)
    {
        var schema = context.SchemaGenerator.GenerateSchema(
            resourceType,
            context.SchemaRepository);

        operation.RequestBody = new OpenApiRequestBody
        {
            Required = true,
            Description = description,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                [FhirJson] = new()
                {
                    Schema = schema,
                    Example = exampleFactory()
                },
                [Json] = new()
                {
                    Schema = schema,
                    Example = exampleFactory()
                }
            }
        };
    }

    private static void SetEncounterSearchExample(OpenApiOperation operation)
    {
        var responses = operation.Responses;
        if (responses is null ||
            !responses.TryGetValue("200", out var response) ||
            response?.Content is null)
            return;

        foreach (var content in response.Content.Values)
        {
            if (content is not null)
                content.Example = EncounterSearchExample();
        }
    }

    private static void SetPractitionerSearchExample(OpenApiOperation operation)
    {
        var responses = operation.Responses;
        if (responses is null ||
            !responses.TryGetValue("200", out var response) ||
            response?.Content is null)
            return;

        foreach (var content in response.Content.Values)
        {
            if (content is not null)
                content.Example = PractitionerSearchExample();
        }
    }

    private static void SetOrganizationSearchExample(OpenApiOperation operation)
    {
        var responses = operation.Responses;
        if (responses is null ||
            !responses.TryGetValue("200", out var response) ||
            response?.Content is null)
            return;

        foreach (var content in response.Content.Values)
        {
            if (content is not null)
                content.Example = OrganizationSearchExample();
        }
    }

    private static void SetLocationSearchExample(OpenApiOperation operation)
    {
        SetSearchExample(operation, LocationSearchExample);
    }

    private static void SetHealthcareServiceSearchExample(OpenApiOperation operation)
    {
        SetSearchExample(operation, HealthcareServiceSearchExample);
    }

    private static void SetEndpointSearchExample(OpenApiOperation operation)
    {
        SetSearchExample(operation, EndpointSearchExample);
    }

    private static void SetSearchExample(
        OpenApiOperation operation,
        Func<JsonNode> exampleFactory)
    {
        var responses = operation.Responses;
        if (responses is null ||
            !responses.TryGetValue("200", out var response) ||
            response?.Content is null)
            return;

        foreach (var content in response.Content.Values)
        {
            if (content is not null)
                content.Example = exampleFactory();
        }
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

    private static JsonNode EncounterExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Encounter",
              "id": "encounter-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/encounter-id",
                  "value": "ENC-1001"
                }
              ],
              "status": "finished",
              "class": {
                "system": "http://terminology.hl7.org/CodeSystem/v3-ActCode",
                "code": "AMB",
                "display": "ambulatory"
              },
              "subject": {
                "reference": "Patient/patient-001"
              },
              "period": {
                "start": "2025-02-01T10:00:00Z",
                "end": "2025-02-01T10:30:00Z"
              }
            }
            """)!;
    }

    private static JsonNode EncounterSearchExample()
    {
        var encounter = EncounterExample();
        var example =
            """
            {
              "resourceType": "Bundle",
              "type": "searchset",
              "total": 1,
              "entry": [
                {
                  "resource": ENCOUNTER_RESOURCE,
                  "search": {
                    "mode": "match"
                  }
                }
              ]
            }
            """.Replace(
                "ENCOUNTER_RESOURCE",
                encounter.ToJsonString(),
                StringComparison.Ordinal);

        return JsonNode.Parse(example)!;
    }

    private static JsonNode PractitionerExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Practitioner",
              "id": "practitioner-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/provider-id",
                  "value": "PRAC-1001"
                }
              ],
              "active": true,
              "name": [
                {
                  "use": "official",
                  "text": "Dr. Lina Shah",
                  "family": "Shah",
                  "given": ["Lina"]
                }
              ],
              "telecom": [
                {
                  "system": "email",
                  "value": "lina.shah@example.org",
                  "use": "work"
                }
              ],
              "gender": "female",
              "birthDate": "1982-05-14",
              "qualification": [
                {
                  "code": {
                    "text": "Family medicine"
                  }
                }
              ]
            }
            """)!;
    }

    private static JsonNode PractitionerSearchExample()
    {
        var practitioner = PractitionerExample();
        var example =
            """
            {
              "resourceType": "Bundle",
              "type": "searchset",
              "total": 1,
              "entry": [
                {
                  "resource": PRACTITIONER_RESOURCE,
                  "search": {
                    "mode": "match"
                  }
                }
              ]
            }
            """.Replace(
                "PRACTITIONER_RESOURCE",
                practitioner.ToJsonString(),
                StringComparison.Ordinal);

        return JsonNode.Parse(example)!;
    }

    private static JsonNode OrganizationExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Organization",
              "id": "organization-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/organization-id",
                  "value": "ORG-1001"
                }
              ],
              "active": true,
              "type": [
                {
                  "coding": [
                    {
                      "system": "http://terminology.hl7.org/CodeSystem/organization-type",
                      "code": "prov",
                      "display": "Healthcare Provider"
                    },
                    {
                      "system": "https://aroconnex.tech/CodeSystem/organization-type",
                      "code": "hospital",
                      "display": "General hospital"
                    }
                  ],
                  "text": "General hospital"
                }
              ],
              "name": "Northstar Community Hospital",
              "alias": ["Northstar Hospital"],
              "telecom": [
                {
                  "system": "phone",
                  "value": "+1-555-0200",
                  "use": "work"
                }
              ],
              "address": [
                {
                  "use": "work",
                  "type": "physical",
                  "line": ["100 Fictional Way"],
                  "city": "Fairhaven",
                  "state": "CA",
                  "postalCode": "90000",
                  "country": "US"
                }
              ]
            }
            """)!;
    }

    private static JsonNode OrganizationSearchExample()
    {
        var organization = OrganizationExample();
        var example =
            """
            {
              "resourceType": "Bundle",
              "type": "searchset",
              "total": 1,
              "entry": [
                {
                  "resource": ORGANIZATION_RESOURCE,
                  "search": {
                    "mode": "match"
                  }
                }
              ]
            }
            """.Replace(
                "ORGANIZATION_RESOURCE",
                organization.ToJsonString(),
                StringComparison.Ordinal);

        return JsonNode.Parse(example)!;
    }

    private static JsonNode LocationExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Location",
              "id": "location-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/location-id",
                  "value": "LOC-1001"
                }
              ],
              "status": "active",
              "name": "Northstar Main Campus",
              "managingOrganization": {
                "reference": "Organization/organization-001"
              },
              "address": {
                "use": "work",
                "type": "physical",
                "line": ["100 Fictional Way"],
                "city": "Fairhaven",
                "state": "CA",
                "postalCode": "90000",
                "country": "US"
              }
            }
            """)!;
    }

    private static JsonNode LocationSearchExample()
    {
        return SearchBundleExample(LocationExample());
    }

    private static JsonNode HealthcareServiceExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "HealthcareService",
              "id": "healthcare-service-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/healthcare-service-id",
                  "value": "HCS-1001"
                }
              ],
              "active": true,
              "providedBy": {
                "reference": "Organization/organization-001"
              },
              "category": [
                {
                  "text": "Emergency care"
                }
              ],
              "type": [
                {
                  "coding": [
                    {
                      "system": "http://terminology.hl7.org/CodeSystem/service-type",
                      "code": "emergency",
                      "display": "Emergency medical care"
                    }
                  ],
                  "text": "Emergency medical care"
                }
              ],
              "name": "Emergency Department",
              "location": [
                {
                  "reference": "Location/location-001"
                }
              ],
              "endpoint": [
                {
                  "reference": "Endpoint/endpoint-001"
                }
              ]
            }
            """)!;
    }

    private static JsonNode HealthcareServiceSearchExample()
    {
        return SearchBundleExample(HealthcareServiceExample());
    }

    private static JsonNode EndpointExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Endpoint",
              "id": "endpoint-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/endpoint-id",
                  "value": "END-1001"
                }
              ],
              "status": "active",
              "connectionType": {
                "system": "http://terminology.hl7.org/CodeSystem/endpoint-connection-type",
                "code": "hl7-fhir-rest",
                "display": "HL7 FHIR"
              },
              "name": "Northstar FHIR R4 API",
              "managingOrganization": {
                "reference": "Organization/organization-001"
              },
              "address": "https://api.northstar.example.org/fhir",
              "payloadType": [
                {
                  "text": "FHIR resources"
                }
              ]
            }
            """)!;
    }

    private static JsonNode EndpointSearchExample()
    {
        return SearchBundleExample(EndpointExample());
    }

    private static JsonNode SearchBundleExample(JsonNode resource)
    {
        var example =
            """
            {
              "resourceType": "Bundle",
              "type": "searchset",
              "total": 1,
              "entry": [
                {
                  "resource": RESOURCE_PLACEHOLDER,
                  "search": {
                    "mode": "match"
                  }
                }
              ]
            }
            """.Replace(
                "RESOURCE_PLACEHOLDER",
                resource.ToJsonString(),
                StringComparison.Ordinal);

        return JsonNode.Parse(example)!;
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
