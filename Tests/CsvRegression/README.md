# Tag/caption CSV regression tests

## Contract

- Export always writes exactly one header: `Type,ContentDirection,Style,Text,EngagementValue,RiskValue`.
- Import recognizes that six-column header (case-insensitive, trimmed names). Otherwise it processes the first record as data. Headerless legacy files retain their first record.
- Exactly six columns are required. Extra columns, malformed quoting, unknown types, non-name/undefined enums, blank text, integer overflow, invalid numbers, NaN and Infinity reject the complete import.
- Empty, whitespace-only, BOM-only and header-only inputs reject the import, including replacement mode. They do not clear data.
- All rows are parsed and validated into temporary entries. Append clones entries and both nested lists. Any validation error returns before Undo, SetDirty or SaveAssets and leaves original list identities and cached lookups untouched.
- Successful import swaps the staged list once and refreshes the runtime lookup. Undo/Redo also refreshes the lookup through the editor callback. Real editor dispatch is a separate verification item below.
- Duplicate policy preserves the existing importer behavior: first exact, case-sensitive text wins within a type/direction/style. Existing append data wins over incoming duplicates. Tags and captions are distinct. Invalid duplicate rows still reject the whole transaction. In existing duplicate groups, the last group is used, matching the runtime lookup.
- Text whitespace, Unicode, commas, doubled quotes and quoted LF/CR/CRLF are preserved. Numbers use invariant culture and round-trip float formatting. Duplicate/empty groups are not an asset-level lossless serialization format; round-trip guarantees concern supported unique tag/caption records.
- Export serializes and validates completely before touching the destination, writes to a same-directory temporary file, then atomically replaces/moves the output. Failed serialization leaves the previous file untouched. Empty selected exports are rejected rather than generating an unusable header-only file.
- Previously supplied spreadsheets with extra columns (for example the historical Assal import CSV) now fail clearly instead of silently ignoring data. Normalize them to the six-column contract before importing.

## Standalone execution

Install an official .NET 8 SDK. Then either:

```sh
dotnet run --project Tests/CsvRegression/CsvRegression.csproj --configuration Release
```

Or use the offline runner (no package download or NuGet restore):

```sh
DOTNET_ROOT=/path/to/dotnet-sdk ./Tests/CsvRegression/run.sh
```

The runner compiles the actual importer, exporter, model, shared codec and tests. `UnityApiDoubles.cs` explicitly substitutes only the unavailable Unity APIs. It measures importer save/dirty/Undo calls and simulates the Undo/Redo callback. This is **not a Unity EditMode run**, actual asset persistence test, or game-runtime test.

The core suite covers headered/headerless round trips; all enum combinations; special text and cultures; malformed/empty/header-only/mixed-validity input in append and replace modes; numeric/type/duplicate semantics; deep copies; file preservation and temporary-file cleanup. The standalone importer checks zero side effects on failures, one commit on success and current lookup results.

## Actual Unity verification still required

Project editor version: **6000.0.34f1**. The dependency-free core suite is also available from `Tools > Tests > Run TagCaption CSV Regressions`, or in a clean clone:

```sh
Unity -batchmode -quit -projectPath /path/to/theWhisperer \
  -executeMethod TagCaptionCsvRegressionTests.RunAll -logFile csv-tests.log
```

That suite creates only temporary OS files and does not save project assets. In addition, use disposable dictionary assets to verify actual editor import save/reload, failed-import unchanged bytes/dirty state, Undo/Redo dispatch, inspector preview, and atomic output replacement on the deployment OS. No Unity editor/license was available in the cloud test environment, so these checks have not been represented as completed.
