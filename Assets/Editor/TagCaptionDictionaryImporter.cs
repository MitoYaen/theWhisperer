using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;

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

    // CSV column indices for easy reference
    private enum CSVColumns
    {
        Type = 0,
        ContentDirection = 1,
        Style = 2,
        Text = 3,
        EngagementValue = 4,
        RiskValue = 5
    }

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

        using (StringReader reader = new StringReader(content))
        {
            string line;
            int count = 0;

            while ((line = reader.ReadLine()) != null && count < previewLimit)
            {
                previewData.Add(ParseCSVLine(line));
                count++;
            }
        }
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

        string content = GetCSVContent();
        if (string.IsNullOrEmpty(content))
        {
            EditorUtility.DisplayDialog("Error", "Could not read CSV file.", "OK");
            return;
        }

        // Create a dictionary for quick lookups of existing entries
        Dictionary<TagCaptionDictionary.ContentDirection, Dictionary<TagCaptionDictionary.Style, TagCaptionDictionary.TagCaptionEntry>> entriesLookup =
            new Dictionary<TagCaptionDictionary.ContentDirection, Dictionary<TagCaptionDictionary.Style, TagCaptionDictionary.TagCaptionEntry>>();

        // Initialize or clear the entries if not appending
        if (!appendData)
        {
            targetDictionary.entries.Clear();
        }
        else
        {
            // If appending, build a lookup dictionary for existing entries
            foreach (var entry in targetDictionary.entries)
            {
                if (!entriesLookup.ContainsKey(entry.contentDirection))
                {
                    entriesLookup[entry.contentDirection] = new Dictionary<TagCaptionDictionary.Style, TagCaptionDictionary.TagCaptionEntry>();
                }
                entriesLookup[entry.contentDirection][entry.style] = entry;
            }
        }

        int importedCount = 0;
        int lineNumber = 0;
        List<string> errors = new List<string>();

        using (StringReader reader = new StringReader(content))
        {
            string line;

            // Skip header line
            reader.ReadLine();
            lineNumber++;

            while ((line = reader.ReadLine()) != null)
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line)) continue;

                string[] values = ParseCSVLine(line);
                if (values.Length < 6)
                {
                    errors.Add($"Line {lineNumber}: Not enough columns. Expected 6, got {values.Length}");
                    continue;
                }

                try
                {
                    // Get or create the entry for this ContentDirection and Style
                    TagCaptionDictionary.ContentDirection contentDirection;
                    TagCaptionDictionary.Style style;

                    if (!TryParseEnum(values[(int)CSVColumns.ContentDirection], out contentDirection))
                    {
                        errors.Add($"Line {lineNumber}: Invalid ContentDirection '{values[(int)CSVColumns.ContentDirection]}'");
                        continue;
                    }

                    if (!TryParseEnum(values[(int)CSVColumns.Style], out style))
                    {
                        errors.Add($"Line {lineNumber}: Invalid Style '{values[(int)CSVColumns.Style]}'");
                        continue;
                    }

                    // Get or create entry
                    TagCaptionDictionary.TagCaptionEntry entry = GetOrCreateEntry(entriesLookup, contentDirection, style);

                    // Determine if this is a Tag or Caption
                    string type = values[(int)CSVColumns.Type].Trim();
                    string text = values[(int)CSVColumns.Text].Trim();

                    int engagementValue;
                    float riskValue;

                    if (!int.TryParse(values[(int)CSVColumns.EngagementValue], out engagementValue))
                    {
                        errors.Add($"Line {lineNumber}: Invalid EngagementValue '{values[(int)CSVColumns.EngagementValue]}'");
                        continue;
                    }

                    if (!float.TryParse(values[(int)CSVColumns.RiskValue], out riskValue))
                    {
                        errors.Add($"Line {lineNumber}: Invalid RiskValue '{values[(int)CSVColumns.RiskValue]}'");
                        continue;
                    }

                    if (type.Equals("Tag", System.StringComparison.OrdinalIgnoreCase))
                    {
                        // Add Tag
                        TagCaptionDictionary.TagData tagData = new TagCaptionDictionary.TagData
                        {
                            text = text,
                            engagementValue = engagementValue,
                            riskValue = riskValue
                        };

                        // Skip duplicate tags
                        if (!entry.tags.Any(t => t.text == text))
                        {
                            entry.tags.Add(tagData);
                            importedCount++;
                        }
                    }
                    else if (type.Equals("Caption", System.StringComparison.OrdinalIgnoreCase))
                    {
                        // Add Caption
                        TagCaptionDictionary.CaptionData captionData = new TagCaptionDictionary.CaptionData
                        {
                            text = text,
                            engagementValue = engagementValue,
                            riskValue = riskValue
                        };

                        // Skip duplicate captions
                        if (!entry.captions.Any(c => c.text == text))
                        {
                            entry.captions.Add(captionData);
                            importedCount++;
                        }
                    }
                    else
                    {
                        errors.Add($"Line {lineNumber}: Invalid Type '{type}'. Must be 'Tag' or 'Caption'");
                    }
                }
                catch (System.Exception ex)
                {
                    errors.Add($"Line {lineNumber}: Error processing line - {ex.Message}");
                }
            }
        }

        // Save the changes to the target dictionary
        EditorUtility.SetDirty(targetDictionary);
        AssetDatabase.SaveAssets();

        // Display results
        if (errors.Count > 0)
        {
            string errorMessage = $"Imported {importedCount} items with {errors.Count} errors:\n\n" + string.Join("\n", errors);
            EditorUtility.DisplayDialog("Import Completed with Errors", errorMessage, "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Import Successful", $"Successfully imported {importedCount} items.", "OK");
        }
    }

    private TagCaptionDictionary.TagCaptionEntry GetOrCreateEntry(
        Dictionary<TagCaptionDictionary.ContentDirection, Dictionary<TagCaptionDictionary.Style, TagCaptionDictionary.TagCaptionEntry>> lookup,
        TagCaptionDictionary.ContentDirection direction,
        TagCaptionDictionary.Style style)
    {
        // Check if entry already exists
        if (lookup.ContainsKey(direction) && lookup[direction].ContainsKey(style))
        {
            return lookup[direction][style];
        }

        // Find if entry exists in the target dictionary
        TagCaptionDictionary.TagCaptionEntry existingEntry = targetDictionary.entries
            .FirstOrDefault(e => e.contentDirection == direction && e.style == style);

        if (existingEntry != null)
        {
            if (!lookup.ContainsKey(direction))
            {
                lookup[direction] = new Dictionary<TagCaptionDictionary.Style, TagCaptionDictionary.TagCaptionEntry>();
            }
            lookup[direction][style] = existingEntry;
            return existingEntry;
        }

        // Create new entry
        TagCaptionDictionary.TagCaptionEntry newEntry = new TagCaptionDictionary.TagCaptionEntry
        {
            contentDirection = direction,
            style = style,
            tags = new List<TagCaptionDictionary.TagData>(),
            captions = new List<TagCaptionDictionary.CaptionData>()
        };

        targetDictionary.entries.Add(newEntry);

        // Add to lookup for future reference
        if (!lookup.ContainsKey(direction))
        {
            lookup[direction] = new Dictionary<TagCaptionDictionary.Style, TagCaptionDictionary.TagCaptionEntry>();
        }
        lookup[direction][style] = newEntry;

        return newEntry;
    }

    private bool TryParseEnum<T>(string value, out T result) where T : System.Enum
    {
        try
        {
            result = (T)System.Enum.Parse(typeof(T), value, true);
            return true;
        }
        catch
        {
            result = default(T);
            return false;
        }
    }

    private string[] ParseCSVLine(string line)
    {
        List<string> result = new List<string>();
        bool inQuotes = false;
        System.Text.StringBuilder currentValue = new System.Text.StringBuilder();

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    // Double quotes inside quotes - add a single quote
                    currentValue.Append('"');
                    i++;
                }
                else
                {
                    // Toggle quote state
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                // End of value
                result.Add(currentValue.ToString());
                currentValue.Clear();
            }
            else
            {
                // Regular character
                currentValue.Append(c);
            }
        }

        // Add the last value
        result.Add(currentValue.ToString());

        return result.ToArray();
    }
}
#endif