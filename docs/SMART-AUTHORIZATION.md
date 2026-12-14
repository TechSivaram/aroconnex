# SMART on FHIR authorization

AroConnex validates JWT access tokens with the configured OIDC issuer/JWKS and
FHIR audience, then evaluates SMART v2 resource scopes for each resource
interaction.

## Scope evaluation

The API reads space-delimited `scope` claims and also accepts `scp` claims
(including a JSON string array). It recognizes SMART context prefixes
`patient/`, `user/` and `system/`, resource wildcards, and compact interaction
permissions:

- `r`: instance read (`GET /Resource/{id}`)
- `s`: search (`GET /Resource`)
- `c`: create (`POST /Resource`)
- `u`: update (`PUT /Resource/{id}`)
- `d`: delete (`DELETE /Resource/{id}`), when a delete endpoint exists

Examples: `patient/*.rs`, `patient/Observation.rs`, `user/Encounter.rs`, `user/PractitionerRole.rs`.

Every non-public FHIR resource action receives a scope policy automatically
from its controller resource name and HTTP method. SMART discovery and FHIR
metadata remain anonymous. A valid JWT without a sufficient scope receives
HTTP 403 with a FHIR `OperationOutcome`; missing/invalid authentication
receives HTTP 401 with a FHIR `OperationOutcome`.

## Patient launch context

Patient-context scopes use the trusted `launch` claim from the validated
access token. Configure the claim name with:

```json
{
  "AroConnex": {
    "Authorization": {
      "PatientContextClaimType": "launch"
    }
  }
}
```

For `GET /Patient/{id}`, AroConnex requires the route Patient ID to exactly
match the `launch` claim. A missing launch claim or a different Patient ID is
denied with HTTP 403. The launch value is trusted only because it is carried
in an access token whose signature, issuer, audience, and lifetime have been
validated; it must be issued by the trusted authorization server after the
SMART launch has been authorized. AroConnex must not accept launch or patient
identity from a client-controlled query parameter or header.

This deployment assumes the trusted TSCloak `launch` value is the same patient
identifier used by AroVista. If that invariant changes, a trusted mapping layer
will be required rather than treating an opaque launch handle as a Patient ID.

## Compartment enforcement boundary

Scope evaluation and launch-context matching for Patient reads are not, by themselves,
complete patient-compartment enforcement. The current adapter contracts do not
yet accept a patient-context constraint, and the REST adapter implementations
are not present. Before using patient scopes with real clinical data, each
adapter/downstream EHR integration must constrain searches and instance
reads/writes to the authorized patient context. Do not treat this first
authorization increment as production-ready patient compartment isolation.

## Current advertised scopes

The SMART configuration advertises patient/user read-search and create-update
wildcard scopes. The new PractitionerRole endpoint uses the same automatic
resource-scope convention: instance reads require `user/PractitionerRole.r`,
search requires `user/PractitionerRole.s`, create requires `.c`, and update
requires `.u` (or equivalent patient-context scopes when the trusted patient
claim is present). It does not advertise system scopes or delete permissions.
System scopes are recognized by the authorization handler if a trusted token
contains them, but SMART Backend Services/client-credentials support is not
currently implemented or advertised.
