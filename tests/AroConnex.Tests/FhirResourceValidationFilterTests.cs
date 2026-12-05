
using System.Text;
using AroConnex.Api.Fhir;
using AroConnex.Api.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AroConnex.Tests;

public sealed class FhirResourceValidationFilterTests
{
    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    public async Task ValidPatient_ContinuesToController(string method)
    {
        var (_, filterContext) = CreateContext(
            method,
            "Patient",
            "application/fhir+json",
            "{\"resourceType\":\"Patient\",\"active\":true}");

        var nextCalled = false;

        await CreateFilter().OnActionExecutionAsync(filterContext, () =>
        {
            nextCalled = true;
            return Task.FromResult(CreateExecutedContext(filterContext));
        });

        Assert.True(
            nextCalled,
            (filterContext.Result as ContentResult)?.Content
                ?? "The validation filter stopped execution without returning a ContentResult.");

        Assert.Null(filterContext.Result);
    }

    [Fact]
    public async Task InvalidObservation_ReturnsBadRequestOperationOutcome()
    {
        var (_, filterContext) = CreateContext(
            "POST",
            "Observation",
            "application/fhir+json",
            "{\"resourceType\":\"Observation\"}");

        var nextCalled = false;

        await CreateFilter().OnActionExecutionAsync(filterContext, () =>
        {
            nextCalled = true;
            return Task.FromResult(CreateExecutedContext(filterContext));
        });

        Assert.False(nextCalled);

        var result = Assert.IsType<ContentResult>(filterContext.Result);

        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
        Assert.StartsWith("application/fhir+json", result.ContentType);
        Assert.Contains("OperationOutcome", result.Content);
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/xml")]
    [InlineData(null)]
    public async Task UnsupportedContentType_SkipsValidationAndContinues(
        string? contentType)
    {
        var (_, filterContext) = CreateContext(
            "POST",
            "Patient",
            contentType,
            "not-json");

        var nextCalled = false;

        await CreateFilter().OnActionExecutionAsync(filterContext, () =>
        {
            nextCalled = true;
            return Task.FromResult(CreateExecutedContext(filterContext));
        });

        Assert.True(nextCalled);
        Assert.Null(filterContext.Result);
    }

    [Fact]
    public async Task MalformedJson_DoesNotCauseFilterToThrow()
    {
        var (_, filterContext) = CreateContext(
            "POST",
            "Patient",
            "application/fhir+json",
            "{ invalid json");

        var nextCalled = false;

        await CreateFilter().OnActionExecutionAsync(filterContext, () =>
        {
            nextCalled = true;
            return Task.FromResult(CreateExecutedContext(filterContext));
        });

        if (nextCalled)
        {
            Assert.Null(filterContext.Result);
        }
        else
        {
            var result = Assert.IsType<ContentResult>(filterContext.Result);

            Assert.Equal(
                StatusCodes.Status400BadRequest,
                result.StatusCode);

            Assert.Contains("OperationOutcome", result.Content);
        }
    }

    [Fact]
    public async Task GetRequest_SkipsValidation()
    {
        var (_, filterContext) = CreateContext(
            "GET",
            "Patient",
            "application/fhir+json",
            "not-json");

        var nextCalled = false;

        await CreateFilter().OnActionExecutionAsync(filterContext, () =>
        {
            nextCalled = true;
            return Task.FromResult(CreateExecutedContext(filterContext));
        });

        Assert.True(nextCalled);
        Assert.Null(filterContext.Result);
    }

    private static FhirResourceValidationFilter CreateFilter()
    {
        return new FhirResourceValidationFilter(
            new FhirResourceValidator(),
            NullLogger<FhirResourceValidationFilter>.Instance);
    }

    private static (
        DefaultHttpContext HttpContext,
        ActionExecutingContext FilterContext) CreateContext(
        string method,
        string resourceType,
        string? contentType,
        string body)
    {
        var httpContext = new DefaultHttpContext();

        httpContext.Request.Method = method;
        httpContext.Request.ContentType = contentType;

        var bytes = Encoding.UTF8.GetBytes(body);

        httpContext.Request.Body = new MemoryStream(bytes);
        httpContext.Request.ContentLength = bytes.Length;

        var actionDescriptor = new ControllerActionDescriptor
        {
            RouteValues = new Dictionary<string, string?>
            {
                ["controller"] = resourceType
            }
        };

        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            actionDescriptor,
            new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary());

        var filterContext = new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            new object());

        return (httpContext, filterContext);
    }

    private static ActionExecutedContext CreateExecutedContext(
        ActionExecutingContext filterContext)
    {
        var actionContext = new ActionContext(
            filterContext.HttpContext,
            filterContext.RouteData,
            filterContext.ActionDescriptor,
            filterContext.ModelState);

        return new ActionExecutedContext(
            actionContext,
            new List<IFilterMetadata>(),
            new object());
    }
}
