#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using Entry = TagCaptionDictionary.TagCaptionEntry;
using Direction = TagCaptionDictionary.ContentDirection;
using Style = TagCaptionDictionary.Style;

/// <summary>
/// Dependency-free production-code regressions. Can run from a clean Unity editor via
/// -batchmode -quit -executeMethod TagCaptionCsvRegressionTests.RunAll -logFile csv-tests.log
/// or in the separately labelled standalone .NET harness. No live assets are saved by this suite.
/// </summary>
public static class TagCaptionCsvRegressionTests
{
    private const string Row = "Tag,ProtestOrganization,Stealth,first,12,0.125";
    private static int passed;

    [UnityEditor.MenuItem("Tools/Tests/Run TagCaption CSV Regressions")]
    public static void RunAll()
    {
        passed = 0;
        Run("headerless single record is retained", () => Equal(1, Stage(Row, null, false)[0].tags.Count));
        Run("headerless multiple records retain first", () => Equal("first", Stage(Row + "\n" + Row.Replace("first", "second"), null, false)[0].tags[0].text));
        Run("canonical header is recognized", () => Equal(1, Stage(TagCaptionCsv.Header + "\n" + Row, null, false)[0].tags.Count));
        Run("BOM CRLF and blank lines", () => Equal(1, Stage("\uFEFF\r\n" + TagCaptionCsv.Header + "\r\n\r\n" + Row + "\r\n", null, false)[0].tags.Count));
        Run("header spelling is case insensitive", () => Equal(1, Stage(TagCaptionCsv.Header.ToLowerInvariant() + "\n" + Row, null, false)[0].tags.Count));
        Run("wrong header is rejected", () => Reject("Wrong,ContentDirection,Style,Text,EngagementValue,RiskValue\n" + Row));
        Run("replace does not preserve old records", () => Equal("first", Stage(Row, Seed(), false).Single().tags.Single().text));
        Run("append deep clones source entries and lists", () =>
        {
            var original = Seed(); var staged = Stage(Row, original, true);
            Equal(1, original[0].tags.Count); Equal(2, staged[0].tags.Count);
            Check(!ReferenceEquals(original[0], staged[0]), "Entry was not cloned");
            Check(!ReferenceEquals(original[0].tags, staged[0].tags), "Tags were not cloned");
            Check(!ReferenceEquals(original[0].captions, staged[0].captions), "Captions were not cloned");
        });
        string[] invalid = {
            null, "", " \r\n\t\n", "\uFEFF", TagCaptionCsv.Header,
            Row.Replace("0.125", "bad"), Row.Replace("12,", "1.5,"), Row.Replace("12,", "2147483648,"),
            Row.Replace("Tag,", "Other,"), Row.Replace("ProtestOrganization", "999"), Row.Replace("Stealth", "0"),
            Row.Replace("Stealth", "Stealth,Amplify"), Row.Replace("first", ""), Row + ",extra", "Tag,too,few",
            Row.Replace("0.125", "NaN"), Row.Replace("0.125", "Infinity"), Row.Replace("0.125", "1e1000"),
            "Tag,ProtestOrganization,Stealth,\"unterminated,12,0.125",
            "Tag,ProtestOrganization,Stealth,\"closed\"suffix,12,0.125",
            "Tag,ProtestOrganization,Stealth,bad\"quote,12,0.125"
        };
        for (int i = 0; i < invalid.Length; i++)
        {
            string input = invalid[i]; int index = i;
            Run("invalid input " + index + " preserves replace and append", () => Reject(input));
        }
        Run("valid then invalid rolls back every staged row", () => Reject(Row + "\n" + Row.Replace("0.125", "bad")));
        Run("invalid then valid remains rejected", () => Reject(Row.Replace("Tag,", "Bad,") + "\n" + Row));
        Run("invalid duplicate still rejects whole transaction", () => Reject(Row + "\n" + Row.Replace("12,0.125", "bad,0.125")));
        Run("duplicate first value wins", () =>
        {
            var entries = Stage(Row + "\n" + Row.Replace("12,0.125", "99,0.5"), null, false);
            Equal(1, entries[0].tags.Count); Equal(12, entries[0].tags[0].engagementValue);
        });
        Run("append duplicate preserves existing value", () =>
        {
            var entries = Stage(Row.Replace("first", "existing"), Seed(), true);
            Equal(1, entries[0].tags.Count); Equal(7, entries[0].tags[0].engagementValue);
        });
        Run("duplicate matching is case sensitive", () => Equal(2, Stage(Row + "\n" + Row.Replace("first", "First"), null, false)[0].tags.Count));
        Run("tag and caption text can match", () => Equal(1, Stage(Row + "\n" + Row.Replace("Tag,", "Caption,"), null, false)[0].captions.Count));
        Run("same text is allowed across groups", () => Equal(2, Stage(Row + "\n" + Row.Replace("Stealth", "Meme"), null, false).Count));
        Run("type and enum names are case insensitive", () => Equal(1, Stage(Row.ToLowerInvariant(), null, false)[0].tags.Count));
        Run("export has one canonical header", () =>
        {
            int count; string csv = TagCaptionCsv.Export(Seed(), true, true, out count);
            Check(csv.StartsWith(TagCaptionCsv.Header + "\n", StringComparison.Ordinal), "Missing header"); Equal(2, count);
        });
        Run("round trip preserves punctuation unicode whitespace and multiline text", () =>
        {
            var original = Seed();
            string[] texts = { " leading and trailing ", "comma,inside", "quote\"inside", "LF\ntext", "CR\rtext", "CRLF\r\ntext", "汉字 🐈", "Type" };
            original[0].tags = texts.Select((t, i) => new TagCaptionDictionary.TagData { text = t, engagementValue = i - 3, riskValue = (i + 1) / 7f }).ToList();
            int count; string csv = TagCaptionCsv.Export(original, true, true, out count);
            Equal(csv, TagCaptionCsv.Export(Stage(csv, null, false), true, true, out count));
        });
        Run("round trip covers every direction and style", () =>
        {
            var entries = new List<Entry>();
            foreach (Direction direction in Enum.GetValues(typeof(Direction)))
                foreach (Style style in Enum.GetValues(typeof(Style)))
                { var e = Seed()[0]; e.contentDirection = direction; e.style = style; entries.Add(e); }
            int count; string csv = TagCaptionCsv.Export(entries, true, true, out count);
            Equal(42, count); Equal(csv, TagCaptionCsv.Export(Stage(csv, null, false), true, true, out count));
        });
        Run("invariant numeric round trip under French locale", () =>
        {
            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                int count; string csv = TagCaptionCsv.Export(Stage(Row, null, false), true, true, out count);
                Check(csv.Contains(",12,0.125\n"), "Culture leaked into CSV"); Equal(0.125f, Stage(csv, null, false)[0].tags[0].riskValue);
                Reject(Row.Replace("0.125", "\"0,125\""));
            }
            finally { CultureInfo.CurrentCulture = previous; }
        });
        Run("finite float extremes and exponent round trip", () =>
        {
            var entries = Seed(); entries[0].tags[0] = new TagCaptionDictionary.TagData { text = "small", engagementValue = int.MinValue, riskValue = float.Epsilon };
            entries[0].captions[0] = new TagCaptionDictionary.CaptionData { text = "large", engagementValue = int.MaxValue, riskValue = float.MaxValue };
            int count; string csv = TagCaptionCsv.Export(entries, true, true, out count);
            var imported = Stage(csv, null, false); Equal(float.Epsilon, imported[0].tags[0].riskValue); Equal(float.MaxValue, imported[0].captions[0].riskValue);
        });
        Run("export type filters", () =>
        {
            int count; string tags = TagCaptionCsv.Export(Seed(), true, false, out count); Equal(1, count); Check(!tags.Contains("\nCaption,"), "Caption leaked");
            string captions = TagCaptionCsv.Export(Seed(), false, true, out count); Equal(1, count); Check(!captions.Contains("\nTag,"), "Tag leaked");
        });
        Run("null entries and no export selection rejected", () =>
        { int count; Throws(() => TagCaptionCsv.Export(null, true, true, out count)); Throws(() => TagCaptionCsv.Export(Seed(), false, false, out count)); });
        Run("empty export rejected", () => { int count; Throws(() => TagCaptionCsv.Export(new List<Entry>(), true, true, out count)); });
        Run("invalid export preserves existing file bytes", () => WithFile(path =>
        {
            File.WriteAllText(path, "sentinel"); var entries = Seed();
            entries[0].tags.Add(new TagCaptionDictionary.TagData { text = "bad", riskValue = float.NaN });
            int count; Throws(() => TagCaptionCsv.WriteFile(path, entries, true, true, out count)); Equal("sentinel", File.ReadAllText(path));
        }));
        Run("atomic file creation and replacement round trip", () => WithFile(path =>
        {
            int count; TagCaptionCsv.WriteFile(path, Seed(), true, true, out count); Equal(2, count);
            TagCaptionCsv.WriteFile(path, Stage(Row, null, false), true, true, out count); Equal(1, count);
            Equal("first", Stage(File.ReadAllText(path), null, false)[0].tags[0].text);
            Equal(1, Directory.GetFiles(Path.GetDirectoryName(path)).Length);
        }));
        Run("file write failure cleans staging file", () => WithFile(path =>
        {
            Directory.CreateDirectory(path); int count;
            Throws(() => TagCaptionCsv.WriteFile(path, Seed(), true, true, out count));
            Equal(0, Directory.GetFiles(Path.GetDirectoryName(path)).Length);
        }));
        Debug.Log("Core CSV regressions: " + passed + " passed, 0 failed.");
    }

    public static List<Entry> Seed()
    {
        return new List<Entry> { new Entry { contentDirection = Direction.ProtestOrganization, style = Style.Stealth,
            tags = new List<TagCaptionDictionary.TagData> { new TagCaptionDictionary.TagData { text = "existing", engagementValue = 7, riskValue = 0.5f } },
            captions = new List<TagCaptionDictionary.CaptionData> { new TagCaptionDictionary.CaptionData { text = "original caption", engagementValue = 8, riskValue = 0.75f } } } };
    }
    private static List<Entry> Stage(string csv, List<Entry> existing, bool append)
    {
        List<Entry> staged; List<string> errors; int count;
        Check(TagCaptionCsv.TryStage(csv, existing, append, out staged, out count, out errors), string.Join("; ", errors)); return staged;
    }
    private static void Reject(string csv)
    {
        foreach (bool append in new[] { false, true })
        {
            var original = Seed(); var reference = original[0]; var tags = reference.tags; var captions = reference.captions;
            List<Entry> staged; List<string> errors; int count;
            Check(!TagCaptionCsv.TryStage(csv, original, append, out staged, out count, out errors), "Invalid input accepted");
            Check(staged == null && count == 0 && errors.Count > 0, "Failure exposed partial result");
            Check(ReferenceEquals(reference, original[0]) && ReferenceEquals(tags, original[0].tags) && ReferenceEquals(captions, original[0].captions), "Original references changed");
            Equal(1, original.Count); Equal(1, tags.Count); Equal("existing", tags[0].text); Equal(7, tags[0].engagementValue); Equal(1, captions.Count);
        }
    }
    private static void WithFile(Action<string> action)
    {
        string directory = Path.Combine(Path.GetTempPath(), "whisperer-csv-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        try { action(Path.Combine(directory, "test.csv")); } finally { Directory.Delete(directory, true); }
    }
    private static void Throws(Action action) { bool thrown = false; try { action(); } catch (Exception) { thrown = true; } Check(thrown, "Expected an exception"); }
    private static void Equal<T>(T expected, T actual) { Check(EqualityComparer<T>.Default.Equals(expected, actual), "Expected " + expected + ", got " + actual); }
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static void Run(string name, Action test) { try { test(); passed++; Debug.Log("PASS " + name); } catch (Exception ex) { throw new Exception("FAIL " + name + ": " + ex.Message, ex); } }
}
#endif
