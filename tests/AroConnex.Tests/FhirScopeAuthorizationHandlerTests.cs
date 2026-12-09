using System.Security.Claims;
using AroConnex.Api.Authorization;
using Microsoft.AspNetCore.Authorization;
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
            new Claim("patient", "Patient/123"));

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
            new Claim("patient", "123"));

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
            new Claim("patient", "123"));

        var result = await AuthorizeAsync(principal, "Condition", "read");

        Assert.False(result);
    }

    private static async Task<bool> AuthorizeAsync(
        ClaimsPrincipal principal,
        string resource,
        string interaction)
    {
        var requirement = new FhirScopeRequirement(resource, interaction);
        var context = new AuthorizationHandlerContext([requirement], principal, null);
        var handler = new FhirScopeAuthorizationHandler(
            Options.Create(new SmartAuthorizationOptions()));

        await ((IAuthorizationHandler)handler).HandleAsync(context);
        return context.HasSucceeded;
    }

    private static ClaimsPrincipal CreatePrincipal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, authenticationType: "Bearer"));
}
