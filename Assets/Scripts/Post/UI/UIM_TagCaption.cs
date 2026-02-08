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

    // 添加對PostingFlowManager的引用
    public PostingFlowManager flowManager;

    // 從 UIM_PostDataLoader 中抓
    private PostData postData;
    private TagCaptionDictionary tagCaptionDictionary;
    private TagCaptionDictionary.ContentDirection contentDirection;

    [Header("Limits")]
    [SerializeField] private bool canSelectUpToThreeTags = true;
    [SerializeField] private bool canSelectOnlyOneCaption = true;

    // 新增: 指定Caption是否為直接覆蓋模式
    [Header("Caption Settings")]
    [SerializeField] private bool captionDirectOverwrite = false;

    [HideInInspector] public int selectedTagCount = 0;
    private bool hasSelectedCaption = false;

    [Header("Debug")]
    [SerializeField] private bool debugLog;

    private bool hasInit = false;
    private UIM_PostDataLoader postDataLoader;
    private bool shouldReinitialize = false;

    //------------------------------------------------------------------------
    // Init
    //------------------------------------------------------------------------
    void Start()
    {
        // 如果沒有指定flowManager，則在場景中查找
        if (flowManager == null)
        {
            flowManager = FindObjectOfType<PostingFlowManager>();
        }
    }

    public void Invoke(UIM_PostDataLoader PDL)
    {
        // 强制重置狀態改為保留狀態，只更新PostData引用
        postDataLoader = PDL;

        if (!hasInit || shouldReinitialize)
        {
            Init(PDL);
            shouldReinitialize = false;
            GameUtils.Log("UI initialized");
        }
        else
        {
            // 如果已經初始化過，只需要設置為可見，不需要重新加載數據和配置按鈕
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
        // 重置所有選擇狀態
        ResetAllSelections();

        // 重置選擇計數器
        selectedTagCount = 0;
        hasSelectedCaption = false;

        // 標記需要重新初始化，但不立即設置hasInit=false，這樣在CompleteFlow後才會重新初始化
        shouldReinitialize = true;
        GameUtils.Log("UIM_TagCaption Reset completed.", debugLog);
    }

    // 修改: 增強重置選擇狀態的方法
    private void ResetAllSelections()
    {
        foreach (var slot in buttonSlots)
        {
            // 重置選擇狀態
            slot.isSelected = false;

            // 更新按鈕視覺樣式，確保恢復正常顏色
            if (slot.button != null)
            {
                UpdateButtonStyle(slot.button, false);
                slot.button.onClick.RemoveAllListeners();
            }
        }

        // 如果有postData，清除其Tag和Caption
        if (postData != null)
        {
            postData.Tag1 = "";
            postData.Tag2 = "";
            postData.Tag3 = "";
            // 選擇是否重置QuoteFromTheSource
            postData.QuoteFromTheSource = "";
        }
    }

    //------------------------------------------------------------------------
    // Load PostData from postDataLoader
    //------------------------------------------------------------------------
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

        // 重要修改：每次加載新的PostData時，先重置選擇計數
        selectedTagCount = 0;
        hasSelectedCaption = false;

        // 更新按鈕的選中狀態
        UpdateButtonSelectionStates();

        GameUtils.Log($"Loaded PostData with {selectedTagCount} tags and caption: {hasSelectedCaption}", debugLog);
    }

    // 新增方法: 根據當前postData更新按鈕選中狀態
    private void UpdateButtonSelectionStates()
    {
        foreach (var slot in buttonSlots)
        {
            bool shouldBeSelected = false;

            if (slot.type == TagOrCaption.Tag)
            {
                // 檢查是否匹配任何一個tag
                shouldBeSelected =
                    slot.selectedText == postData.Tag1 ||
                    slot.selectedText == postData.Tag2 ||
                    slot.selectedText == postData.Tag3;
            }
            else // Caption
            {
                // 檢查是否匹配caption
                shouldBeSelected = slot.selectedText == postData.QuoteFromTheSource;
            }

            // 更新按鈕狀態
            slot.isSelected = shouldBeSelected;
            if (slot.button != null)
            {
                UpdateButtonStyle(slot.button, shouldBeSelected);
            }
        }
    }

    //------------------------------------------------------------------------
    // ConfigureButtons()：改回「隨機抽取」的方式
    //------------------------------------------------------------------------
    void ConfigureButtons()
    {
        if (postData == null || tagCaptionDictionary == null)
        {
            GameUtils.LogWarning("No postData or tagCaptionDictionary to configure buttons.", debugLog);
            return;
        }

        // 用來暫存每種 (TagOrCaption, Style) 的「亂數索引」隊列，避免重複
        Dictionary<(TagOrCaption, TagCaptionDictionary.Style), Queue<int>> randomizedIndices
            = new Dictionary<(TagOrCaption, TagCaptionDictionary.Style), Queue<int>>();

        // 走訪所有 slot
        for (int slotIndex = 0; slotIndex < buttonSlots.Count; slotIndex++)
        {
            var slot = buttonSlots[slotIndex];
            if (slot.button == null)
            {
                GameUtils.LogWarning($"Slot {slotIndex} has no assigned button.", debugLog);
                continue;
            }

            // 準備 key，依照 slot.type + slot.style
            var key = (slot.type, slot.style);

            // 如果這組合還沒隨機化過，就建立它
            if (!randomizedIndices.ContainsKey(key))
            {
                int itemCount = (slot.type == TagOrCaption.Tag)
                    ? tagCaptionDictionary.GetTags(contentDirection, slot.style).Count
                    : tagCaptionDictionary.GetCaptions(contentDirection, slot.style).Count;

                // 建立 index 列表 [0,1,2, ... itemCount-1]
                List<int> indices = new List<int>();
                for (int i = 0; i < itemCount; i++)
                {
                    indices.Add(i);
                }
                // 洗牌
                Shuffle(indices);

                // 放入字典
                randomizedIndices[key] = new Queue<int>(indices);
            }

            // 從對應的隨機隊列中取一個 index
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
                else // Caption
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
                // 沒得選了
                GameUtils.LogWarning($"No more unique items available for {contentDirection}, {slot.style}, {slot.type}.", debugLog);
                pickedText = "N/A";
                pickedEng = 0;
                pickedRisk = 0;
            }

            // 保存當前的選中狀態和文本
            bool wasSelected = slot.isSelected;
            string originalText = slot.selectedText;

            // 將抽取到的資訊記錄在 slot
            slot.selectedText = pickedText;
            slot.selectedEngagement = pickedEng;
            slot.selectedRisk = pickedRisk;

            // 如果之前選中且文本改變了，需要更新postData
            if (wasSelected && originalText != pickedText)
            {
                // 從postData中移除舊文本
                if (slot.type == TagOrCaption.Tag)
                {
                    RemoveSpecificTag(originalText);
                    // 添加新文本
                    SetPostDataTag(pickedText, true);
                }
                else // Caption
                {
                    if (postData.QuoteFromTheSource == originalText)
                    {
                        postData.QuoteFromTheSource = pickedText;
                    }
                }
            }

            // 更新按鈕的文字
            UpdateButtonLabel(slot.button, buttonText);

            // 移除舊的 listener，並加回點擊事件
            slot.button.onClick.RemoveAllListeners();
            int indexCopy = slotIndex; // 用來捕捉當前 slotIndex
            slot.button.onClick.AddListener(() => OnTagCaptionButtonClicked(indexCopy));

            // 更新按鈕視覺樣式
            UpdateButtonStyle(slot.button, slot.isSelected);

            GameUtils.Log($"Configured slot {slotIndex} with text: {pickedText}", debugLog);
        }
    }

    //------------------------------------------------------------------------
    // OnTagCaptionButtonClicked: toggle select / deselect
    //------------------------------------------------------------------------
    void OnTagCaptionButtonClicked(int slotIndex)
    {
        if (postData == null)
        {
            GameUtils.LogWarning("No postData in OnTagCaptionButtonClicked", debugLog);
            return;
        }

        var slot = buttonSlots[slotIndex];

        // 新增: Caption直接覆蓋模式
        if (slot.type == TagOrCaption.Caption && captionDirectOverwrite)
        {
            // 如果已有選中的Caption，先減去原來的engagement和risk
            if (hasSelectedCaption && !string.IsNullOrEmpty(postData.QuoteFromTheSource))
            {
                // 查找原來選中的Caption按鈕，減去其engagement和risk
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

            // 直接覆蓋Caption
            postData.QuoteFromTheSource = slot.selectedText;
            postData.initialEngagement += slot.selectedEngagement;
            postData.riskLevel += slot.selectedRisk;

            // 標記為選中狀態
            slot.isSelected = true;
            UpdateButtonStyle(slot.button, true);
            hasSelectedCaption = true;

            GameUtils.Log($"Caption OVERWRITTEN => {slot.selectedText}", debugLog);
            return;
        }

        // 已經選了 -> 執行取消
        if (slot.isSelected)
        {
            DeselectSlot(slotIndex);
        }
        else
        {
            // 要選擇
            if (slot.type == TagOrCaption.Tag)
            {
                // 若已選了3個 => 不可再選
                if (canSelectUpToThreeTags && selectedTagCount >= 3)
                {
                    GameUtils.Log("Already selected " + selectedTagCount.ToString() + " tags, cannot select more.", debugLog);
                    return;
                }
                SelectSlot(slotIndex);
            }
            else // Caption
            {
                // 若只能選1個 Caption，且已經選過 => 不可再選
                if (canSelectOnlyOneCaption && hasSelectedCaption)
                {
                    GameUtils.Log("Already selected 1 caption, cannot select more.", debugLog);
                    return;
                }
                SelectSlot(slotIndex);
            }
        }
    }

    //------------------------------------------------------------------------
    // SelectSlot: 執行選定
    //------------------------------------------------------------------------
    void SelectSlot(int slotIndex)
    {
        var slot = buttonSlots[slotIndex];

        // 1) 將文本填入 postData
        if (slot.type == TagOrCaption.Tag)
        {
            // 依序填入 tag1 / tag2 / tag3
            selectedTagCount++;
            SetPostDataTag(slot.selectedText, true);
        }
        else // Caption
        {
            // 只用 postData.QuoteFromTheSource
            postData.QuoteFromTheSource = slot.selectedText;
            hasSelectedCaption = true;
        }

        // 2) 增加 engagement / risk
        postData.initialEngagement += slot.selectedEngagement;
        postData.riskLevel += slot.selectedRisk;

        // 3) 更新 slot 狀態
        slot.isSelected = true;
        // 立即更新按鈕視覺樣式
        UpdateButtonStyle(slot.button, true);

        GameUtils.Log($"Slot {slotIndex} SELECTED => {slot.selectedText}", debugLog);
    }

    //------------------------------------------------------------------------
    // DeselectSlot: 執行取消選定
    //------------------------------------------------------------------------
    void DeselectSlot(int slotIndex)
    {
        var slot = buttonSlots[slotIndex];

        // 1) 從 postData 中移除
        if (slot.type == TagOrCaption.Tag)
        {
            // 使用新方法移除特定的tag，而不是基於selectedTagCount
            RemoveSpecificTag(slot.selectedText);
            selectedTagCount = Mathf.Max(0, selectedTagCount - 1);

            // 重新整理Tag（將空缺的位置填充）
            CompactTags();
        }
        else
        {
            // caption
            if (postData.QuoteFromTheSource == slot.selectedText)
                postData.QuoteFromTheSource = "";
            hasSelectedCaption = false;
        }

        // 2) 減 engagement / risk
        postData.initialEngagement -= slot.selectedEngagement;
        postData.riskLevel -= slot.selectedRisk;
        if (postData.initialEngagement < 0) postData.initialEngagement = 0;
        if (postData.riskLevel < 0) postData.riskLevel = 0;

        // 3) 更新 slot 狀態
        slot.isSelected = false;
        // 更新按鈕視覺樣式
        UpdateButtonStyle(slot.button, false);

        GameUtils.Log($"Slot {slotIndex} DE-SELECTED => {slot.selectedText}", debugLog);
    }

    // 新增方法：更新按鈕視覺樣式
    private void UpdateButtonStyle(Button button, bool isSelected)
    {
        if (button == null) return;

        // 這裡可以根據需要修改按鈕的視覺效果，例如顏色或圖像
        ColorBlock colors = button.colors;
        if (isSelected)
        {
            // 選中狀態 - 更深的顏色
            colors.normalColor = new Color(0.7f, 0.7f, 1.0f);
        }
        else
        {
            // 未選中狀態 - 恢復預設顏色
            colors.normalColor = new Color(1.0f, 1.0f, 1.0f);
        }
        button.colors = colors;
    }

    // 新增方法: 查找並移除特定tag
    private void RemoveSpecificTag(string tagToRemove)
    {
        // 遍歷三個tag位置，查找匹配的tag並清除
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

    // 新增方法: 整理Tag（將空缺的位置填充）
    private void CompactTags()
    {
        // 如果Tag1為空，將Tag2移動到Tag1，Tag3移動到Tag2
        if (string.IsNullOrEmpty(postData.Tag1) && !string.IsNullOrEmpty(postData.Tag2))
        {
            postData.Tag1 = postData.Tag2;
            postData.Tag2 = postData.Tag3;
            postData.Tag3 = "";
            return;
        }
        // 如果Tag2為空，將Tag3移動到Tag2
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

    //------------------------------------------------------------------------
    // Utility: Shuffle List (Fisher-Yates 或類似)
    //------------------------------------------------------------------------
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

    //------------------------------------------------------------------------
    // Utility: 更新按鈕文字
    //------------------------------------------------------------------------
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