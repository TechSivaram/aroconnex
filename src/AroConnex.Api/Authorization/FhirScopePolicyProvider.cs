using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace AroConnex.Api.Authorization;

public sealed class FhirScopePolicyProvider(IOptions<AuthorizationOptions> options)
    : IAuthorizationPolicyProvider
{
    private const string PolicyPrefix = "FhirScope:";
    private readonly DefaultAuthorizationPolicyProvider _fallback = new(options);

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => _fallback.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _fallback.GetFallbackPolicyAsync();

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(PolicyPrefix, StringComparison.Ordinal))
            return _fallback.GetPolicyAsync(policyName);

        var parts = policyName[PolicyPrefix.Length..].Split(':');
        if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) ||
            parts[1] is not ("read" or "search" or "create" or "update" or "delete"))
            return Task.FromResult<AuthorizationPolicy?>(null);

        var policy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new FhirScopeRequirement(parts[0], parts[1]))
            .Build();

        return Task.FromResult<AuthorizationPolicy?>(policy);
    }
}
