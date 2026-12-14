# AroConnex SMART authorization update

This is a patch containing only the files added or changed for the first SMART
scope-authorization increment. Extract it over the existing AroConnex solution
root, preserving the folder structure.

## Included

- JWT-authenticated resource endpoint scope policies applied automatically by
  controller/action convention.
- SMART `scope` and `scp` parsing, including space-delimited scopes and JSON
  array `scp` claims.
- `patient/`, `user/`, and `system/` contexts; resource-specific and `*`
  resource patterns; `c/r/u/d/s` interaction permissions.
- Required trusted patient-context claim for patient-context scopes.
- FHIR `OperationOutcome` responses for HTTP 401 and 403 authorization failures.
- Unit tests for wildcard, resource-specific, interaction, and patient-context
  scope behavior.

## Apply

Extract into the AroConnex solution root and overwrite `src/AroConnex.Api/Program.cs`
and `src/AroConnex.Api/appsettings.json` when prompted. New files will be added
under `Authorization`, `tests`, and `docs`.

## Important patient-context note

Patient-context scopes use the trusted `launch` claim (configurable as
`AroConnex:Authorization:PatientContextClaimType`). For `GET /Patient/{id}`,
the requested Patient ID must exactly match `launch`; a missing claim or mismatch
returns HTTP 403. The launch value must be issued by TSCloak only after the SMART
launch has been authorized.

This patch implements scope authorization and exact launch-to-ID matching for
Patient instance reads; it does not yet implement complete patient-compartment
filtering inside adapters. Before
using patient scopes against real clinical data, the adapters/downstream EHR
services must constrain reads, searches, creates, and updates to that patient.
See `docs/SMART-AUTHORIZATION.md`.

## Verify

```bash
dotnet test
```

The build/tests could not be executed in the preparation environment because
the .NET SDK is not installed there.


## Synthetic DiagnosticReport test data

See [docs/MOCK-DIAGNOSTIC-REPORT-TEST-DATA.md](docs/MOCK-DIAGNOSTIC-REPORT-TEST-DATA.md) for the 1,000 seeded reports, search/sort/paging behavior, API examples, and verification script (`scripts/verify-diagnostic-report-test-data.ps1`).
