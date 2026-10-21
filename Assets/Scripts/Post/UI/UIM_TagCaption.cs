using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;

public class UIM_TagCaption : MonoBehaviour
{
    public enum TagOrCaption { Tag, Caption }

    [System.Serializable]
    public class TagCaptionButtonSlot
    {
        public TagCaptionDictionary.Style style;
        public TagOrCaption type;
        public Button button;

        [HideInInspector] public bool isSelected;
        [HideInInspector] public string selectedText;
        [HideInInspector] public int selectedEngagement;
        [HideInInspector] public float selectedRisk;
    }

    [Header("Button Slot Setup")]
    public List<TagCaptionButtonSlot> buttonSlots;

    public PostingFlowManager flowManager;

    private PostData postData;
    private TagCaptionDictionary tagCaptionDictionary;
    private TagCaptionDictionary.ContentDirection contentDirection;

    [Header("Limits")]
    [SerializeField] private bool canSelectUpToThreeTags = true;
    [SerializeField] private bool canSelectOnlyOneCaption = true;

    [Header("Caption Settings")]
    [SerializeField] private bool captionDirectOverwrite = false;

    [HideInInspector] public int selectedTagCount = 0;
    private bool hasSelectedCaption = false;

    [Header("Debug")]
    [SerializeField] private bool debugLog;

    private bool hasInit = false;
    private UIM_PostDataLoader postDataLoader;
    private bool shouldReinitialize = false;

    void Start()
    {
        if (flowManager == null)
        {
            flowManager = FindObjectOfType<PostingFlowManager>();
        }
    }

    public void Invoke(UIM_PostDataLoader PDL)
    {
        // Keep choices between visits
        postDataLoader = PDL;

        if (!hasInit || shouldReinitialize)
        {
            Init(PDL);
            shouldReinitialize = false;
            GameUtils.Log("UI initialized");
        }
        else
        {
            gameObject.SetActive(true);
            GameUtils.Log("UI activated (without reinitialization)");
        }
    }

    public void Init(UIM_PostDataLoader PDL)
    {
        postDataLoader = PDL;
        LoadPostData();
        ConfigureButtons();
        hasInit = true;
        gameObject.SetActive(true);
        GameUtils.Log("UIM_TagCaption Initialized.", debugLog);
    }

    public void Reset()
    {
        ResetAllSelections();

        selectedTagCount = 0;
        hasSelectedCaption = false;

        // Rebuild on next Invoke
        shouldReinitialize = true;
        GameUtils.Log("UIM_TagCaption Reset completed.", debugLog);
    }

    private void ResetAllSelections()
    {
        foreach (var slot in buttonSlots)
        {
            slot.isSelected = false;

            if (slot.button != null)
            {
                UpdateButtonStyle(slot.button, false);
                slot.button.onClick.RemoveAllListeners();
            }
        }

        if (postData != null)
        {
            postData.Tag1 = "";
            postData.Tag2 = "";
            postData.Tag3 = "";
            postData.QuoteFromTheSource = "";
        }
    }

    void LoadPostData()
    {
        if (postDataLoader == null)
        {
            GameUtils.LogWarning("PostDataLoader is null.", debugLog);
            return;
        }

        postData = postDataLoader.postDataInstance;
        if (postData == null)
        {
            GameUtils.LogWarning("postDataInstance is null in PostDataLoader.", debugLog);
            return;
        }

        contentDirection = postData.contentDirection;
        tagCaptionDictionary = postData.tagCaptionDictionary;

        if (tagCaptionDictionary == null)
        {
            GameUtils.LogWarning("TagCaptionDictionary is null in PostData.", debugLog);
        }

        selectedTagCount = 0;
        hasSelectedCaption = false;

        UpdateButtonSelectionStates();

        GameUtils.Log($"Loaded PostData with {selectedTagCount} tags and caption: {hasSelectedCaption}", debugLog);
    }

    private void UpdateButtonSelectionStates()
    {
        foreach (var slot in buttonSlots)
        {
            bool shouldBeSelected = false;

            if (slot.type == TagOrCaption.Tag)
            {
                shouldBeSelected =
                    slot.selectedText == postData.Tag1 ||
                    slot.selectedText == postData.Tag2 ||
                    slot.selectedText == postData.Tag3;
            }
            else
            {
                shouldBeSelected = slot.selectedText == postData.QuoteFromTheSource;
            }

            slot.isSelected = shouldBeSelected;
            if (slot.button != null)
            {
                UpdateButtonStyle(slot.button, shouldBeSelected);
            }
        }
    }

