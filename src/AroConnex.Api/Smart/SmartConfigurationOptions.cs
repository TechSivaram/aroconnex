namespace AroConnex.Api.Smart;

public sealed class SmartConfigurationOptions
{
    public const string SectionName = "AroConnex:Smart";

    /// <summary>The exact issuer identifier configured by the identity provider.</summary>
    public string? Issuer { get; set; }

    /// <summary>SMART capabilities actually implemented by this FHIR server.</summary>
    public string[] Capabilities { get; set; } = [];

    /// <summary>SMART scopes actually supported by this FHIR server.</summary>
    public string[] ScopesSupported { get; set; } = [];

    /// <summary>OAuth grant types AroConnex supports, intersected with provider support.</summary>
    public string[] GrantTypesSupported { get; set; } = ["authorization_code"];

    /// <summary>OAuth response types AroConnex supports, intersected with provider support.</summary>
    public string[] ResponseTypesSupported { get; set; } = ["code"];

    /// <summary>PKCE methods AroConnex supports, intersected with provider support. SMART requires S256.</summary>
    public string[] CodeChallengeMethodsSupported { get; set; } = ["S256"];

    /// <summary>Optional allow-list of token endpoint client authentication methods. When empty, use the SMART-compatible provider methods.</summary>
    public string[] TokenEndpointAuthMethodsSupported { get; set; } = [];

    /// <summary>Optional AroConnex application-access management endpoint.</summary>
    public string? ManagementEndpoint { get; set; }

    /// <summary>Metadata cache lifetime in seconds. Defaults to one hour.</summary>
    public int MetadataCacheSeconds { get; set; } = 3600;
}
