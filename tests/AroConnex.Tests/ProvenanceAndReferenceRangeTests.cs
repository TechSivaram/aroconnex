using AroConnex.Adapter.Mock;
using AroConnex.Adapter.Abstractions;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using AroConnex.Fhir.Configuration;
using AroConnex.Api.Controllers;
using AroConnex.Fhir.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AroConnex.Tests;

public sealed class ProvenanceAndReferenceRangeTests
{
    [Fact]
    public async Task Provenance_SearchByDiagnosticReportTarget_ReturnsSeparateAuthorizer()
    {
        var adapter = new MockProvenanceAdapter();
        var matches = await adapter.SearchAsync("DiagnosticReport/diagnosticreport-test-009-100");
        var provenance = Assert.Single(matches);

        Assert.Equal("provenance-report-test-009-100", provenance.Id);
        Assert.Contains(provenance.Target, x => x.Reference == "DiagnosticReport/diagnosticreport-test-009-100");
        var agent = Assert.Single(provenance.Agent);
        Assert.Equal("PractitionerRole/role-report-authorizer-001", agent.Who?.Reference);
        Assert.Equal("Organization/organization-004", agent.OnBehalfOf?.Reference);
        Assert.NotNull(provenance.Recorded);
        Assert.Null(provenance.Signature); // No digital signature is fabricated.
    }

    [Fact]
    public async Task AuthorizerRole_ResolvesPractitionerAndOrganization_AndDiffersFromReviewer()
    {
        var reportAdapter = new MockDiagnosticReportAdapter();
        var report = await reportAdapter.GetByIdAsync("diagnosticreport-test-009-100");
        Assert.NotNull(report);
        Assert.Contains(report!.ResultsInterpreter, x => x.Reference == "PractitionerRole/role-pathologist-002");

        var roleAdapter = new MockPractitionerRoleAdapter();
        var authorizerRole = await roleAdapter.GetByIdAsync("role-report-authorizer-001");
        Assert.NotNull(authorizerRole);
        Assert.Equal("Practitioner/practitioner-006", authorizerRole!.Practitioner?.Reference);
        Assert.Equal("Organization/organization-004", authorizerRole.Organization?.Reference);

        var practitionerAdapter = new MockPractitionerAdapter();
        Assert.NotNull(await practitionerAdapter.GetByIdAsync("practitioner-006"));
        var organizationAdapter = new MockOrganizationAdapter();
        Assert.NotNull(await organizationAdapter.GetByIdAsync("organization-004"));
    }

    [Fact]
    public async Task Provenance_SearchForUnapprovedReport_ReturnsNoAuthorizer()
    {
        var adapter = new MockProvenanceAdapter();
        var matches = await adapter.SearchAsync("DiagnosticReport/diagnosticreport-test-009-099");
        Assert.Empty(matches);
    }

    [Fact]
    public void ObservationReferenceRange_AndComponentReferenceRange_SurviveFhirJsonRoundTrip()
    {
        // Test-only values, not a clinical reference interval and not assigned to demo patient data.
        var observation = new Observation
        {
            Id = "reference-range-roundtrip-test",
            Status = ObservationStatus.Final,
            Code = new CodeableConcept("urn:aroconnex:test", "test-only", "Technical round-trip test"),
            ReferenceRange =
            [
                new Observation.ReferenceRangeComponent
                {
                    Low = new Quantity(1m, "test-unit"),
                    High = new Quantity(2m, "test-unit"),
                    Text = "Test-only synthetic interval; not for clinical use."
                }
            ],
            Component =
            [
                new Observation.ComponentComponent
                {
                    Code = new CodeableConcept("urn:aroconnex:test", "component-test", "Test component"),
                    ReferenceRange =
                    [
                        new Observation.ReferenceRangeComponent
                        {
                            Text = "Component test-only range; not for clinical use."
                        }
                    ]
                }
            ]
        };

        var json = new FhirJsonSerializer().SerializeToString(observation);
        var roundTripped = Assert.IsType<Observation>(FhirJsonDeserializer.DEFAULT.DeserializeResource(json));

        var range = Assert.Single(roundTripped.ReferenceRange);
        Assert.Equal(1m, range.Low?.Value);
        Assert.Equal(2m, range.High?.Value);
        Assert.Equal("test-unit", range.Low?.Unit);
        Assert.Equal("Test-only synthetic interval; not for clinical use.", range.Text);
        Assert.Equal("Component test-only range; not for clinical use.",
            Assert.Single(Assert.Single(roundTripped.Component).ReferenceRange).Text);
    }
    [Theory]
    [InlineData("DiagnosticReport/diagnosticreport-test-009-100")]
    [InlineData("https://ehr.example/fhir/R4/DiagnosticReport/diagnosticreport-test-009-100")]
    [InlineData("DiagnosticReport/diagnosticreport-test-009-100/_history/3")]
    [InlineData("https://ehr.example/fhir/R4/DiagnosticReport/diagnosticreport-test-009-100/_history/3")]
    public async Task Provenance_SearchByTarget_SupportsRelativeAbsoluteAndVersionedReferences(string target)
    {
        var adapter = new MockProvenanceAdapter();

        var matches = await adapter.SearchAsync(target);

        var provenance = Assert.Single(matches);
        Assert.Equal("provenance-report-test-009-100", provenance.Id);
    }

