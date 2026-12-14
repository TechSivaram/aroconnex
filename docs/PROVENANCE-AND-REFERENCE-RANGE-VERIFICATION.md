# Provenance and Observation reference-range verification

## Provenance demo fixture

The mock adapter includes one explicitly synthetic authorization fixture:

- Provenance: `provenance-report-test-009-100`
- Target: `DiagnosticReport/diagnosticreport-test-009-100`
- Authorizer role: `PractitionerRole/role-report-authorizer-001`
- Practitioner: `Practitioner/practitioner-006`
- Organization: `Organization/organization-004`
- Recorded: `2026-12-10T11:21:00Z`

The authorizer is separate from the report's results interpreter. This fixture demonstrates resource linkage only; it is not evidence of a real-world signature or authorization. No `signature` is supplied because no actual digital signature exists.

## API requests

Run with the same valid demo SMART bearer token used for other protected FHIR resources:

```http
GET http://localhost:5197/Provenance/provenance-report-test-009-100
Accept: application/fhir+json
Authorization: Bearer <demo-token>
```

```http
GET http://localhost:5197/Provenance?target=DiagnosticReport/diagnosticreport-test-009-100
Accept: application/fhir+json
Authorization: Bearer <demo-token>
```

Resolve the linked participants using the existing resource endpoints:

```http
GET http://localhost:5197/PractitionerRole/role-report-authorizer-001
GET http://localhost:5197/Practitioner/practitioner-006
GET http://localhost:5197/Organization/organization-004
```

The report itself remains available at:

```http
GET http://localhost:5197/DiagnosticReport/diagnosticreport-test-009-100
```

A report without a matching Provenance target returns an empty searchset Bundle; no authorizer is inferred from `resultsInterpreter`.

## Observation reference ranges

FHIR R4 `Observation.referenceRange` and `Observation.component.referenceRange` are retained by the Firely model and the mock adapter's in-memory resource storage. Existing synthetic observations are not populated with ranges because this source contains no validated test catalog with population/method-specific intervals. The synthetic bounds used to generate test results are not reference intervals.

To verify round-trip behavior, POST or PUT an Observation containing a referenceRange obtained from the configured laboratory catalog, then compare the response from `GET /Observation/{id}` and `GET /Observation?...`. Include `low`, `high`, `type`, `appliesTo`, `age`, `text`, UCUM unit coding, and multiple ranges/components as provided by the source catalog. Do not use invented numeric values in a clinical fixture.

## Known scope

- `_include` and `_revinclude` traversal are not implemented by this change and are not advertised.
- The Provenance search currently supports `target` only.
- Mock adapter data is in-memory; production persistence and source-system authorization event mapping remain the responsibility of the configured upstream adapter.
- SMART scope authorization is applied automatically by the existing FHIR scope authorization convention to the Provenance controller's read/search/create/update interactions.
