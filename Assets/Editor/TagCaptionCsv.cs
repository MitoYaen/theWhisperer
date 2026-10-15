using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

/// <summary>Shared, side-effect-free CSV contract for the editor importer and exporter.</summary>
public static class TagCaptionCsv
{
    public const string Header = "Type,ContentDirection,Style,Text,EngagementValue,RiskValue";
    private static readonly string[] Columns = Header.Split(',');

    public static bool TryStage(string content, IList<TagCaptionDictionary.TagCaptionEntry> existing,
        bool append, out List<TagCaptionDictionary.TagCaptionEntry> staged,
        out int importedCount, out List<string> errors)
    {
        staged = null;
        importedCount = 0;
        List<string[]> records;
        if (!TryReadRecords(content, out records, out errors)) return false;
        int first = records.Count > 0 && IsHeader(records[0]) ? 1 : 0;
        if (records.Count == first)
        {
            errors.Add("CSV contains no data records; the dictionary was not changed.");
            return false;
        }

        // Clone nested lists as well as entries. Append must never mutate the original.
        var candidate = new List<TagCaptionDictionary.TagCaptionEntry>();
        if (append && existing != null)
        {
            foreach (var entry in existing)
            {
                if (entry == null || entry.tags == null || entry.captions == null)
                {
                    errors.Add("Existing dictionary contains a null entry or list.");
                    return false;
                }
                candidate.Add(new TagCaptionDictionary.TagCaptionEntry
                {
                    contentDirection = entry.contentDirection,
                    style = entry.style,
                    tags = new List<TagCaptionDictionary.TagData>(entry.tags),
                    captions = new List<TagCaptionDictionary.CaptionData>(entry.captions)
                });
            }
        }

        int count = 0;
        for (int i = first; i < records.Count; i++)
        {
            string[] row = records[i];
            string location = "Record " + (i + 1) + ": ";
            if (row.Length != Columns.Length)
            {
                errors.Add(location + "Expected exactly 6 columns, got " + row.Length + ".");
                continue;
            }
            string type = row[0].Trim();
            bool isTag = type.Equals("Tag", StringComparison.OrdinalIgnoreCase);
            bool isCaption = type.Equals("Caption", StringComparison.OrdinalIgnoreCase);
            TagCaptionDictionary.ContentDirection direction;
            TagCaptionDictionary.Style style;
            int engagement;
            float risk;
            int errorsBefore = errors.Count;
            if (!isTag && !isCaption) errors.Add(location + "Type must be Tag or Caption.");
            if (!TryNamedEnum(row[1], out direction)) errors.Add(location + "Invalid ContentDirection '" + row[1] + "'.");
            if (!TryNamedEnum(row[2], out style)) errors.Add(location + "Invalid Style '" + row[2] + "'.");
            if (string.IsNullOrWhiteSpace(row[3])) errors.Add(location + "Text cannot be empty.");
            if (!int.TryParse(row[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out engagement))
                errors.Add(location + "EngagementValue must be a 32-bit integer.");
            if (!float.TryParse(row[5], NumberStyles.Float, CultureInfo.InvariantCulture, out risk)
                || float.IsNaN(risk) || float.IsInfinity(risk))
                errors.Add(location + "RiskValue must be a finite number using a decimal point.");
            if (errors.Count != errorsBefore) continue;

            // Match the runtime dictionary's last-entry-wins group lookup.
            var entry = candidate.LastOrDefault(e => e.contentDirection == direction && e.style == style);
            if (entry == null)
            {
                entry = new TagCaptionDictionary.TagCaptionEntry { contentDirection = direction, style = style };
                candidate.Add(entry);
            }
            // First exact text wins within each type/direction/style, including existing append data.
            // Preserve text whitespace: trimming it would break exported text round trips.
            if (isTag && !entry.tags.Any(t => t.text == row[3]))
            {
                entry.tags.Add(new TagCaptionDictionary.TagData { text = row[3], engagementValue = engagement, riskValue = risk });
                count++;
            }
            else if (isCaption && !entry.captions.Any(c => c.text == row[3]))
            {
                entry.captions.Add(new TagCaptionDictionary.CaptionData { text = row[3], engagementValue = engagement, riskValue = risk });
                count++;
            }
        }
        if (errors.Count > 0) return false;
        staged = candidate;
        importedCount = count;
        return true;
    }

    private static bool TryNamedEnum<T>(string value, out T result) where T : struct
    {
        string trimmed = value.Trim();
        // Enum.TryParse also accepts undefined numbers and comma-separated combinations.
        foreach (string name in Enum.GetNames(typeof(T)))
        {
            if (name.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
            {
                result = (T)Enum.Parse(typeof(T), name);
                return true;
            }
        }
        result = default(T);
        return false;
    }

    public static bool IsHeader(string[] row)
    {
        return row.Length == Columns.Length && row.Select((cell, i) =>
            cell.Trim().Equals(Columns[i], StringComparison.OrdinalIgnoreCase)).All(equal => equal);
    }

    /// <summary>Reads logical CSV records, including quoted CR/LF, escaped quotes and UTF-8 BOM.</summary>
    public static bool TryReadRecords(string content, out List<string[]> records, out List<string> errors)
    {
        records = new List<string[]>();
        errors = new List<string>();
        if (string.IsNullOrWhiteSpace(content)) return true;
        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false, closedQuote = false, recordStarted = false;
        int line = 1;
        int start = content[0] == '\uFEFF' ? 1 : 0;
        for (int i = start; i < content.Length; i++)
        {
            char ch = content[i];
            if (quoted)
            {
                if (ch == '"')
                {
                    if (i + 1 < content.Length && content[i + 1] == '"') { cell.Append('"'); i++; }
                    else { quoted = false; closedQuote = true; }
                }
                else { cell.Append(ch); if (ch == '\n' || (ch == '\r' && (i + 1 == content.Length || content[i + 1] != '\n'))) line++; }
                continue;
            }
            if (ch == ',' || ch == '\r' || ch == '\n')
            {
                row.Add(cell.ToString());
                cell.Length = 0;
                closedQuote = false;
                if (ch == ',') recordStarted = true;
                else
                {
                    if (recordStarted || row.Count > 1 || !string.IsNullOrWhiteSpace(row[0])) records.Add(row.ToArray());
                    row.Clear();
                    recordStarted = false;
                    if (ch == '\r' && i + 1 < content.Length && content[i + 1] == '\n') i++;
                    line++;
                }
            }
            else if (closedQuote)
            {
                errors.Add("Line " + line + ": Unexpected character after closing quote.");
                return false;
            }
            else if (ch == '"')
            {
                if (cell.Length != 0)
                {
                    errors.Add("Line " + line + ": Quote inside an unquoted field.");
                    return false;
                }
                quoted = true;
                recordStarted = true;
            }
            else cell.Append(ch);
        }
        if (quoted)
        {
            errors.Add("Line " + line + ": Unterminated quoted field.");
            return false;
        }
        if (recordStarted || row.Count > 0 || cell.Length > 0)
        {
            row.Add(cell.ToString());
            if (recordStarted || row.Count > 1 || !string.IsNullOrWhiteSpace(row[0])) records.Add(row.ToArray());
        }
        return true;
    }

    public static string Export(IList<TagCaptionDictionary.TagCaptionEntry> entries,
        bool includeTags, bool includeCaptions, out int exportedCount)
    {
        if (entries == null) throw new ArgumentException("Dictionary entries cannot be null.");
        if (!includeTags && !includeCaptions) throw new ArgumentException("Select at least one content type.");
        var csv = new StringBuilder(Header).Append('\n');
        exportedCount = 0;
        foreach (var entry in entries)
        {
            if (entry == null || !Enum.IsDefined(typeof(TagCaptionDictionary.ContentDirection), entry.contentDirection)
                || !Enum.IsDefined(typeof(TagCaptionDictionary.Style), entry.style))
                throw new ArgumentException("Dictionary contains a null entry or undefined enum value.");
            if (includeTags)
            {
                if (entry.tags == null) throw new ArgumentException("Tag list cannot be null.");
                foreach (var tag in entry.tags)
                {
                    AppendRow(csv, "Tag", entry, tag.text, tag.engagementValue, tag.riskValue);
                    exportedCount++;
                }
            }
            if (includeCaptions)
            {
                if (entry.captions == null) throw new ArgumentException("Caption list cannot be null.");
                foreach (var caption in entry.captions)
                {
                    AppendRow(csv, "Caption", entry, caption.text, caption.engagementValue, caption.riskValue);
                    exportedCount++;
                }
            }
        }
        if (exportedCount == 0) throw new ArgumentException("No selected data records to export.");
        return csv.ToString();
    }

    private static void AppendRow(StringBuilder csv, string type, TagCaptionDictionary.TagCaptionEntry entry,
        string text, int engagement, float risk)
    {
        if (string.IsNullOrWhiteSpace(text) || float.IsNaN(risk) || float.IsInfinity(risk))
            throw new ArgumentException("Exported text must be nonempty and RiskValue must be finite.");
        csv.Append(type).Append(',').Append(entry.contentDirection).Append(',').Append(entry.style).Append(',');
        if (text.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            csv.Append('"').Append(text.Replace("\"", "\"\"")).Append('"');
        else csv.Append(text);
        csv.Append(',').Append(engagement.ToString(CultureInfo.InvariantCulture)).Append(',')
            .Append(risk.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
    }

    /// <summary>Serialize/validate first; replace only after a complete same-directory temporary write.</summary>
    public static void WriteFile(string path, IList<TagCaptionDictionary.TagCaptionEntry> entries,
        bool includeTags, bool includeCaptions, out int exportedCount)
    {
        string csv = Export(entries, includeTags, includeCaptions, out exportedCount);
        string fullPath = Path.GetFullPath(path);
        string temporaryPath = Path.Combine(Path.GetDirectoryName(fullPath), "." + Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllText(temporaryPath, csv, new UTF8Encoding(false));
            if (File.Exists(fullPath)) File.Replace(temporaryPath, fullPath, null);
            else File.Move(temporaryPath, fullPath);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }
}
