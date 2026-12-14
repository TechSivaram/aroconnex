using AroConnex.Adapter.Abstractions;
using AroConnex.Adapter.Mock;
using Hl7.Fhir.Model;
using System.Text.Json;
using Xunit;

namespace AroConnex.Tests;

public sealed class MockClinicalTestDataTests
{
    [Fact]
    public async Task PatientAdapter_SeedsTenAdditionalPatientsWithoutReplacingOriginal()
    {
        var adapter = new MockPatientAdapter();

        var patients = await adapter.SearchAsync();

        Assert.Equal(11, patients.Count);
        Assert.Contains(patients, patient => patient.Id == "patient-001");
        for (var index = 1; index <= 10; index++)
        {
            var id = $"patient-test-{index:000}";
            var patient = await adapter.GetByIdAsync(id);
            Assert.NotNull(patient);
            Assert.True(patient.Active == true);
            Assert.NotNull(patient.Gender);
            Assert.False(string.IsNullOrWhiteSpace(patient.BirthDate));
            Assert.Contains(patient.Identifier, identifier =>
                identifier.System == "https://aroconnex.tech/mrn" &&
                identifier.Value == $"TEST-MRN-{index:000}");
        }
    }

    [Fact]
    public async Task ObservationAdapter_SeedsOneHundredAndOneObservationsPerTestPatient()
    {
        var adapter = new MockObservationAdapter();

        var all = await adapter.SearchAsync();
        Assert.Equal(1013, all.Count);

        for (var index = 1; index <= 10; index++)
        {
            var patientId = $"patient-test-{index:000}";
            var results = await adapter.SearchAsync(new ObservationSearchCriteria(
                PatientReference: $"Patient/{patientId}"));

            Assert.Equal(101, results.Count);
            Assert.All(results, observation =>
                Assert.Equal($"Patient/{patientId}", observation.Subject?.Reference));
            Assert.Equal(101, results.Select(observation => observation.Id).Distinct().Count());
        }
    }

    [Fact]
    public async Task ObservationAdapter_SeedsSyntheticReferenceRangesForEveryTestType()
    {
        var adapter = new MockObservationAdapter();
        var observations = await adapter.SearchAsync(new ObservationSearchCriteria(
            PatientReference: "Patient/patient-test-001"));

        Assert.Equal(101, observations.Count);
        Assert.All(observations, observation =>
        {
            var range = Assert.Single(observation.ReferenceRange);
            Assert.NotNull(range.Low);
            Assert.NotNull(range.High);
            var value = Assert.IsType<Quantity>(observation.Value);
            Assert.Equal(value.System, range.Low.System);
            Assert.Equal(value.Code, range.Low.Code);
            Assert.Equal(value.System, range.High.System);
            Assert.Equal(value.Code, range.High.Code);
            Assert.Contains("Synthetic demonstration", range.Text);
        });
    }

    [Theory]
    [InlineData("Glu")]
    [InlineData("Blood")]
    [InlineData("Heart")]
    [InlineData("Cholesterol")]
    public async Task ObservationAdapter_SearchesSeededCodeText(string text)
    {
        var adapter = new MockObservationAdapter();

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(
            PatientReference: "Patient/patient-test-001",
            CodeText: text));

