using System.Text;
using System.Text.Json;
using Task = System.Threading.Tasks.Task;
using AroConnex.Api.Validation;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AroConnex.Api.Fhir;

public sealed class FhirResourceValidationFilter : IAsyncActionFilter
{
    private readonly FhirResourceValidator _validator;
    private readonly ILogger<FhirResourceValidationFilter> _logger;

    public FhirResourceValidationFilter(
        FhirResourceValidator validator,
        ILogger<FhirResourceValidationFilter> logger)
    {
        _validator = validator;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var request = context.HttpContext.Request;

        if (!HttpMethods.IsPost(request.Method) &&
            !HttpMethods.IsPut(request.Method))
        {
            await next();
            return;
        }

        if (request.ContentLength == 0 || request.Body == Stream.Null)
        {
            await next();
            return;
        }

        // The controller handles unsupported content types and returns 415.
        // The validation filter only processes supported JSON request bodies.
        if (!FhirHttpResponses.HasSupportedRequestContentType(request))
        {
            await next();
            return;
        }

        context.ActionDescriptor.RouteValues.TryGetValue(
            "controller",
            out var expectedResourceType);

        request.EnableBuffering();

        string json;

        try
        {
            request.Body.Position = 0;

            using var reader = new StreamReader(
                request.Body,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true,
                leaveOpen: true);

            json = await reader.ReadToEndAsync(
                context.HttpContext.RequestAborted);
        }
        finally
        {
            if (request.Body.CanSeek)
            {
                request.Body.Position = 0;
            }
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            await next();
            return;
        }

        Resource resource;

        try
        {
            resource = FhirJsonDeserializer.DEFAULT.DeserializeResource(json);
        }
        catch (DeserializationFailedException ex)
        {
            _logger.LogInformation(
                ex,
                "FHIR resource failed structural deserialization for {ResourceType}.",
                expectedResourceType);

            var outcome = new OperationOutcome();

            outcome.Issue.Add(new OperationOutcome.IssueComponent
            {
                Severity = OperationOutcome.IssueSeverity.Error,
                Code = OperationOutcome.IssueType.Invalid,
                Diagnostics = ex.Message
            });

            context.Result = FhirHttpResponses.Resource(
                outcome,
                StatusCodes.Status400BadRequest,
                request);

            return;
        }
        catch (Exception ex) when (
            ex is FormatException || ex is JsonException)
        {
            _logger.LogWarning(
                ex,
                "Invalid FHIR JSON received for {ResourceType}.",
                expectedResourceType);

            await next();
            return;
        }

        if (!string.Equals(
                resource.GetType().Name,
                expectedResourceType,
                StringComparison.Ordinal))
        {
            await next();
            return;
        }

        var validationOutcome = _validator.Validate(resource);

        var hasValidationErrors = validationOutcome.Issue.Any(issue =>
            issue.Severity is OperationOutcome.IssueSeverity.Error
                or OperationOutcome.IssueSeverity.Fatal);

        if (!hasValidationErrors)
        {
            await next();
            return;
        }

        _logger.LogInformation(
            "FHIR R4 validation rejected {ResourceType} with {IssueCount} issue(s).",
            expectedResourceType,
            validationOutcome.Issue.Count);

        context.Result = FhirHttpResponses.Resource(
            validationOutcome,
            StatusCodes.Status400BadRequest,
            request);
    }
}
