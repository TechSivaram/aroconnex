using Microsoft.Extensions.DependencyInjection;

namespace AroConnex.Adapter.Rest.Configuration;

public static class DependencyInjection
{
    public static IServiceCollection AddRestAdapters(
        this IServiceCollection services)
    {
        // Register REST adapter implementations here.

        return services;
    }
}
