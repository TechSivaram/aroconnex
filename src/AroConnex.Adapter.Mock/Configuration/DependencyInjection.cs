using AroConnex.Adapter.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace AroConnex.Adapter.Mock.Configuration;

public static class DependencyInjection
{
    public static IServiceCollection AddMockAdapters(
        this IServiceCollection services)
    {
        services.AddSingleton<IPatientAdapter, MockPatientAdapter>();
        services.AddSingleton<IEncounterAdapter, MockEncounterAdapter>();
        services.AddSingleton<IPractitionerAdapter, MockPractitionerAdapter>();
        services.AddSingleton<IPractitionerRoleAdapter, MockPractitionerRoleAdapter>();
        services.AddSingleton<IOrganizationAdapter, MockOrganizationAdapter>();
        services.AddSingleton<ILocationAdapter, MockLocationAdapter>();
        services.AddSingleton<IHealthcareServiceAdapter, MockHealthcareServiceAdapter>();
        services.AddSingleton<IEndpointAdapter, MockEndpointAdapter>();
        services.AddSingleton<IConditionAdapter, MockConditionAdapter>();
        services.AddSingleton<IObservationAdapter, MockObservationAdapter>();
        services.AddSingleton<IAllergyIntoleranceAdapter, MockAllergyIntoleranceAdapter>();
        services.AddSingleton<IMedicationAdapter, MockMedicationAdapter>();
        services.AddSingleton<IMedicationRequestAdapter, MockMedicationRequestAdapter>();
        services.AddSingleton<IMedicationStatementAdapter, MockMedicationStatementAdapter>();
        services.AddSingleton<IMedicationAdministrationAdapter, MockMedicationAdministrationAdapter>();
        services.AddSingleton<IProcedureAdapter, MockProcedureAdapter>();
        services.AddSingleton<IDiagnosticReportAdapter, MockDiagnosticReportAdapter>();
        services.AddSingleton<IProvenanceAdapter, MockProvenanceAdapter>();
        services.AddSingleton<IServiceRequestAdapter, MockServiceRequestAdapter>();
        services.AddSingleton<ISpecimenAdapter, MockSpecimenAdapter>();
        services.AddSingleton<ICarePlanAdapter, MockCarePlanAdapter>();
        services.AddSingleton<IGoalAdapter, MockGoalAdapter>();
        services.AddSingleton<ICareTeamAdapter, MockCareTeamAdapter>();
        services.AddSingleton<IDocumentReferenceAdapter, MockDocumentReferenceAdapter>();
        services.AddSingleton<ICompositionAdapter, MockCompositionAdapter>();
        services.AddSingleton<ICoverageAdapter, MockCoverageAdapter>();
        services.AddSingleton<IClaimAdapter, MockClaimAdapter>();
        services.AddSingleton<IExplanationOfBenefitAdapter, MockExplanationOfBenefitAdapter>();

        return services;
    }
}
