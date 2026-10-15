using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

#if UNITY_EDITOR
public class TagCaptionDictionaryImporter : EditorWindow
{
    private string csvFilePath = "";
    private TagCaptionDictionary targetDictionary;
    private TextAsset csvFile;
    private bool appendData = false;
    private bool showPreview = false;
    private Vector2 previewScrollPosition;
    private List<string[]> previewData = new List<string[]>();
    private int previewLimit = 10;

    [MenuItem("Tools/Import TagCaptionDictionary from CSV")]
    public static void ShowWindow()
    {
        EditorWindow.GetWindow(typeof(TagCaptionDictionaryImporter), false, "TagCaption CSV Importer");
    }

    private void OnGUI()
    {
        GUILayout.Label("Import Tags and Captions from CSV", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // CSV File Selection
        EditorGUILayout.BeginHorizontal();
        csvFile = (TextAsset)EditorGUILayout.ObjectField("CSV File", csvFile, typeof(TextAsset), false);
        EditorGUILayout.EndHorizontal();

        if (csvFile != null)
        {
            csvFilePath = AssetDatabase.GetAssetPath(csvFile);
        }

        // Manual path input option
        EditorGUILayout.BeginHorizontal();
        csvFilePath = EditorGUILayout.TextField("Or CSV Path", csvFilePath);
        if (GUILayout.Button("Browse...", GUILayout.Width(80)))
        {
            string path = EditorUtility.OpenFilePanel("Select CSV File", "", "csv");
            if (!string.IsNullOrEmpty(path))
            {
                csvFilePath = path;
                csvFile = null; // Clear the TextAsset if manual path is used
            }
        }
        EditorGUILayout.EndHorizontal();

        // Target dictionary selection
        targetDictionary = (TagCaptionDictionary)EditorGUILayout.ObjectField(
            "Target Dictionary", targetDictionary, typeof(TagCaptionDictionary), false);

        // Import options
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Import Options", EditorStyles.boldLabel);
        appendData = EditorGUILayout.Toggle("Append (don't clear existing)", appendData);

        // Preview section
        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        showPreview = EditorGUILayout.Foldout(showPreview, "CSV Preview");
        if (GUILayout.Button("Refresh Preview", GUILayout.Width(120)) && !string.IsNullOrEmpty(csvFilePath))
        {
            LoadPreview();
        }
        EditorGUILayout.EndHorizontal();

        if (showPreview && previewData.Count > 0)
        {
            DisplayPreview();
        }

        // Import button
        EditorGUILayout.Space();
        GUI.enabled = targetDictionary != null && !string.IsNullOrEmpty(csvFilePath);
        if (GUILayout.Button("Import Data"))
        {
            ImportCSV();
        }
        GUI.enabled = true;
    }

    private void LoadPreview()
    {
        previewData.Clear();
        string content = GetCSVContent();

        if (string.IsNullOrEmpty(content)) return;

        List<string[]> records;
        List<string> errors;
        if (!TagCaptionCsv.TryReadRecords(content, out records, out errors))
        {
            EditorUtility.DisplayDialog("Invalid CSV", string.Join("\n", errors), "OK");
            return;
        }
        previewData.Add(TagCaptionCsv.Header.Split(','));
        int first = records.Count > 0 && TagCaptionCsv.IsHeader(records[0]) ? 1 : 0;
        for (int i = first; i < records.Count && previewData.Count <= previewLimit; i++)
            previewData.Add(records[i]);
    }

    private string GetCSVContent()
    {
        if (csvFile != null)
        {
            return csvFile.text;
        }
        else if (File.Exists(csvFilePath))
        {
            return File.ReadAllText(csvFilePath, System.Text.Encoding.UTF8);
        }
        return null;
    }

    private void DisplayPreview()
    {
        previewScrollPosition = EditorGUILayout.BeginScrollView(previewScrollPosition);

        // Display headers in bold
        if (previewData.Count > 0)
        {
            EditorGUILayout.BeginHorizontal();
            foreach (string header in previewData[0])
            {
                EditorGUILayout.LabelField(header, EditorStyles.boldLabel, GUILayout.MinWidth(100));
            }
            EditorGUILayout.EndHorizontal();

            // Display data rows
            for (int i = 1; i < previewData.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                foreach (string cell in previewData[i])
                {
                    EditorGUILayout.LabelField(cell, GUILayout.MinWidth(100));
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        EditorGUILayout.EndScrollView();
    }

    private void ImportCSV()
    {
        if (targetDictionary == null)
        {
            EditorUtility.DisplayDialog("Error", "Please select a target TagCaptionDictionary asset.", "OK");
            return;
        }

        try
        {
            int importedCount;
            List<string> errors;
            if (!TryImport(targetDictionary, GetCSVContent(), appendData, out importedCount, out errors))
            {
                EditorUtility.DisplayDialog("Import Rejected", "Original data was preserved; nothing was saved.\n\n" + string.Join("\n", errors), "OK");
                return;
            }
            EditorUtility.DisplayDialog("Import Successful", $"Successfully imported {importedCount} items.", "OK");
        }
        catch (System.Exception ex)
        {
            EditorUtility.DisplayDialog("Import Failed", ex.Message, "OK");
        }
    }

    public static bool TryImport(TagCaptionDictionary target, string content, bool append,
        out int importedCount, out List<string> errors)
    {
        importedCount = 0;
        errors = new List<string>();
        if (target == null)
        {
            errors.Add("Please select a target TagCaptionDictionary asset.");
            return false;
        }
        List<TagCaptionDictionary.TagCaptionEntry> staged;
        if (!TagCaptionCsv.TryStage(content, target.entries, append, out staged, out importedCount, out errors))
            return false;

        // No original lists, dirty flags or saved assets are touched before validation succeeds.
        Undo.RecordObject(target, "Import TagCaption CSV");
        target.entries = staged;
        target.RebuildLookup();
        EditorUtility.SetDirty(target);
        AssetDatabase.SaveAssets();
        return true;
    }
}
#endif
