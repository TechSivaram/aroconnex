using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.ActionConstraints;

namespace AroConnex.Api.Authorization;

/// <summary>
/// Applies a SMART scope policy to each FHIR resource action based on its
/// controller resource name, HTTP method, and whether a GET targets an
/// instance or a collection. Controllers/actions marked AllowAnonymous are skipped.
/// </summary>
public sealed class FhirScopeAuthorizationConvention : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        {
            if (controller.Attributes.OfType<AllowAnonymousAttribute>().Any())
                continue;

            var resourceType = controller.ControllerName;

            foreach (var action in controller.Actions)
            {
                if (action.Attributes.OfType<AllowAnonymousAttribute>().Any())
                    continue;

                foreach (var selector in action.Selectors)
                {
                    var methods = selector.ActionConstraints?
                        .OfType<HttpMethodActionConstraint>()
                        .SelectMany(constraint => constraint.HttpMethods)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToArray() ?? Array.Empty<string>();

                    foreach (var method in methods)
                    {
                        var interaction = GetInteraction(method, selector);
                        if (interaction is null)
                            continue;

                        var policyName = $"FhirScope:{resourceType}:{interaction}";
                        var alreadyApplied = selector.EndpointMetadata
                            .OfType<AuthorizeAttribute>()
                            .Any(attribute => string.Equals(
                                attribute.Policy,
                                policyName,
                                StringComparison.Ordinal));

                        if (!alreadyApplied)
                        {
                            // Endpoint metadata belongs to SelectorModel, not ActionModel.
                            selector.EndpointMetadata.Add(
                                new AuthorizeAttribute { Policy = policyName });
                        }
                    }
                }
            }
        }
    }

    private static string? GetInteraction(string method, SelectorModel selector)
    {
        return method.ToUpperInvariant() switch
        {
            "GET" => IsInstanceRead(selector) ? "read" : "search",
            "POST" => "create",
            "PUT" or "PATCH" => "update",
            "DELETE" => "delete",
            _ => null
        };
    }

    private static bool IsInstanceRead(SelectorModel selector)
    {
        var template = selector.AttributeRouteModel?.Template;
        if (string.IsNullOrWhiteSpace(template))
            return false;

        // FHIR instance routes contain a route parameter, e.g. Patient/{id}.
        return template.Contains('{', StringComparison.Ordinal);
    }
}
