using AroConnex.Adapter.Abstractions;
using AroConnex.Adapter.Mock;
using AroConnex.Api.Controllers;
using AroConnex.Fhir.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Hl7.Fhir.Model;
using Xunit;

namespace AroConnex.Tests;

public sealed class ObservationCodeTextSearchTests
{
    [Theory]
    [InlineData("Glu")]
    [InlineData("gluc")]
    [InlineData("ucose")]
    [InlineData("GLU")]
    public async Task Search_MatchesCodeableConceptTextByCaseInsensitiveSubstring(string search)
    {
        var adapter = CreateAdapterWithText("Glucose");

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(CodeText: search));

        Assert.Single(results);
    }

    [Fact]
    public async Task Search_MatchesCodingDisplayWhenConceptTextIsAbsent()
    {
        var adapter = new MockObservationAdapter();
        var observation = new Observation
        {
            Status = ObservationStatus.Final,
            Code = new CodeableConcept
            {
                Coding = { new Coding("http://loinc.org", "2345-7", "Fasting Glucose") }
            },
            Subject = new ResourceReference("Patient/patient-001")
        };
        await adapter.CreateAsync(observation);

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(CodeText: "GLUC"));

        Assert.Contains(results, item => item.Id == observation.Id);
    }

    [Fact]
    public async Task Search_CombinesTextWithPatientAndTokenUsingAndSemantics()
    {
        var adapter = new MockObservationAdapter();

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(
            PatientReference: "Patient/patient-001",
            CodeSystem: "http://loinc.org",
            Code: "2345-7",
            CodeText: "luc"));

        var match = Assert.Single(results);
        Assert.Equal("observation-003", match.Id);
    }

    [Fact]
    public async Task Search_ReturnsEmptyWhenTextDoesNotMatch()
    {
        var adapter = new MockObservationAdapter();

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(CodeText: "not-a-code"));

        Assert.Empty(results);
    }


    [Fact]
    public async Task SearchEndpoint_FiltersBeforePagingAndPreservesTextFilterInNextLink()
    {
        var adapter = new MockObservationAdapter();
        await adapter.CreateAsync(new Observation
        {
            Status = ObservationStatus.Final,
            Code = new CodeableConcept { Text = "Serum Glucose" },
            Subject = new ResourceReference("Patient/patient-001")
        });
        await adapter.CreateAsync(new Observation
        {
            Status = ObservationStatus.Final,
            Code = new CodeableConcept { Text = "Glucose" },
            Subject = new ResourceReference("Patient/patient-002")
        });

        var first = await ExecuteSearch(adapter,
            "?patient=patient-001&_count=1&code%3Atext=Glu", "patient-001");
        using var firstJson = JsonDocument.Parse(Assert.IsType<ContentResult>(first).Content!);
        var firstRoot = firstJson.RootElement;

        Assert.Equal(2, firstRoot.GetProperty("total").GetInt32());
        Assert.Single(firstRoot.GetProperty("entry").EnumerateArray());
        var next = firstRoot.GetProperty("link").EnumerateArray()
            .Single(link => link.GetProperty("relation").GetString() == "next")
            .GetProperty("url").GetString()!;
        Assert.Contains("patient=patient-001", next);
        Assert.Contains("code%3Atext=Glu", next);

        var secondContext = new DefaultHttpContext();
        secondContext.Request.Scheme = "http";
        secondContext.Request.Host = new HostString("localhost:5197");
        secondContext.Request.Path = "/Observation";
        secondContext.Request.QueryString = new QueryString(new Uri(next).Query);
        var secondController = new ObservationController(new ObservationService(adapter))
        {
            ControllerContext = new ControllerContext { HttpContext = secondContext }
        };
        var second = await secondController.Search(
            "patient-001", null, null, null, null, null, null, CancellationToken.None);
        using var secondJson = JsonDocument.Parse(Assert.IsType<ContentResult>(second).Content!);

        Assert.Equal(2, secondJson.RootElement.GetProperty("total").GetInt32());
        Assert.Single(secondJson.RootElement.GetProperty("entry").EnumerateArray());
    }

    private static async Task<IActionResult> ExecuteSearch(
        MockObservationAdapter adapter,
        string query,
        string patient)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("localhost:5197");
        context.Request.Path = "/Observation";
        context.Request.QueryString = new QueryString(query);
        var controller = new ObservationController(new ObservationService(adapter))
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
        return await controller.Search(
            patient, null, null, null, null, null, null, CancellationToken.None);
    }

    private static MockObservationAdapter CreateAdapterWithText(string text)
    {
        var adapter = new MockObservationAdapter();
        var observation = new Observation
        {
            Status = ObservationStatus.Final,
            Code = new CodeableConcept { Text = text },
            Subject = new ResourceReference("Patient/patient-001")
        };
        adapter.CreateAsync(observation).GetAwaiter().GetResult();
        return adapter;
    }
}

