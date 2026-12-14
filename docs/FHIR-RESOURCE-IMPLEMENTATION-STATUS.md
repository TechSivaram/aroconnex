# FHIR R4 Resource Implementation Status

Status reviewed: 2026-12-14

This inventory reports implemented API interactions and advertised search
parameters. CRUD support does not imply complete FHIR R4 conformance. The repository
contains an automated test project; individual coverage varies by resource.

## Implemented resources

| Resource | Read | Search | Create | Update | Supported search parameters | Adapter | CapabilityStatement | Swagger | Automated test coverage | Known limitations |
|---|---|---|---|---|---|---|---|---|---|---|
| Patient | Yes | Yes | Yes | Yes | `identifier` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested | Identifier search only; Mock is in-memory. |
| Encounter | Yes | Yes | Yes | Yes | `identifier` (token), `patient` (reference), `status` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested | Only listed parameters are implemented; Mock is in-memory. |
| Practitioner | Yes | Yes | Yes | Yes | `identifier` (token), `name` (partial string), `active` (token) | Mock | Yes | Yes | Existing automated tests; mock seeds clinical and laboratory personnel | Name matching is case-insensitive substring matching; Mock is in-memory. |
| PractitionerRole | Yes | Yes | Yes | Yes | `practitioner` (reference), `organization` (reference), `specialty` (token), `role` (token), `active` (token) | Mock | Yes | Yes | Adapter and metadata tests added in this change | In-memory mock only; reference existence is not enforced at write time. |
| Organization | Yes | Yes | Yes | Yes | `identifier` (token), `name` (partial string), `type` (token), `active` (token) | Mock | Yes | Yes | Existing automated tests | Mock includes two synthetic diagnostic laboratories; in-memory only. |
| Location | Yes | Yes | Yes | Yes | `identifier` (token), `name` (partial string), `status` (token), `organization` (reference), `partof` (reference) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | No address, near, type, or other Location searches. |
| HealthcareService | Yes | Yes | Yes | Yes | `identifier` (token), `name` (partial string), `active` (token), `organization` (reference), `location` (reference), `endpoint` (reference), `service-type` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | No category, specialty, program, coverage-area, or other HealthcareService searches. |
| Endpoint | Yes | Yes | Yes | Yes | `identifier` (token), `name` (partial string), `status` (token), `connection-type` (token), `organization` (reference) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | No address, payload-type, or other Endpoint searches. |
| Condition | Yes | Yes | Yes | Yes | `patient` (reference), `encounter` (reference), `clinical-status` (token), `verification-status` (token), `category` (token), `code` (token), `onset-date` (date), `recorded-date` (date) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | FHIR date prefixes supported except `ap`; onset search supports dateTime and Period. |
| Observation | Yes | Yes | Yes | Yes | `patient` (reference), `encounter` (reference), `category` (token), `code` (token), `status` (token), `date` (date), `subject` (reference) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | FHIR date prefixes supported except `ap`; effective date search supports dateTime, instant, Period, and Timing.event values. |
| AllergyIntolerance | Yes | Yes | Yes | Yes | `patient` (reference), `clinical-status` (token), `verification-status` (token), `type` (token), `category` (token), `criticality` (token), `code` (token), `onset` (date) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `onset` searches `reaction.onset` per the R4 definition; FHIR date prefix `ap` is unsupported. |
| Medication | Yes | Yes | Yes | Yes | `code` (token), `form` (token), `ingredient` (reference), `ingredient-code` (token), `manufacturer` (reference), `status` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `ingredient` searches Reference-valued items; `ingredient-code` searches CodeableConcept-valued items. Mock is in-memory. |
| MedicationRequest | Yes | Yes | Yes | Yes | `patient` (reference), `encounter` (reference), `authoredon` (date), `status` (token), `intent` (token), `category` (token), `code` (token), `requester` (reference), `medication` (reference), `subject` (reference) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `code` searches inline medication CodeableConcepts; `medication` searches Medication references. Date prefix `ap` is unsupported. |
| MedicationStatement | Yes | Yes | Yes | Yes | `patient` (reference), `status` (token), `medication` (reference), `effective` (date), `source` (reference), `subject` (reference), `category` (token), `code` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `effective` is the R4 date parameter (`date` is not defined); code searches inline medication CodeableConcepts. Date prefix `ap` is unsupported. |
| MedicationAdministration | Yes | Yes | Yes | Yes | `patient` (reference), `context` (reference), `effective-time` (date), `medication` (reference), `status` (token), `subject` (reference), `request` (reference), `performer` (reference), `code` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `code` searches inline medication CodeableConcepts; `medication` searches Medication references. Date prefix `ap` is unsupported. |
| Procedure | Yes | Yes | Yes | Yes | `patient` (reference), `encounter` (reference), `date` (date), `status` (token), `code` (token), `category` (token), `performer` (reference) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | Date search matches performed dateTime/Period only; date prefix `ap` and other unsupported search features are rejected. |
| DiagnosticReport | Yes | Yes | Yes | Yes | `patient` (reference), `encounter` (reference), `category` (token), `code` (token), `date` (date), `issued` (date), `status` (token), `performer` (reference), `result` (reference), `specimen` (reference) | Mock | Yes | Yes | Linked-resource tests added in this change | Mock reports link laboratory performer, interpreter role, specimen, and results; basedOn is populated for original sample reports.
| ServiceRequest | Yes | Yes | Yes | Yes | `patient` (reference), `encounter` (reference), `authored` (date), `status` (token), `intent` (token), `category` (token), `code` (token), `requester` (reference), `performer` (reference), `specimen` (reference) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `authored` supports the authoredOn dateTime; date prefix `ap` and other unsupported search features are rejected. |
| Specimen | Yes | Yes | Yes | Yes | `patient` (reference), `subject` (reference), `type` (token), `status` (token), `collected` (date), `collector` (reference), `parent` (reference), `identifier` (token), `accession` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `collected` matches collection dateTime/Period; date prefix `ap` and other unsupported search features are rejected. |
| CarePlan | Yes | Yes | Yes | Yes | `patient` (reference), `subject` (reference), `encounter` (reference), `status` (token), `intent` (token), `category` (token), `date` (date), `goal` (reference), `activity-code` (token), `activity-date` (date), `performer` (reference), `part-of` (reference) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `date` matches period; `activity-date` matches scheduled dateTime/Period and Timing.event only; prefix `ap` is unsupported. `period` is not an R4 search parameter. |
| Goal | Yes | Yes | Yes | Yes | `patient` (reference), `subject` (reference), `lifecycle-status` (token), `achievement-status` (token), `category` (token), `target-date` (date), `start-date` (date) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `target-date` matches dueDate, not dueDuration; prefix `ap` is unsupported. `description` and `status-date` are not R4 search parameters. |
| CareTeam | Yes | Yes | Yes | Yes | `patient` (reference), `subject` (reference), `encounter` (reference), `status` (token), `category` (token), `participant` (reference), `date` (date), `identifier` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `date` matches CareTeam.period; `name` is not an R4 search parameter; prefix `ap` is unsupported. |
| DocumentReference | Yes | Yes | Yes | Yes | `identifier` (token), `patient` (reference), `subject` (reference), `encounter` (reference), `type` (token), `category` (token), `status` (token), `date` (date), `author` (reference), `custodian` (reference), `setting` (token), `period` (date), `facility` (token), `relatesto` (reference), `security-label` (token) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `relatesto` is the exact R4 parameter spelling. `date` matches DocumentReference.date; `period` matches context.period; date prefix `ap` and other unsupported search features are rejected. |
| Composition | Yes | Yes | Yes | Yes | `identifier` (token), `patient` (reference), `subject` (reference), `encounter` (reference), `date` (date), `author` (reference), `type` (token), `category` (token), `status` (token), `title` (string), `attester` (reference), `custodian` (reference), `section` (token), `confidentiality` (token), `entry` (reference) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `title` uses case-insensitive prefix matching; `date` matches Composition.date; date prefix `ap` and other unsupported search features are rejected. |
| Coverage | Yes | Yes | Yes | Yes | `identifier` (token), `patient`, `beneficiary`, `subscriber`, `policy-holder`, `payor` (reference), `type`, `status`, `class-type` (token), `class-value`, `dependent` (string) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `patient` and `beneficiary` both search `Coverage.beneficiary` as defined in R4. String searches use case-insensitive prefixes. Cross-resource references are not resolved. |
| Claim | Yes | Yes | Yes | Yes | `identifier`, `status`, `use`, `priority` (token), `patient`, `insurer`, `provider`, `encounter`, `care-team`, `facility`, `item-udi` (reference), `created` (date) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `encounter` and `item-udi` search Claim.item values. `created` supports `eq`, `ne`, `gt`, `ge`, `lt`, `le`, `sa`, and `eb`; `ap` is unsupported. Cross-resource references are not resolved. |
| ExplanationOfBenefit | Yes | Yes | Yes | Yes | `identifier`, `status` (token), `patient`, `provider`, `care-team`, `facility`, `claim`, `encounter` (reference), `created` (date), `disposition` (string) | Mock | Yes | Yes | No automated test project; runtime smoke-tested for this batch | `encounter` searches ExplanationOfBenefit.item values. `disposition` uses case-insensitive prefix matching. `created` supports `eq`, `ne`, `gt`, `ge`, `lt`, `le`, `sa`, and `eb`; `ap` is unsupported. Cross-resource references are not resolved. |

