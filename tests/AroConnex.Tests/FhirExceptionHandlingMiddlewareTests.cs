using Xunit;
using System.Text;
using AroConnex.Api.Fhir;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace AroConnex.Tests;

public sealed class FhirExceptionHandlingMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WhenUnhandledExceptionOccurs_ReturnsSafeFhirOperationOutcome()
    {
        var context = new DefaultHttpContext();
        context.TraceIdentifier = "c4-test-trace";
        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        var middleware = new FhirExceptionHandlingMiddleware(
            _ => throw new InvalidOperationException("sensitive internal detail"),
            NullLogger<FhirExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.StartsWith(
            "application/fhir+json",
            context.Response.ContentType,
            StringComparison.OrdinalIgnoreCase);

        responseBody.Position = 0;
        using var reader = new StreamReader(responseBody, Encoding.UTF8);
        var body = await reader.ReadToEndAsync();

        Assert.Contains("\"resourceType\":\"OperationOutcome\"", body);
        Assert.Contains("c4-test-trace", body);
        Assert.DoesNotContain("sensitive internal detail", body);
    }

    [Fact]
    public async Task InvokeAsync_WhenClientCancelsRequest_DoesNotReturnServerError()
    {
        var context = new DefaultHttpContext();
        context.RequestAborted = new CancellationToken(canceled: true);
        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        var middleware = new FhirExceptionHandlingMiddleware(
            _ => throw new OperationCanceledException(),
            NullLogger<FhirExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.NotEqual(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal(0, responseBody.Length);
    }
}