    void ConfigureButtons()
    {
        if (postData == null || tagCaptionDictionary == null)
        {
            GameUtils.LogWarning("No postData or tagCaptionDictionary to configure buttons.", debugLog);
            return;
        }

        // One shuffle per type/style, no repeats
        Dictionary<(TagOrCaption, TagCaptionDictionary.Style), Queue<int>> randomizedIndices
            = new Dictionary<(TagOrCaption, TagCaptionDictionary.Style), Queue<int>>();

        for (int slotIndex = 0; slotIndex < buttonSlots.Count; slotIndex++)
        {
            var slot = buttonSlots[slotIndex];
            if (slot.button == null)
            {
                GameUtils.LogWarning($"Slot {slotIndex} has no assigned button.", debugLog);
                continue;
            }

            var key = (slot.type, slot.style);

            if (!randomizedIndices.ContainsKey(key))
            {
                int itemCount = (slot.type == TagOrCaption.Tag)
                    ? tagCaptionDictionary.GetTags(contentDirection, slot.style).Count
                    : tagCaptionDictionary.GetCaptions(contentDirection, slot.style).Count;

                List<int> indices = new List<int>();
                for (int i = 0; i < itemCount; i++)
                {
                    indices.Add(i);
                }
                Shuffle(indices);

                randomizedIndices[key] = new Queue<int>(indices);
            }

            string pickedText = "";
            string buttonText = "";
            int pickedEng = 0;
            float pickedRisk = 0f;

            if (randomizedIndices[key].Count > 0)
            {
                int selectedIndex = randomizedIndices[key].Dequeue();
                if (slot.type == TagOrCaption.Tag)
                {
                    var tags = tagCaptionDictionary.GetTags(contentDirection, slot.style);
                    if (selectedIndex < tags.Count)
                    {
                        var selectedTag = tags[selectedIndex];
                        pickedText = selectedTag.text;
                        buttonText = "#" + pickedText;
                        pickedEng = selectedTag.engagementValue;
                        pickedRisk = selectedTag.riskValue;
                    }
                }
                else
                {
                    var captions = tagCaptionDictionary.GetCaptions(contentDirection, slot.style);
                    if (selectedIndex < captions.Count)
                    {
                        var selectedCaption = captions[selectedIndex];
                        pickedText = selectedCaption.text;

                        switch (slot.style)
                        {
                            case TagCaptionDictionary.Style.Stealth:
                                buttonText = "\"Stealthy\"Caption";
                                break;
                            case TagCaptionDictionary.Style.Amplify:
                                buttonText = "\"Direct\"Caption";
                                break;
                            case TagCaptionDictionary.Style.Meme:
                                buttonText = "\"Meme\"Caption";
                                break;
                            default:
                                break;
                        }


                        pickedEng = selectedCaption.engagementValue;
                        pickedRisk = selectedCaption.riskValue;
                    }
                }
            }
            else
            {
                GameUtils.LogWarning($"No more unique items available for {contentDirection}, {slot.style}, {slot.type}.", debugLog);
                pickedText = "N/A";
                pickedEng = 0;
                pickedRisk = 0;
            }

            bool wasSelected = slot.isSelected;
            string originalText = slot.selectedText;

            slot.selectedText = pickedText;
            slot.selectedEngagement = pickedEng;
            slot.selectedRisk = pickedRisk;

            // Keep selected text in sync after a reroll
            if (wasSelected && originalText != pickedText)
            {
                if (slot.type == TagOrCaption.Tag)
                {
                    RemoveSpecificTag(originalText);
                    SetPostDataTag(pickedText, true);
                }
                else
                {
                    if (postData.QuoteFromTheSource == originalText)
                    {
                        postData.QuoteFromTheSource = pickedText;
                    }
                }
            }

            UpdateButtonLabel(slot.button, buttonText);

            slot.button.onClick.RemoveAllListeners();
            int indexCopy = slotIndex; // Capture this slot
            slot.button.onClick.AddListener(() => OnTagCaptionButtonClicked(indexCopy));

            UpdateButtonStyle(slot.button, slot.isSelected);

            GameUtils.Log($"Configured slot {slotIndex} with text: {pickedText}", debugLog);
        }
    }

    void OnTagCaptionButtonClicked(int slotIndex)
    {
        if (postData == null)
        {
            GameUtils.LogWarning("No postData in OnTagCaptionButtonClicked", debugLog);
            return;
        }

        var slot = buttonSlots[slotIndex];

        if (slot.type == TagOrCaption.Caption && captionDirectOverwrite)
        {
            // Undo the old caption's score before replacing it
            if (hasSelectedCaption && !string.IsNullOrEmpty(postData.QuoteFromTheSource))
            {
                foreach (var oldSlot in buttonSlots)
                {
                    if (oldSlot.type == TagOrCaption.Caption && oldSlot.isSelected)
                    {
                        postData.initialEngagement -= oldSlot.selectedEngagement;
                        postData.riskLevel -= oldSlot.selectedRisk;
                        oldSlot.isSelected = false;
                        UpdateButtonStyle(oldSlot.button, false);
                        break;
                    }
                }
            }

            postData.QuoteFromTheSource = slot.selectedText;
            postData.initialEngagement += slot.selectedEngagement;
            postData.riskLevel += slot.selectedRisk;

            slot.isSelected = true;
            UpdateButtonStyle(slot.button, true);
            hasSelectedCaption = true;

            GameUtils.Log($"Caption OVERWRITTEN => {slot.selectedText}", debugLog);
            return;
        }

        if (slot.isSelected)
        {
            DeselectSlot(slotIndex);
        }
        else
        {
            if (slot.type == TagOrCaption.Tag)
            {
                if (canSelectUpToThreeTags && selectedTagCount >= 3)
                {
                    GameUtils.Log("Already selected " + selectedTagCount.ToString() + " tags, cannot select more.", debugLog);
                    return;
                }
                SelectSlot(slotIndex);
            }
            else
            {
                if (canSelectOnlyOneCaption && hasSelectedCaption)
                {
                    GameUtils.Log("Already selected 1 caption, cannot select more.", debugLog);
                    return;
                }
                SelectSlot(slotIndex);
            }
        }
    }

