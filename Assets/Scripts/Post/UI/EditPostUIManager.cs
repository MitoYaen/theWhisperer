using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;

public class EditPostUIManager : MonoBehaviour
{
    public enum FieldToEdit
    {
        SourcePlatform,
        Quote,
        PostTime,
        IsRealSource,
        EngageAndRisk,
    }

    public FieldToEdit targetField;
    [HideInInspector] public PostData targetPost;

    [Header("Debug")]
    [SerializeField] private bool DebugLog;

    [Header("Poster Name")]
    public string PosterName = "Hadis99";

    [Header("Elements")]
    public PostData.Platforms SourcePlatform;
    public string QuoteFromTheSource;
    public bool isRealSource;
    public int AddingEngagement;
    public float AddingRiskLevel;
    public DateTime dateTimeValue;
    public PostData.SerializableDateTime dateTime;

    private Button selfButton;
    [HideInInspector] public string BtnText;

    // 🔄 Automatically find and connect to PostDataLoader in scene
    public UIM_PostDataLoader postDataLoaderReference;

    // 添加對PostingFlowManager的引用
    private PostingFlowManager flowManager;

    private UIM_TagCaption TagCaptionManager;

    private TimeManager timeManager;

    void Start()
    {
        selfButton = gameObject.GetComponent<Button>();
        SetTargetPostData();

        // 查找PostingFlowManager
        flowManager = FindFirstObjectByType<PostingFlowManager>();

        timeManager = FindFirstObjectByType<TimeManager>();

    }

    /// <summary>
    /// Set target PostData, able to find automatically.
    /// </summary>
    public void SetTargetPostData(bool AutoFind = true, PostData? Targetpost = null)
    {
        if (Targetpost != null)
        {
            targetPost = Targetpost;
            GameUtils.Log("PostData manually assigned: " + targetPost.name, DebugLog);
        }
        else if (AutoFind)
        {
            if (postDataLoaderReference == null)
            {
                postDataLoaderReference = FindFirstObjectByType<UIM_PostDataLoader>();
                GameUtils.Log("UIM_PDL Found.", DebugLog);
            }

            if (postDataLoaderReference != null && postDataLoaderReference.postDataInstance != null)
            {
                targetPost = postDataLoaderReference.postDataInstance;
                GameUtils.Log("PostData Assigned.", DebugLog);
            }
            else
            {
                GameUtils.LogWarning("PostDataLoader or its instance is not available.", DebugLog);
            }
        }

        SetButtonListener();
    }



    public void EditPostData()
    {
        if (targetPost == null)
        {
            GameUtils.LogWarning("No target post assigned!", DebugLog);
            return;
        }

        switch (targetField)
        {
            case FieldToEdit.SourcePlatform:
                targetPost.SourcePlatform = SourcePlatform;
                break;
            case FieldToEdit.Quote:
                targetPost.QuoteFromTheSource = QuoteFromTheSource;
                break;
            case FieldToEdit.IsRealSource:
                targetPost.isRealSource = isRealSource;
                break;
            case FieldToEdit.EngageAndRisk:
                targetPost.initialEngagement += AddingEngagement;
                targetPost.riskLevel += AddingRiskLevel;
                break;
            case FieldToEdit.PostTime:
                targetPost.postTime = dateTime;
                break;
        }

        targetPost.PosterName = PosterName;
        PostData.SerializableDateTime time = new PostData.SerializableDateTime(
            2022,
            9,
            16 + (timeManager.currentDay - 1),
            timeManager.currentHour,
            timeManager.currentMinute,
            0);
        targetPost.postTime = time;

        GameUtils.Log("PostData updated: " + targetField.ToString(), DebugLog);
    }

    public void SetBtnText(string newText)
    {
        GameUtils.Log("Start setting button text.", DebugLog);
        selfButton = gameObject.GetComponent<Button>();

        if (selfButton != null)
        {
            TextMeshProUGUI tmpText = selfButton.GetComponentInChildren<TextMeshProUGUI>();
            if (tmpText != null)
            {
                tmpText.text = newText;
                GameUtils.Log("TMP Text Set to " + newText, DebugLog);
                return;
            }

            Text legacyText = selfButton.GetComponentInChildren<Text>();
            if (legacyText != null)
            {
                legacyText.text = newText;
                GameUtils.Log("Text Set to " + newText, DebugLog);
                return;
            }

            GameUtils.LogWarning("No text component found in button.", DebugLog);
        }
        else
        {
            GameUtils.LogWarning("Button is not assigned.", DebugLog);
        }
    }

    public void SetButtonListener()
    {
        if (selfButton != null)
        {
            selfButton.onClick.AddListener(EditPostData);
        }
        else
        {
            GameUtils.LogWarning("No Button component found on this GameObject.", DebugLog);
        }
    }


}