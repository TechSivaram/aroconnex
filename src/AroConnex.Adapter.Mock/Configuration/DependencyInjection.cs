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
        services.AddSingleton<IOrganizationAdapter, MockOrganizationAdapter>();

        return services;
    }
}
