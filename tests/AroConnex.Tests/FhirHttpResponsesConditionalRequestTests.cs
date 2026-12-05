
using System;
using System.Globalization;
using System.Text.Json;
using AroConnex.Api.Fhir;
using Hl7.Fhir.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AroConnex.Tests;

public sealed class FhirHttpResponsesConditionalRequestTests
{
    private static readonly DateTimeOffset LastUpdated =
        new(2026, 12, 5, 10, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Resource_GeneratesStrongEtag()
    {
        var (result, context) = Execute(CreatePatient());

        Assert.IsType<ContentResult>(result);

        var etag = context.Response.Headers.ETag.ToString();

        Assert.StartsWith("\"", etag);
        Assert.EndsWith("\"", etag);
        Assert.Equal(66, etag.Length);
    }

    [Fact]
    public void Resource_ReturnsNotModifiedForMatchingIfNoneMatch()
    {
        var patient = CreatePatient();
        var (_, firstContext) = Execute(patient);
        var etag = firstContext.Response.Headers.ETag.ToString();

        var (result, context) = Execute(patient, request =>
            request.Headers.IfNoneMatch = etag);

        var status = Assert.IsType<StatusCodeResult>(result);

        Assert.Equal(StatusCodes.Status304NotModified, status.StatusCode);
        Assert.Equal(etag, context.Response.Headers.ETag.ToString());
    }

    [Fact]
    public void Resource_ReturnsNotModifiedForWildcardIfNoneMatch()
    {
        var (result, _) = Execute(CreatePatient(), request =>
            request.Headers.IfNoneMatch = "*");

        Assert.Equal(
            StatusCodes.Status304NotModified,
            Assert.IsType<StatusCodeResult>(result).StatusCode);
    }

    [Fact]
    public void Resource_DoesNotReturnNotModifiedForNonMatchingIfNoneMatch()
    {
        var (result, _) = Execute(CreatePatient(), request =>
            request.Headers.IfNoneMatch = "\"not-the-current-etag\"");

        Assert.IsType<ContentResult>(result);
        Assert.Equal(
            StatusCodes.Status200OK,
            Assert.IsType<ContentResult>(result).StatusCode);
    }

    [Fact]
    public void Resource_GeneratesLastModifiedFromMetaLastUpdated()
    {
        var (_, context) = Execute(CreatePatient(includeMetadata: true));

        Assert.Equal(
            LastUpdated.ToString("R", CultureInfo.InvariantCulture),
            context.Response.Headers.LastModified.ToString());
    }

    [Fact]
    public void Resource_ReturnsNotModifiedWhenIfModifiedSinceIsCurrentOrLater()
    {
        var (result, _) = Execute(
            CreatePatient(includeMetadata: true),
            request => request.Headers.IfModifiedSince =
                LastUpdated.AddMinutes(1).ToString("R", CultureInfo.InvariantCulture));

        Assert.Equal(
            StatusCodes.Status304NotModified,
            Assert.IsType<StatusCodeResult>(result).StatusCode);
    }

    [Fact]
    public void Resource_ReturnsContentWhenIfModifiedSinceIsEarlier()
    {
        var (result, _) = Execute(
            CreatePatient(includeMetadata: true),
            request => request.Headers.IfModifiedSince =
                LastUpdated.AddMinutes(-1).ToString("R", CultureInfo.InvariantCulture));

        Assert.IsType<ContentResult>(result);
        Assert.Equal(
            StatusCodes.Status200OK,
            Assert.IsType<ContentResult>(result).StatusCode);
    }

    [Fact]
    public void Resource_IfNoneMatchTakesPrecedenceOverIfModifiedSince()
    {
        var (result, _) = Execute(
            CreatePatient(includeMetadata: true),
            request =>
            {
                request.Headers.IfNoneMatch = "\"different-etag\"";
                request.Headers.IfModifiedSince =
                    LastUpdated.AddDays(1).ToString("R", CultureInfo.InvariantCulture);
            });

        Assert.IsType<ContentResult>(result);
        Assert.Equal(
            StatusCodes.Status200OK,
            Assert.IsType<ContentResult>(result).StatusCode);
    }

    [Fact]
    public void Resource_DoesNotGenerateLastModifiedWhenMetadataIsAbsent()
    {
        var (_, context) = Execute(CreatePatient());

        Assert.False(context.Response.Headers.ContainsKey("Last-Modified"));
        Assert.True(context.Response.Headers.ContainsKey("ETag"));
    }

    [Fact]
    public void Resource_PreservesUpstreamVersionAndLastUpdatedMetadata()
    {
        var patient = CreatePatient(includeMetadata: true);

        var (result, _) = Execute(patient);

        var content = Assert.IsType<ContentResult>(result);

        using var json = JsonDocument.Parse(content.Content!);
        var meta = json.RootElement.GetProperty("meta");

        Assert.Equal(
            "upstream-version-17",
            meta.GetProperty("versionId").GetString());

        var actualLastUpdated = DateTimeOffset.Parse(
            meta.GetProperty("lastUpdated").GetString()!,
            CultureInfo.InvariantCulture);

        Assert.Equal(LastUpdated, actualLastUpdated);
    }

    [Fact]
    public void Resource_DoesNotApplyConditionalReadToNonOkStatus()
    {
        var (result, _) = Execute(
            CreatePatient(),
            request => request.Headers.IfNoneMatch = "*",
            StatusCodes.Status201Created);

        var content = Assert.IsType<ContentResult>(result);

        Assert.Equal(StatusCodes.Status201Created, content.StatusCode);
    }

    private static Patient CreatePatient(bool includeMetadata = false)
    {
        var patient = new Patient
        {
            Id = "conditional-test-patient",
            Active = true
        };

        if (includeMetadata)
        {
            patient.Meta = new Meta
            {
                VersionId = "upstream-version-17",
                LastUpdated = LastUpdated
            };
        }

        return patient;
    }

    private static (IActionResult Result, DefaultHttpContext Context) Execute(
        Resource resource,
        Action<HttpRequest>? configureRequest = null,
        int statusCode = StatusCodes.Status200OK)
    {
        var context = new DefaultHttpContext();

        context.Request.Scheme = "http";
        context.Request.Host = new HostString("localhost:5197");
        context.Request.Path = "/Patient/conditional-test-patient";

        configureRequest?.Invoke(context.Request);

        var result = FhirHttpResponses.Resource(
            resource,
            statusCode,
            context.Request);

        return (result, context);
    }
}
