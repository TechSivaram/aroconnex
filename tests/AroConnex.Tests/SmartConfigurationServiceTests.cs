using System.Net;
using System.Text;
using AroConnex.Api.Smart;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AroConnex.Tests;

public sealed class SmartConfigurationServiceTests
{
    [Fact]
    public async Task BuildsSmartDocumentUsingProviderMetadataAndAroConnexCapabilities()
    {
        const string issuer = "http://localhost:3000";
        var handler = CreateProviderHandler();
        var settings = CreateSmartOptions();
        var service = CreateService(handler, settings);

        var result = await service.GetConfigurationAsync(CancellationToken.None);

        Assert.Equal(issuer, result["issuer"]);
        Assert.Equal(new[] { issuer }, Assert.IsType<string[]>(result["authorization_servers"]));
        Assert.Equal("http://localhost:3000/auth", result["authorization_endpoint"]);
        Assert.Equal("http://localhost:3000/token", result["token_endpoint"]);
        Assert.Equal("http://localhost:3000/jwks", result["jwks_uri"]);
        Assert.Equal("http://localhost:3000/reg", result["registration_endpoint"]);
        Assert.Equal("http://localhost:3000/token/introspection", result["introspection_endpoint"]);
        Assert.Equal("http://localhost:3000/token/revocation", result["revocation_endpoint"]);
        Assert.Equal(new[] { "launch-standalone", "sso-openid-connect" },
            Assert.IsType<string[]>(result["capabilities"]));
        Assert.Equal(new[] { "openid", "fhirUser", "patient/*.rs" },
            Assert.IsType<string[]>(result["scopes_supported"]));
        Assert.Equal(new[] { "authorization_code" },
            Assert.IsType<string[]>(result["grant_types_supported"]));
        Assert.Equal(new[] { "code" },
            Assert.IsType<string[]>(result["response_types_supported"]));
        Assert.Equal(new[] { "S256" },
            Assert.IsType<string[]>(result["code_challenge_methods_supported"]));
        Assert.Equal(new[] { "client_secret_basic", "client_secret_post", "private_key_jwt" },
            Assert.IsType<string[]>(result["token_endpoint_auth_methods_supported"]));
        Assert.False(result.ContainsKey("userinfo_endpoint"));
        Assert.False(result.ContainsKey("claims_supported"));
        Assert.False(result.ContainsKey("end_session_endpoint"));
    }

    [Fact]
    public async Task DoesNotPublishOidcIssuerOrJwksWithoutSsoCapability()
    {
        var settings = CreateSmartOptions();
        settings.Capabilities = ["launch-standalone"];
        var service = CreateService(CreateProviderHandler(), settings);

        var result = await service.GetConfigurationAsync(CancellationToken.None);

        Assert.False(result.ContainsKey("issuer"));
        Assert.False(result.ContainsKey("jwks_uri"));
        Assert.Equal(new[] { "http://localhost:3000" },
            Assert.IsType<string[]>(result["authorization_servers"]));
        Assert.True(result.ContainsKey("authorization_endpoint"));
    }

    [Fact]
    public async Task RejectsClientCredentialsUntilBackendServicesFlowIsImplemented()
    {
        var settings = CreateSmartOptions();
        settings.Capabilities = [];
        settings.GrantTypesSupported = ["client_credentials"];
        settings.ResponseTypesSupported = [];
        var service = CreateService(CreateProviderHandler(), settings);

        await Assert.ThrowsAsync<SmartConfigurationUnavailableException>(
            () => service.GetConfigurationAsync(CancellationToken.None));
    }

    [Fact]
    public async Task FiltersUnsupportedProviderGrantAndResponseTypesAndDeduplicatesValues()
    {
        var settings = CreateSmartOptions();
        settings.GrantTypesSupported = ["authorization_code", "implicit", "authorization_code"];
        settings.ResponseTypesSupported = ["code", "id_token", "code"];
        var service = CreateService(CreateProviderHandler(), settings);

        var result = await service.GetConfigurationAsync(CancellationToken.None);

        Assert.Equal(new[] { "authorization_code" }, Assert.IsType<string[]>(result["grant_types_supported"]));
        Assert.Equal(new[] { "code" }, Assert.IsType<string[]>(result["response_types_supported"]));
    }

