using System.Net;
using System.Text;
using System.Text.Json;
using AroConnex.Api.Controllers;
using AroConnex.Api.Smart;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AroConnex.Tests;

public sealed class SmartConfigurationControllerTests
{
    [Fact]
    public async Task Get_ReturnsConfiguredSmartDiscoveryDocument()
    {
        const string issuer = "https://identity.example.com";
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                {
                  "issuer": "https://identity.example.com",
                  "authorization_endpoint": "https://identity.example.com/connect/authorize",
                  "token_endpoint": "https://identity.example.com/connect/token",
                  "jwks_uri": "https://identity.example.com/.well-known/jwks",
                  "grant_types_supported": ["authorization_code"],
                  "response_types_supported": ["code"],
                  "code_challenge_methods_supported": ["S256"]
                }
                """, Encoding.UTF8, "application/json")
        });

        var settings = new SmartConfigurationOptions
        {
            Issuer = issuer,
            Capabilities = ["launch-standalone", "sso-openid-connect"],
            ScopesSupported = ["openid", "fhirUser"],
            GrantTypesSupported = ["authorization_code"],
            ResponseTypesSupported = ["code"],
            CodeChallengeMethodsSupported = ["S256"]
        };

        var controller = CreateController(handler, settings);
        var result = Assert.IsType<OkObjectResult>(
            await controller.Get(CancellationToken.None));
        var payload = JsonSerializer.SerializeToElement(result.Value);

        Assert.Equal(issuer, payload.GetProperty("issuer").GetString());
        Assert.Equal("https://identity.example.com/connect/authorize",
            payload.GetProperty("authorization_endpoint").GetString());
        Assert.Equal("https://identity.example.com/connect/token",
            payload.GetProperty("token_endpoint").GetString());
        Assert.Equal("https://identity.example.com/.well-known/jwks",
            payload.GetProperty("jwks_uri").GetString());
        Assert.Equal("S256",
            payload.GetProperty("code_challenge_methods_supported")[0].GetString());
        Assert.Equal("launch-standalone",
            payload.GetProperty("capabilities")[0].GetString());
        Assert.False(payload.TryGetProperty("registration_endpoint", out _));
    }

    [Fact]
    public async Task Get_Returns503_WhenRequiredProviderMetadataIsMissing()
    {
        var handler = new StubHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            });

        var controller = CreateController(handler, new SmartConfigurationOptions
        {
            Issuer = "https://identity.example.com"
        });

        var result = Assert.IsType<ObjectResult>(
            await controller.Get(CancellationToken.None));

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
    }

    [Fact]
    public void Controller_AllowsAnonymousDiscovery()
    {
        var attribute = typeof(SmartConfigurationController)
            .GetCustomAttributes(
                typeof(Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute),
                inherit: true)
            .SingleOrDefault();

        Assert.NotNull(attribute);
    }

    private static SmartConfigurationController CreateController(
        StubHttpMessageHandler handler,
        SmartConfigurationOptions settings)
    {
        var service = new SmartConfigurationService(
            new StubHttpClientFactory(handler),
            new MemoryCache(new MemoryCacheOptions()),
            new StaticOptionsMonitor<SmartConfigurationOptions>(settings),
            NullLogger<SmartConfigurationService>.Instance);

        return new SmartConfigurationController(service);
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler)
        : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(handler, disposeHandler: false);
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(responseFactory(request));
    }

    private sealed class StaticOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
