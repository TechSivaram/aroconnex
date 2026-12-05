# AroConnex C4 – Initial automated tests

This patch adds an initial .NET 10 xUnit test project.

Included coverage:
- FHIR date search range parsing: supported precision, invalid dates, leap day, explicit timezone offsets, and calendar month boundaries.
- FHIR exception middleware: safe HTTP 500 OperationOutcome output and client cancellation behavior.

This is the first C4 increment, not the complete regression suite. Controller/API integration tests, search matcher tests, paging, conditional requests, validation filter tests, and CapabilityStatement coverage remain follow-up work.

## Apply

Extract the patch at the repository root. It adds `tests/AroConnex.Tests` and updates `AroConnex.slnx`.

## Run

```powershell
dotnet restore AroConnex.slnx
dotnet test AroConnex.slnx
```

The test project uses NuGet packages:
- Microsoft.NET.Test.Sdk 17.14.1
- xunit 2.9.3
- xunit.runner.visualstudio 3.1.5

A package restore may require NuGet access if these versions are not already cached.