    [Fact]
    public async Task FiltersProviderTokenAuthenticationMethodsToSmartSupportedMethods()
    {
        var settings = CreateSmartOptions();
        settings.TokenEndpointAuthMethodsSupported = ["client_secret_basic"];
        var service = CreateService(CreateProviderHandler(), settings);

        var result = await service.GetConfigurationAsync(CancellationToken.None);

        Assert.Equal(new[] { "client_secret_basic" },
            Assert.IsType<string[]>(result["token_endpoint_auth_methods_supported"]));
    }

    [Fact]
    public async Task RejectsProviderWithoutPkceS256()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                {"issuer":"http://localhost:3000","token_endpoint":"http://localhost:3000/token","authorization_endpoint":"http://localhost:3000/auth","jwks_uri":"http://localhost:3000/jwks","code_challenge_methods_supported":["plain"]}
                """, Encoding.UTF8, "application/json")
        });
        var service = CreateService(handler, CreateSmartOptions());

        await Assert.ThrowsAsync<SmartConfigurationUnavailableException>(
            () => service.GetConfigurationAsync(CancellationToken.None));
    }

    [Fact]
    public async Task RejectsDiscoveryDocumentWhoseIssuerDoesNotExactlyMatchConfiguration()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                {"issuer":"http://localhost:3000/","authorization_endpoint":"http://localhost:3000/auth","token_endpoint":"http://localhost:3000/token","jwks_uri":"http://localhost:3000/jwks","grant_types_supported":["authorization_code"],"response_types_supported":["code"],"code_challenge_methods_supported":["S256"]}
                """, Encoding.UTF8, "application/json")
        });
        var service = CreateService(handler, CreateSmartOptions());

        await Assert.ThrowsAsync<SmartConfigurationUnavailableException>(
            () => service.GetConfigurationAsync(CancellationToken.None));
    }

    [Fact]
    public async Task RejectsNonHttpsNonLoopbackIssuer()
    {
        var handler = CreateProviderHandler();
        var settings = CreateSmartOptions();
        settings.Issuer = "http://identity.example.com";
        var service = CreateService(handler, settings);

        await Assert.ThrowsAsync<SmartConfigurationUnavailableException>(
            () => service.GetConfigurationAsync(CancellationToken.None));
        Assert.Equal(0, handler.RequestCount);
    }

    private static SmartConfigurationOptions CreateSmartOptions() => new()
    {
        Issuer = "http://localhost:3000",
        Capabilities = ["launch-standalone", "sso-openid-connect", "launch-standalone"],
        ScopesSupported = ["openid", "fhirUser", "patient/*.rs", "openid"],
        GrantTypesSupported = ["authorization_code", "client_credentials", "authorization_code"],
        ResponseTypesSupported = ["code", "code"],
        CodeChallengeMethodsSupported = ["S256", "S256"]
    };

    private static StubHttpMessageHandler CreateProviderHandler() => new(_ => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent("""
            {
              "issuer":"http://localhost:3000",
              "authorization_endpoint":"http://localhost:3000/auth",
              "token_endpoint":"http://localhost:3000/token",
              "jwks_uri":"http://localhost:3000/jwks",
              "registration_endpoint":"http://localhost:3000/reg",
              "introspection_endpoint":"http://localhost:3000/token/introspection",
              "revocation_endpoint":"http://localhost:3000/token/revocation",
              "token_endpoint_auth_methods_supported":["none","client_secret_basic","client_secret_jwt","client_secret_post","private_key_jwt","client_secret_basic"],
              "grant_types_supported":["implicit","authorization_code","refresh_token","client_credentials"],
              "response_types_supported":["code id_token","code","id_token","none"],
              "code_challenge_methods_supported":["S256"]
            }
            """, Encoding.UTF8, "application/json")
    });

    private static SmartConfigurationService CreateService(
        StubHttpMessageHandler handler,
        SmartConfigurationOptions settings) => new(
            new StubHttpClientFactory(handler),
            new MemoryCache(new MemoryCacheOptions()),
            new StaticOptionsMonitor<SmartConfigurationOptions>(settings),
            NullLogger<SmartConfigurationService>.Instance);

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
        : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            return Task.FromResult(responseFactory(request));
        }
    }

    private sealed class StaticOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
