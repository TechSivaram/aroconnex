using System.Security.Claims;
using AroConnex.Api.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Xunit;

namespace AroConnex.Tests;

public sealed class FhirScopeAuthorizationHandlerTests
{
    [Fact]
    public async Task PatientWildcardReadScope_AllowsPatientSearchWhenPatientContextExists()
    {
        var principal = CreatePrincipal(
            new Claim("scope", "openid patient/*.rs launch/patient"),
            new Claim("launch", "123"));

        var result = await AuthorizeAsync(principal, "Observation", "search");

        Assert.True(result);
    }

    [Fact]
    public async Task PatientScopeWithoutPatientContext_IsDenied()
    {
        var principal = CreatePrincipal(
            new Claim("scope", "openid patient/*.rs launch/patient"));

        var result = await AuthorizeAsync(principal, "Patient", "search");

        Assert.False(result);
    }

    [Fact]
    public async Task PatientReadScope_DoesNotAllowCreate()
    {
        var principal = CreatePrincipal(
            new Claim("scope", "patient/*.rs"),
            new Claim("launch", "123"));

        var result = await AuthorizeAsync(principal, "Patient", "create");

        Assert.False(result);
    }

    [Fact]
    public async Task ResourceSpecificUserScope_AllowsReadForAuthenticatedUser()
    {
        var principal = CreatePrincipal(
            new Claim("scope", "user/Observation.rs"),
            new Claim("sub", "user-123"));

        var result = await AuthorizeAsync(principal, "Observation", "read");

        Assert.True(result);
    }

    [Fact]
    public async Task ScopeForDifferentResource_IsDenied()
    {
        var principal = CreatePrincipal(
            new Claim("scope", "patient/Observation.rs"),
            new Claim("launch", "123"));

        var result = await AuthorizeAsync(principal, "Condition", "read");

        Assert.False(result);
    }

    [Fact]
    public async Task PatientReadScope_AllowsOnlyPatientMatchingLaunchClaim()
    {
        var principal = CreatePrincipal(
            new Claim("scope", "patient/*.rs"),
            new Claim("launch", "patient-test-001"));

        var matchingResult = await AuthorizeAsync(
            principal, "Patient", "read", "patient-test-001");
        var differentResult = await AuthorizeAsync(
            principal, "Patient", "read", "patient-test-002");

        Assert.True(matchingResult);
        Assert.False(differentResult);
    }

    [Fact]
    public async Task PatientReadScope_WithoutLaunchClaim_IsDenied()
    {
        var principal = CreatePrincipal(new Claim("scope", "patient/*.rs"));

        var result = await AuthorizeAsync(
            principal, "Patient", "read", "patient-test-001");

        Assert.False(result);
    }

    private static async Task<bool> AuthorizeAsync(
        ClaimsPrincipal principal,
        string resource,
        string interaction,
        string? routeId = null)
    {
        var requirement = new FhirScopeRequirement(resource, interaction);
        object? authorizationResource = null;
        if (routeId is not null)
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Request.RouteValues["id"] = routeId;
            authorizationResource = httpContext;
        }

        var context = new AuthorizationHandlerContext(
            [requirement], principal, authorizationResource);
        var handler = new FhirScopeAuthorizationHandler(
            Options.Create(new SmartAuthorizationOptions()));

        await ((IAuthorizationHandler)handler).HandleAsync(context);
        return context.HasSucceeded;
    }

    private static ClaimsPrincipal CreatePrincipal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, authenticationType: "Bearer"));
}
