# FHIR R4 Resource Implementation Status

Status reviewed: 2026-12-05

This inventory reports implemented API interactions and advertised search
parameters. CRUD support does not imply complete FHIR R4 conformance.

## Implemented resources

| Resource | Read | Search | Create | Update | Supported search parameters | Adapter | CapabilityStatement | Swagger | Automated test coverage | Known limitations |
|---|---|---|---|---|---|---|---|---|---|---|
| Patient | Yes | Yes | Yes | Yes | `identifier` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested | Identifier search only; Mock is in-memory. |
| Encounter | Yes | Yes | Yes | Yes | `identifier` (token), `patient` (reference), `status` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested | Only listed parameters are implemented; Mock is in-memory. |
| Practitioner | Yes | Yes | Yes | Yes | `identifier` (token), `name` (partial string), `active` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested | Name matching is case-insensitive substring matching; Mock is in-memory. |
| Organization | Yes | Yes | Yes | Yes | `identifier` (token), `name` (partial string), `type` (token), `active` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested | Only listed parameters are implemented; Mock is in-memory. |
| Location | Yes | Yes | Yes | Yes | `identifier` (token), `name` (partial string), `status` (token), `organization` (reference), `partof` (reference) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | No address, near, type, or other Location searches. |
| HealthcareService | Yes | Yes | Yes | Yes | `identifier` (token), `name` (partial string), `active` (token), `organization` (reference), `location` (reference), `endpoint` (reference), `service-type` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | No category, specialty, program, coverage-area, or other HealthcareService searches. |
| Endpoint | Yes | Yes | Yes | Yes | `identifier` (token), `name` (partial string), `status` (token), `connection-type` (token), `organization` (reference) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | No address, payload-type, or other Endpoint searches. |

## Planned resources

These resources have not been implemented. Interactions, search parameters,
adapters, CapabilityStatement entries, Swagger documentation, and test coverage
remain pending.

| Batch | Resource | Read | Search | Create | Update | Supported search parameters | Adapter | CapabilityStatement | Swagger | Automated test coverage | Known limitations |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 2 - Clinical data | Condition | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 2 - Clinical data | Observation | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 2 - Clinical data | AllergyIntolerance | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 3 - Medication management | Medication | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 3 - Medication management | MedicationRequest | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 3 - Medication management | MedicationStatement | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 3 - Medication management | MedicationAdministration | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 4 - Procedures and diagnostics | Procedure | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 4 - Procedures and diagnostics | DiagnosticReport | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 4 - Procedures and diagnostics | ServiceRequest | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 4 - Procedures and diagnostics | Specimen | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 5 - Care management | CarePlan | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 5 - Care management | Goal | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 5 - Care management | CareTeam | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 6 - Clinical documents | DocumentReference | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 6 - Clinical documents | Composition | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 7 - Insurance and financial | Coverage | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 7 - Insurance and financial | Claim | No | No | No | No | Not scoped | No | No | No | None | Not started. |
| 7 - Insurance and financial | ExplanationOfBenefit | No | No | No | No | Not scoped | No | No | No | None | Not started. |

## Cross-cutting limitations and search behavior

- The Mock adapters use in-memory collections; data is lost when the process
  stops.
- The REST adapter currently contains no concrete resource adapters. Resource
  operations are available through the Mock provider only.
- Batch 1 search accepts one value per parameter. Comma-separated OR lists,
  search modifiers, chained searches, `_include`, `_revinclude`, sorting, and
  paging are not implemented. Batch 1 controllers return an OperationOutcome
  for unknown query parameters and unsupported comma-separated values.
- String searches in the current Mock implementations use
  case-insensitive substring matching.
- Search results and CRUD operations do not perform terminology validation or
  cross-resource reference validation.
- This repository has no automated test project. The reported verification
  consists of runtime API smoke tests; these are not a substitute for a
  maintained automated conformance suite.
- Existing resource controllers have not been changed as part of Batch 1.
  Their handling of unrecognized query parameters is not uniform with the
  strict rejection implemented by the new Batch 1 controllers.