public sealed class ObservationDateSortTests
{
    [Fact]
    public async Task Search_SortsByClinicalDateAscending()
    {
        var adapter = new MockObservationAdapter();

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(SortByDate: true));

        Assert.Equal(
            new[] { "observation-001", "observation-002", "observation-003" },
            results.Select(item => item.Id));
    }

    [Fact]
    public async Task Search_SortsByClinicalDateDescending()
    {
        var adapter = new MockObservationAdapter();

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(
            SortByDate: true,
            SortByDateDescending: true));

        Assert.Equal(
            new[] { "observation-003", "observation-002", "observation-001" },
            results.Select(item => item.Id));
    }

    [Fact]
    public async Task Search_UsesIssuedWhenEffectiveIsMissing()
    {
        var adapter = new MockObservationAdapter();
        var observation = new Observation
        {
            Status = ObservationStatus.Final,
            Issued = new Instant("2025-01-01T00:00:00Z")
        };
        var created = await adapter.CreateAsync(observation);

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(SortByDate: true));

        Assert.Equal(created.Id, results.First().Id);
    }

    [Fact]
    public async Task SearchEndpoint_SortsBeforePagingAndPreservesSortInLinks()
    {
        var adapter = new MockObservationAdapter();
        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("localhost:5197");
        context.Request.Path = "/Observation";
        context.Request.QueryString = new QueryString("?_sort=-date&_count=1");
        var controller = new ObservationController(new ObservationService(adapter))
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };

        var action = await controller.Search(
            null, null, null, null, null, null, null, CancellationToken.None);
        using var json = JsonDocument.Parse(Assert.IsType<ContentResult>(action).Content!);
        var root = json.RootElement;

        Assert.Equal(3, root.GetProperty("total").GetInt32());
        Assert.Equal("observation-003", root.GetProperty("entry")[0]
            .GetProperty("resource").GetProperty("id").GetString());
        var next = root.GetProperty("link").EnumerateArray()
            .Single(link => link.GetProperty("relation").GetString() == "next")
            .GetProperty("url").GetString();
        Assert.Contains("_sort=-date", next);
        Assert.Contains("_count=1", next);
    }
}

public sealed class ObservationDateSortPrecedenceTests
{
    [Fact]
    public async Task Search_PrefersEffectiveDateOverIssuedDate()
    {
        var adapter = new MockObservationAdapter();
        var observation = await adapter.CreateAsync(new Observation
        {
            Status = ObservationStatus.Final,
            Effective = new FhirDateTime("2025-01-15T00:00:00Z"),
            Issued = new Instant("2024-01-01T00:00:00Z")
        });

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(SortByDate: true));

        Assert.Equal(observation.Id, results.First().Id);
    }

    [Fact]
    public async Task Search_SortsPeriodAndInstantEffectiveValues()
    {
        var adapter = new MockObservationAdapter();
        var periodObservation = await adapter.CreateAsync(new Observation
        {
            Status = ObservationStatus.Final,
            Effective = new Period("2025-01-01T00:00:00Z", "2025-01-02T00:00:00Z")
        });
        var instantObservation = await adapter.CreateAsync(new Observation
        {
            Status = ObservationStatus.Final,
            Effective = new Instant("2025-01-03T00:00:00Z")
        });

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(SortByDate: true));
        var ids = results.Select(item => item.Id).ToList();

        Assert.True(ids.IndexOf(periodObservation.Id) < ids.IndexOf(instantObservation.Id));
    }
}
