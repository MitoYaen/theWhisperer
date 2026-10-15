using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "TagCaptionDictionary", menuName = "Game/TagCaptionDictionary")]
public class TagCaptionDictionary : ScriptableObject
{
    public enum ContentDirection
    {
        ProtestOrganization,
        EyewitnessReport,
        CensorshipAwareness,
        PoliticalCommentary,
        InternationalSolidarity,
        Martyrdom,
        Disinformation
    }

    public enum Style { Stealth, Amplify, Meme }

    [System.Serializable]
    public struct TagData
    {
        public string text;
        public int engagementValue;
        public float riskValue;
    }

    [System.Serializable]
    public struct CaptionData
    {
        public string text;
        public int engagementValue;
        public float riskValue;
    }

    [System.Serializable]
    public class TagCaptionEntry
    {
        public ContentDirection contentDirection;
        public Style style;
        public List<TagData> tags = new List<TagData>();
        public List<CaptionData> captions = new List<CaptionData>();
    }

    public List<TagCaptionEntry> entries = new List<TagCaptionEntry>();

    private Dictionary<ContentDirection, Dictionary<Style, TagCaptionEntry>> lookup;

    private void OnEnable()
    {
        RebuildLookup();
#if UNITY_EDITOR
        UnityEditor.Undo.undoRedoPerformed -= RebuildLookup;
        UnityEditor.Undo.undoRedoPerformed += RebuildLookup;
#endif
    }

#if UNITY_EDITOR
    private void OnDisable()
    {
        UnityEditor.Undo.undoRedoPerformed -= RebuildLookup;
    }
#endif

    /// <summary>Refresh cached lists after a validated editor import or Undo/Redo.</summary>
    public void RebuildLookup()
    {
        lookup = new Dictionary<ContentDirection, Dictionary<Style, TagCaptionEntry>>();

        foreach (var entry in entries)
        {
            if (!lookup.ContainsKey(entry.contentDirection))
            {
                lookup[entry.contentDirection] = new Dictionary<Style, TagCaptionEntry>();
            }
            lookup[entry.contentDirection][entry.style] = entry;
        }
    }

    /// <summary>
    /// Get list of tags by direction and style.
    /// </summary>
    public List<TagData> GetTags(ContentDirection direction, Style textStyle)
    {
        if (lookup.ContainsKey(direction) && lookup[direction].ContainsKey(textStyle))
        {
            return lookup[direction][textStyle].tags;
        }
        return new List<TagData>();
    }

    /// <summary>
    /// Get list of captions by direction and style.
    /// </summary>
    public List<CaptionData> GetCaptions(ContentDirection direction, Style textStyle)
    {
        if (lookup.ContainsKey(direction) && lookup[direction].ContainsKey(textStyle))
        {
            return lookup[direction][textStyle].captions;
        }
        return new List<CaptionData>();
    }
}
