# SMART on FHIR configuration discovery

AroConnex exposes the SMART App Launch discovery document at:

`GET /.well-known/smart-configuration`

The endpoint is public and reads the identity provider's OpenID Connect discovery document at:

`{AroConnex:Smart:Issuer}/.well-known/openid-configuration`

## Environment configuration

Set only the issuer per environment. The discovery document supplies the issuer's authorization, token, JWKS, registration, introspection, revocation and token-endpoint-authentication metadata when available.

Development (`appsettings.Development.json`):

```json
{
  "AroConnex": {
    "Smart": {
      "Issuer": "http://localhost:3000"
    }
  }
}
```

QA/production environment variables (ASP.NET Core double-underscore syntax):

```text
AroConnex__Smart__Issuer=https://identity.example.com
```

Do not put production issuer values in source-controlled settings files. Use the actual HTTPS issuer for each deployed environment. The configured issuer must exactly match the `issuer` value returned by the OIDC discovery document. HTTP is accepted only for loopback development addresses.

## SMART-specific settings

The following settings belong to AroConnex, not the identity provider, and must describe capabilities actually implemented by this FHIR server:

- `Capabilities`
- `ScopesSupported`
- `GrantTypesSupported`
- `ResponseTypesSupported`
- `CodeChallengeMethodsSupported`

Defaults advertise authorization-code flow, `code` response type and PKCE `S256`. The checked-in development configuration explicitly advertises the implemented OIDC and SMART v2 permission capabilities. Add or remove capabilities and scopes only when the associated launch and authorization behavior is implemented and tested.

The development configuration currently advertises `sso-openid-connect`, confidential symmetric/asymmetric client authentication, patient/user permission scopes, and SMART v2 permissions. It does not advertise EHR/standalone launch or Backend Services (`client_credentials`), because those workflows are not implemented by this FHIR API.

Optional settings:

- `TokenEndpointAuthMethodsSupported`: overrides the methods obtained from OIDC metadata. Leave unset to use provider metadata.
- `MetadataCacheSeconds`: OIDC discovery cache lifetime (60–86400 seconds; default 3600).

If issuer configuration is missing, discovery fails, required OIDC endpoints are missing, or the discovered issuer does not exactly match the configured issuer, the endpoint returns HTTP 503. It does not silently publish stale or fabricated endpoint URLs.

## Validation

Test locally:

```powershell
Invoke-RestMethod http://localhost:5197/.well-known/smart-configuration | ConvertTo-Json -Depth 10
```

The endpoint is discovery metadata only. It does not itself implement SMART launch, token validation, scope enforcement or patient-context authorization.
