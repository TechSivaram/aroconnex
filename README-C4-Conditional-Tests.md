# AroConnex C4 – Conditional HTTP request tests

Adds tests against the existing `FhirHttpResponses.Resource` helper.

Coverage:
- Strong ETag generation
- Matching and wildcard `If-None-Match`
- Non-matching ETag behavior
- `Last-Modified` generation from FHIR `meta.lastUpdated`
- `If-Modified-Since` hit and miss behavior
- `If-None-Match` precedence over `If-Modified-Since`
- Missing metadata behavior
- Preservation of upstream `meta.versionId` and `meta.lastUpdated`
- Conditional headers not changing non-200 responses

The tests exercise the shared response helper directly with `DefaultHttpContext`; no production code is changed.

Run:

```powershell
dotnet test AroConnex.slnx
```
