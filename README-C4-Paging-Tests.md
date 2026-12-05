# AroConnex C4 – Paging tests

Adds focused tests against the existing `FhirHttpResponses.Resource` paging implementation.

Coverage:
- Default page size (20)
- Maximum page size (100)
- Requested `_count`
- Next/previous/first/last/self links
- Invalid and misaligned `_page` tokens
- Invalid and repeated `_count`
- Empty search results

The tests invoke the actual shared response helper using an ASP.NET Core `DefaultHttpContext`; they do not start the API host or change production paging code.

The test project must have `InternalsVisibleTo("AroConnex.Tests")` in the API assembly. This was included in the preceding search-test increment.

Run:

```powershell
dotnet test AroConnex.slnx
```
