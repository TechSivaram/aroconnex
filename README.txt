AroConnex JWT access-token validation patch

Files to overwrite:
  src/AroConnex.Api/Program.cs
  src/AroConnex.Api/AroConnex.Api.csproj
  src/AroConnex.Api/appsettings.json

IMPORTANT CONFIGURATION
1. AroConnex:Smart:Issuer must exactly match the `issuer` in the OIDC
   discovery document. The sample uses http://localhost:3000 as documented
   for this local project. Change it if your actual issuer differs.
2. AroConnex:Smart:Audience MUST be replaced with the audience value expected
   in the access token's `aud` claim. Do not assume this placeholder is valid.
   Decode a real access token locally to inspect `iss` and `aud`; do not share
   the token itself. Configure the identity provider's API/resource audience
   to match if necessary.
3. This config validates JWT access tokens using OIDC discovery and the JWKS
   signing keys. It does not validate opaque/reference tokens. Those require
   token introspection, if supported by the identity provider.
4. All endpoints require authentication by default. The existing SMART
   discovery endpoint and FHIR /metadata endpoint remain anonymous.

After replacing the audience value, run `dotnet restore` and `dotnet run`.
Requests without a valid Bearer token should receive HTTP 401.
