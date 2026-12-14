using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace AroConnex.Api.Authorization;

/// <summary>
/// Evaluates SMART v2 resource scopes. Scope values are space-delimited and
/// use the compact interaction suffixes c/r/u/d/s (for example patient/*.rs).
/// </summary>
public sealed class FhirScopeAuthorizationHandler(
    IOptions<SmartAuthorizationOptions> options)
    : AuthorizationHandler<FhirScopeRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        FhirScopeRequirement requirement)
    {
        var grantedScopes = GetGrantedScopes(context.User).ToArray();

        foreach (var scope in grantedScopes)
        {
            if (!TryParseScope(scope, out var scopeContext, out var resource, out var permissions))
                continue;

            if (!resource.Equals("*", StringComparison.Ordinal) &&
                !resource.Equals(requirement.ResourceType, StringComparison.OrdinalIgnoreCase))
                continue;

            if (!permissions.Contains(InteractionPermission(requirement.Interaction)))
                continue;

            if (!HasRequiredContext(context.User, scopeContext, requirement, context.Resource))
                continue;

            context.Succeed(requirement);
            break;
        }

        return Task.CompletedTask;
    }

    private bool HasRequiredContext(
        ClaimsPrincipal user,
        string scopeContext,
        FhirScopeRequirement requirement,
        object? authorizationResource)
    {
        if (scopeContext == "patient")
        {
            var launch = user.FindFirst(options.Value.PatientContextClaimType)?.Value;
            if (string.IsNullOrWhiteSpace(launch))
                return false;

            // For a direct Patient read, the launch context must identify the
            // exact Patient being requested. Do not let a patient-scoped token
            // read a different Patient merely because a launch claim exists.
            if (requirement.ResourceType.Equals("Patient", StringComparison.OrdinalIgnoreCase) &&
                requirement.Interaction.Equals("read", StringComparison.OrdinalIgnoreCase))
            {
                if (authorizationResource is not HttpContext httpContext ||
                    !httpContext.Request.RouteValues.TryGetValue("id", out var routeId) ||
                    routeId is null)
                    return false;

                return string.Equals(
                    Convert.ToString(routeId),
                    launch,
                    StringComparison.Ordinal);
            }

            return true;
        }

        return scopeContext switch
        {
            "user" => user.HasClaim(claim => claim.Type == "sub" && !string.IsNullOrWhiteSpace(claim.Value)),
            "system" => user.Claims.Any(claim =>
                (claim.Type == "client_id" || claim.Type == "azp") &&
                !string.IsNullOrWhiteSpace(claim.Value)),
            _ => false
        };
    }

    private static IEnumerable<string> GetGrantedScopes(ClaimsPrincipal principal)
    {
        foreach (var claim in principal.Claims.Where(c =>
                     c.Type.Equals("scope", StringComparison.OrdinalIgnoreCase) ||
                     c.Type.Equals("scp", StringComparison.OrdinalIgnoreCase)))
        {
            var value = claim.Value?.Trim();
            if (string.IsNullOrWhiteSpace(value))
                continue;

            // Most OAuth providers emit a space-delimited string. Also accept
            // JSON arrays for providers that serialize scp as an array claim.
            if (value.StartsWith("[", StringComparison.Ordinal))
            {
                string[]? arrayScopes = null;
                try
                {
                    using var document = JsonDocument.Parse(value);
                    if (document.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        arrayScopes = document.RootElement.EnumerateArray()
                            .Where(item => item.ValueKind == JsonValueKind.String)
                            .Select(item => item.GetString())
                            .Where(item => !string.IsNullOrWhiteSpace(item))
                            .Cast<string>()
                            .ToArray();
                    }
                }
                catch (JsonException)
                {
                    // Treat malformed JSON as a regular scope string below.
                }

                if (arrayScopes is not null)
                {
                    foreach (var item in arrayScopes)
                        yield return item;
                    continue;
                }
            }

            foreach (var scope in value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                yield return scope;
        }
    }

    private static bool TryParseScope(
        string scope,
        out string context,
        out string resource,
        out string permissions)
    {
        context = resource = permissions = string.Empty;

        var slash = scope.IndexOf('/');
        var dot = scope.LastIndexOf('.');
        if (slash <= 0 || dot <= slash + 1 || dot == scope.Length - 1)
            return false;

        context = scope[..slash];
        if (context is not ("patient" or "user" or "system"))
            return false;

        resource = scope[(slash + 1)..dot];
        permissions = scope[(dot + 1)..];

        if (resource.Length == 0 || permissions.Length == 0)
            return false;

        // Reject unknown permission characters rather than accidentally
        // interpreting malformed scopes as grants.
        return permissions.All(character => character is 'c' or 'r' or 'u' or 'd' or 's');
    }

    private static char InteractionPermission(string interaction) => interaction switch
    {
        "read" => 'r',
        "search" => 's',
        "create" => 'c',
        "update" => 'u',
        "delete" => 'd',
        _ => '\0'
    };
}
