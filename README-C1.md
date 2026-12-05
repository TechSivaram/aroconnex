# AroConnex Batch C1 — FHIR R4 resource validation

## Included changes

- Adds a scoped `FhirResourceValidator` using Firely FHIR R4 validation 3.7.0.
- Loads the local core R4 definitions from `specification.zip` in the application output directory.
- Uses Firely's local core terminology service.
- Adds a global MVC action filter for POST and PUT actions. It validates successfully parsed resources before the existing controller action runs.
- Preserves existing controller parsing and adapter/service logic. Malformed JSON and wrong resource types continue through the existing controller parsing path.
- Returns the Firely-produced `OperationOutcome` with HTTP 400 when validation reports error/fatal issues.
- Registers validator and filter as scoped services because Firely documents that Validator and its resolver instances are not thread-safe.

## Important validation scope

The implementation invokes Firely's profile validator against the core R4 resource definitions. Resources that declare `meta.profile` may also be checked against those declared profiles when the profile definitions are resolvable. This batch does not install or configure US Core or another implementation guide. Terminology validation is backed by Firely's local core terminology service; external terminology systems and complete terminology coverage are not claimed.

## Build and runtime verification required

This source package was assembled from the latest supplied Batch B archive and the package versions confirmed in the user's local project. It has not been compiled in the user's Windows/.NET environment. Run:

```powershell
dotnet restore AroConnex.slnx
dotnet clean AroConnex.slnx
dotnet build AroConnex.slnx
```

Then test at least:

1. A valid Patient create returns 201 and reaches the adapter.
2. An Observation missing required `status` is rejected with HTTP 400 and an `OperationOutcome`.
3. A valid Patient update succeeds.
4. An invalid Patient update is rejected and does not reach the adapter.
5. A malformed JSON request still returns the existing parse error response.
6. A resource type that does not match the controller route still returns the existing type-mismatch response.
7. Confirm `specification.zip` is present in `src/AroConnex.Api/bin/Debug/net10.0` after build and in the published output.

Do not commit this batch until build and runtime checks pass.
