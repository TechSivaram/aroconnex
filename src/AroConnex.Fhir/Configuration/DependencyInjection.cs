using AroConnex.Adapter.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using AroConnex.Fhir.Services;

namespace AroConnex.Fhir.Configuration;

public static class DependencyInjection
{
    public static IServiceCollection AddAroConnexFhir(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddAroConnexAdapters(configuration);
        services.AddScoped<PatientService>();
        services.AddScoped<EncounterService>();
        services.AddScoped<PractitionerService>();
        services.AddScoped<PractitionerRoleService>();
        services.AddScoped<OrganizationService>();
        services.AddScoped<LocationService>();
        services.AddScoped<HealthcareServiceService>();
        services.AddScoped<EndpointService>();
        services.AddScoped<ConditionService>();
        services.AddScoped<ObservationService>();
        services.AddScoped<AllergyIntoleranceService>();
        services.AddScoped<MedicationService>();
        services.AddScoped<MedicationRequestService>();
        services.AddScoped<MedicationStatementService>();
        services.AddScoped<MedicationAdministrationService>();
        services.AddScoped<ProcedureService>();
        services.AddScoped<DiagnosticReportService>();
        services.AddScoped<ProvenanceService>();
        services.AddScoped<ServiceRequestService>();
        services.AddScoped<SpecimenService>();
        services.AddScoped<CarePlanService>();
        services.AddScoped<GoalService>();
        services.AddScoped<CareTeamService>();
        services.AddScoped<DocumentReferenceService>();
        services.AddScoped<CompositionService>();
        services.AddScoped<CoverageService>();
        services.AddScoped<ClaimService>();
        services.AddScoped<ExplanationOfBenefitService>();

        return services;
    }
}