    void SelectSlot(int slotIndex)
    {
        var slot = buttonSlots[slotIndex];

        if (slot.type == TagOrCaption.Tag)
        {
            selectedTagCount++;
            SetPostDataTag(slot.selectedText, true);
        }
        else
        {
            postData.QuoteFromTheSource = slot.selectedText;
            hasSelectedCaption = true;
        }

        postData.initialEngagement += slot.selectedEngagement;
        postData.riskLevel += slot.selectedRisk;

        slot.isSelected = true;
        UpdateButtonStyle(slot.button, true);

        GameUtils.Log($"Slot {slotIndex} SELECTED => {slot.selectedText}", debugLog);
    }

    void DeselectSlot(int slotIndex)
    {
        var slot = buttonSlots[slotIndex];

        if (slot.type == TagOrCaption.Tag)
        {
            // Remove by text; selection order can change
            RemoveSpecificTag(slot.selectedText);
            selectedTagCount = Mathf.Max(0, selectedTagCount - 1);

            CompactTags();
        }
        else
        {
            if (postData.QuoteFromTheSource == slot.selectedText)
                postData.QuoteFromTheSource = "";
            hasSelectedCaption = false;
        }

        postData.initialEngagement -= slot.selectedEngagement;
        postData.riskLevel -= slot.selectedRisk;
        if (postData.initialEngagement < 0) postData.initialEngagement = 0;
        if (postData.riskLevel < 0) postData.riskLevel = 0;

        slot.isSelected = false;
        UpdateButtonStyle(slot.button, false);

        GameUtils.Log($"Slot {slotIndex} DE-SELECTED => {slot.selectedText}", debugLog);
    }

    private void UpdateButtonStyle(Button button, bool isSelected)
    {
        if (button == null) return;

        ColorBlock colors = button.colors;
        if (isSelected)
        {
            colors.normalColor = new Color(0.7f, 0.7f, 1.0f);
        }
        else
        {
            colors.normalColor = new Color(1.0f, 1.0f, 1.0f);
        }
        button.colors = colors;
    }

    private void RemoveSpecificTag(string tagToRemove)
    {
        if (postData.Tag1 == tagToRemove)
        {
            postData.Tag1 = "";
            return;
        }
        if (postData.Tag2 == tagToRemove)
        {
            postData.Tag2 = "";
            return;
        }
        if (postData.Tag3 == tagToRemove)
        {
            postData.Tag3 = "";
            return;
        }
    }

    private void CompactTags()
    {
        if (string.IsNullOrEmpty(postData.Tag1) && !string.IsNullOrEmpty(postData.Tag2))
        {
            postData.Tag1 = postData.Tag2;
            postData.Tag2 = postData.Tag3;
            postData.Tag3 = "";
            return;
        }
        else if (string.IsNullOrEmpty(postData.Tag2) && !string.IsNullOrEmpty(postData.Tag3))
        {
            postData.Tag2 = postData.Tag3;
            postData.Tag3 = "";
            return;
        }
    }

    void SetPostDataTag(string text, bool IsAdd)
    {
        if (IsAdd)
        {
            switch (selectedTagCount)
            {
                case 1:
                    postData.Tag1 = text;
                    postData.IsTag1Changed = true;
                    break;
                case 2:
                    postData.Tag2 = text;
                    postData.IsTag2Changed = true;
                    break;
                case 3:
                    postData.Tag3 = text;
                    postData.IsTag3Changed = true;
                    break;
                default:
                    break;
            }
        }
        else
        {
            switch (selectedTagCount)
            {
                case 1:
                    postData.Tag1 = "";
                    break;
                case 2:
                    postData.Tag2 = "";
                    break;
                case 3:
                    postData.Tag3 = "";
                    break;
                default:
                    break;
            }
        }
    }

    void Shuffle<T>(List<T> list)
    {
        System.Random rng = new System.Random();
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            T temp = list[k];
            list[k] = list[n];
            list[n] = temp;
        }
    }

    void UpdateButtonLabel(Button btn, string text)
    {
        if (btn == null) return;
        TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.text = text;
            return;
        }
        Text legacy = btn.GetComponentInChildren<Text>();
        if (legacy != null)
        {
            legacy.text = text;
        }
    }
}