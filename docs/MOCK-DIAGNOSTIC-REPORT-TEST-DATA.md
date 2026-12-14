# Synthetic DiagnosticReport fixtures

The Mock adapter seeds 100 deterministic DiagnosticReport resources for each of
`patient-test-001` through `patient-test-010` when the adapter singleton is
constructed. Existing reports are preserved via `TryAdd`.

This adds 1,000 reports (1,003 total including the three original samples), exceeding the requested minimum and providing five full pages per patient at `_count=20`. Reports
use FHIR R4 DiagnosticReport resources, LOINC-coded report types where
applicable, HL7 v2-0074 categories (LAB/RAD/OTH), synthetic effective and issued
dates, performer references, conclusions, and result references to the matching
patient's seeded Observation IDs.

## API examples

```http
GET /DiagnosticReport?patient=patient-test-001&_count=20&_sort=date
Accept: application/fhir+json
```

Follow the returned `next` URL verbatim for page 2 and subsequent pages. The
`_page` token is opaque to clients. To sort newest first:

```http
GET /DiagnosticReport?patient=patient-test-001&_count=20&_sort=-date
```

Other supported filters include `status`, `category`, `code`, and `date`.
The shared FHIR response layer applies `_count` (default 20), `_page`, and
creates `self`, `first`, `previous`, `next`, and `last` links. `Bundle.total`
represents the complete filtered result count before paging.

## Storage note

These are mock-adapter fixtures in in-memory storage, not durable database
records. They are loaded when the Mock DiagnosticReport adapter is constructed
and are available through the running API. They are recreated on process
restart. This implementation does not write to an external or production EHR.
