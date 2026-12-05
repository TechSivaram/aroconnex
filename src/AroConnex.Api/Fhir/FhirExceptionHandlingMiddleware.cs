using Hl7.Fhir.Model;
using Task = System.Threading.Tasks.Task;

namespace AroConnex.Api.Fhir;

/// <summary>
/// Converts unexpected API exceptions into FHIR OperationOutcome responses.
/// Detailed exception information is logged server-side only.
/// </summary>
public sealed class FhirExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<FhirExceptionHandlingMiddleware> _logger;

    public FhirExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<FhirExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogDebug(
                "FHIR request was cancelled by the client. TraceId: {TraceId}",
                context.TraceIdentifier);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unhandled exception while processing FHIR request. TraceId: {TraceId}",
                context.TraceIdentifier);

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();

            var outcome = FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.Exception,
                $"An unexpected server error occurred. Reference: {context.TraceIdentifier}",
                StatusCodes.Status500InternalServerError);

            context.Response.StatusCode = outcome.StatusCode ?? StatusCodes.Status500InternalServerError;
            context.Response.ContentType = outcome.ContentType ?? "application/fhir+json; charset=utf-8";

            if (!string.IsNullOrEmpty(outcome.Content))
            {
                await context.Response.WriteAsync(
                    outcome.Content,
                    context.RequestAborted);
            }
        }
    }
}
