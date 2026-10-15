using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

#if UNITY_EDITOR
public class TagCaptionDictionaryExporter : EditorWindow
{
    private TagCaptionDictionary sourceDictionary;
    private string exportPath = "";
    private bool exportTagsSelected = true;
    private bool exportCaptionsSelected = true;

    [MenuItem("Tools/Export TagCaptionDictionary to CSV")]
    public static void ShowWindow()
    {
        EditorWindow.GetWindow(typeof(TagCaptionDictionaryExporter), false, "TagCaption CSV Exporter");
    }

    private void OnGUI()
    {
        GUILayout.Label("Export Tags and Captions to CSV", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // Source dictionary selection
        sourceDictionary = (TagCaptionDictionary)EditorGUILayout.ObjectField(
            "Source Dictionary", sourceDictionary, typeof(TagCaptionDictionary), false);

        // Export path
        EditorGUILayout.BeginHorizontal();
        exportPath = EditorGUILayout.TextField("Export Path", exportPath);
        if (GUILayout.Button("...", GUILayout.Width(30)))
        {
            string path = EditorUtility.SaveFilePanel("Save CSV File", "", "tags_captions.csv", "csv");
            if (!string.IsNullOrEmpty(path))
            {
                exportPath = path;
            }
        }
        EditorGUILayout.EndHorizontal();

        // Export options
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Export Options", EditorStyles.boldLabel);

        EditorGUILayout.LabelField("CSV Header", TagCaptionCsv.Header);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Export Content Types:", GUILayout.Width(150));
        exportTagsSelected = EditorGUILayout.Toggle("Tags", exportTagsSelected);
        exportCaptionsSelected = EditorGUILayout.Toggle("Captions", exportCaptionsSelected);
        EditorGUILayout.EndHorizontal();

        // Dictionary info display
        if (sourceDictionary != null)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Dictionary Info", EditorStyles.boldLabel);

            int tagCount = 0;
            int captionCount = 0;
            HashSet<TagCaptionDictionary.ContentDirection> directions = new HashSet<TagCaptionDictionary.ContentDirection>();
            HashSet<TagCaptionDictionary.Style> styles = new HashSet<TagCaptionDictionary.Style>();

            foreach (var entry in sourceDictionary.entries)
            {
                directions.Add(entry.contentDirection);
                styles.Add(entry.style);
                tagCount += entry.tags.Count;
                captionCount += entry.captions.Count;
            }

            EditorGUILayout.LabelField($"Entries: {sourceDictionary.entries.Count}");
            EditorGUILayout.LabelField($"Content Directions: {directions.Count}");
            EditorGUILayout.LabelField($"Styles: {styles.Count}");
            EditorGUILayout.LabelField($"Total Tags: {tagCount}");
            EditorGUILayout.LabelField($"Total Captions: {captionCount}");
        }

        // Export button
        EditorGUILayout.Space();
        GUI.enabled = sourceDictionary != null && !string.IsNullOrEmpty(exportPath) && (exportTagsSelected || exportCaptionsSelected);
        if (GUILayout.Button("Export to CSV"))
        {
            ExportToCSV();
        }
        GUI.enabled = true;
    }

    private void ExportToCSV()
    {
        if (sourceDictionary == null)
        {
            EditorUtility.DisplayDialog("Error", "Please select a source TagCaptionDictionary asset.", "OK");
            return;
        }

        try
        {
            int exportedItems;
            TagCaptionCsv.WriteFile(exportPath, sourceDictionary.entries,
                exportTagsSelected, exportCaptionsSelected, out exportedItems);
            EditorUtility.DisplayDialog("Export Successful", $"Successfully exported {exportedItems} items to CSV.", "OK");
        }
        catch (System.Exception ex)
        {
            EditorUtility.DisplayDialog("Export Failed", $"Failed to export to CSV: {ex.Message}", "OK");
        }
    }

}
#endif
