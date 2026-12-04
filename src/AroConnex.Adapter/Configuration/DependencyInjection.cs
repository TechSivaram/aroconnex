using AroConnex.Adapter.Mock.Configuration;
using AroConnex.Adapter.Rest.Configuration;
using AroConnex.Adapter.Providers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AroConnex.Adapter.Configuration;

public static class DependencyInjection
{
    public static IServiceCollection AddAroConnexAdapters(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var options = configuration
            .GetSection(AdapterOptions.SectionName)
            .Get<AdapterOptions>() ?? new AdapterOptions();

        switch (options.AdapterProvider.Trim().ToLowerInvariant())
        {
            case "mock":
                services.AddMockAdapters();
                break;

            case "rest":
                services.AddRestAdapters();
                break;

            default:
                throw new InvalidOperationException(
                    $"Unsupported adapter provider: {options.AdapterProvider}");
        }

        return services;
    }
}
