
using Hl7.Fhir.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace AroConnex.Api.Fhir;

[ApiController]
[AllowAnonymous]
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
                    Documentation = "AroConnex exposes FHIR R4 JSON REST endpoints. Search supports _count (default 20, maximum 100), the AroConnex-specific _page opaque offset token, and Patient supports _sort=name or _sort=-name; Observation and DiagnosticReport support _sort=date or _sort=-date. Sorting is applied after filtering and before paging; equal dates use the resource ID as a stable tie-breaker. The mock adapter evaluates searches in memory; database-side execution depends on a future persistence-backed adapter. Search responses include self, first, previous, next, and last links when applicable. Paging is stateless and does not provide a stable snapshot if upstream data changes between requests. Conditional reads support If-None-Match and If-Modified-Since when Last-Modified metadata is available. Resource endpoints require a valid JWT Bearer access token; the metadata endpoint is public.",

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
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "name",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Patient-name",
                                    Type = SearchParamType.String,
                                    Documentation = "Search by Patient name."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "gender",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Patient-gender",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Patient administrative gender."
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
                            Type = ResourceType.PractitionerRole.ToString(),
                            Interaction =
                            [
                                new CapabilityStatement.ResourceInteractionComponent { Code = CapabilityStatement.TypeRestfulInteraction.Read },
                                new CapabilityStatement.ResourceInteractionComponent { Code = CapabilityStatement.TypeRestfulInteraction.SearchType },
                                new CapabilityStatement.ResourceInteractionComponent { Code = CapabilityStatement.TypeRestfulInteraction.Create },
                                new CapabilityStatement.ResourceInteractionComponent { Code = CapabilityStatement.TypeRestfulInteraction.Update }
                            ],
                            SearchParam =
                            [
                                new CapabilityStatement.SearchParamComponent { Name = "practitioner", Definition = "http://hl7.org/fhir/SearchParameter/PractitionerRole-practitioner", Type = SearchParamType.Reference, Documentation = "Search by practitioner reference." },
                                new CapabilityStatement.SearchParamComponent { Name = "organization", Definition = "http://hl7.org/fhir/SearchParameter/PractitionerRole-organization", Type = SearchParamType.Reference, Documentation = "Search by organization reference." },
                                new CapabilityStatement.SearchParamComponent { Name = "specialty", Definition = "http://hl7.org/fhir/SearchParameter/PractitionerRole-specialty", Type = SearchParamType.Token, Documentation = "Search by specialty." },
                                new CapabilityStatement.SearchParamComponent { Name = "role", Definition = "http://hl7.org/fhir/SearchParameter/PractitionerRole-role", Type = SearchParamType.Token, Documentation = "Search by practitioner role code." },
                                new CapabilityStatement.SearchParamComponent { Name = "active", Definition = "http://hl7.org/fhir/SearchParameter/PractitionerRole-active", Type = SearchParamType.Token, Documentation = "Search by active status." }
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
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Location.ToString(),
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
                                    Definition = "http://hl7.org/fhir/SearchParameter/Location-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Location identifier token."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "name",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Location-name",
                                    Type = SearchParamType.String,
                                    Documentation = "Search by Location name."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Location-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Location status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "organization",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Location-organization",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by managing Organization reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "partof",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Location-partof",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by parent Location reference."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.HealthcareService.ToString(),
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
                                    Definition = "http://hl7.org/fhir/SearchParameter/HealthcareService-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by HealthcareService identifier token."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "name",
                                    Definition = "http://hl7.org/fhir/SearchParameter/HealthcareService-name",
                                    Type = SearchParamType.String,
                                    Documentation = "Search by HealthcareService name."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "active",
                                    Definition = "http://hl7.org/fhir/SearchParameter/HealthcareService-active",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by HealthcareService active status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "organization",
                                    Definition = "http://hl7.org/fhir/SearchParameter/HealthcareService-organization",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by providing Organization reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "location",
                                    Definition = "http://hl7.org/fhir/SearchParameter/HealthcareService-location",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Location reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "endpoint",
                                    Definition = "http://hl7.org/fhir/SearchParameter/HealthcareService-endpoint",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Endpoint reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "service-type",
                                    Definition = "http://hl7.org/fhir/SearchParameter/HealthcareService-service-type",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by service type coding."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Endpoint.ToString(),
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
                                    Definition = "http://hl7.org/fhir/SearchParameter/Endpoint-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Endpoint identifier token."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "name",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Endpoint-name",
                                    Type = SearchParamType.String,
                                    Documentation = "Search by Endpoint name."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Endpoint-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Endpoint status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "connection-type",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Endpoint-connection-type",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Endpoint connection type coding."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "organization",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Endpoint-organization",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by managing Organization reference."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Condition.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "encounter",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Condition-encounter",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "clinical-status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Condition-clinical-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Condition clinical status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "verification-status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Condition-verification-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Condition verification status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Condition-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Condition category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "code",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-code",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Condition code."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "onset-date",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Condition-onset-date",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by Condition onset date."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "recorded-date",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Condition-recorded-date",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by Condition recorded date."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Observation.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "encounter",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-encounter",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Observation-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Observation category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "code",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-code",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Observation code token; supports the :text modifier for case-insensitive substring matching across CodeableConcept.text and Coding.display."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Observation-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Observation status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "date",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-date",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by clinically relevant Observation time."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "subject",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Observation-subject",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by the resource the Observation is about."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.AllergyIntolerance.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "clinical-status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/AllergyIntolerance-clinical-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by AllergyIntolerance clinical status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "verification-status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/AllergyIntolerance-verification-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by AllergyIntolerance verification status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "type",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-type",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by AllergyIntolerance type."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/AllergyIntolerance-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by AllergyIntolerance category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "criticality",
                                    Definition = "http://hl7.org/fhir/SearchParameter/AllergyIntolerance-criticality",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by AllergyIntolerance criticality."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "code",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-code",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by allergen code."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "onset",
                                    Definition = "http://hl7.org/fhir/SearchParameter/AllergyIntolerance-onset",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by reaction onset date."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Medication.ToString(),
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
                                    Name = "code",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-code",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Medication code."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "form",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Medication-form",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Medication form."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "ingredient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Medication-ingredient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by referenced Medication or Substance ingredient."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "ingredient-code",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Medication-ingredient-code",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by coded Medication ingredient."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "manufacturer",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Medication-manufacturer",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by manufacturer Organization reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Medication-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Medication status."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.MedicationRequest.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "encounter",
                                    Definition = "http://hl7.org/fhir/SearchParameter/medications-encounter",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "authoredon",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationRequest-authoredon",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by the date the request was authored."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/medications-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by MedicationRequest status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "intent",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationRequest-intent",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by MedicationRequest intent."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationRequest-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by MedicationRequest category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "code",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-code",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by coded medication concept."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "requester",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationRequest-requester",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by requester reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "medication",
                                    Definition = "http://hl7.org/fhir/SearchParameter/medications-medication",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by referenced Medication."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "subject",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationRequest-subject",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by subject reference."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.MedicationStatement.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/medications-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by MedicationStatement status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "medication",
                                    Definition = "http://hl7.org/fhir/SearchParameter/medications-medication",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by referenced Medication."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "effective",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationStatement-effective",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by clinically relevant medication effective time."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "source",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationStatement-source",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by information source reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "subject",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationStatement-subject",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationStatement-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by MedicationStatement category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "code",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-code",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by coded medication concept."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.MedicationAdministration.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "context",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationAdministration-context",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter or EpisodeOfCare context."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "effective-time",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationAdministration-effective-time",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by medication administration effective time."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "medication",
                                    Definition = "http://hl7.org/fhir/SearchParameter/medications-medication",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by referenced Medication."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/medications-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by MedicationAdministration status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "subject",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationAdministration-subject",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "request",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationAdministration-request",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by MedicationRequest reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "performer",
                                    Definition = "http://hl7.org/fhir/SearchParameter/MedicationAdministration-performer",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by performer reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "code",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-code",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by coded medication concept."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Procedure.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "encounter",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-encounter",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter or EpisodeOfCare reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "date",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-date",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by the date or period the procedure was performed."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Procedure-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Procedure status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "code",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-code",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Procedure code."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Procedure-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Procedure category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "performer",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Procedure-performer",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by performer actor reference."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.DiagnosticReport.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "encounter",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-encounter",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter or EpisodeOfCare reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DiagnosticReport-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by DiagnosticReport category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "code",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-code",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by DiagnosticReport code."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "date",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-date",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by clinically relevant report time."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "issued",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DiagnosticReport-issued",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by the time the report version was issued."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DiagnosticReport-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by DiagnosticReport status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "performer",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DiagnosticReport-performer",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by diagnostic service performer."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "result",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DiagnosticReport-result",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Observation result reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "specimen",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DiagnosticReport-specimen",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Specimen reference."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.ServiceRequest.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "encounter",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-encounter",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter or EpisodeOfCare reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "authored",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ServiceRequest-authored",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by the date the request was authored."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ServiceRequest-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by ServiceRequest status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "intent",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ServiceRequest-intent",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by ServiceRequest intent."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ServiceRequest-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by ServiceRequest category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "code",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-code",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by ServiceRequest code."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "requester",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ServiceRequest-requester",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by requester reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "performer",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ServiceRequest-performer",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by requested performer reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "specimen",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ServiceRequest-specimen",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Specimen reference."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Specimen.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Specimen-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "subject",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Specimen-subject",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by specimen subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "type",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Specimen-type",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by specimen type."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Specimen-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Specimen status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "collected",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Specimen-collected",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by specimen collection time."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "collector",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Specimen-collector",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by specimen collector."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "parent",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Specimen-parent",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by parent Specimen reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "identifier",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Specimen-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by external specimen identifier."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "accession",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Specimen-accession",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by laboratory accession identifier."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.CarePlan.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "subject",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CarePlan-subject",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient or Group subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "encounter",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CarePlan-encounter",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CarePlan-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by CarePlan status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "intent",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CarePlan-intent",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by CarePlan intent."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CarePlan-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by CarePlan category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "date",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-date",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by the CarePlan period."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "goal",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CarePlan-goal",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Goal reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "activity-code",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CarePlan-activity-code",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by inline activity code."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "activity-date",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CarePlan-activity-date",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by scheduled activity date."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "performer",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CarePlan-performer",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by activity performer."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "part-of",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CarePlan-part-of",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by parent CarePlan reference."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Goal.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "subject",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Goal-subject",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient, Group, or Organization subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "lifecycle-status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Goal-lifecycle-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Goal lifecycle status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "achievement-status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Goal-achievement-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Goal achievement status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Goal-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Goal category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "target-date",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Goal-target-date",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by Goal target date."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "start-date",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Goal-start-date",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by Goal start date."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.CareTeam.ToString(),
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
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "subject",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CareTeam-subject",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient or Group subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "encounter",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CareTeam-encounter",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CareTeam-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by CareTeam status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CareTeam-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by CareTeam category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "participant",
                                    Definition = "http://hl7.org/fhir/SearchParameter/CareTeam-participant",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by care team participant."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "date",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-date",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by the CareTeam period."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "identifier",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by CareTeam identifier."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.DocumentReference.ToString(),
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
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by DocumentReference identifier."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "subject",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DocumentReference-subject",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by permitted DocumentReference subject."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "encounter",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-encounter",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter or EpisodeOfCare context."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "type",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-type",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by document type."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DocumentReference-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by document category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DocumentReference-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by DocumentReference status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "date",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DocumentReference-date",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by document reference date."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "author",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DocumentReference-author",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by permitted document author."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "custodian",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DocumentReference-custodian",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Organization custodian."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "setting",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DocumentReference-setting",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by practice setting."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "period",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DocumentReference-period",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by document context period."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "facility",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DocumentReference-facility",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by facility type."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "relatesto",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DocumentReference-relatesto",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by related DocumentReference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "security-label",
                                    Definition = "http://hl7.org/fhir/SearchParameter/DocumentReference-security-label",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by document security label."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Composition.ToString(),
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
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Composition identifier."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Patient subject reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "subject",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Composition-subject",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Composition subject."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "encounter",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-encounter",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter or EpisodeOfCare."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "date",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-date",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by Composition date."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "author",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Composition-author",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by permitted Composition author."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "type",
                                    Definition = "http://hl7.org/fhir/SearchParameter/clinical-type",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Composition type."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "category",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Composition-category",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Composition category."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Composition-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Composition status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "title",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Composition-title",
                                    Type = SearchParamType.String,
                                    Documentation = "Search by Composition title prefix."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "attester",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Composition-attester",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by permitted Composition attester."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "custodian",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Composition-custodian",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Organization custodian."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "section",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Composition-section",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by section code."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "confidentiality",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Composition-confidentiality",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by confidentiality classification."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "entry",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Composition-entry",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by section entry resource."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Coverage.ToString(),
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
                                    Definition = "http://hl7.org/fhir/SearchParameter/Coverage-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Coverage identifier."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Coverage-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Coverage beneficiary as a Patient."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "beneficiary",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Coverage-beneficiary",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Coverage beneficiary."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "subscriber",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Coverage-subscriber",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Coverage subscriber."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "policy-holder",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Coverage-policy-holder",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Coverage policy holder."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "payor",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Coverage-payor",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Coverage payor."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "type",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Coverage-type",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Coverage type."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Coverage-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Coverage financial resource status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "class-type",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Coverage-class-type",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Coverage class type."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "class-value",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Coverage-class-value",
                                    Type = SearchParamType.String,
                                    Documentation = "Search by Coverage class value prefix."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "dependent",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Coverage-dependent",
                                    Type = SearchParamType.String,
                                    Documentation = "Search by Coverage dependent number prefix."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.Claim.ToString(),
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
                                    Definition = "http://hl7.org/fhir/SearchParameter/Claim-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Claim identifier."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Claim-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Claim patient."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Claim-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Claim financial resource status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "use",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Claim-use",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Claim use."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "created",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Claim-created",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by Claim creation date."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "insurer",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Claim-insurer",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Claim insurer Organization."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "provider",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Claim-provider",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Claim provider."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "priority",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Claim-priority",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by Claim processing priority."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "encounter",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Claim-encounter",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter associated with a Claim item."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "care-team",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Claim-care-team",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Claim care-team provider."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "facility",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Claim-facility",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Claim facility Location."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "item-udi",
                                    Definition = "http://hl7.org/fhir/SearchParameter/Claim-item-udi",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Device referenced as a Claim item UDI."
                                }
                            ]
                        },
                        new CapabilityStatement.ResourceComponent
                        {
                            Type = ResourceType.ExplanationOfBenefit.ToString(),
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
                                    Definition = "http://hl7.org/fhir/SearchParameter/ExplanationOfBenefit-identifier",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by ExplanationOfBenefit identifier."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "patient",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ExplanationOfBenefit-patient",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by ExplanationOfBenefit patient."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "status",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ExplanationOfBenefit-status",
                                    Type = SearchParamType.Token,
                                    Documentation = "Search by ExplanationOfBenefit financial resource status."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "created",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ExplanationOfBenefit-created",
                                    Type = SearchParamType.Date,
                                    Documentation = "Search by ExplanationOfBenefit creation date."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "provider",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ExplanationOfBenefit-provider",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by ExplanationOfBenefit provider."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "disposition",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ExplanationOfBenefit-disposition",
                                    Type = SearchParamType.String,
                                    Documentation = "Search by ExplanationOfBenefit disposition prefix."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "care-team",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ExplanationOfBenefit-care-team",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by ExplanationOfBenefit care-team provider."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "facility",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ExplanationOfBenefit-facility",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by ExplanationOfBenefit facility Location."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "claim",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ExplanationOfBenefit-claim",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Claim reference."
                                },
                                new CapabilityStatement.SearchParamComponent
                                {
                                    Name = "encounter",
                                    Definition = "http://hl7.org/fhir/SearchParameter/ExplanationOfBenefit-encounter",
                                    Type = SearchParamType.Reference,
                                    Documentation = "Search by Encounter associated with an ExplanationOfBenefit item."
                                }
                            ]
                        }
                    ]
                }
            ]
        };

        // Every resource uses the shared response helper, which implements
        // conditional GET handling with ETag and Last-Modified headers.
        foreach (var resource in capabilityStatement.Rest.SelectMany(rest => rest.Resource))
        {
            resource.ConditionalRead = CapabilityStatement.ConditionalReadStatus.FullSupport;
        }

        return FhirHttpResponses.Resource(capabilityStatement);
    }
}
