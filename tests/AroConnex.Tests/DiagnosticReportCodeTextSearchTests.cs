using System.Text.Json;
using AroConnex.Adapter.Abstractions;
using AroConnex.Adapter.Mock;
using AroConnex.Api.Controllers;
using AroConnex.Fhir.Services;
using Hl7.Fhir.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AroConnex.Tests;

public sealed class DiagnosticReportCodeTextSearchTests
{
    [Theory]
    [InlineData("comprehensive")]
    [InlineData("PREHENSIVE")]
    [InlineData("Compre")]
    public async Task Adapter_MatchesCodeTextAndCodingDisplayCaseInsensitively(string search)
    {
        var adapter = new MockDiagnosticReportAdapter();
        var report = await adapter.CreateAsync(new DiagnosticReport
        {
            Status = DiagnosticReport.DiagnosticReportStatus.Final,
            Code = new CodeableConcept
            {
                Text = "Comprehensive Metabolic Panel",
                Coding = { new Coding("http://loinc.org", "24323-8", "Comprehensive metabolic panel") }
            },
            Subject = new ResourceReference("Patient/patient-test-006")
        });

        var results = await adapter.SearchAsync(new DiagnosticReportSearchCriteria(
            PatientReference: "Patient/patient-test-006",
            CodeText: search));

        Assert.Contains(results, item => item.Id == report.Id);
        Assert.All(results, item => Assert.Equal("Patient/patient-test-006", item.Subject?.Reference));
    }

    [Fact]
    public async Task Adapter_ReturnsNoResultsForNonMatchingText()
    {
        var adapter = new MockDiagnosticReportAdapter();
        var results = await adapter.SearchAsync(new DiagnosticReportSearchCriteria(CodeText: "not-a-real-report"));
        Assert.Empty(results);
    }

    [Fact]
    public async Task Controller_FiltersBeforePagingAndPreservesCodeTextInNextLink()
    {
        var adapter = new MockDiagnosticReportAdapter();
        for (var i = 0; i < 3; i++)
        {
            await adapter.CreateAsync(new DiagnosticReport
            {
                Status = DiagnosticReport.DiagnosticReportStatus.Final,
                Code = new CodeableConcept { Text = "Comprehensive Metabolic Panel" },
                Subject = new ResourceReference("Patient/patient-test-006"),
                Effective = new FhirDateTime($"2026-01-0{i + 1}T00:00:00Z")
            });
        }

        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("localhost");
        context.Request.Path = "/DiagnosticReport";
        context.Request.QueryString = new QueryString("?patient=patient-test-006&code%3Atext=Comprehensive&_count=1&_sort=-date");
        var controller = new DiagnosticReportController(new DiagnosticReportService(adapter))
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };

        var action = await controller.Search("patient-test-006", null, null, null, null,
            null, null, null, null, null, CancellationToken.None);
        using var json = JsonDocument.Parse(Assert.IsType<ContentResult>(action).Content!);
        var root = json.RootElement;
        Assert.True(root.GetProperty("total").GetInt32() >= 3);
        Assert.Single(root.GetProperty("entry").EnumerateArray());

        var next = root.GetProperty("link").EnumerateArray()
            .Single(link => link.GetProperty("relation").GetString() == "next")
            .GetProperty("url").GetString()!;
        Assert.Contains("code%3Atext=Comprehensive", next);
        Assert.Contains("_sort=-date", next);
        Assert.Contains("_count=1", next);
    }
}
