using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;

public class UIM_Platform : MonoBehaviour
{
    [System.Serializable]
    public class PlatformButtonSlot
    {
        public PostData.Platforms platform;
        public Button button;
    }

    [System.Serializable]
    public class PlatformTextMapping
    {
        public PostData.Platforms platform;
        public string displayText;
    }

    [Header("Debug")]
    [SerializeField] private bool DebugLog;

    [Header("Elements")]
    public List<PlatformButtonSlot> platformButtonSlots;
    public List<PlatformTextMapping> platformTexts = new List<PlatformTextMapping>();

    // 添加對PostingFlowManager的引用
    public PostingFlowManager flowManager;

    // 添加對PostDataLoader的引用，方便直接獲取最新的postDataInstance
    [HideInInspector] public UIM_PostDataLoader postDataLoader;

    //Internal
    [HideInInspector] public bool hasInit = false;

#if UNITY_EDITOR
    private void OnValidate()
    {
        SyncPlatformTextList();
    }

    private void SyncPlatformTextList()
    {
        Array enumValues = Enum.GetValues(typeof(PostData.Platforms));

        // Ensure platformTexts matches enum length
        foreach (PostData.Platforms p in enumValues)
        {
            if (!platformTexts.Exists(entry => entry.platform == p))
            {
                PlatformTextMapping newEntry = new PlatformTextMapping();
                newEntry.platform = p;
                newEntry.displayText = p.ToString(); // default
                platformTexts.Add(newEntry);
            }
        }

        // Remove any leftover
        platformTexts.RemoveAll(entry =>
            Array.IndexOf(enumValues, entry.platform) < 0);
    }
#endif

    private void Start()
    {
        // 如果沒有指定flowManager，則在場景中查找
        if (flowManager == null)
        {
            flowManager = FindObjectOfType<PostingFlowManager>();
        }

        // 查找PostDataLoader
        if (postDataLoader == null && flowManager != null)
        {
            postDataLoader = flowManager.postDataLoader;
        }
    }

    public void Init()
    {
        // 確保有對PostDataLoader的引用
        if (postDataLoader == null && flowManager != null)
        {
            postDataLoader = flowManager.postDataLoader;
        }

        ConfigureButtons();
        GameUtils.Log("UIM_Platform Initialized.", DebugLog);
        hasInit = true;
    }

    public void Reset()
    {
        // 重置所有按鈕的狀態
        ResetAllButtons();
        hasInit = false;
        GameUtils.Log("UIM_Platform Reset completed.", DebugLog);
    }

    // 新增方法：重置所有按鈕狀態
    private void ResetAllButtons()
    {
        foreach (var slot in platformButtonSlots)
        {
            if (slot.button == null) continue;

            EditPostUIManager editor = slot.button.GetComponent<EditPostUIManager>();
            if (editor == null)
            {
                editor = slot.button.GetComponentInChildren<EditPostUIManager>();
            }

            if (editor != null)
            {
                // 清除按鈕的事件監聽
                slot.button.onClick.RemoveAllListeners();

                // 重置編輯器的目標引用
                editor.targetPost = null;
            }
        }
    }

    private void ConfigureButtons()
    {
        // 確保有最新的PostDataInstance可用
        if (postDataLoader == null || postDataLoader.postDataInstance == null)
        {
            GameUtils.LogWarning("No postDataLoader or postDataInstance available!", DebugLog);
            return;
        }

        // For each PlatformButtonSlot, configure its EditPostUIManager
        foreach (var slot in platformButtonSlots)
        {
            if (slot.button == null) continue;

            // 1) Find the EditPostUIManager script on this button (or its child)
            EditPostUIManager editor = slot.button.GetComponent<EditPostUIManager>();
            if (editor == null)
            {
                // If it's not on the button itself, maybe it's on a child:
                editor = slot.button.GetComponentInChildren<EditPostUIManager>();
            }

            if (editor != null)
            {
                // 設置目標PostData為最新的實例
                editor.SetTargetPostData(false, postDataLoader.postDataInstance);
                GameUtils.Log("Set editor's target post to latest postDataInstance.", DebugLog);

                // 2) Set targetField to SourcePlatform
                editor.targetField = EditPostUIManager.FieldToEdit.SourcePlatform;
                GameUtils.Log("button's target field has been changed to " + editor.targetField.ToString() + ".", DebugLog);

                // 3) Set editor's SourcePlatform to this slot's platform
                editor.SourcePlatform = slot.platform;
                GameUtils.Log("button's platform has been changed to " + editor.SourcePlatform.ToString() + ".", DebugLog);

                // 重新綁定按鈕事件
                editor.SetButtonListener();
            }

            // 4) Update the button's text using platformTexts
            string customText = GetDisplayTextForPlatform(slot.platform);
            if (editor != null)
            {
                editor.BtnText = customText;
                editor.SetBtnText(customText);
            }
            GameUtils.Log("button's text has been changed to " + customText + ".", DebugLog);
        }
    }

    private string GetDisplayTextForPlatform(PostData.Platforms platform)
    {
        foreach (var mapping in platformTexts)
        {
            if (mapping.platform == platform)
            {
                return mapping.displayText;
            }
        }
        // fallback
        return platform.ToString();
    }
}