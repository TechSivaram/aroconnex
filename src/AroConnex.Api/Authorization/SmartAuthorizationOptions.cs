namespace AroConnex.Api.Authorization;

public sealed class SmartAuthorizationOptions
{
    public const string SectionName = "AroConnex:Authorization";

    /// <summary>
    /// Claim containing the patient selected during SMART patient launch.
    /// This claim must be issued by the trusted authorization server; do not
    /// derive it from a client-controlled request header or query parameter.
    /// </summary>
    public string PatientContextClaimType { get; set; } = "patient";
}
