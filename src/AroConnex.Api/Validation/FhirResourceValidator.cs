
using Firely.Fhir.Validation;
using Hl7.Fhir.Model;
using Hl7.Fhir.Specification.Source;
using Hl7.Fhir.Specification.Terminology;

namespace AroConnex.Api.Validation;

/// <summary>
/// Performs FHIR R4 instance validation using the locally deployed
/// core specification archive.
/// </summary>
public sealed class FhirResourceValidator
{
    private readonly Validator _validator;

    public FhirResourceValidator()
    {
        var specificationPath = Path.Combine(
            AppContext.BaseDirectory,
            "specification.zip");

        if (!File.Exists(specificationPath))
        {
            throw new FileNotFoundException(
                $"FHIR R4 specification archive was not found: {specificationPath}",
                specificationPath);
        }

        var resourceResolver = new ZipSource(specificationPath);

        var terminologyService = LocalTerminologyService.CreateDefaultForCore(
            resourceResolver,
            new ValueSetExpanderSettings());

        _validator = new Validator(
            resourceResolver,
            terminologyService);
    }

    public OperationOutcome Validate(Resource resource)
    {
        ArgumentNullException.ThrowIfNull(resource);

        return _validator.Validate(resource);
    }
}
