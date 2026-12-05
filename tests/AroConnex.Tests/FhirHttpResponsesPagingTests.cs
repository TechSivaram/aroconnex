
using System;
using System.Linq;
using System.Text.Json;
using AroConnex.Api.Fhir;
using Hl7.Fhir.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Xunit;

namespace AroConnex.Tests;

public sealed class FhirHttpResponsesPagingTests
{
    [Fact]
    public void Resource_UsesDefaultPageSizeOfTwenty()
    {
        var (result, _) = Execute(CreateSearchBundle(25), "");

        Assert.Equal(StatusCodes.Status200OK, result.StatusCode);

        using var json = JsonDocument.Parse(result.Content!);
        var root = json.RootElement;

        Assert.Equal(25, root.GetProperty("total").GetInt32());
        Assert.Equal(20, GetEntryCount(root));

        AssertLinkExists(root, "self");
        AssertLinkExists(root, "first");
        AssertLinkExists(root, "next");
        AssertLinkExists(root, "last");
        AssertLinkMissing(root, "previous");
    }

    [Fact]
    public void Resource_AppliesRequestedCountAndBuildsNextPageLink()
    {
        var (result, _) = Execute(CreateSearchBundle(5), "?_count=2");

        Assert.Equal(StatusCodes.Status200OK, result.StatusCode);

        using var json = JsonDocument.Parse(result.Content!);
        var root = json.RootElement;

        Assert.Equal(5, root.GetProperty("total").GetInt32());
        Assert.Equal(2, GetEntryCount(root));

        var nextUrl = GetLinkUrl(root, "next");

        Assert.Contains("_count=2", nextUrl);
        Assert.Contains("_page=", nextUrl);
    }

    [Fact]
    public void Resource_UsesMaximumPageSizeOfOneHundred()
    {
        var (result, _) = Execute(CreateSearchBundle(105), "?_count=100");

        Assert.Equal(StatusCodes.Status200OK, result.StatusCode);

        using var json = JsonDocument.Parse(result.Content!);
        var root = json.RootElement;

        Assert.Equal(105, root.GetProperty("total").GetInt32());
        Assert.Equal(100, GetEntryCount(root));

        AssertLinkExists(root, "next");
    }

    [Theory]
    [InlineData("?_count=0")]
    [InlineData("?_count=101")]
    [InlineData("?_count=abc")]
    [InlineData("?_count=-1")]
    [InlineData("?_count=1&_count=2")]
    public void Resource_RejectsInvalidCount(string query)
    {
        var (result, _) = Execute(CreateSearchBundle(3), query);

        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);

        using var json = JsonDocument.Parse(result.Content!);

        Assert.Equal(
            "OperationOutcome",
            json.RootElement.GetProperty("resourceType").GetString());
    }

    [Fact]
    public void Resource_RejectsInvalidPageToken()
    {
        var (result, _) = Execute(
            CreateSearchBundle(5),
            "?_count=2&_page=not-a-valid-token");

        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);

        using var json = JsonDocument.Parse(result.Content!);

        Assert.Equal(
            "OperationOutcome",
            json.RootElement.GetProperty("resourceType").GetString());
    }

    [Fact]
    public void Resource_RejectsPageTokenThatDoesNotAlignWithPageSize()
    {
        var token = WebEncoders.Base64UrlEncode(
            BitConverter.GetBytes(1));

        var (result, _) = Execute(
            CreateSearchBundle(5),
            $"?_count=2&_page={token}");

        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
    }

    [Fact]
    public void Resource_BuildsPreviousAndLastLinksForFinalPage()
    {
        // Five records with a page size of two have offsets 0, 2 and 4.
        // Offset 4 represents the final page.
        var token = WebEncoders.Base64UrlEncode(
            BitConverter.GetBytes(4));

        var (result, _) = Execute(
            CreateSearchBundle(5),
            $"?_count=2&_page={token}");

        Assert.Equal(StatusCodes.Status200OK, result.StatusCode);

        using var json = JsonDocument.Parse(result.Content!);
        var root = json.RootElement;

        Assert.Equal(5, root.GetProperty("total").GetInt32());
        Assert.Equal(1, GetEntryCount(root));

        AssertLinkExists(root, "self");
        AssertLinkExists(root, "first");
        AssertLinkExists(root, "previous");
        AssertLinkExists(root, "last");
        AssertLinkMissing(root, "next");
    }

    [Fact]
    public void Resource_HandlesEmptySearchResultsWithoutLastLink()
    {
        var (result, _) = Execute(CreateSearchBundle(0), "");

        Assert.Equal(StatusCodes.Status200OK, result.StatusCode);

        using var json = JsonDocument.Parse(result.Content!);
        var root = json.RootElement;

        Assert.Equal(0, root.GetProperty("total").GetInt32());

        // The FHIR serializer may omit an empty entry array.
        Assert.Equal(0, GetEntryCount(root));

        AssertLinkExists(root, "self");
        AssertLinkExists(root, "first");
        AssertLinkMissing(root, "previous");
        AssertLinkMissing(root, "next");
        AssertLinkMissing(root, "last");
    }

    private static (ContentResult Result, DefaultHttpContext Context) Execute(
        Bundle bundle,
        string query)
    {
        var context = new DefaultHttpContext();

        context.Request.Scheme = "http";
        context.Request.Host = new HostString("localhost:5197");
        context.Request.Path = "/Patient";
        context.Request.QueryString = new QueryString(query);

        var actionResult = FhirHttpResponses.Resource(
            bundle,
            request: context.Request);

        return (
            Assert.IsType<ContentResult>(actionResult),
            context);
    }

    private static Bundle CreateSearchBundle(int count)
    {
        var bundle = new Bundle
        {
            Type = Bundle.BundleType.Searchset,
            Total = count
        };

        for (var index = 0; index < count; index++)
        {
            bundle.Entry.Add(new Bundle.EntryComponent
            {
                Resource = new Patient
                {
                    Id = $"patient-{index + 1}"
                },
                Search = new Bundle.SearchComponent
                {
                    Mode = Bundle.SearchEntryMode.Match
                }
            });
        }

        return bundle;
    }

    private static int GetEntryCount(JsonElement bundle)
    {
        return bundle.TryGetProperty("entry", out var entries)
            ? entries.GetArrayLength()
            : 0;
    }

    private static void AssertLinkExists(
        JsonElement bundle,
        string relation)
    {
        Assert.Contains(
            bundle.GetProperty("link").EnumerateArray(),
            link => link.GetProperty("relation").GetString() == relation);
    }

    private static void AssertLinkMissing(
        JsonElement bundle,
        string relation)
    {
        Assert.DoesNotContain(
            bundle.GetProperty("link").EnumerateArray(),
            link => link.GetProperty("relation").GetString() == relation);
    }

    private static string GetLinkUrl(
        JsonElement bundle,
        string relation)
    {
        var link = bundle.GetProperty("link")
            .EnumerateArray()
            .Single(item =>
                item.GetProperty("relation").GetString() == relation);

        return link.GetProperty("url").GetString()!;
    }
}
