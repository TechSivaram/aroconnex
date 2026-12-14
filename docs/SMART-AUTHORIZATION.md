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

Patient-context scopes require a trusted `patient` claim in the validated
access-token principal. Configure a different claim name with:

```json
{
  "AroConnex": {
    "Authorization": {
      "PatientContextClaimType": "patient"
    }
  }
}
```

The claim must be issued by the trusted authorization server. AroConnex must
not accept patient identity from a client-controlled query parameter or header.
The sample TScloak access token used during development has
`patient/*.rs` and `launch/patient`, but its decoded JWT payload did not contain
a `patient` claim. It will therefore correctly receive HTTP 403 for
patient-context operations until TScloak issues that context claim in the
access token (or an equivalent trusted server-side context lookup is added).

## Compartment enforcement boundary

Scope evaluation and presence of patient context are not, by themselves,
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
