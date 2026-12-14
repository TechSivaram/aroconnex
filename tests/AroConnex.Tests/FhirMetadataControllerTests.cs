
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using AroConnex.Api.Fhir;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AroConnex.Tests;

public sealed class FhirMetadataControllerTests
{
    private static readonly string[] ExpectedResources =
    [
        "Patient",
        "Encounter",
        "Practitioner",
        "PractitionerRole",
        "Organization",
        "Location",
        "HealthcareService",
        "Endpoint",
        "Condition",
        "Observation",
        "AllergyIntolerance",
        "Medication",
        "MedicationRequest",
        "MedicationStatement",
        "MedicationAdministration",
        "Procedure",
        "DiagnosticReport",
        "ServiceRequest",
        "Specimen",
        "CarePlan",
        "Goal",
        "CareTeam",
        "DocumentReference",
        "Composition",
        "Coverage",
        "Claim",
        "ExplanationOfBenefit"
    ];

    private static readonly Dictionary<string, string[]> ExpectedSearchParameters =
        new(StringComparer.Ordinal)
        {
            ["Patient"] =
            [
                "identifier:token"
            ],
            ["Encounter"] =
            [
                "identifier:token",
                "patient:reference",
                "status:token"
            ],
            ["Practitioner"] =
            [
                "identifier:token",
                "name:string",
                "active:token"
            ],
            ["PractitionerRole"] =
            [
                "practitioner:reference",
                "organization:reference",
                "specialty:token",
                "role:token",
                "active:token"
            ],
            ["Organization"] =
            [
                "identifier:token",
                "name:string",
                "type:token",
                "active:token"
            ],
            ["Location"] =
            [
                "identifier:token",
                "name:string",
                "status:token",
                "organization:reference",
                "partof:reference"
            ],
            ["HealthcareService"] =
            [
                "identifier:token",
                "name:string",
                "active:token",
                "organization:reference",
                "location:reference",
                "endpoint:reference",
                "service-type:token"
            ],
            ["Endpoint"] =
            [
                "identifier:token",
                "name:string",
                "status:token",
                "connection-type:token",
                "organization:reference"
            ],
            ["Condition"] =
            [
                "patient:reference",
                "encounter:reference",
                "clinical-status:token",
                "verification-status:token",
                "category:token",
                "code:token",
                "onset-date:date",
                "recorded-date:date"
            ],
            ["Observation"] =
            [
                "patient:reference",
                "encounter:reference",
                "category:token",
                "code:token",
                "status:token",
                "date:date",
                "subject:reference"
            ],
            ["AllergyIntolerance"] =
            [
                "patient:reference",
                "clinical-status:token",
                "verification-status:token",
                "type:token",
                "category:token",
                "criticality:token",
                "code:token",
                "onset:date"
            ],
            ["Medication"] =
            [
                "code:token",
                "form:token",
                "ingredient:reference",
                "ingredient-code:token",
                "manufacturer:reference",
                "status:token"
            ],
            ["MedicationRequest"] =
            [
                "patient:reference",
                "encounter:reference",
                "authoredon:date",
                "status:token",
                "intent:token",
                "category:token",
                "code:token",
                "requester:reference",
                "medication:reference",
                "subject:reference"
            ],
            ["MedicationStatement"] =
            [
                "patient:reference",
                "status:token",
                "medication:reference",
                "effective:date",
                "source:reference",
                "subject:reference",
                "category:token",
                "code:token"
            ],
            ["MedicationAdministration"] =
            [
                "patient:reference",
                "context:reference",
                "effective-time:date",
                "medication:reference",
                "status:token",
                "subject:reference",
                "request:reference",
                "performer:reference",
                "code:token"
            ],
            ["Procedure"] =
            [
                "patient:reference",
                "encounter:reference",
                "date:date",
                "status:token",
                "code:token",
                "category:token",
                "performer:reference"
            ],
            ["DiagnosticReport"] =
            [
                "patient:reference",
                "encounter:reference",
                "category:token",
                "code:token",
                "date:date",
                "issued:date",
                "status:token",
                "performer:reference",
                "result:reference",
                "specimen:reference"
            ],
            ["ServiceRequest"] =
            [
                "patient:reference",
                "encounter:reference",
                "authored:date",
                "status:token",
                "intent:token",
                "category:token",
                "code:token",
                "requester:reference",
                "performer:reference",
                "specimen:reference"
            ],
            ["Specimen"] =
            [
                "patient:reference",
                "subject:reference",
                "type:token",
                "status:token",
                "collected:date",
                "collector:reference",
                "parent:reference",
                "identifier:token",
                "accession:token"
            ],
            ["CarePlan"] =
            [
                "patient:reference",
                "subject:reference",
                "encounter:reference",
                "status:token",
                "intent:token",
                "category:token",
                "date:date",
                "goal:reference",
                "activity-code:token",
                "activity-date:date",
                "performer:reference",
                "part-of:reference"
            ],
            ["Goal"] =
            [
                "patient:reference",
                "subject:reference",
                "lifecycle-status:token",
                "achievement-status:token",
                "category:token",
                "target-date:date",
                "start-date:date"
            ],
            ["CareTeam"] =
            [
                "patient:reference",
                "subject:reference",
                "encounter:reference",
                "status:token",
                "category:token",
                "participant:reference",
                "date:date",
                "identifier:token"
            ],
            ["DocumentReference"] =
            [
                "identifier:token",
                "patient:reference",
                "subject:reference",
                "encounter:reference",
                "type:token",
                "category:token",
                "status:token",
                "date:date",
                "author:reference",
                "custodian:reference",
                "setting:token",
                "period:date",
                "facility:token",
                "relatesto:reference",
                "security-label:token"
            ],
            ["Composition"] =
            [
                "identifier:token",
                "patient:reference",
                "subject:reference",
                "encounter:reference",
                "date:date",
                "author:reference",
                "type:token",
                "category:token",
                "status:token",
                "title:string",
                "attester:reference",
                "custodian:reference",
                "section:token",
                "confidentiality:token",
                "entry:reference"
            ],
            ["Coverage"] =
            [
                "identifier:token",
                "patient:reference",
                "beneficiary:reference",
                "subscriber:reference",
                "policy-holder:reference",
                "payor:reference",
                "type:token",
                "status:token",
                "class-type:token",
                "class-value:string",
                "dependent:string"
            ],
            ["Claim"] =
            [
                "identifier:token",
                "patient:reference",
                "status:token",
                "use:token",
                "created:date",
                "insurer:reference",
                "provider:reference",
                "priority:token",
                "encounter:reference",
                "care-team:reference",
                "facility:reference",
                "item-udi:reference"
            ],
            ["ExplanationOfBenefit"] =
            [
                "identifier:token",
                "patient:reference",
                "status:token",
                "created:date",
                "provider:reference",
                "disposition:string",
                "care-team:reference",
                "facility:reference",
                "claim:reference",
                "encounter:reference"
            ]
        };

