using UnityEngine;
using UnityEditor;
using System.IO;
using System.Text;
using System.Collections.Generic;

#if UNITY_EDITOR
public class TagCaptionDictionaryExporter : EditorWindow
{
    private TagCaptionDictionary sourceDictionary;
    private string exportPath = "";
    private bool includeHeaders = true;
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

        includeHeaders = EditorGUILayout.Toggle("Include Headers", includeHeaders);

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
            StringBuilder csv = new StringBuilder();

            // Add headers
            if (includeHeaders)
            {
                csv.AppendLine("Type,ContentDirection,Style,Text,EngagementValue,RiskValue");
            }

            int exportedItems = 0;

            // Process all entries
            foreach (var entry in sourceDictionary.entries)
            {
                string contentDirection = entry.contentDirection.ToString();
                string style = entry.style.ToString();

                // Export tags
                if (exportTagsSelected)
                {
                    foreach (var tag in entry.tags)
                    {
                        string line = FormatCSVLine("Tag", contentDirection, style, tag.text, tag.engagementValue, tag.riskValue);
                        csv.AppendLine(line);
                        exportedItems++;
                    }
                }

                // Export captions
                if (exportCaptionsSelected)
                {
                    foreach (var caption in entry.captions)
                    {
                        string line = FormatCSVLine("Caption", contentDirection, style, caption.text, caption.engagementValue, caption.riskValue);
                        csv.AppendLine(line);
                        exportedItems++;
                    }
                }
            }

            // Write to file
            File.WriteAllText(exportPath, csv.ToString(), System.Text.Encoding.UTF8);
            EditorUtility.DisplayDialog("Export Successful", $"Successfully exported {exportedItems} items to CSV.", "OK");
        }
        catch (System.Exception ex)
        {
            EditorUtility.DisplayDialog("Export Failed", $"Failed to export to CSV: {ex.Message}", "OK");
        }
    }

    private string FormatCSVLine(string type, string contentDirection, string style, string text, int engagementValue, float riskValue)
    {
        // Escape text properly for CSV
        string escapedText = text.Contains(",") || text.Contains("\"") || text.Contains("\n")
            ? "\"" + text.Replace("\"", "\"\"") + "\""
            : text;

        return $"{type},{contentDirection},{style},{escapedText},{engagementValue},{riskValue}";
    }
}
#endif