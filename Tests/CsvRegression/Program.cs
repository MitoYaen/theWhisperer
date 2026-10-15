using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

internal static class Program
{
    private const string Row = "Tag,ProtestOrganization,Stealth,new,2,0.25";
    private static int Main()
    {
        Console.WriteLine("Whisperer CSV standalone C# regression runner");
        Console.WriteLine("Runtime: " + System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription);
        Console.WriteLine("Production source is compiled directly; Unity editor APIs use named test doubles.");
        Console.WriteLine("This is NOT a Unity EditMode, asset-persistence, or game-runtime run.");
        try
        {
            TagCaptionCsvRegressionTests.RunAll();
            int cases = 0;
            foreach (bool append in new[] { false, true })
            {
                foreach (string invalid in new[] { null, "", " \n", TagCaptionCsv.Header, Row + "\nBad,ProtestOrganization,Stealth,bad,3,0.5", Row + "\n" + Row.Replace("0.25", "NaN"), Row + "\n\"unterminated" })
                {
                    var target = NewTarget(); var entries = target.entries; var tags = target.GetTags(TagCaptionDictionary.ContentDirection.ProtestOrganization, TagCaptionDictionary.Style.Stealth);
                    int count; List<string> errors; ResetCalls();
                    Check(!TagCaptionDictionaryImporter.TryImport(target, invalid, append, out count, out errors), "Invalid import accepted");
                    Check(AssetDatabase.SaveCalls == 0 && EditorUtility.DirtyCalls == 0 && Undo.RecordCalls == 0, "Invalid import caused editor side effects");
                    Check(ReferenceEquals(entries, target.entries) && ReferenceEquals(tags, target.GetTags(TagCaptionDictionary.ContentDirection.ProtestOrganization, TagCaptionDictionary.Style.Stealth)), "Invalid import changed data/lookup");
                    Check(target.entries[0].tags.Count == 1 && target.entries[0].captions.Count == 1, "Invalid import modified nested lists"); cases++;
                }
                var validTarget = NewTarget(); ResetCalls(); int imported; List<string> importErrors;
                Check(TagCaptionDictionaryImporter.TryImport(validTarget, Row + "\n" + Row.Replace("Tag,", "Caption,"), append, out imported, out importErrors), "Valid import failed");
                Check(imported == 2 && AssetDatabase.SaveCalls == 1 && EditorUtility.DirtyCalls == 1 && Undo.RecordCalls == 1, "Valid import must commit exactly once");
                var currentTags = validTarget.GetTags(TagCaptionDictionary.ContentDirection.ProtestOrganization, TagCaptionDictionary.Style.Stealth);
                var currentCaptions = validTarget.GetCaptions(TagCaptionDictionary.ContentDirection.ProtestOrganization, TagCaptionDictionary.Style.Stealth);
                Check(currentTags.Count == (append ? 2 : 1) && currentCaptions.Count == (append ? 2 : 1), "Lookup cache is stale");
                Check(ReferenceEquals(currentTags, validTarget.entries[0].tags) && ReferenceEquals(currentCaptions, validTarget.entries[0].captions), "Lookup is not the committed data"); cases++;
            }
            ResetCalls(); int missingCount; List<string> missingErrors;
            Check(!TagCaptionDictionaryImporter.TryImport(null, Row, false, out missingCount, out missingErrors) && AssetDatabase.SaveCalls == 0, "Null target had side effects"); cases++;
            var undoTarget = NewTarget();
            var enable = typeof(TagCaptionDictionary).GetMethod("OnEnable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var disable = typeof(TagCaptionDictionary).GetMethod("OnDisable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            enable.Invoke(undoTarget, null);
            undoTarget.entries = new List<TagCaptionDictionary.TagCaptionEntry>();
            Undo.SimulateUndoRedo();
            Check(undoTarget.GetTags(TagCaptionDictionary.ContentDirection.ProtestOrganization, TagCaptionDictionary.Style.Stealth).Count == 0, "Undo callback left stale lookup");
            disable.Invoke(undoTarget, null); cases++;
            Console.WriteLine("Importer orchestration regressions (Unity API doubles): " + cases + " passed, 0 failed.");
            Console.WriteLine("ALL EXECUTED REGRESSIONS PASSED. Unity 6000.0.34f1 editor execution remains unverified.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
    private static TagCaptionDictionary NewTarget() { var target = ScriptableObject.CreateInstance<TagCaptionDictionary>(); target.entries = TagCaptionCsvRegressionTests.Seed(); target.RebuildLookup(); return target; }
    private static void ResetCalls() { AssetDatabase.SaveCalls = 0; EditorUtility.DirtyCalls = 0; Undo.RecordCalls = 0; }
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
}
