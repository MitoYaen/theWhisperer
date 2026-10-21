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

    public PostingFlowManager flowManager;

    // Keep edits on the latest runtime copy
    [HideInInspector] public UIM_PostDataLoader postDataLoader;

    [HideInInspector] public bool hasInit = false;

#if UNITY_EDITOR
    private void OnValidate()
    {
        SyncPlatformTextList();
    }

    private void SyncPlatformTextList()
    {
        Array enumValues = Enum.GetValues(typeof(PostData.Platforms));

        foreach (PostData.Platforms p in enumValues)
        {
            if (!platformTexts.Exists(entry => entry.platform == p))
            {
                PlatformTextMapping newEntry = new PlatformTextMapping();
                newEntry.platform = p;
                newEntry.displayText = p.ToString();
                platformTexts.Add(newEntry);
            }
        }

        platformTexts.RemoveAll(entry =>
            Array.IndexOf(enumValues, entry.platform) < 0);
    }
#endif

    private void Start()
    {
        if (flowManager == null)
        {
            flowManager = FindObjectOfType<PostingFlowManager>();
        }

        if (postDataLoader == null && flowManager != null)
        {
            postDataLoader = flowManager.postDataLoader;
        }
    }

    public void Init()
    {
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
        ResetAllButtons();
        hasInit = false;
        GameUtils.Log("UIM_Platform Reset completed.", DebugLog);
    }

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
                slot.button.onClick.RemoveAllListeners();

                editor.targetPost = null;
            }
        }
    }

    private void ConfigureButtons()
    {
        if (postDataLoader == null || postDataLoader.postDataInstance == null)
        {
            GameUtils.LogWarning("No postDataLoader or postDataInstance available!", DebugLog);
            return;
        }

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
                editor.SetTargetPostData(false, postDataLoader.postDataInstance);
                GameUtils.Log("Set editor's target post to latest postDataInstance.", DebugLog);

                editor.targetField = EditPostUIManager.FieldToEdit.SourcePlatform;
                GameUtils.Log("button's target field has been changed to " + editor.targetField.ToString() + ".", DebugLog);

                editor.SourcePlatform = slot.platform;
                GameUtils.Log("button's platform has been changed to " + editor.SourcePlatform.ToString() + ".", DebugLog);

                editor.SetButtonListener();
            }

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
        return platform.ToString();
    }
}