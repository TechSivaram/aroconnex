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
        else if (controllerType == typeof(ConditionController))
        {
            SetConditionOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(ObservationController))
        {
            SetObservationOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(AllergyIntoleranceController))
        {
            SetAllergyIntoleranceOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(MedicationController))
        {
            SetMedicationOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(MedicationRequestController))
        {
            SetMedicationRequestOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(MedicationStatementController))
        {
            SetMedicationStatementOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(MedicationAdministrationController))
        {
            SetMedicationAdministrationOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(ProcedureController))
        {
            SetProcedureOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(DiagnosticReportController))
        {
            SetDiagnosticReportOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(ServiceRequestController))
        {
            SetServiceRequestOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(SpecimenController))
        {
            SetSpecimenOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(CarePlanController))
        {
            SetCarePlanOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(GoalController))
        {
            SetGoalOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(CareTeamController))
        {
            SetCareTeamOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(DocumentReferenceController))
        {
            SetDocumentReferenceOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(CompositionController))
        {
            SetCompositionOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(CoverageController))
        {
            SetCoverageOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(ClaimController))
        {
            SetClaimOperation(operation, context, actionName);
        }
        else if (controllerType == typeof(ExplanationOfBenefitController))
        {
            SetExplanationOfBenefitOperation(operation, context, actionName);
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

    private static void SetConditionOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(ConditionController.GetById):
                operation.Summary = "Read a Condition";
                operation.Description = "Returns a Condition by its FHIR logical ID.";
                break;
            case nameof(ConditionController.Search):
                operation.Summary = "Search Conditions";
                operation.Description =
                    "Search Conditions by Patient, Encounter, clinical status, verification status, " +
                    "category, code, onset date and/or recorded date. Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "encounter", "Encounter reference, for example Encounter/encounter-001.");
                SetParameterDescription(operation, "clinical-status", "Token search using code or system|code.");
                SetParameterDescription(operation, "verification-status", "Token search using code or system|code.");
                SetParameterDescription(operation, "category", "Token search using code or system|code.");
                SetParameterDescription(operation, "code", "Token search using code or system|code.");
                SetParameterDescription(operation, "onset-date", "FHIR date search. Supports eq, ne, gt, ge, lt, le, sa and eb prefixes.");
                SetParameterDescription(operation, "recorded-date", "FHIR date search. Supports eq, ne, gt, ge, lt, le, sa and eb prefixes.");
                SetConditionSearchExample(operation);
                break;
            case nameof(ConditionController.Create):
                operation.Summary = "Create a Condition";
                operation.Description = "Creates a Condition from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Condition),
                    "FHIR R4 Condition resource.",
                    ConditionExample);
                break;
            case nameof(ConditionController.Update):
                operation.Summary = "Update a Condition";
                operation.Description = "Updates a Condition; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Condition),
                    "FHIR R4 Condition resource.",
                    ConditionExample);
                break;
        }
    }

    private static void SetObservationOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(ObservationController.GetById):
                operation.Summary = "Read an Observation";
                operation.Description = "Returns an Observation by its FHIR logical ID.";
                break;
            case nameof(ObservationController.Search):
                operation.Summary = "Search Observations";
                operation.Description =
                    "Search Observations by Patient, Encounter, category, code, status, date and/or subject. " +
                    "Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "encounter", "Encounter reference, for example Encounter/encounter-001.");
                SetParameterDescription(operation, "category", "Token search using code or system|code.");
                SetParameterDescription(operation, "code", "Token search using code or system|code.");
                SetParameterDescription(operation, "status", "Observation status token; system|code may use the FHIR Observation status system.");
                SetParameterDescription(operation, "date", "FHIR date search against Observation.effective; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "subject", "Resource reference, for example Patient/patient-001.");
                SetObservationSearchExample(operation);
                break;
            case nameof(ObservationController.Create):
                operation.Summary = "Create an Observation";
                operation.Description = "Creates an Observation from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Observation),
                    "FHIR R4 Observation resource.",
                    ObservationExample);
                break;
            case nameof(ObservationController.Update):
                operation.Summary = "Update an Observation";
                operation.Description = "Updates an Observation; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Observation),
                    "FHIR R4 Observation resource.",
                    ObservationExample);
                break;
        }
    }

    private static void SetAllergyIntoleranceOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(AllergyIntoleranceController.GetById):
                operation.Summary = "Read an AllergyIntolerance";
                operation.Description = "Returns an AllergyIntolerance by its FHIR logical ID.";
                break;
            case nameof(AllergyIntoleranceController.Search):
                operation.Summary = "Search AllergyIntolerances";
                operation.Description =
                    "Search AllergyIntolerances by Patient, clinical status, verification status, type, " +
                    "category, criticality, code and/or reaction onset. Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "clinical-status", "Token search using code or system|code.");
                SetParameterDescription(operation, "verification-status", "Token search using code or system|code.");
                SetParameterDescription(operation, "type", "Token search for allergy or intolerance; system|code may use the FHIR type system.");
                SetParameterDescription(operation, "category", "Token search for food, medication, environment or biologic.");
                SetParameterDescription(operation, "criticality", "Token search for low, high or unable-to-assess.");
                SetParameterDescription(operation, "code", "Token search using code or system|code.");
                SetParameterDescription(operation, "onset", "FHIR date search over reaction onset; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetAllergyIntoleranceSearchExample(operation);
                break;
            case nameof(AllergyIntoleranceController.Create):
                operation.Summary = "Create an AllergyIntolerance";
                operation.Description = "Creates an AllergyIntolerance from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(AllergyIntolerance),
                    "FHIR R4 AllergyIntolerance resource.",
                    AllergyIntoleranceExample);
                break;
            case nameof(AllergyIntoleranceController.Update):
                operation.Summary = "Update an AllergyIntolerance";
                operation.Description = "Updates an AllergyIntolerance; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(AllergyIntolerance),
                    "FHIR R4 AllergyIntolerance resource.",
                    AllergyIntoleranceExample);
                break;
        }
    }

    private static void SetMedicationOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(MedicationController.GetById):
                operation.Summary = "Read a Medication";
                operation.Description = "Returns a Medication by its FHIR logical ID.";
                break;
            case nameof(MedicationController.Search):
                operation.Summary = "Search Medications";
                operation.Description =
                    "Search Medications by code, form, ingredient, ingredient code, manufacturer and/or status. " +
                    "Multiple supplied parameters are combined with AND.";
                SetParameterDescription(operation, "code", "Token search using code or system|code.");
                SetParameterDescription(operation, "form", "Token search using code or system|code.");
                SetParameterDescription(
                    operation,
                    "ingredient",
                    "Ingredient reference, for example Medication/medication-001 or Substance/substance-001.");
                SetParameterDescription(
                    operation,
                    "ingredient-code",
                    "Token search against CodeableConcept ingredients using code or system|code.");
                SetParameterDescription(
                    operation,
                    "manufacturer",
                    "Organization reference, for example Organization/organization-001.");
                SetParameterDescription(
                    operation,
                    "status",
                    "Medication status token: active, inactive, or entered-in-error.");
                SetMedicationSearchExample(operation);
                break;
            case nameof(MedicationController.Create):
                operation.Summary = "Create a Medication";
                operation.Description = "Creates a Medication from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Medication),
                    "FHIR R4 Medication resource.",
                    MedicationExample);
                break;
            case nameof(MedicationController.Update):
                operation.Summary = "Update a Medication";
                operation.Description = "Updates a Medication; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Medication),
                    "FHIR R4 Medication resource.",
                    MedicationExample);
                break;
        }
    }

    private static void SetMedicationRequestOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(MedicationRequestController.GetById):
                operation.Summary = "Read a MedicationRequest";
                operation.Description = "Returns a MedicationRequest by its FHIR logical ID.";
                break;
            case nameof(MedicationRequestController.Search):
                operation.Summary = "Search MedicationRequests";
                operation.Description =
                    "Search MedicationRequests by Patient, Encounter, authored date, status, intent, category, " +
                    "medication code/reference, requester and/or subject. Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "encounter", "Encounter reference, for example Encounter/encounter-001.");
                SetParameterDescription(operation, "authoredon", "FHIR date search; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "status", "MedicationRequest status token using code or system|code.");
                SetParameterDescription(operation, "intent", "MedicationRequest intent token using code or system|code.");
                SetParameterDescription(operation, "category", "Token search using code or system|code.");
                SetParameterDescription(operation, "code", "Token search against a coded medication concept.");
                SetParameterDescription(operation, "requester", "Requester reference, for example Practitioner/practitioner-001.");
                SetParameterDescription(operation, "medication", "Medication reference, for example Medication/medication-001.");
                SetParameterDescription(operation, "subject", "Subject reference, for example Patient/patient-001.");
                SetMedicationRequestSearchExample(operation);
                break;
            case nameof(MedicationRequestController.Create):
                operation.Summary = "Create a MedicationRequest";
                operation.Description = "Creates a MedicationRequest from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(MedicationRequest),
                    "FHIR R4 MedicationRequest resource.",
                    MedicationRequestExample);
                break;
            case nameof(MedicationRequestController.Update):
                operation.Summary = "Update a MedicationRequest";
                operation.Description = "Updates a MedicationRequest; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(MedicationRequest),
                    "FHIR R4 MedicationRequest resource.",
                    MedicationRequestExample);
                break;
        }
    }

    private static void SetMedicationStatementOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(MedicationStatementController.GetById):
                operation.Summary = "Read a MedicationStatement";
                operation.Description = "Returns a MedicationStatement by its FHIR logical ID.";
                break;
            case nameof(MedicationStatementController.Search):
                operation.Summary = "Search MedicationStatements";
                operation.Description =
                    "Search MedicationStatements by Patient, status, medication, effective time, source, subject, " +
                    "category and/or code. Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "status", "MedicationStatement status token using code or system|code.");
                SetParameterDescription(operation, "medication", "Medication reference, for example Medication/medication-001.");
                SetParameterDescription(operation, "effective", "FHIR date search; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "source", "Information source reference, for example Practitioner/practitioner-001.");
                SetParameterDescription(operation, "subject", "Subject reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "category", "Token search using code or system|code.");
                SetParameterDescription(operation, "code", "Token search against a coded medication concept.");
                SetMedicationStatementSearchExample(operation);
                break;
            case nameof(MedicationStatementController.Create):
                operation.Summary = "Create a MedicationStatement";
                operation.Description = "Creates a MedicationStatement from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(MedicationStatement),
                    "FHIR R4 MedicationStatement resource.",
                    MedicationStatementExample);
                break;
            case nameof(MedicationStatementController.Update):
                operation.Summary = "Update a MedicationStatement";
                operation.Description = "Updates a MedicationStatement; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(MedicationStatement),
                    "FHIR R4 MedicationStatement resource.",
                    MedicationStatementExample);
                break;
        }
    }

    private static void SetMedicationAdministrationOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(MedicationAdministrationController.GetById):
                operation.Summary = "Read a MedicationAdministration";
                operation.Description = "Returns a MedicationAdministration by its FHIR logical ID.";
                break;
            case nameof(MedicationAdministrationController.Search):
                operation.Summary = "Search MedicationAdministrations";
                operation.Description =
                    "Search MedicationAdministrations by Patient, context, effective time, medication, status, " +
                    "subject, request, performer and/or code. Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "context", "Encounter or EpisodeOfCare reference.");
                SetParameterDescription(operation, "effective-time", "FHIR date search; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "medication", "Medication reference, for example Medication/medication-001.");
                SetParameterDescription(operation, "status", "MedicationAdministration status token using code or system|code.");
                SetParameterDescription(operation, "subject", "Subject reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "request", "MedicationRequest reference.");
                SetParameterDescription(operation, "performer", "Performer reference, for example Practitioner/practitioner-001.");
                SetParameterDescription(operation, "code", "Token search against a coded medication concept.");
                SetMedicationAdministrationSearchExample(operation);
                break;
            case nameof(MedicationAdministrationController.Create):
                operation.Summary = "Create a MedicationAdministration";
                operation.Description = "Creates a MedicationAdministration from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(MedicationAdministration),
                    "FHIR R4 MedicationAdministration resource.",
                    MedicationAdministrationExample);
                break;
            case nameof(MedicationAdministrationController.Update):
                operation.Summary = "Update a MedicationAdministration";
                operation.Description = "Updates a MedicationAdministration; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(MedicationAdministration),
                    "FHIR R4 MedicationAdministration resource.",
                    MedicationAdministrationExample);
                break;
        }
    }

    private static void SetProcedureOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(ProcedureController.GetById):
                operation.Summary = "Read a Procedure";
                operation.Description = "Returns a Procedure by its FHIR logical ID.";
                break;
            case nameof(ProcedureController.Search):
                operation.Summary = "Search Procedures";
                operation.Description =
                    "Search Procedures by patient, encounter, date, status, code, category and/or performer. " +
                    "Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "encounter", "Encounter or EpisodeOfCare reference.");
                SetParameterDescription(operation, "date", "FHIR date search; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "status", "Procedure event-status token.");
                SetParameterDescription(operation, "code", "Procedure code token; supports code or system|code.");
                SetParameterDescription(operation, "category", "Procedure category token; supports code or system|code.");
                SetParameterDescription(operation, "performer", "Procedure performer actor reference.");
                SetSearchExample(operation, ProcedureSearchExample);
                break;
            case nameof(ProcedureController.Create):
                operation.Summary = "Create a Procedure";
                operation.Description = "Creates a Procedure from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Procedure),
                    "FHIR R4 Procedure resource.",
                    ProcedureExample);
                break;
            case nameof(ProcedureController.Update):
                operation.Summary = "Update a Procedure";
                operation.Description = "Updates a Procedure; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Procedure),
                    "FHIR R4 Procedure resource.",
                    ProcedureExample);
                break;
        }
    }

    private static void SetDiagnosticReportOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(DiagnosticReportController.GetById):
                operation.Summary = "Read a DiagnosticReport";
                operation.Description = "Returns a DiagnosticReport by its FHIR logical ID.";
                break;
            case nameof(DiagnosticReportController.Search):
                operation.Summary = "Search DiagnosticReports";
                operation.Description =
                    "Search DiagnosticReports by patient, encounter, category, code, effective date, issued date, " +
                    "status, performer, result and/or specimen. Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "encounter", "Encounter or EpisodeOfCare reference.");
                SetParameterDescription(operation, "category", "DiagnosticReport category token.");
                SetParameterDescription(operation, "code", "DiagnosticReport code token.");
                SetParameterDescription(operation, "date", "FHIR date search on effective time; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "issued", "FHIR date search on report issue time; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "status", "DiagnosticReport status token.");
                SetParameterDescription(operation, "performer", "Diagnostic service Organization, Practitioner, CareTeam or PractitionerRole reference.");
                SetParameterDescription(operation, "result", "Observation result reference.");
                SetParameterDescription(operation, "specimen", "Specimen reference.");
                SetSearchExample(operation, DiagnosticReportSearchExample);
                break;
            case nameof(DiagnosticReportController.Create):
                operation.Summary = "Create a DiagnosticReport";
                operation.Description = "Creates a DiagnosticReport from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(DiagnosticReport),
                    "FHIR R4 DiagnosticReport resource.",
                    DiagnosticReportExample);
                break;
            case nameof(DiagnosticReportController.Update):
                operation.Summary = "Update a DiagnosticReport";
                operation.Description = "Updates a DiagnosticReport; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(DiagnosticReport),
                    "FHIR R4 DiagnosticReport resource.",
                    DiagnosticReportExample);
                break;
        }
    }

    private static void SetServiceRequestOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(ServiceRequestController.GetById):
                operation.Summary = "Read a ServiceRequest";
                operation.Description = "Returns a ServiceRequest by its FHIR logical ID.";
                break;
            case nameof(ServiceRequestController.Search):
                operation.Summary = "Search ServiceRequests";
                operation.Description =
                    "Search ServiceRequests by patient, encounter, authored date, status, intent, category, code, " +
                    "requester, performer and/or specimen. Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "encounter", "Encounter or EpisodeOfCare reference.");
                SetParameterDescription(operation, "authored", "FHIR date search; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "status", "ServiceRequest request-status token.");
                SetParameterDescription(operation, "intent", "ServiceRequest request-intent token.");
                SetParameterDescription(operation, "category", "ServiceRequest category token.");
                SetParameterDescription(operation, "code", "ServiceRequest code token.");
                SetParameterDescription(operation, "requester", "Reference to a permitted ServiceRequest requester.");
                SetParameterDescription(operation, "performer", "Reference to a requested performer.");
                SetParameterDescription(operation, "specimen", "Specimen reference.");
                SetSearchExample(operation, ServiceRequestSearchExample);
                break;
            case nameof(ServiceRequestController.Create):
                operation.Summary = "Create a ServiceRequest";
                operation.Description = "Creates a ServiceRequest from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(ServiceRequest),
                    "FHIR R4 ServiceRequest resource.",
                    ServiceRequestExample);
                break;
            case nameof(ServiceRequestController.Update):
                operation.Summary = "Update a ServiceRequest";
                operation.Description = "Updates a ServiceRequest; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(ServiceRequest),
                    "FHIR R4 ServiceRequest resource.",
                    ServiceRequestExample);
                break;
        }
    }

    private static void SetSpecimenOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(SpecimenController.GetById):
                operation.Summary = "Read a Specimen";
                operation.Description = "Returns a Specimen by its FHIR logical ID.";
                break;
            case nameof(SpecimenController.Search):
                operation.Summary = "Search Specimens";
                operation.Description =
                    "Search Specimens by patient, subject, type, status, collection date, collector, parent, " +
                    "identifier and/or accession. Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "subject", "Specimen subject reference.");
                SetParameterDescription(operation, "type", "Specimen type token.");
                SetParameterDescription(operation, "status", "Specimen status token.");
                SetParameterDescription(operation, "collected", "FHIR date search; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "collector", "Practitioner or PractitionerRole reference.");
                SetParameterDescription(operation, "parent", "Parent Specimen reference.");
                SetParameterDescription(operation, "identifier", "External identifier token; supports value or system|value.");
                SetParameterDescription(operation, "accession", "Laboratory accession token; supports value or system|value.");
                SetSearchExample(operation, SpecimenSearchExample);
                break;
            case nameof(SpecimenController.Create):
                operation.Summary = "Create a Specimen";
                operation.Description = "Creates a Specimen from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Specimen),
                    "FHIR R4 Specimen resource.",
                    SpecimenExample);
                break;
            case nameof(SpecimenController.Update):
                operation.Summary = "Update a Specimen";
                operation.Description = "Updates a Specimen; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Specimen),
                    "FHIR R4 Specimen resource.",
                    SpecimenExample);
                break;
        }
    }

    private static void SetCarePlanOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(CarePlanController.GetById):
                operation.Summary = "Read a CarePlan";
                operation.Description = "Returns a CarePlan by its FHIR logical ID.";
                break;
            case nameof(CarePlanController.Search):
                operation.Summary = "Search CarePlans";
                operation.Description =
                    "Search CarePlans by patient, subject, encounter, status, intent, category, date, goal, " +
                    "activity code/date, performer and/or parent CarePlan. Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "subject", "Patient or Group subject reference.");
                SetParameterDescription(operation, "encounter", "Encounter reference.");
                SetParameterDescription(operation, "status", "CarePlan request-status token.");
                SetParameterDescription(operation, "intent", "CarePlan request-intent token.");
                SetParameterDescription(operation, "category", "CarePlan category token.");
                SetParameterDescription(operation, "date", "FHIR date search against CarePlan.period; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "goal", "Goal reference.");
                SetParameterDescription(operation, "activity-code", "Token for an inline CarePlan activity code.");
                SetParameterDescription(operation, "activity-date", "FHIR date search against scheduled activity; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "performer", "Reference to a permitted activity performer.");
                SetParameterDescription(operation, "part-of", "Parent CarePlan reference.");
                SetSearchExample(operation, CarePlanSearchExample);
                break;
            case nameof(CarePlanController.Create):
                operation.Summary = "Create a CarePlan";
                operation.Description = "Creates a CarePlan from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(CarePlan),
                    "FHIR R4 CarePlan resource.",
                    CarePlanExample);
                break;
            case nameof(CarePlanController.Update):
                operation.Summary = "Update a CarePlan";
                operation.Description = "Updates a CarePlan; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(CarePlan),
                    "FHIR R4 CarePlan resource.",
                    CarePlanExample);
                break;
        }
    }

    private static void SetGoalOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(GoalController.GetById):
                operation.Summary = "Read a Goal";
                operation.Description = "Returns a Goal by its FHIR logical ID.";
                break;
            case nameof(GoalController.Search):
                operation.Summary = "Search Goals";
                operation.Description =
                    "Search Goals by patient, subject, lifecycle status, achievement status, category, " +
                    "target date and/or start date. Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "subject", "Patient, Group, or Organization subject reference.");
                SetParameterDescription(operation, "lifecycle-status", "Goal lifecycle-status token.");
                SetParameterDescription(operation, "achievement-status", "Goal achievement-status token.");
                SetParameterDescription(operation, "category", "Goal category token.");
                SetParameterDescription(operation, "target-date", "FHIR date search for target dueDate values; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "start-date", "FHIR date search for Goal.start; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetSearchExample(operation, GoalSearchExample);
                break;
            case nameof(GoalController.Create):
                operation.Summary = "Create a Goal";
                operation.Description = "Creates a Goal from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Goal),
                    "FHIR R4 Goal resource.",
                    GoalExample);
                break;
            case nameof(GoalController.Update):
                operation.Summary = "Update a Goal";
                operation.Description = "Updates a Goal; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Goal),
                    "FHIR R4 Goal resource.",
                    GoalExample);
                break;
        }
    }

    private static void SetCareTeamOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(CareTeamController.GetById):
                operation.Summary = "Read a CareTeam";
                operation.Description = "Returns a CareTeam by its FHIR logical ID.";
                break;
            case nameof(CareTeamController.Search):
                operation.Summary = "Search CareTeams";
                operation.Description =
                    "Search CareTeams by patient, subject, encounter, status, category, participant, date " +
                    "and/or identifier. Filters combine with AND.";
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "subject", "Patient or Group subject reference.");
                SetParameterDescription(operation, "encounter", "Encounter reference.");
                SetParameterDescription(operation, "status", "CareTeam care-team-status token.");
                SetParameterDescription(operation, "category", "CareTeam category token.");
                SetParameterDescription(operation, "participant", "Reference to a permitted CareTeam participant.");
                SetParameterDescription(operation, "date", "FHIR date search against CareTeam.period; supports eq, ne, gt, ge, lt, le, sa and eb.");
                SetParameterDescription(operation, "identifier", "CareTeam identifier token; supports value or system|value.");
                SetSearchExample(operation, CareTeamSearchExample);
                break;
            case nameof(CareTeamController.Create):
                operation.Summary = "Create a CareTeam";
                operation.Description = "Creates a CareTeam from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(CareTeam),
                    "FHIR R4 CareTeam resource.",
                    CareTeamExample);
                break;
            case nameof(CareTeamController.Update):
                operation.Summary = "Update a CareTeam";
                operation.Description = "Updates a CareTeam; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(CareTeam),
                    "FHIR R4 CareTeam resource.",
                    CareTeamExample);
                break;
        }
    }

    private static void SetDocumentReferenceOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(DocumentReferenceController.GetById):
                operation.Summary = "Read a DocumentReference";
                operation.Description = "Returns a DocumentReference by its FHIR logical ID.";
                break;
            case nameof(DocumentReferenceController.Search):
                operation.Summary = "Search DocumentReferences";
                operation.Description =
                    "Search DocumentReferences by identifier, patient, subject, encounter, type, category, status, " +
                    "date, author, custodian, setting, period, facility, relatesto and/or security-label. " +
                    "Filters combine with AND.";
                SetParameterDescription(operation, "identifier", "FHIR token; supports value or system|value.");
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "subject", "Permitted DocumentReference subject reference.");
                SetParameterDescription(operation, "encounter", "Encounter or EpisodeOfCare reference.");
                SetParameterDescription(operation, "type", "Document type token; supports code or system|code.");
                SetParameterDescription(operation, "category", "Document category token.");
                SetParameterDescription(operation, "status", "DocumentReference status token.");
                SetParameterDescription(operation, "date", "FHIR date search; supports eq, ne, gt, ge, lt, le, sa and eb; ap is rejected.");
                SetParameterDescription(operation, "author", "Reference to a permitted DocumentReference author.");
                SetParameterDescription(operation, "custodian", "Organization reference.");
                SetParameterDescription(operation, "setting", "Practice setting token.");
                SetParameterDescription(operation, "period", "FHIR date search against DocumentReference.context.period; supports eq, ne, gt, ge, lt, le, sa and eb; ap is rejected.");
                SetParameterDescription(operation, "facility", "Facility type token.");
                SetParameterDescription(operation, "relatesto", "Related DocumentReference reference (exact R4 parameter spelling).");
                SetParameterDescription(operation, "security-label", "Document security-label token.");
                SetSearchExample(operation, DocumentReferenceSearchExample);
                break;
            case nameof(DocumentReferenceController.Create):
                operation.Summary = "Create a DocumentReference";
                operation.Description = "Creates a DocumentReference from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(DocumentReference),
                    "FHIR R4 DocumentReference resource.",
                    DocumentReferenceExample);
                break;
            case nameof(DocumentReferenceController.Update):
                operation.Summary = "Update a DocumentReference";
                operation.Description = "Updates a DocumentReference; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(DocumentReference),
                    "FHIR R4 DocumentReference resource.",
                    DocumentReferenceExample);
                break;
        }
    }

    private static void SetCompositionOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(CompositionController.GetById):
                operation.Summary = "Read a Composition";
                operation.Description = "Returns a Composition by its FHIR logical ID.";
                break;
            case nameof(CompositionController.Search):
                operation.Summary = "Search Compositions";
                operation.Description =
                    "Search Compositions by identifier, patient, subject, encounter, date, author, type, category, " +
                    "status, title, attester, custodian, section, confidentiality and/or entry. Filters combine with AND.";
                SetParameterDescription(operation, "identifier", "FHIR token; supports value or system|value.");
                SetParameterDescription(operation, "patient", "Patient reference, for example Patient/patient-001.");
                SetParameterDescription(operation, "subject", "Reference to a permitted FHIR resource subject.");
                SetParameterDescription(operation, "encounter", "Encounter or EpisodeOfCare reference.");
                SetParameterDescription(operation, "date", "FHIR date search; supports eq, ne, gt, ge, lt, le, sa and eb; ap is rejected.");
                SetParameterDescription(operation, "author", "Reference to a permitted Composition author.");
                SetParameterDescription(operation, "type", "Composition type token.");
                SetParameterDescription(operation, "category", "Composition category token.");
                SetParameterDescription(operation, "status", "Composition status token.");
                SetParameterDescription(operation, "title", "Case-insensitive title prefix search.");
                SetParameterDescription(operation, "attester", "Reference to a permitted Composition attester.");
                SetParameterDescription(operation, "custodian", "Organization reference.");
                SetParameterDescription(operation, "section", "Composition section code token.");
                SetParameterDescription(operation, "confidentiality", "FHIR v3 confidentiality-classification token.");
                SetParameterDescription(operation, "entry", "Reference to a resource in a Composition section.");
                SetSearchExample(operation, CompositionSearchExample);
                break;
            case nameof(CompositionController.Create):
                operation.Summary = "Create a Composition";
                operation.Description = "Creates a Composition from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Composition),
                    "FHIR R4 Composition resource.",
                    CompositionExample);
                break;
            case nameof(CompositionController.Update):
                operation.Summary = "Update a Composition";
                operation.Description = "Updates a Composition; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Composition),
                    "FHIR R4 Composition resource.",
                    CompositionExample);
                break;
        }
    }

    private static void SetCoverageOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(CoverageController.GetById):
                operation.Summary = "Read a Coverage";
                operation.Description = "Returns a Coverage by its FHIR logical ID.";
                break;
            case nameof(CoverageController.Search):
                operation.Summary = "Search Coverages";
                operation.Description =
                    "Search Coverages by identifier, patient, beneficiary, subscriber, policy-holder, payor, type, " +
                    "status, class-type, class-value and/or dependent. Filters combine with AND.";
                SetParameterDescription(operation, "identifier", "FHIR token; supports value or system|value.");
                SetParameterDescription(operation, "patient", "Patient reference; searches Coverage.beneficiary.");
                SetParameterDescription(operation, "beneficiary", "Reference to a Patient beneficiary.");
                SetParameterDescription(operation, "subscriber", "Reference to a Patient or RelatedPerson subscriber.");
                SetParameterDescription(operation, "policy-holder", "Reference to an Organization, Patient or RelatedPerson.");
                SetParameterDescription(operation, "payor", "Reference to an Organization, Patient or RelatedPerson.");
                SetParameterDescription(operation, "type", "Coverage type token; supports code or system|code.");
                SetParameterDescription(operation, "status", "Financial resource status token.");
                SetParameterDescription(operation, "class-type", "Coverage class type token.");
                SetParameterDescription(operation, "class-value", "Case-insensitive class value prefix.");
                SetParameterDescription(operation, "dependent", "Case-insensitive dependent number prefix.");
                SetSearchExample(operation, CoverageSearchExample);
                break;
            case nameof(CoverageController.Create):
                operation.Summary = "Create a Coverage";
                operation.Description = "Creates a Coverage from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Coverage),
                    "FHIR R4 Coverage resource.",
                    CoverageExample);
                break;
            case nameof(CoverageController.Update):
                operation.Summary = "Update a Coverage";
                operation.Description = "Updates a Coverage; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Coverage),
                    "FHIR R4 Coverage resource.",
                    CoverageExample);
                break;
        }
    }

    private static void SetClaimOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(ClaimController.GetById):
                operation.Summary = "Read a Claim";
                operation.Description = "Returns a Claim by its FHIR logical ID.";
                break;
            case nameof(ClaimController.Search):
                operation.Summary = "Search Claims";
                operation.Description =
                    "Search Claims by identifier, patient, status, use, created, insurer, provider, priority, " +
                    "encounter, care-team, facility and/or item-udi. Filters combine with AND.";
                SetParameterDescription(operation, "identifier", "FHIR token; supports value or system|value.");
                SetParameterDescription(operation, "patient", "Patient reference.");
                SetParameterDescription(operation, "status", "Financial resource status token.");
                SetParameterDescription(operation, "use", "Claim use token.");
                SetParameterDescription(operation, "created", "FHIR date search; supports eq, ne, gt, ge, lt, le, sa and eb; ap is rejected.");
                SetParameterDescription(operation, "insurer", "Organization reference.");
                SetParameterDescription(operation, "provider", "Practitioner, Organization or PractitionerRole reference.");
                SetParameterDescription(operation, "priority", "Claim processing priority token.");
                SetParameterDescription(operation, "encounter", "Encounter reference in a Claim item.");
                SetParameterDescription(operation, "care-team", "Practitioner, Organization or PractitionerRole care-team provider.");
                SetParameterDescription(operation, "facility", "Location reference.");
                SetParameterDescription(operation, "item-udi", "Device reference in a Claim item UDI.");
                SetSearchExample(operation, ClaimSearchExample);
                break;
            case nameof(ClaimController.Create):
                operation.Summary = "Create a Claim";
                operation.Description = "Creates a Claim from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Claim),
                    "FHIR R4 Claim resource.",
                    ClaimExample);
                break;
            case nameof(ClaimController.Update):
                operation.Summary = "Update a Claim";
                operation.Description = "Updates a Claim; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(Claim),
                    "FHIR R4 Claim resource.",
                    ClaimExample);
                break;
        }
    }

    private static void SetExplanationOfBenefitOperation(
        OpenApiOperation operation,
        OperationFilterContext context,
        string actionName)
    {
        switch (actionName)
        {
            case nameof(ExplanationOfBenefitController.GetById):
                operation.Summary = "Read an ExplanationOfBenefit";
                operation.Description = "Returns an ExplanationOfBenefit by its FHIR logical ID.";
                break;
            case nameof(ExplanationOfBenefitController.Search):
                operation.Summary = "Search ExplanationsOfBenefit";
                operation.Description =
                    "Search ExplanationsOfBenefit by identifier, patient, status, created, provider, disposition, " +
                    "care-team, facility, claim and/or encounter. Filters combine with AND.";
                SetParameterDescription(operation, "identifier", "FHIR token; supports value or system|value.");
                SetParameterDescription(operation, "patient", "Patient reference.");
                SetParameterDescription(operation, "status", "Financial resource status token.");
                SetParameterDescription(operation, "created", "FHIR date search; supports eq, ne, gt, ge, lt, le, sa and eb; ap is rejected.");
                SetParameterDescription(operation, "provider", "Practitioner, Organization or PractitionerRole reference.");
                SetParameterDescription(operation, "disposition", "Case-insensitive disposition prefix.");
                SetParameterDescription(operation, "care-team", "Practitioner, Organization or PractitionerRole care-team provider.");
                SetParameterDescription(operation, "facility", "Location reference.");
                SetParameterDescription(operation, "claim", "Claim reference.");
                SetParameterDescription(operation, "encounter", "Encounter reference in an ExplanationOfBenefit item.");
                SetSearchExample(operation, ExplanationOfBenefitSearchExample);
                break;
            case nameof(ExplanationOfBenefitController.Create):
                operation.Summary = "Create an ExplanationOfBenefit";
                operation.Description = "Creates an ExplanationOfBenefit from a FHIR R4 JSON resource.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(ExplanationOfBenefit),
                    "FHIR R4 ExplanationOfBenefit resource.",
                    ExplanationOfBenefitExample);
                break;
            case nameof(ExplanationOfBenefitController.Update):
                operation.Summary = "Update an ExplanationOfBenefit";
                operation.Description = "Updates an ExplanationOfBenefit; its ID must match the URL ID.";
                SetResourceRequestBody(
                    operation,
                    context,
                    typeof(ExplanationOfBenefit),
                    "FHIR R4 ExplanationOfBenefit resource.",
                    ExplanationOfBenefitExample);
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

    private static void SetConditionSearchExample(OpenApiOperation operation)
    {
        SetSearchExample(operation, ConditionSearchExample);
    }

    private static void SetObservationSearchExample(OpenApiOperation operation)
    {
        SetSearchExample(operation, ObservationSearchExample);
    }

    private static void SetAllergyIntoleranceSearchExample(OpenApiOperation operation)
    {
        SetSearchExample(operation, AllergyIntoleranceSearchExample);
    }

    private static void SetMedicationSearchExample(OpenApiOperation operation)
    {
        SetSearchExample(operation, MedicationSearchExample);
    }

    private static void SetMedicationRequestSearchExample(OpenApiOperation operation)
    {
        SetSearchExample(operation, MedicationRequestSearchExample);
    }

    private static void SetMedicationStatementSearchExample(OpenApiOperation operation)
    {
        SetSearchExample(operation, MedicationStatementSearchExample);
    }

    private static void SetMedicationAdministrationSearchExample(OpenApiOperation operation)
    {
        SetSearchExample(operation, MedicationAdministrationSearchExample);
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

    private static JsonNode ConditionExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Condition",
              "id": "condition-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/condition-id",
                  "value": "COND-1001"
                }
              ],
              "clinicalStatus": {
                "coding": [
                  {
                    "system": "http://terminology.hl7.org/CodeSystem/condition-clinical",
                    "code": "active"
                  }
                ]
              },
              "verificationStatus": {
                "coding": [
                  {
                    "system": "http://terminology.hl7.org/CodeSystem/condition-ver-status",
                    "code": "confirmed"
                  }
                ]
              },
              "category": [
                {
                  "coding": [
                    {
                      "system": "http://terminology.hl7.org/CodeSystem/condition-category",
                      "code": "problem-list-item"
                    }
                  ]
                }
              ],
              "code": {
                "coding": [
                  {
                    "system": "http://snomed.info/sct",
                    "code": "44054006",
                    "display": "Type 2 diabetes mellitus"
                  }
                ]
              },
              "subject": {
                "reference": "Patient/patient-001"
              },
              "encounter": {
                "reference": "Encounter/encounter-001"
              },
              "onsetDateTime": "2024-08-15",
              "recordedDate": "2024-08-15"
            }
            """)!;
    }

    private static JsonNode ConditionSearchExample()
    {
        return SearchBundleExample(ConditionExample());
    }

    private static JsonNode ObservationExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Observation",
              "id": "observation-001",
              "status": "final",
              "category": [
                {
                  "coding": [
                    {
                      "system": "http://terminology.hl7.org/CodeSystem/observation-category",
                      "code": "vital-signs"
                    }
                  ]
                }
              ],
              "code": {
                "coding": [
                  {
                    "system": "http://loinc.org",
                    "code": "8867-4",
                    "display": "Heart rate"
                  }
                ]
              },
              "subject": {
                "reference": "Patient/patient-001"
              },
              "encounter": {
                "reference": "Encounter/encounter-001"
              },
              "effectiveDateTime": "2025-02-01T10:15:00Z",
              "valueQuantity": {
                "value": 72,
                "unit": "beats/minute",
                "system": "http://unitsofmeasure.org"
              }
            }
            """)!;
    }

    private static JsonNode ObservationSearchExample()
    {
        return SearchBundleExample(ObservationExample());
    }

    private static JsonNode AllergyIntoleranceExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "AllergyIntolerance",
              "id": "allergyintolerance-001",
              "clinicalStatus": {
                "coding": [
                  {
                    "system": "http://terminology.hl7.org/CodeSystem/allergyintolerance-clinical",
                    "code": "active"
                  }
                ]
              },
              "verificationStatus": {
                "coding": [
                  {
                    "system": "http://terminology.hl7.org/CodeSystem/allergyintolerance-verification",
                    "code": "confirmed"
                  }
                ]
              },
              "type": "allergy",
              "category": ["medication"],
              "criticality": "high",
              "code": {
                "coding": [
                  {
                    "system": "http://snomed.info/sct",
                    "code": "91936005",
                    "display": "Allergy to penicillin"
                  }
                ]
              },
              "patient": {
                "reference": "Patient/patient-001"
              },
              "encounter": {
                "reference": "Encounter/encounter-001"
              },
              "reaction": [
                {
                  "onset": "2024-06-03",
                  "manifestation": [
                    {
                      "coding": [
                        {
                          "system": "http://snomed.info/sct",
                          "code": "39579001",
                          "display": "Anaphylactic reaction"
                        }
                      ]
                    }
                  ]
                }
              ]
            }
            """)!;
    }

    private static JsonNode AllergyIntoleranceSearchExample()
    {
        return SearchBundleExample(AllergyIntoleranceExample());
    }

    private static JsonNode MedicationExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Medication",
              "id": "medication-001",
              "code": {
                "coding": [
                  {
                    "system": "http://www.nlm.nih.gov/research/umls/rxnorm",
                    "code": "308191",
                    "display": "Amoxicillin 500 mg oral capsule"
                  }
                ]
              },
              "status": "active",
              "manufacturer": {
                "reference": "Organization/organization-001"
              },
              "form": {
                "coding": [
                  {
                    "system": "http://snomed.info/sct",
                    "code": "385055001",
                    "display": "Capsule"
                  }
                ]
              },
              "ingredient": [
                {
                  "itemCodeableConcept": {
                    "coding": [
                      {
                        "system": "http://www.nlm.nih.gov/research/umls/rxnorm",
                        "code": "723",
                        "display": "Amoxicillin"
                      }
                    ]
                  },
                  "isActive": true
                }
              ]
            }
            """)!;
    }

    private static JsonNode MedicationSearchExample()
    {
        return SearchBundleExample(MedicationExample());
    }

    private static JsonNode MedicationRequestExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "MedicationRequest",
              "id": "medicationrequest-001",
              "status": "active",
              "intent": "order",
              "category": [
                {
                  "coding": [
                    {
                      "system": "http://terminology.hl7.org/CodeSystem/medicationrequest-category",
                      "code": "outpatient",
                      "display": "Outpatient"
                    }
                  ]
                }
              ],
              "medicationReference": {
                "reference": "Medication/medication-001"
              },
              "subject": {
                "reference": "Patient/patient-001"
              },
              "encounter": {
                "reference": "Encounter/encounter-001"
              },
              "authoredOn": "2025-02-01T10:00:00Z",
              "requester": {
                "reference": "Practitioner/practitioner-001"
              },
              "dosageInstruction": [
                {
                  "text": "Take as directed by the prescribing clinician."
                }
              ]
            }
            """)!;
    }

    private static JsonNode MedicationRequestSearchExample()
    {
        return SearchBundleExample(MedicationRequestExample());
    }

    private static JsonNode MedicationStatementExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "MedicationStatement",
              "id": "medicationstatement-001",
              "status": "active",
              "category": {
                "coding": [
                  {
                    "system": "http://terminology.hl7.org/CodeSystem/medication-statement-category",
                    "code": "community",
                    "display": "Community"
                  }
                ]
              },
              "medicationReference": {
                "reference": "Medication/medication-001"
              },
              "subject": {
                "reference": "Patient/patient-001"
              },
              "effectiveDateTime": "2025-02-01",
              "informationSource": {
                "reference": "Practitioner/practitioner-001"
              },
              "dosage": [
                {
                  "text": "Patient-reported use reviewed during medication reconciliation."
                }
              ]
            }
            """)!;
    }

    private static JsonNode MedicationStatementSearchExample()
    {
        return SearchBundleExample(MedicationStatementExample());
    }

    private static JsonNode MedicationAdministrationExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "MedicationAdministration",
              "id": "medicationadministration-001",
              "status": "completed",
              "medicationReference": {
                "reference": "Medication/medication-001"
              },
              "subject": {
                "reference": "Patient/patient-001"
              },
              "context": {
                "reference": "Encounter/encounter-001"
              },
              "effectiveDateTime": "2025-02-01T10:15:00Z",
              "performer": [
                {
                  "actor": {
                    "reference": "Practitioner/practitioner-001"
                  }
                }
              ],
              "request": {
                "reference": "MedicationRequest/medicationrequest-001"
              },
              "dosage": {
                "text": "Administered according to the active medication order.",
                "dose": {
                  "value": 500,
                  "unit": "mg"
                }
              }
            }
            """)!;
    }

    private static JsonNode MedicationAdministrationSearchExample()
    {
        return SearchBundleExample(MedicationAdministrationExample());
    }

    private static JsonNode ProcedureExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Procedure",
              "id": "procedure-001",
              "status": "completed",
              "category": {
                "coding": [
                  {
                    "system": "http://snomed.info/sct",
                    "code": "387713003",
                    "display": "Surgical procedure"
                  }
                ]
              },
              "code": {
                "coding": [
                  {
                    "system": "http://snomed.info/sct",
                    "code": "80146002",
                    "display": "Appendectomy"
                  }
                ]
              },
              "subject": {
                "reference": "Patient/patient-001"
              },
              "encounter": {
                "reference": "Encounter/encounter-001"
              },
              "performedDateTime": "2025-02-01T10:20:00Z",
              "performer": [
                {
                  "actor": {
                    "reference": "Practitioner/practitioner-001"
                  }
                }
              ]
            }
            """)!;
    }

    private static JsonNode ProcedureSearchExample()
    {
        return SearchBundleExample(ProcedureExample());
    }

    private static JsonNode DiagnosticReportExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "DiagnosticReport",
              "id": "diagnosticreport-001",
              "status": "final",
              "category": [
                {
                  "coding": [
                    {
                      "system": "http://terminology.hl7.org/CodeSystem/v2-0074",
                      "code": "LAB",
                      "display": "Laboratory"
                    }
                  ]
                }
              ],
              "code": {
                "coding": [
                  {
                    "system": "http://loinc.org",
                    "code": "24323-8",
                    "display": "Comprehensive metabolic panel"
                  }
                ]
              },
              "subject": {
                "reference": "Patient/patient-001"
              },
              "encounter": {
                "reference": "Encounter/encounter-001"
              },
              "effectiveDateTime": "2025-02-01T10:15:00Z",
              "issued": "2025-02-01T10:30:00Z",
              "performer": [
                {
                  "reference": "Organization/organization-001"
                }
              ],
              "specimen": [
                {
                  "reference": "Specimen/specimen-001"
                }
              ],
              "result": [
                {
                  "reference": "Observation/observation-001"
                }
              ],
              "conclusion": "Fictional diagnostic report for demonstration."
            }
            """)!;
    }

    private static JsonNode DiagnosticReportSearchExample()
    {
        return SearchBundleExample(DiagnosticReportExample());
    }

    private static JsonNode ServiceRequestExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "ServiceRequest",
              "id": "servicerequest-001",
              "status": "active",
              "intent": "order",
              "category": [
                {
                  "coding": [
                    {
                      "system": "http://snomed.info/sct",
                      "code": "108252007",
                      "display": "Laboratory procedure"
                    }
                  ]
                }
              ],
              "code": {
                "coding": [
                  {
                    "system": "http://loinc.org",
                    "code": "24323-8",
                    "display": "Comprehensive metabolic panel"
                  }
                ]
              },
              "subject": {
                "reference": "Patient/patient-001"
              },
              "encounter": {
                "reference": "Encounter/encounter-001"
              },
              "authoredOn": "2025-02-01T10:00:00Z",
              "requester": {
                "reference": "Practitioner/practitioner-001"
              },
              "performer": [
                {
                  "reference": "Organization/organization-001"
                }
              ],
              "specimen": [
                {
                  "reference": "Specimen/specimen-001"
                }
              ]
            }
            """)!;
    }

    private static JsonNode ServiceRequestSearchExample()
    {
        return SearchBundleExample(ServiceRequestExample());
    }

    private static JsonNode SpecimenExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Specimen",
              "id": "specimen-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/specimen-id",
                  "value": "SP-1001"
                }
              ],
              "accessionIdentifier": {
                "system": "https://aroconnex.tech/specimen-accession",
                "value": "SP-ACC-1001"
              },
              "status": "available",
              "type": {
                "coding": [
                  {
                    "system": "http://snomed.info/sct",
                    "code": "119297000",
                    "display": "Blood specimen"
                  }
                ]
              },
              "subject": {
                "reference": "Patient/patient-001"
              },
              "collection": {
                "collector": {
                  "reference": "Practitioner/practitioner-001"
                },
                "collectedDateTime": "2025-02-01T09:45:00Z"
              }
            }
            """)!;
    }

    private static JsonNode SpecimenSearchExample()
    {
        return SearchBundleExample(SpecimenExample());
    }

    private static JsonNode CarePlanExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "CarePlan",
              "id": "careplan-001",
              "status": "active",
              "intent": "plan",
              "category": [
                {
                  "coding": [
                    {
                      "system": "http://snomed.info/sct",
                      "code": "734163000",
                      "display": "Care plan"
                    }
                  ],
                  "text": "Disease management"
                }
              ],
              "title": "Diabetes management care plan",
              "description": "Fictional care plan for ongoing diabetes management.",
              "subject": {
                "reference": "Patient/patient-001"
              },
              "encounter": {
                "reference": "Encounter/encounter-001"
              },
              "period": {
                "start": "2025-01-01",
                "end": "2025-06-30"
              },
              "goal": [
                {
                  "reference": "Goal/goal-001"
                }
              ],
              "activity": [
                {
                  "detail": {
                    "code": {
                      "coding": [
                        {
                          "system": "http://snomed.info/sct",
                          "code": "73211009",
                          "display": "Diabetes mellitus"
                        }
                      ]
                    },
                    "scheduledPeriod": {
                      "start": "2025-01-01",
                      "end": "2025-06-30"
                    },
                    "performer": [
                      {
                        "reference": "Practitioner/practitioner-001"
                      }
                    ]
                  }
                }
              ]
            }
            """)!;
    }

    private static JsonNode CarePlanSearchExample()
    {
        return SearchBundleExample(CarePlanExample());
    }

    private static JsonNode GoalExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Goal",
              "id": "goal-001",
              "lifecycleStatus": "active",
              "achievementStatus": {
                "coding": [
                  {
                    "system": "http://terminology.hl7.org/CodeSystem/goal-achievement",
                    "code": "in-progress",
                    "display": "In Progress"
                  }
                ]
              },
              "category": [
                {
                  "coding": [
                    {
                      "system": "http://terminology.hl7.org/CodeSystem/goal-category",
                      "code": "dietary",
                      "display": "Dietary"
                    }
                  ]
                }
              ],
              "description": {
                "text": "Improve weight management through an individualized nutrition plan."
              },
              "subject": {
                "reference": "Patient/patient-001"
              },
              "startDate": "2025-01-01",
              "target": [
                {
                  "measure": {
                    "coding": [
                      {
                        "system": "http://loinc.org",
                        "code": "29463-7",
                        "display": "Body weight"
                      }
                    ]
                  },
                  "detailQuantity": {
                    "value": 75,
                    "unit": "kg",
                    "system": "http://unitsofmeasure.org",
                    "code": "kg"
                  },
                  "dueDate": "2025-06-30"
                }
              ]
            }
            """)!;
    }

    private static JsonNode GoalSearchExample()
    {
        return SearchBundleExample(GoalExample());
    }

    private static JsonNode CareTeamExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "CareTeam",
              "id": "careteam-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/care-team-id",
                  "value": "careteam-001"
                }
              ],
              "status": "active",
              "category": [
                {
                  "coding": [
                    {
                      "system": "http://loinc.org",
                      "code": "LA27976-2",
                      "display": "Encounter-focused care team"
                    }
                  ]
                }
              ],
              "name": "Northstar primary care team",
              "subject": {
                "reference": "Patient/patient-001"
              },
              "encounter": {
                "reference": "Encounter/encounter-001"
              },
              "period": {
                "start": "2025-01-01",
                "end": "2025-06-30"
              },
              "participant": [
                {
                  "role": [
                    {
                      "text": "Care coordinator"
                    }
                  ],
                  "member": {
                    "reference": "Practitioner/practitioner-001"
                  }
                },
                {
                  "member": {
                    "reference": "Organization/organization-001"
                  }
                }
              ]
            }
            """)!;
    }

    private static JsonNode CareTeamSearchExample()
    {
        return SearchBundleExample(CareTeamExample());
    }

    private static JsonNode DocumentReferenceExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "DocumentReference",
              "id": "documentreference-001",
              "masterIdentifier": {
                "system": "https://aroconnex.tech/document-id",
                "value": "DOC-001"
              },
              "status": "current",
              "type": {
                "coding": [
                  {
                    "system": "http://loinc.org",
                    "code": "34133-9",
                    "display": "Summary of episode note"
                  }
                ]
              },
              "category": [
                {
                  "coding": [
                    {
                      "system": "http://hl7.org/fhir/us/core/CodeSystem/us-core-documentreference-category",
                      "code": "clinical-note",
                      "display": "Clinical Note"
                    }
                  ]
                }
              ],
              "subject": {
                "reference": "Patient/patient-001"
              },
              "date": "2025-01-15T10:30:00Z",
              "author": [
                {
                  "reference": "Practitioner/practitioner-001"
                }
              ],
              "custodian": {
                "reference": "Organization/organization-001"
              },
              "securityLabel": [
                {
                  "coding": [
                    {
                      "system": "http://terminology.hl7.org/CodeSystem/v3-Confidentiality",
                      "code": "N",
                      "display": "Normal"
                    }
                  ]
                }
              ],
              "content": [
                {
                  "attachment": {
                    "contentType": "text/plain",
                    "data": "RmljdGlvbmFsIGNvbnN1bHRhdGlvbiBub3RlLg==",
                    "title": "Consultation note"
                  }
                }
              ],
              "context": {
                "encounter": [
                  {
                    "reference": "Encounter/encounter-001"
                  }
                ],
                "period": {
                  "start": "2025-01-01",
                  "end": "2025-01-31"
                },
                "practiceSetting": {
                  "coding": [
                    {
                      "system": "http://snomed.info/sct",
                      "code": "394802001",
                      "display": "General medicine"
                    }
                  ]
                },
                "facilityType": {
                  "coding": [
                    {
                      "system": "http://snomed.info/sct",
                      "code": "22232009",
                      "display": "Hospital"
                    }
                  ]
                }
              }
            }
            """)!;
    }

    private static JsonNode DocumentReferenceSearchExample()
    {
        return SearchBundleExample(DocumentReferenceExample());
    }

    private static JsonNode CompositionExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Composition",
              "id": "composition-001",
              "identifier": {
                "system": "https://aroconnex.tech/composition-id",
                "value": "COMP-001"
              },
              "status": "final",
              "type": {
                "coding": [
                  {
                    "system": "http://loinc.org",
                    "code": "34133-9",
                    "display": "Summary of episode note"
                  }
                ]
              },
              "category": [
                {
                  "coding": [
                    {
                      "system": "http://loinc.org",
                      "code": "34133-9",
                      "display": "Summarization of episode note"
                    }
                  ]
                }
              ],
              "subject": {
                "reference": "Patient/patient-001"
              },
              "encounter": {
                "reference": "Encounter/encounter-001"
              },
              "date": "2025-01-15T10:30:00Z",
              "author": [
                {
                  "reference": "Practitioner/practitioner-001"
                }
              ],
              "title": "Summary of episode note",
              "attester": [
                {
                  "mode": "professional",
                  "time": "2025-01-15T10:30:00Z",
                  "party": {
                    "reference": "Practitioner/practitioner-001"
                  }
                }
              ],
              "custodian": {
                "reference": "Organization/organization-001"
              },
              "confidentiality": "N",
              "section": [
                {
                  "title": "Allergies and adverse reactions",
                  "code": {
                    "coding": [
                      {
                        "system": "http://loinc.org",
                        "code": "48765-2",
                        "display": "Allergies and adverse reactions"
                      }
                    ]
                  },
                  "text": {
                    "status": "generated",
                    "div": "<div xmlns=\"http://www.w3.org/1999/xhtml\">Fictional allergy section.</div>"
                  },
                  "entry": [
                    {
                      "reference": "Condition/condition-001"
                    }
                  ]
                }
              ]
            }
            """)!;
    }

    private static JsonNode CompositionSearchExample()
    {
        return SearchBundleExample(CompositionExample());
    }

    private static JsonNode CoverageExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Coverage",
              "id": "coverage-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/coverage-id",
                  "value": "COV-001"
                }
              ],
              "status": "active",
              "type": {
                "coding": [
                  {
                    "system": "http://terminology.hl7.org/CodeSystem/v3-ActCode",
                    "code": "EHCPOL",
                    "display": "Health insurance policy"
                  }
                ]
              },
              "policyHolder": {
                "reference": "Patient/patient-001"
              },
              "subscriber": {
                "reference": "Patient/patient-001"
              },
              "beneficiary": {
                "reference": "Patient/patient-001"
              },
              "dependent": "0",
              "period": {
                "start": "2025-01-01",
                "end": "2025-12-31"
              },
              "payor": [
                {
                  "reference": "Organization/organization-001"
                }
              ],
              "class": [
                {
                  "type": {
                    "coding": [
                      {
                        "system": "http://terminology.hl7.org/CodeSystem/coverage-class",
                        "code": "group"
                      }
                    ]
                  },
                  "value": "NORTHSTAR-GROUP",
                  "name": "Fictional employer group"
                }
              ]
            }
            """)!;
    }

    private static JsonNode CoverageSearchExample() =>
        SearchBundleExample(CoverageExample());

    private static JsonNode ClaimExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "Claim",
              "id": "claim-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/claim-id",
                  "value": "CLM-001"
                }
              ],
              "status": "active",
              "type": {
                "coding": [
                  {
                    "system": "http://terminology.hl7.org/CodeSystem/claim-type",
                    "code": "professional",
                    "display": "Professional"
                  }
                ]
              },
              "use": "claim",
              "patient": {
                "reference": "Patient/patient-001"
              },
              "billablePeriod": {
                "start": "2025-01-15",
                "end": "2025-01-15"
              },
              "created": "2025-01-15T12:00:00Z",
              "insurer": {
                "reference": "Organization/organization-001"
              },
              "provider": {
                "reference": "Practitioner/practitioner-001"
              },
              "priority": {
                "coding": [
                  {
                    "system": "http://terminology.hl7.org/CodeSystem/processpriority",
                    "code": "normal",
                    "display": "Normal"
                  }
                ]
              },
              "facility": {
                "reference": "Location/location-001"
              },
              "careTeam": [
                {
                  "sequence": 1,
                  "provider": {
                    "reference": "Practitioner/practitioner-001"
                  }
                }
              ],
              "insurance": [
                {
                  "sequence": 1,
                  "focal": true,
                  "coverage": {
                    "reference": "Coverage/coverage-001"
                  }
                }
              ],
              "item": [
                {
                  "sequence": 1,
                  "productOrService": {
                    "coding": [
                      {
                        "system": "http://www.ama-assn.org/go/cpt",
                        "code": "99213",
                        "display": "Office or other outpatient visit"
                      }
                    ]
                  },
                  "servicedDate": "2025-01-15",
                  "unitPrice": {
                    "value": 125,
                    "currency": "USD"
                  },
                  "net": {
                    "value": 125,
                    "currency": "USD"
                  },
                  "encounter": [
                    {
                      "reference": "Encounter/encounter-001"
                    }
                  ],
                  "udi": [
                    {
                      "reference": "Device/device-001"
                    }
                  ]
                }
              ],
              "total": {
                "value": 125,
                "currency": "USD"
              }
            }
            """)!;
    }

    private static JsonNode ClaimSearchExample() =>
        SearchBundleExample(ClaimExample());

    private static JsonNode ExplanationOfBenefitExample()
    {
        return JsonNode.Parse(
            """
            {
              "resourceType": "ExplanationOfBenefit",
              "id": "explanationofbenefit-001",
              "identifier": [
                {
                  "system": "https://aroconnex.tech/eob-id",
                  "value": "EOB-001"
                }
              ],
              "status": "active",
              "type": {
                "coding": [
                  {
                    "system": "http://terminology.hl7.org/CodeSystem/claim-type",
                    "code": "professional",
                    "display": "Professional"
                  }
                ]
              },
              "use": "claim",
              "patient": {
                "reference": "Patient/patient-001"
              },
              "created": "2025-01-20T10:00:00Z",
              "insurer": {
                "reference": "Organization/organization-001"
              },
              "provider": {
                "reference": "Practitioner/practitioner-001"
              },
              "facility": {
                "reference": "Location/location-001"
              },
              "claim": {
                "reference": "Claim/claim-001"
              },
              "outcome": "complete",
              "disposition": "Processed and paid in full",
              "careTeam": [
                {
                  "sequence": 1,
                  "provider": {
                    "reference": "Practitioner/practitioner-001"
                  }
                }
              ],
              "insurance": [
                {
                  "focal": true,
                  "coverage": {
                    "reference": "Coverage/coverage-001"
                  }
                }
              ],
              "item": [
                {
                  "sequence": 1,
                  "productOrService": {
                    "coding": [
                      {
                        "system": "http://www.ama-assn.org/go/cpt",
                        "code": "99213",
                        "display": "Office or other outpatient visit"
                      }
                    ]
                  },
                  "servicedDate": "2025-01-15",
                  "net": {
                    "value": 125,
                    "currency": "USD"
                  },
                  "encounter": [
                    {
                      "reference": "Encounter/encounter-001"
                    }
                  ],
                  "adjudication": [
                    {
                      "category": {
                        "coding": [
                          {
                            "system": "http://terminology.hl7.org/CodeSystem/adjudication",
                            "code": "benefit",
                            "display": "Benefit amount"
                          }
                        ]
                      },
                      "amount": {
                        "value": 125,
                        "currency": "USD"
                      }
                    }
                  ]
                }
              ],
              "payment": {
                "date": "2025-01-20",
                "amount": {
                  "value": 125,
                  "currency": "USD"
                }
              }
            }
            """)!;
    }

    private static JsonNode ExplanationOfBenefitSearchExample() =>
        SearchBundleExample(ExplanationOfBenefitExample());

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