        Assert.NotEmpty(results);
        Assert.All(results, observation =>
            Assert.True(observation.Code?.Text?.Contains(text, StringComparison.OrdinalIgnoreCase) == true ||
                        observation.Code?.Coding.Any(coding =>
                            coding.Display?.Contains(text, StringComparison.OrdinalIgnoreCase) == true) == true));
    }

    [Fact]
    public async Task ObservationAdapter_SearchesSeededLoincGlucoseCode()
    {
        var adapter = new MockObservationAdapter();

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(
            PatientReference: "Patient/patient-test-001",
            CodeSystem: "http://loinc.org",
            Code: "2345-7"));

        Assert.NotEmpty(results);
        Assert.All(results, observation =>
            Assert.Contains(observation.Code!.Coding, coding =>
                coding.System == "http://loinc.org" && coding.Code == "2345-7"));
    }

    [Theory]
    [InlineData("vital-signs")]
    [InlineData("laboratory")]
    public async Task ObservationAdapter_SearchesSeededCategories(string category)
    {
        var adapter = new MockObservationAdapter();

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(
            PatientReference: "Patient/patient-test-001",
            CategorySystem: "http://terminology.hl7.org/CodeSystem/observation-category",
            CategoryCode: category));

        Assert.NotEmpty(results);
        Assert.All(results, observation =>
            Assert.Contains(observation.Category, concept =>
                concept.Coding.Any(coding => coding.Code == category)));
    }

    [Fact]
    public async Task ObservationAdapter_SortsSeededObservationsInBothDateDirections()
    {
        var adapter = new MockObservationAdapter();

        var ascending = await adapter.SearchAsync(new ObservationSearchCriteria(
            PatientReference: "Patient/patient-test-001",
            SortByDate: true));
        var descending = await adapter.SearchAsync(new ObservationSearchCriteria(
            PatientReference: "Patient/patient-test-001",
            SortByDate: true,
            SortByDateDescending: true));

        Assert.Equal(101, ascending.Count);
        Assert.Equal(101, descending.Count);
        Assert.Equal(
            ascending.Select(item => item.Id).Reverse(),
            descending.Select(item => item.Id));
    }


    [Fact]
    public async Task ObservationAdapter_SearchesFastingGlucoseWithSyntheticReferenceRange()
    {
        var adapter = new MockObservationAdapter();
        var results = await adapter.SearchAsync(new ObservationSearchCriteria(
            PatientReference: "Patient/patient-test-002",
            CodeSystem: "http://loinc.org",
            Code: "1558-6"));

        var observation = Assert.Single(results);
        Assert.Equal("Fasting glucose", observation.Code?.Text);
        Assert.Equal(ObservationStatus.Final, observation.Status);
        var value = Assert.IsType<Quantity>(observation.Value);
        Assert.Equal("mg/dL", value.Code);
        var range = Assert.Single(observation.ReferenceRange);
        Assert.Equal(70m, range.Low?.Value);
        Assert.Equal(99m, range.High?.Value);
        Assert.Contains("Synthetic demonstration", range.Text);
    }

    [Fact]
    public async Task ObservationAdapter_SearchesFinalStatus()
    {
        var adapter = new MockObservationAdapter();

        var results = await adapter.SearchAsync(new ObservationSearchCriteria(
            PatientReference: "Patient/patient-test-001",
            StatusSystem: "http://hl7.org/fhir/observation-status",
            Status: "final"));

        Assert.Equal(91, results.Count);
        Assert.All(results, observation => Assert.Equal(ObservationStatus.Final, observation.Status));
    }

    [Fact]
    public async Task ObservationAdapter_OnlyReturnsRequestedPatientObservations()
    {
        var adapter = new MockObservationAdapter();

        var first = await adapter.SearchAsync(new ObservationSearchCriteria(
            PatientReference: "Patient/patient-test-001"));
        var second = await adapter.SearchAsync(new ObservationSearchCriteria(
            PatientReference: "Patient/patient-test-002"));

        Assert.Equal(101, first.Count);
        Assert.Equal(101, second.Count);
        Assert.Empty(first.Select(item => item.Id).Intersect(second.Select(item => item.Id)));
    }

    [Fact]
    public async Task ObservationEndpoint_PaginatesAllSixPagesWithoutDuplicatesOrPatientLeakage()
    {
        var adapter = new MockObservationAdapter();
        var ids = new List<string>();
        var pageCount = 0;
        string? query = "?patient=patient-test-001&_count=20&_sort=date";
        while (query is not null)
        {
                using var document = await SearchPage(adapter, query);
                pageCount++;
                var root = document.RootElement;
                Assert.Equal(101, root.GetProperty("total").GetInt32());

                var entries = root.GetProperty("entry").EnumerateArray().ToList();
                Assert.Equal(Math.Min(20, 101 - ids.Count), entries.Count);
                foreach (var entry in entries)
                {
                    var resource = entry.GetProperty("resource");
                    Assert.Equal("Patient/patient-test-001",
                        resource.GetProperty("subject").GetProperty("reference").GetString());
                    ids.Add(resource.GetProperty("id").GetString()!);
                }

                var next = root.GetProperty("link").EnumerateArray()
                    .FirstOrDefault(link => link.GetProperty("relation").GetString() == "next");
                query = next.ValueKind == JsonValueKind.Undefined
                    ? null
                    : new Uri(next.GetProperty("url").GetString()!).Query;

                if (query is null)
                {
                    Assert.Contains(root.GetProperty("link").EnumerateArray(),
                        link => link.GetProperty("relation").GetString() == "previous");
                    Assert.DoesNotContain(root.GetProperty("link").EnumerateArray(),
                        link => link.GetProperty("relation").GetString() == "next");
                }
        }

        Assert.Equal(6, pageCount);
        Assert.Equal(101, ids.Count);
        Assert.Equal(101, ids.Distinct(StringComparer.Ordinal).Count());
    }

    private static async Task<JsonDocument> SearchPage(
        MockObservationAdapter adapter,
        string query)
    {
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        context.Request.Scheme = "http";
        context.Request.Host = new Microsoft.AspNetCore.Http.HostString("localhost:5197");
        context.Request.Path = "/Observation";
        context.Request.QueryString = new Microsoft.AspNetCore.Http.QueryString(query);

        var controller = new AroConnex.Api.Controllers.ObservationController(
            new AroConnex.Fhir.Services.ObservationService(adapter))
        {
            ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
            {
                HttpContext = context
            }
        };

        var result = await controller.Search(
            "patient-test-001",
            null,
            null,
            null,
            null,
            null,
            null,
            CancellationToken.None);

        var content = Assert.IsType<Microsoft.AspNetCore.Mvc.ContentResult>(result);
        return JsonDocument.Parse(content.Content!);
    }


    [Fact]
    public async Task DiagnosticReportAdapter_SeedsTwentyReportsPerTestPatientWithoutReplacingOriginal()
    {
        var adapter = new MockDiagnosticReportAdapter();
        var all = await adapter.SearchAsync();
        Assert.Equal(1003, all.Count);
        Assert.Contains(all, report => report.Id == "diagnosticreport-001");

        for (var index = 1; index <= 10; index++)
        {
            var patientId = $"patient-test-{index:000}";
            var reports = await adapter.SearchAsync(new DiagnosticReportSearchCriteria(
                PatientReference: $"Patient/{patientId}"));
            Assert.Equal(100, reports.Count);
            Assert.All(reports, report =>
                Assert.Equal($"Patient/{patientId}", report.Subject?.Reference));
            Assert.Equal(100, reports.Select(report => report.Id).Distinct().Count());
        }
    }

    [Fact]
    public async Task DiagnosticReportAdapter_ReferencesExistingObservationsForSamePatient()
    {
        var reports = await new MockDiagnosticReportAdapter().SearchAsync();
        var observations = await new MockObservationAdapter().SearchAsync();
        var observationMap = observations.ToDictionary(item => item.Id!);

        foreach (var report in reports.Where(item => item.Id!.StartsWith("diagnosticreport-test-", StringComparison.Ordinal)))
        {
            Assert.NotEmpty(report.Result);
            foreach (var reference in report.Result)
            {
                var id = reference.Reference!.Split('/').Last();
                Assert.True(observationMap.TryGetValue(id, out var observation));
                Assert.Equal(report.Subject?.Reference, observation!.Subject?.Reference);
            }
        }
    }

    [Fact]
    public async Task DiagnosticReportAdapter_SortsByEffectiveDateInBothDirections()
    {
        var adapter = new MockDiagnosticReportAdapter();
        var ascending = await adapter.SearchAsync(new DiagnosticReportSearchCriteria(
            PatientReference: "Patient/patient-test-001", SortByDate: true));
        var descending = await adapter.SearchAsync(new DiagnosticReportSearchCriteria(
            PatientReference: "Patient/patient-test-001", SortByDate: true, SortByDateDescending: true));

        Assert.Equal(100, ascending.Count);
        Assert.Equal(100, descending.Count);
        Assert.Equal(ascending.Select(item => item.Id).Reverse(), descending.Select(item => item.Id));
    }

    [Fact]
    public async Task DiagnosticReportAdapter_FiltersStatusCategoryAndCode()
    {
        var adapter = new MockDiagnosticReportAdapter();
        var final = await adapter.SearchAsync(new DiagnosticReportSearchCriteria(
            PatientReference: "Patient/patient-test-001",
            StatusSystem: "http://hl7.org/fhir/diagnostic-report-status",
            StatusCode: "final"));
        Assert.NotEmpty(final);
        Assert.All(final, report => Assert.Equal(
            DiagnosticReport.DiagnosticReportStatus.Final, report.Status));

        var radiology = await adapter.SearchAsync(new DiagnosticReportSearchCriteria(
            PatientReference: "Patient/patient-test-001",
            CategorySystem: "http://terminology.hl7.org/CodeSystem/v2-0074",
            CategoryCode: "RAD"));
        Assert.NotEmpty(radiology);
        Assert.All(radiology, report => Assert.Contains(report.Category,
            category => category.Coding.Any(coding => coding.Code == "RAD")));

        var cbc = await adapter.SearchAsync(new DiagnosticReportSearchCriteria(
            PatientReference: "Patient/patient-test-001",
            CodeSystem: "http://loinc.org",
            Code: "58410-2"));
        Assert.Equal(10, cbc.Count);
    }

}