## Batch status

- Batch 4 — Procedures and diagnostics: Complete.
- Batch 5 — Care management: Complete.
- Batch 6 — Clinical documents: Complete.
- Batch 7 — Insurance and financial: Complete.

## Cross-cutting limitations and search behavior

- The Mock adapters use in-memory collections; data is lost when the process
  stops.
- The REST adapter currently contains no concrete resource adapters. Resource
  operations are available through the Mock provider only.
- Batch 1 through Batch 7 search accept one value per parameter. Comma-separated OR lists,
  search modifiers, chained searches, `_include`, `_revinclude`, sorting, and
  paging are not implemented. Batch 1 through Batch 6 controllers return an
  OperationOutcome for unknown query parameters and unsupported comma-separated values.
- Batch 2 date searches support `eq`, `ne`, `gt`, `ge`, `lt`, `le`, `sa`, and
  `eb`; approximate (`ap`) searches are rejected. Observation date matching
  covers `effectiveDateTime`, `effectiveInstant`, `effectivePeriod`, and
  `effectiveTiming.event`; it does not inspect Timing repeat bounds.
- Batch 2 token searches support code-only and `system|code`/system-only
  forms where the resource element carries a Coding. Primitive AllergyIntolerance
  tokens accept only the standard code system for that element.
- Batch 3 date searches support `eq`, `ne`, `gt`, `ge`, `lt`, `le`, `sa`, and
  `eb`; approximate (`ap`) searches are rejected. MedicationStatement uses the
  R4 `effective` parameter; there is no MedicationStatement `date` parameter.
