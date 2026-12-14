# AroConnex FHIR server correction: PractitionerRole and laboratory links

This change adds the missing FHIR R4 `PractitionerRole` resource to the existing
controller/service/adapter pattern. It does not add persistence or alter the
EHR-facing REST adapter architecture.

## Changes

- Added `PractitionerRole` read, search, create, and update endpoints.
- Added search support for `practitioner`, `organization`, `specialty`, `role`,
  and `active`.
- Added adapter contract, search criteria, service, in-memory mock adapter,
  and dependency-injection registrations.
- Added the resource and supported interactions/search parameters to the
  CapabilityStatement. The existing authorization convention automatically
  requires SMART resource scopes for the new controller:
  - read: `user/PractitionerRole.r`
  - search: `user/PractitionerRole.s`
  - create: `user/PractitionerRole.c`
  - update: `user/PractitionerRole.u`
- Added two synthetic diagnostic laboratories and synthetic laboratory
  practitioners/roles.
- Linked sample DiagnosticReports to a performing Organization, a
  PractitionerRole results interpreter, Specimen, Observation results, and
  ServiceRequest `basedOn` where the sample data has a matching request.
- Added synthetic specimens and linked synthetic DiagnosticReports to them.
- Added adapter/reference and CapabilityStatement tests.

## Important limitations

- Mock adapters are in-memory and data is lost on restart.
- Create/update do not validate that referenced resources exist. The mock
  fixtures are cross-linked, but production adapters must validate or resolve
  references through the EHR integration.
- This is not complete patient-compartment enforcement. Existing SMART scope
  handling requires trusted patient context for patient scopes, but downstream
  adapter filtering remains an integration responsibility.
- The environment used to prepare this archive did not have the .NET SDK, so
  `dotnet build` and `dotnet test` could not be executed. Run both against
  `AroConnex.slnx` before deployment.
