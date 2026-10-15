#!/usr/bin/env bash
set -euo pipefail
# Offline alternative to dotnet run: no NuGet restore or first-run migration required.
# Usage: DOTNET_ROOT=/path/to/dotnet-sdk ./Tests/CsvRegression/run.sh
root="$(cd "$(dirname "$0")/../.." && pwd)"
if [[ -z "${DOTNET_ROOT:-}" ]]; then
  DOTNET_ROOT="$(dirname "$(readlink -f "$(command -v dotnet)")")"
fi
compiler="$(find "$DOTNET_ROOT/sdk" -path '*/8.0.*/Roslyn/bincore/csc.dll' | sort -V | tail -1)"
references="$(find "$DOTNET_ROOT/packs/Microsoft.NETCore.App.Ref" -path '*/8.0.*/ref/net8.0' -type d | sort -V | tail -1)"
if [[ -z "$compiler" || -z "$references" ]]; then
  echo 'A .NET 8 SDK with its reference pack is required.' >&2
  exit 1
fi
build="$(mktemp -d)"
trap 'rm -rf "$build"' EXIT
for reference in "$references"/*.dll; do printf '%s\n' "-r:\"$reference\""; done > "$build/references.rsp"
cd "$root"
echo "Source commit: $(git rev-parse HEAD)"
if [[ -n "$(git status --porcelain -- Assets/Editor/TagCaptionCsv.cs Assets/Editor/TagCaptionDictionaryImporter.cs Assets/Editor/TagCaptionDictionaryExporter.cs Assets/Scripts/Post/TagCaptionDictionary.cs Assets/Editor/Tests Tests/CsvRegression)" ]]; then
  echo 'Source status: working-tree changes present'
else
  echo 'Source status: clean for CSV source and tests'
fi
"$DOTNET_ROOT/dotnet" "$compiler" -nologo -noconfig -nostdlib+ -target:exe -langversion:9 -warnaserror+ \
  -define:UNITY_EDITOR,CSV_STANDALONE_TESTS "-out:$build/CsvRegression.dll" "@$build/references.rsp" \
  Tests/CsvRegression/Program.cs Tests/CsvRegression/UnityApiDoubles.cs \
  Assets/Editor/TagCaptionCsv.cs Assets/Editor/TagCaptionDictionaryImporter.cs \
  Assets/Editor/TagCaptionDictionaryExporter.cs Assets/Editor/Tests/TagCaptionCsvRegressionTests.cs \
  Assets/Scripts/Post/TagCaptionDictionary.cs
printf '%s\n' '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' > "$build/CsvRegression.runtimeconfig.json"
"$DOTNET_ROOT/dotnet" "$build/CsvRegression.dll"
