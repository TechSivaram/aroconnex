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

The provided TScloak JWT has `patient/*.rs` but no `patient` claim. This patch
requires a trusted patient claim (configurable as
`AroConnex:Authorization:PatientContextClaimType`) and will return 403 until
TScloak issues that claim in the access token or an equivalent trusted
server-side context lookup is implemented.

This patch implements scope authorization and checks for patient context; it
does not yet implement patient-compartment filtering inside adapters. Before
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
