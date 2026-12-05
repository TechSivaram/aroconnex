# AroConnex C4 – Search matching tests

This increment adds focused tests for the existing search parsing and matching implementation.

Coverage:
- String search normalization, case-insensitive prefix behavior, diacritic and punctuation normalization, empty values, and non-prefix rejection.
- Token matching by exact system and code, system-only/code-only matching, and malformed token parsing.
- Date prefix parsing for `eq`, `ne`, `gt`, `ge`, `lt`, `le`, `sa`, and `eb`; rejection of `ap` and malformed values.
- Date range matching for representative `eq` and `gt` cases.

The test assembly is granted internal visibility by the Mock and API projects so tests can exercise the actual existing matcher/parser methods without making production implementation classes public.

## Apply

Extract the patch at the repository root. It replaces the test project file, adds `SearchMatchingTests.cs`, and adds `InternalsVisibleTo` assembly declarations for the test assembly.

The existing test project should already be registered in `AroConnex.slnx`. If not, run:

```powershell
dotnet sln AroConnex.slnx add tests/AroConnex.Tests/AroConnex.Tests.csproj
```

## Run

```powershell
dotnet test AroConnex.slnx
```

No production search matching behavior is changed by this patch.