    [Fact]
    public async Task Provenance_SearchForReportWithoutAuthorization_ReturnsEmpty()
    {
        var adapter = new MockProvenanceAdapter();

        var matches = await adapter.SearchAsync(
            "DiagnosticReport/diagnosticreport-test-005-099");

        Assert.Empty(matches);
    }

    [Fact]
    public async Task Provenance_CreateAndRead_PreservesTargetAgentsActivityRecordedAndSignature()
    {
        var adapter = new MockProvenanceAdapter();
        var source = new Provenance
        {
            Id = "provenance-roundtrip-test",
            Target = [new ResourceReference("DiagnosticReport/diagnosticreport-test-005-099")],
            Recorded = DateTimeOffset.Parse("2026-12-12T10:15:00Z"),
            Activity = new CodeableConcept("urn:test:activity", "approve", "Report approved"),
            Agent =
            [
                new Provenance.AgentComponent
                {
                    Who = new ResourceReference("Practitioner/practitioner-test"),
                    OnBehalfOf = new ResourceReference("Organization/organization-003")
                },
                new Provenance.AgentComponent
                {
                    Who = new ResourceReference("PractitionerRole/role-test")
                }
            ],
            Signature =
            [
                new Signature
                {
                    Type = [new Coding("urn:iso-astm:E1762-95:2013", "1.2.840.10065.1.12.1.1", "Author's Signature")],
                    When = DateTimeOffset.Parse("2026-12-12T10:15:00Z"),
                    Who = new ResourceReference("Practitioner/practitioner-test"),
                    Data = [1, 2, 3]
                }
            ]
        };

        var created = await adapter.CreateAsync(source);
        var json = new FhirJsonSerializer().SerializeToString(created);
        var serialized = Assert.IsType<Provenance>(
            FhirJsonDeserializer.DEFAULT.DeserializeResource(json));

        var retrieved = await adapter.GetByIdAsync("provenance-roundtrip-test");

        Assert.NotNull(retrieved);
        Assert.Equal(serialized.Target[0].Reference, retrieved!.Target[0].Reference);
        Assert.Equal(serialized.Recorded, retrieved.Recorded);
        Assert.Equal(serialized.Activity?.Coding[0].Code, retrieved.Activity?.Coding[0].Code);
        Assert.Contains(retrieved.Agent, agent => agent.Who?.Reference == "Practitioner/practitioner-test");
        Assert.Contains(retrieved.Agent, agent => agent.Who?.Reference == "PractitionerRole/role-test");
        Assert.Contains(retrieved.Agent, agent => agent.OnBehalfOf?.Reference == "Organization/organization-003");
        Assert.NotEmpty(retrieved.Signature);
        Assert.Equal(new byte[] { 1, 2, 3 }, retrieved.Signature[0].Data);
    }

