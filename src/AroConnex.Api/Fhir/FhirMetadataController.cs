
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
                            ]
                        }
                    ]
                }
            ]
        };

        return FhirHttpResponses.Resource(capabilityStatement);
    }
}
