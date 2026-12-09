using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Api.Authorization;

/// <summary>Returns FHIR OperationOutcome bodies for authorization failures.</summary>
public sealed class FhirAuthorizationMiddlewareResultHandler
    : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden)
        {
            var diagnostic = "The authenticated access token does not grant the required SMART on FHIR scope or authorization context.";
            await WriteOutcomeAsync(context, StatusCodes.Status403Forbidden,
                OperationOutcome.IssueType.Forbidden, diagnostic);
            return;
        }

        if (authorizeResult.Challenged)
        {
            await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
            if (!context.Response.HasStarted && context.Response.StatusCode == StatusCodes.Status401Unauthorized)
            {
                await WriteOutcomeAsync(context, StatusCodes.Status401Unauthorized,
                    OperationOutcome.IssueType.Login, "A valid Bearer access token is required.");
            }
            return;
        }

        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }

    private static async Task WriteOutcomeAsync(
        HttpContext context,
        int statusCode,
        OperationOutcome.IssueType issueType,
        string diagnostics)
    {
        var outcome = new OperationOutcome();
        outcome.Issue.Add(new OperationOutcome.IssueComponent
        {
            Severity = OperationOutcome.IssueSeverity.Error,
            Code = issueType,
            Diagnostics = diagnostics
        });

        var json = new FhirJsonSerializer().SerializeToString(outcome);
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/fhir+json; charset=utf-8";
        context.Response.Headers["Cache-Control"] = "no-store";
        await context.Response.WriteAsync(json, context.RequestAborted);
    }
}
