# AroConnex C3 patch — centralized FHIR exception handling

## Files

- `src/AroConnex.Api/Fhir/FhirExceptionHandlingMiddleware.cs` — new middleware.
- `src/AroConnex.Api/Program.cs` — complete replacement with middleware registration.

## Apply

Extract this ZIP into the AroConnex repository root and overwrite `src/AroConnex.Api/Program.cs` when prompted. The middleware file is new.

## Behavior

- Unexpected exceptions are logged server-side and returned as HTTP 500 with a FHIR `OperationOutcome` (`issue.code = exception`).
- Client-aborted `OperationCanceledException` is logged at Debug and does not generate an HTTP 500 response.
- If the response has already started, the exception is rethrown because a replacement FHIR response can no longer safely be sent.
- Detailed exception messages and stack traces are not sent to clients.

## Verify

Run:

```powershell
dotnet build AroConnex.slnx
```

Then run the API and exercise an existing endpoint. To verify the 500 path deterministically, temporarily make a mock adapter method throw an exception, call the corresponding endpoint, and confirm that the response is HTTP 500 with `Content-Type: application/fhir+json; charset=utf-8` and an `OperationOutcome`. Revert the temporary throw immediately after the test.

Also rerun the existing negative tests for 400, 404, 406 and 415 to confirm their controller-specific responses remain unchanged.
