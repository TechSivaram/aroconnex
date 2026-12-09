using Microsoft.AspNetCore.Authorization;

namespace AroConnex.Api.Authorization;

public sealed record FhirScopeRequirement(
    string ResourceType,
    string Interaction) : IAuthorizationRequirement;
