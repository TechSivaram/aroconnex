
using Hl7.Fhir.Model;
using Microsoft.AspNetCore.Mvc;

namespace AroConnex.Api.Fhir;

[ApiController]
[Route("metadata")]
public class FhirMetadataController : ControllerBase
{
    [HttpGet]
    [Produces("application/fhir+json")]
    [ProducesResponseType(typeof(CapabilityStatement), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OperationOutcome), StatusCodes.Status406NotAcceptable)]
    public IActionResult GetMetadata()
    {
        if (!FhirHttpResponses.AcceptsFhirJson(Request))
            return FhirHttpResponses.Outcome(
                OperationOutcome.IssueType.NotSupported,
                "The requested response format is not supported.",
                StatusCodes.Status406NotAcceptable);

        var capabilityStatement = new CapabilityStatement
        {
            Status = PublicationStatus.Active,
            Date = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd"),
            Kind = CapabilityStatementKind.Instance,

            Software = new CapabilityStatement.SoftwareComponent
            {
                Name = "AroConnex",
                Version = "1.0.0"
            },

            Implementation = new CapabilityStatement.ImplementationComponent
            {
                Description = "AroConnex FHIR Interoperability API"
            },

            FhirVersion = FHIRVersion.N4_0_1,
            Format = new[] { "json" },

            Rest = [
                new CapabilityStatement.RestComponent
                {
                    Mode = CapabilityStatement.RestfulCapabilityMode.Server,

                    Resource =
                    [
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Patient.ToString(),

                            Interaction =
                            [
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.Read
                                },
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.SearchType
                                },
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.Create
                                },
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.Update
                                }
                            ],

                            SearchParam =
                            [
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "identifier",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Patient-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Patient identifier token."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Encounter.ToString(),

                            Interaction =
                            [
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.Read
                                },
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.SearchType
                                },
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.Create
                                },
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.Update
                                }
                            ],

                            SearchParam =
                            [
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "identifier",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Encounter-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Encounter identifier token."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Encounter-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Encounter-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Encounter status."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Practitioner.ToString(),

                            Interaction =
                            [
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.Read
                                },
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.SearchType
                                },
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.Create
                                },
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.Update
                                }
                            ],

                            SearchParam =
                            [
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "identifier",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Practitioner-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Practitioner identifier token."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "name",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Practitioner-name",
                                    Type = SearchParamType.String,
                                    Documentation = "Search by Practitioner name."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "active",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Practitioner-active",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Practitioner active status."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Organization.ToString(),

                            Interaction =
                            [
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.Read
                                },
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.SearchType
                                },
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.Create
                                },
                                new CapabilityStatement.ResourceInteractionComponent
                                {
                                    Code = CapabilityStatement.TypeRestfulInteraction.Update
                                }
                            ],

                            SearchParam =
                            [
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "identifier",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Organization-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Organization identifier token."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "name",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Organization-name",
                                    Type = SearchParamType.String,
                                    Documentation = "Search by Organization name."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "type",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Organization-type",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Organization type token."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "active",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Organization-active",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Organization active status."
                                }
                            ]
                        }
                    ]
                }
            ]
        };

        return FhirHttpResponses.Resource(capabilityStatement);
    }
}
