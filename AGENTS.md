# Exceptionless.DateTimeExtensions

This library provides date ranges, Elasticsearch-style date math, time units, and business-day calculations. See [README.md](README.md) for the public API.

## Working on a change

- Start in the affected implementation under `src/Exceptionless.DateTimeExtensions/` and its counterpart under `tests/Exceptionless.DateTimeExtensions.Tests/`. Follow the surrounding code and `.editorconfig`; explain a non-obvious constraint in a short comment when a clear name alone cannot convey it.
- For a parser bug, reproduce the input and expected result in the nearest existing test before changing the parser. Use the existing parser test bases, Arrange/Act/Assert and parameterized cases where appropriate. Documentation-only changes don't need a new unit test.
- Keep each parser responsible for its format. When adding a format, check overlapping inputs: format and part parsers are discovered by reflection, lower `[Priority]` values run first, and a non-match must allow the next parser to try.
- Preserve the public parsing contract: `TryParse` returns failure for invalid input; do not change a public API solely to refactor a parser. For date-math changes, verify explicit offsets and whether rounding is to the lower or upper bound. Exercise DST, leap years or overflow when the changed path can reach them.
- Use the existing source-generated parser regexes and cached parser instances. Measure hot-path changes rather than assuming an allocation or throughput improvement.

## Verification

Run from the repository root. Check the supported library frameworks in `build/common.props`; the test project has its own target. `global.json` selects Microsoft.Testing.Platform.

```bash
dotnet build Exceptionless.DateTimeExtensions.slnx
dotnet test --solution Exceptionless.DateTimeExtensions.slnx
```

While iterating, run the relevant test class first. Run the full suite for parser-chain or shared date arithmetic changes; check platform-specific timezone behavior on the affected platform. Call out public API changes, new warnings, and anything the checks didn't exercise.