    [Fact]
    public void GetMetadata_ReturnsFhirR4CapabilityStatement()
    {
        var document = GetCapabilityStatement();

        Assert.Equal(
            "CapabilityStatement",
            document.RootElement.GetProperty("resourceType").GetString());

        Assert.Equal(
            "4.0.1",
            document.RootElement.GetProperty("fhirVersion").GetString());

        Assert.Equal(
            "active",
            document.RootElement.GetProperty("status").GetString());

        Assert.Equal(
            "instance",
            document.RootElement.GetProperty("kind").GetString());

        Assert.Contains(
            "json",
            document.RootElement.GetProperty("format")
                .EnumerateArray()
                .Select(x => x.GetString()));

        var software = document.RootElement.GetProperty("software");

        Assert.Equal("AroConnex", software.GetProperty("name").GetString());
        Assert.Equal("1.0.0", software.GetProperty("version").GetString());
    }

    [Fact]
    public void GetMetadata_AdvertisesExactlyTheExpectedResources()
    {
        var document = GetCapabilityStatement();

        var resources = GetResources(document);

        var actualResources = resources
            .Select(x => x.GetProperty("type").GetString()!)
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();

        var expectedResources = ExpectedResources
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expectedResources, actualResources);
        Assert.Equal(26, actualResources.Length);
    }

    [Fact]
    public void GetMetadata_AdvertisesExpectedInteractionsAndConditionalRead()
    {
        var document = GetCapabilityStatement();

        foreach (var resource in GetResources(document))
        {
            var resourceName = resource.GetProperty("type").GetString();

            Assert.False(string.IsNullOrWhiteSpace(resourceName));

            var interactions = resource
                .GetProperty("interaction")
                .EnumerateArray()
                .Select(x => x.GetProperty("code").GetString())
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(
                new[] { "create", "read", "search-type", "update" },
                interactions);

            Assert.Equal(
                "full-support",
                resource.GetProperty("conditionalRead").GetString());
        }
    }

    [Fact]
    public void GetMetadata_AdvertisesExpectedSearchParameters()
    {
        var document = GetCapabilityStatement();

        foreach (var resource in GetResources(document))
        {
            var resourceName = resource.GetProperty("type").GetString()!;

            Assert.True(
                ExpectedSearchParameters.ContainsKey(resourceName),
                $"Unexpected resource in CapabilityStatement: {resourceName}");

            var actualParameters = resource
                .GetProperty("searchParam")
                .EnumerateArray()
                .Select(parameter =>
                {
                    var name = parameter.GetProperty("name").GetString()!;
                    var type = parameter.GetProperty("type").GetString()!;

                    return $"{name}:{type}";
                })
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToArray();

            var expectedParameters = ExpectedSearchParameters[resourceName]
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(expectedParameters, actualParameters);

            foreach (var parameter in resource.GetProperty("searchParam").EnumerateArray())
            {
                var name = parameter.GetProperty("name").GetString()!;
                var definition = parameter.GetProperty("definition").GetString();
                var documentation = parameter.GetProperty("documentation").GetString();

                Assert.False(
                    string.IsNullOrWhiteSpace(definition),
                    $"{resourceName}.{name} has no search parameter definition.");

                Assert.StartsWith(
                    "http://hl7.org/fhir/SearchParameter/",
                    definition);

                Assert.False(
                    string.IsNullOrWhiteSpace(documentation),
                    $"{resourceName}.{name} has no search parameter documentation.");
            }
        }
    }

    [Fact]
    public void GetMetadata_ProvidesRestServerDocumentation()
    {
        var document = GetCapabilityStatement();

        var rest = Assert.Single(
            document.RootElement.GetProperty("rest").EnumerateArray());

        Assert.Equal(
            "server",
            rest.GetProperty("mode").GetString());

        var documentation = rest.GetProperty("documentation").GetString();

        Assert.False(string.IsNullOrWhiteSpace(documentation));

        Assert.Contains("_count", documentation);
        Assert.Contains("_page", documentation);
        Assert.Contains("If-None-Match", documentation);
        Assert.Contains("If-Modified-Since", documentation);
        Assert.Contains("Authentication and authorization", documentation);
    }

    [Fact]
    public void GetMetadata_ReturnsNotAcceptableForUnsupportedAcceptHeader()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Accept = "text/plain";

        var controller = new FhirMetadataController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = context
            }
        };

        var result = controller.GetMetadata();

        var content = Assert.IsType<ContentResult>(result);

        Assert.Equal(
            StatusCodes.Status406NotAcceptable,
            content.StatusCode);

        using var json = JsonDocument.Parse(content.Content!);

        Assert.Equal(
            "OperationOutcome",
            json.RootElement.GetProperty("resourceType").GetString());
    }

    private static JsonDocument GetCapabilityStatement()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Accept = "application/fhir+json";
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("localhost:5197");
        context.Request.Path = "/metadata";

        var controller = new FhirMetadataController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = context
            }
        };

        var result = controller.GetMetadata();

        var content = Assert.IsType<ContentResult>(result);

        Assert.Equal(
            StatusCodes.Status200OK,
            content.StatusCode);

        Assert.StartsWith(
            "application/fhir+json",
            content.ContentType);

        return JsonDocument.Parse(content.Content!);
    }

    private static JsonElement[] GetResources(JsonDocument document)
    {
        return document.RootElement
            .GetProperty("rest")
            .EnumerateArray()
            .SelectMany(rest => rest.GetProperty("resource").EnumerateArray())
            .ToArray();
    }
}