    [Fact]
    public void ProvenanceServices_AreRegisteredWithMockAdapterProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AroConnex:AdapterProvider"] = "Mock"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddAroConnexFhir(configuration);

        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<ProvenanceService>());
        Assert.IsType<MockProvenanceAdapter>(
            provider.GetRequiredService<IProvenanceAdapter>());
    }

    [Fact]
    public async Task ProvenanceController_SearchReturnsBundleForAllAndTargetAndUnknownTarget()
    {
        var controller = CreateProvenanceController(new MockProvenanceAdapter());

        var allResult = Assert.IsType<ContentResult>(
            await controller.Search(null, CancellationToken.None));
        using var allJson = System.Text.Json.JsonDocument.Parse(allResult.Content!);
        Assert.Equal("Bundle", allJson.RootElement.GetProperty("resourceType").GetString());
        Assert.Equal(1, allJson.RootElement.GetProperty("total").GetInt32());

        var targetResult = Assert.IsType<ContentResult>(
            await controller.Search(
                "DiagnosticReport/diagnosticreport-test-009-100",
                CancellationToken.None));
        using var targetJson = System.Text.Json.JsonDocument.Parse(targetResult.Content!);
        Assert.Equal(1, targetJson.RootElement.GetProperty("total").GetInt32());
        Assert.Equal(
            "provenance-report-test-009-100",
            targetJson.RootElement.GetProperty("entry")[0]
                .GetProperty("resource").GetProperty("id").GetString());

        var noProvenanceResult = Assert.IsType<ContentResult>(
            await controller.Search(
                "DiagnosticReport/diagnosticreport-test-005-099",
                CancellationToken.None));
        using var noProvenanceJson = System.Text.Json.JsonDocument.Parse(noProvenanceResult.Content!);
        Assert.Equal(0, noProvenanceJson.RootElement.GetProperty("total").GetInt32());

        var unknownResult = Assert.IsType<ContentResult>(
            await controller.Search(
                "DiagnosticReport/unknown-report",
                CancellationToken.None));
        using var unknownJson = System.Text.Json.JsonDocument.Parse(unknownResult.Content!);
        Assert.Equal(0, unknownJson.RootElement.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task ProvenanceController_GetByIdAndDiagnosticReport_GetByIdReturnResources()
    {
        var adapter = new MockProvenanceAdapter();
        var controller = CreateProvenanceController(adapter);

        var provenanceResult = Assert.IsType<ContentResult>(
            await controller.GetById(
                "provenance-report-test-009-100",
                CancellationToken.None));
        using var provenanceJson = System.Text.Json.JsonDocument.Parse(provenanceResult.Content!);
        Assert.Equal("Provenance", provenanceJson.RootElement.GetProperty("resourceType").GetString());

        var reportAdapter = new MockDiagnosticReportAdapter();
        var reportController = new DiagnosticReportController(
            new DiagnosticReportService(reportAdapter));
        var reportContext = new DefaultHttpContext();
        reportContext.Request.Scheme = "http";
        reportContext.Request.Host = new HostString("localhost:5197");
        reportContext.Request.Path = "/DiagnosticReport/diagnosticreport-test-005-099";
        reportController.ControllerContext = new ControllerContext
        {
            HttpContext = reportContext
        };

        var reportResult = Assert.IsType<ContentResult>(
            await reportController.GetById(
                "diagnosticreport-test-005-099",
                CancellationToken.None));
        using var reportJson = System.Text.Json.JsonDocument.Parse(reportResult.Content!);
        var reportResource = reportJson.RootElement;
        Assert.Equal("DiagnosticReport", reportResource.GetProperty("resourceType").GetString());
        Assert.Equal("final", reportResource.GetProperty("status").GetString());
        Assert.Equal(
            "Organization/organization-003",
            reportResource.GetProperty("performer")[0].GetProperty("reference").GetString());
        Assert.Equal(
            "PractitionerRole/role-pathologist-001",
            reportResource.GetProperty("resultsInterpreter")[0].GetProperty("reference").GetString());
    }

    private static ProvenanceController CreateProvenanceController(MockProvenanceAdapter adapter)
    {
        var controller = new ProvenanceController(new ProvenanceService(adapter));
        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("localhost:5197");
        context.Request.Path = "/Provenance";
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = context
        };
        return controller;
    }

}
