using AroConnex.Adapter.Abstractions;
using AroConnex.Adapter.Mock;
using Xunit;

namespace AroConnex.Tests;

public sealed class PractitionerRoleTests
{
    [Fact]
    public async Task MockAdapter_SeedsRolesLinkedToPractitionersAndOrganizations()
    {
        var adapter = new MockPractitionerRoleAdapter();
        var roles = await adapter.SearchAsync();
        Assert.Equal(3, roles.Count);
        Assert.All(roles, role =>
        {
            Assert.StartsWith("Practitioner/", role.Practitioner?.Reference);
            Assert.StartsWith("Organization/", role.Organization?.Reference);
            Assert.NotEmpty(role.Code);
            Assert.NotEmpty(role.Specialty);
        });
    }

    [Fact]
    public async Task MockAdapter_SearchesByPractitionerOrganizationAndRole()
    {
        var adapter = new MockPractitionerRoleAdapter();
        var roles = await adapter.SearchAsync(new PractitionerRoleSearchCriteria(
            Practitioner: "Practitioner/practitioner-005",
            Organization: "Organization/organization-003",
            Role: "pathologist",
            Active: true));
        Assert.Single(roles);
        Assert.Equal("role-pathologist-001", roles.Single().Id);
    }

    [Fact]
    public async Task DiagnosticReports_IncludeLaboratoryAndInterpreterReferences()
    {
        var reports = await new MockDiagnosticReportAdapter().SearchAsync();
        var linked = Assert.Single(reports.Where(r => r.Id == "diagnosticreport-001"));
        Assert.Contains(linked.Performer, r => r.Reference == "Organization/organization-003");
        Assert.Contains(linked.ResultsInterpreter, r => r.Reference == "PractitionerRole/role-pathologist-001");
        Assert.Contains(linked.Specimen, r => r.Reference == "Specimen/specimen-001");
        Assert.Contains(linked.Result, r => r.Reference == "Observation/observation-001");
        Assert.Contains(linked.BasedOn, r => r.Reference == "ServiceRequest/servicerequest-001");
    }
    [Fact]
    public async Task SyntheticReports_LinkToExistingSpecimensAndLaboratoryRoles()
    {
        var reports = await new MockDiagnosticReportAdapter().SearchAsync();
        var report = Assert.Single(reports.Where(r => r.Id == "diagnosticreport-test-001-001"));
        Assert.Contains(report.Performer, r => r.Reference == "Organization/organization-003");
        Assert.Contains(report.ResultsInterpreter, r => r.Reference == "PractitionerRole/role-pathologist-001");
        Assert.Contains(report.Specimen, r => r.Reference == "Specimen/specimen-test-001");
        var specimen = await new MockSpecimenAdapter().GetByIdAsync("specimen-test-001");
        Assert.Equal("Patient/patient-test-001", specimen?.Subject?.Reference);
    }

}
