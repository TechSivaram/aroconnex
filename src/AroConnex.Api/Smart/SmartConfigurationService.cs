using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace AroConnex.Api.Smart;

public sealed class SmartConfigurationService(
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    IOptionsMonitor<SmartConfigurationOptions> options,
    ILogger<SmartConfigurationService> logger)
{
    private const string CacheKeyPrefix = "aroconnex:oidc-metadata:";
    // AroConnex currently implements the SMART authorization-code flow only.
    // Add client_credentials later when SMART Backend Services authorization is implemented.
    private static readonly HashSet<string> SmartGrantTypes =
        ["authorization_code"];
    private static readonly HashSet<string> SmartTokenAuthMethods =
        ["client_secret_basic", "client_secret_post", "private_key_jwt"];

    public async Task<IReadOnlyDictionary<string, object>> GetConfigurationAsync(
        CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        var configuredIssuer = settings.Issuer?.Trim();
        var discoveryIssuer = configuredIssuer?.TrimEnd('/');

        if (!Uri.TryCreate(discoveryIssuer, UriKind.Absolute, out var issuerUri) ||
            (issuerUri.Scheme != Uri.UriSchemeHttps && !issuerUri.IsLoopbackHttp()))
        {
            throw new SmartConfigurationUnavailableException(
                "A valid HTTPS OIDC issuer must be configured (HTTP is permitted for loopback development only).");
        }

        var cacheKey = CacheKeyPrefix + configuredIssuer;
        var metadata = await cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(
                Math.Clamp(settings.MetadataCacheSeconds, 60, 86400));

            var discoveryUri = new Uri(discoveryIssuer + "/.well-known/openid-configuration");
            var client = httpClientFactory.CreateClient("OidcDiscovery");

            OidcProviderMetadata? document;
            try
            {
                document = await client.GetFromJsonAsync<OidcProviderMetadata>(discoveryUri, cancellationToken);
            }
            catch (Exception ex) when ((ex is HttpRequestException or System.Text.Json.JsonException) ||
                                       (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                logger.LogWarning(ex, "Unable to retrieve OIDC discovery metadata from {DiscoveryUri}", discoveryUri);
                throw new SmartConfigurationUnavailableException("The configured OIDC provider discovery document is unavailable.");
            }

            if (document is null || !string.Equals(document.Issuer, configuredIssuer, StringComparison.Ordinal))
            {
                throw new SmartConfigurationUnavailableException(
                    "The OIDC discovery document issuer does not match the configured issuer.");
            }

            RequireAbsoluteEndpoint(document.TokenEndpoint, "token_endpoint");
            ValidateOptionalEndpoint(document.AuthorizationEndpoint, "authorization_endpoint");
            ValidateOptionalEndpoint(document.JwksUri, "jwks_uri");
            ValidateOptionalEndpoint(document.RegistrationEndpoint, "registration_endpoint");
            ValidateOptionalEndpoint(document.IntrospectionEndpoint, "introspection_endpoint");
            ValidateOptionalEndpoint(document.RevocationEndpoint, "revocation_endpoint");
            return document;
        });

        if (metadata is null)
            throw new SmartConfigurationUnavailableException("The OIDC discovery document is empty.");

        var capabilities = NormalizeValues(settings.Capabilities);
        var capabilitySet = capabilities.ToHashSet(StringComparer.Ordinal);
        var requiresAuthorizationEndpoint = capabilitySet.Contains("launch-ehr") ||
                                            capabilitySet.Contains("launch-standalone");
        var requiresOpenIdConnect = capabilitySet.Contains("sso-openid-connect");

        var grantTypes = Intersect(
            settings.GrantTypesSupported, metadata.GrantTypesSupported, SmartGrantTypes);
        if (grantTypes.Length == 0)
            throw new SmartConfigurationUnavailableException(
                "No OAuth grant type is both configured in AroConnex and supported by the OIDC provider.");

        if (requiresAuthorizationEndpoint && !grantTypes.Contains("authorization_code", StringComparer.Ordinal))
            throw new SmartConfigurationUnavailableException(
                "SMART EHR or standalone launch requires the authorization_code grant type.");

        var publishAuthorizationEndpoint = requiresAuthorizationEndpoint ||
            grantTypes.Contains("authorization_code", StringComparer.Ordinal);
        if (publishAuthorizationEndpoint && string.IsNullOrWhiteSpace(metadata.AuthorizationEndpoint))
            throw new SmartConfigurationUnavailableException(
                "The OIDC provider does not publish the authorization_endpoint required by the configured authorization-code flow.");

        if (requiresOpenIdConnect && string.IsNullOrWhiteSpace(metadata.JwksUri))
            throw new SmartConfigurationUnavailableException(
                "The OIDC provider does not publish jwks_uri required by the sso-openid-connect capability.");

        // AroConnex currently implements the authorization-code response only.
        // Do not advertise id_token or hybrid response types merely because the provider supports them.
        var responseTypes = Intersect(
            settings.ResponseTypesSupported, metadata.ResponseTypesSupported,
            new HashSet<string>(StringComparer.Ordinal) { "code" });
        if (grantTypes.Contains("authorization_code", StringComparer.Ordinal) &&
            !responseTypes.Contains("code", StringComparer.Ordinal))
        {
            throw new SmartConfigurationUnavailableException(
                "The authorization_code grant requires the code response type to be supported by both AroConnex and the OIDC provider.");
        }

        var result = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            // SMART authorization_servers contains authorization-server issuer identifiers.
            // SMART clients use each issuer to perform OAuth/OIDC metadata discovery.
            ["authorization_servers"] = new[] { metadata.Issuer! },
            ["token_endpoint"] = metadata.TokenEndpoint!,
            ["capabilities"] = capabilities,
            ["grant_types_supported"] = grantTypes,
            ["code_challenge_methods_supported"] = GetPkceMethods(
                settings.CodeChallengeMethodsSupported, metadata.CodeChallengeMethodsSupported)
        };

        if (publishAuthorizationEndpoint)
            result["authorization_endpoint"] = metadata.AuthorizationEndpoint!;

        if (requiresOpenIdConnect)
        {
            result["issuer"] = metadata.Issuer!;
            result["jwks_uri"] = metadata.JwksUri!;
        }

        if (responseTypes.Length > 0)
            result["response_types_supported"] = responseTypes;

        var scopes = NormalizeValues(settings.ScopesSupported);
        if (scopes.Length > 0)
            result["scopes_supported"] = scopes;

        AddIfPresent(result, "registration_endpoint", metadata.RegistrationEndpoint);
        AddIfPresent(result, "introspection_endpoint", metadata.IntrospectionEndpoint);
        AddIfPresent(result, "revocation_endpoint", metadata.RevocationEndpoint);
        AddIfPresent(result, "management_endpoint", settings.ManagementEndpoint);

        var providerAuthMethods = NormalizeValues(metadata.TokenEndpointAuthMethodsSupported);
        var configuredAuthMethods = NormalizeValues(settings.TokenEndpointAuthMethodsSupported);
        var allowedAuthMethods = configuredAuthMethods.Length > 0
            ? configuredAuthMethods.ToHashSet(StringComparer.Ordinal)
            : SmartTokenAuthMethods;
        var authMethods = providerAuthMethods
            .Where(method => SmartTokenAuthMethods.Contains(method) && allowedAuthMethods.Contains(method))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (authMethods.Length > 0)
            result["token_endpoint_auth_methods_supported"] = authMethods;

        return result;
    }

    private static string[] GetPkceMethods(
        IEnumerable<string>? configuredMethods,
        IEnumerable<string>? providerMethods)
    {
        var configured = NormalizeValues(configuredMethods).ToHashSet(StringComparer.Ordinal);
        var provider = NormalizeValues(providerMethods).ToHashSet(StringComparer.Ordinal);
        var methods = configured.Intersect(provider, StringComparer.Ordinal)
            .Where(method => method == "S256")
            .ToArray();

        if (!methods.Contains("S256", StringComparer.Ordinal))
            throw new SmartConfigurationUnavailableException(
                "SMART App Launch requires PKCE S256, but it is not supported by both AroConnex configuration and the OIDC provider.");

        return methods;
    }

    private static string[] Intersect(
        IEnumerable<string>? configuredValues,
        IEnumerable<string>? providerValues,
        ISet<string>? allowedValues)
    {
        var provider = NormalizeValues(providerValues).ToHashSet(StringComparer.Ordinal);
        return NormalizeValues(configuredValues)
            .Where(value => provider.Contains(value) && (allowedValues is null || allowedValues.Contains(value)))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    private static string[] NormalizeValues(IEnumerable<string>? values) =>
        (values ?? [])
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

    private static void RequireAbsoluteEndpoint(string? value, string name)
    {
        if (!IsAllowedEndpoint(value))
            throw new SmartConfigurationUnavailableException(
                $"The OIDC discovery document contains an invalid {name}.");
    }

    private static void ValidateOptionalEndpoint(string? value, string name)
    {
        if (!string.IsNullOrWhiteSpace(value) && !IsAllowedEndpoint(value))
            throw new SmartConfigurationUnavailableException(
                $"The OIDC discovery document contains an invalid {name}.");
    }

    private static bool IsAllowedEndpoint(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.IsLoopbackHttp());

    private static void AddIfPresent(IDictionary<string, object> target, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            target[key] = value;
    }
}

internal static class UriExtensions
{
    public static bool IsLoopbackHttp(this Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback;
}

public sealed class SmartConfigurationUnavailableException(string message) : Exception(message)
{
}