- Batch 4 date searches support `eq`, `ne`, `gt`, `ge`, `lt`, `le`, `sa`, and
  `eb`; approximate (`ap`) searches are rejected. Procedure `date` matches
  performed dateTime/Period values; DiagnosticReport `date` matches effective
  dateTime/Period and `issued` matches the issued instant; ServiceRequest
  `authored` matches authoredOn; Specimen `collected` matches collection
  dateTime/Period. Other date choices and structures are not searched.
- Batch 5 date searches support `eq`, `ne`, `gt`, `ge`, `lt`, `le`, `sa`, and
  `eb`; approximate (`ap`) searches are rejected. CarePlan `date` matches its
  period and `activity-date` matches scheduled dateTime/Period and Timing.event
  values (not Timing bounds);
  Goal `start-date` matches the date-valued start and `target-date` matches
  target dueDate values; CareTeam `date` matches its period.
- Batch 6 date searches support `eq`, `ne`, `gt`, `ge`, `lt`, `le`, `sa`, and
  `eb`; approximate (`ap`) searches are rejected. DocumentReference `date`
  matches its date and `period` matches context.period; Composition `date`
  matches its date. Composition `title` uses case-insensitive prefix matching.
- Batch 7 supports Coverage token, reference, and string searches; Claim and
  ExplanationOfBenefit token, reference, date, and string searches. Claim and
  ExplanationOfBenefit `created` date searches support `eq`, `ne`, `gt`, `ge`,
  `lt`, `le`, `sa`, and `eb`; approximate (`ap`) searches are rejected.
  Coverage `class-value` and `dependent`, and ExplanationOfBenefit `disposition`,
  use case-insensitive prefix matching.
- Batch 3 code and reference searches distinguish inline medication CodeableConcepts
  from Medication references: the R4 `code` parameter searches CodeableConcepts,
  while `medication` searches Medication references. Medication ingredient
  searches similarly separate Reference-valued `ingredient` from token-valued
  `ingredient-code`.
- Existing Mock name searches use case-insensitive substring matching;
  `Composition.title` uses the FHIR string-search prefix behavior.
- Search results and CRUD operations do not perform terminology validation or
  cross-resource reference validation.
- This repository has no automated test project. The reported verification
  consists of runtime API smoke tests; these are not a substitute for a
  maintained automated conformance suite.
- Existing resource controllers have not been changed as part of Batch 1.
  Their handling of unrecognized query parameters is not uniform with the
  strict rejection implemented by the new Batch 1 controllers.
