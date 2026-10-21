using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class PostingFlowManager : MonoBehaviour
{
    public enum PostingStep
    {
        Scrolling,
        ChooseToProcess,
        ChoosePlatform,
        Tagging,
        Caption,
        Send
    }

    [Header("當前狀態")]
    public PostingStep currentStep = PostingStep.Scrolling;

    [Header("UI面板引用")]
    public GameObject scrollingFeedPanel;
    public GameObject chooseToProcessPanel;
    public GameObject ProcessingUIPanel;
    public GameObject choosePlatformPanel;
    public GameObject taggingPanel;
    public GameObject captionPanel;
    public GameObject sendPanel;

    [Header("導航按鈕")]
    public Button nextButton;
    public Button backButton;

    [Header("組件引用")]
    public UIM_PostDataLoader postDataLoader;
    public SwipeReceiver swipeReceiver;
    public UIM_Platform platformManager;
    public UIM_TagCaption tagManager;
    public UIM_TagCaption captionManager;
    public UIM_Posting postingManager;

    [Header("Time Management")]
    public TimeManager timeManager;
    public int AdvanceTimeAfterPosted = 30;

    [Header("Debug")]
    [SerializeField] private bool debugLog = true;

    private PostData currentPostData;

    // Reuse choices until the next post
    private bool tagUIInitialized = false;
    private bool captionUIInitialized = false;

    private void Awake()
    {
        if (swipeReceiver != null)
        {
            swipeReceiver.flowManager = this;
        }
    }

    private void Start()
    {
        JumpToStep(PostingStep.Scrolling);

        if (nextButton != null)
        {
            nextButton.onClick.AddListener(OnConfirmButtonClick);
        }

        if (backButton != null)
        {
            backButton.onClick.AddListener(OnReturnButtonClick);

        }

        if (ProcessingUIPanel != null && ProcessingUIPanel.active)
        {
            ProcessingUIPanel.SetActive(false);
        }

        if (timeManager == null)
        {
            timeManager = FindObjectOfType<TimeManager>();
        } 

        Log("PostingFlowManager已初始化");
    }

    public void JumpToStep(PostingStep step)
    {
        Log($"跳轉到步驟: {step}");
        currentStep = step;
        UpdateUIVisibility();
        UpdateNavigationButtons();

        if (currentStep == PostingStep.Scrolling)
        {
            if (ProcessingUIPanel != null && ProcessingUIPanel.active)
            {
                ProcessingUIPanel.SetActive(false);
            }
        }

        if (currentStep == PostingStep.Send && postDataLoader != null && postDataLoader.postDataInstance != null)
        {
            postingManager.SetPostData(postDataLoader.postDataInstance);
        }
    }

    private bool CanHideFeedPanel()
    {
        bool result =
        (currentStep != PostingStep.Scrolling && currentStep != PostingStep.ChooseToProcess);
        return result;
    }

    private void UpdateUIVisibility()
    {
        // Keep the feed behind the choice panel
        if (scrollingFeedPanel != null && CanHideFeedPanel()) scrollingFeedPanel.SetActive(false);
        if (chooseToProcessPanel != null) chooseToProcessPanel.SetActive(false);
        if (choosePlatformPanel != null) choosePlatformPanel.SetActive(false);
        if (taggingPanel != null) taggingPanel.SetActive(false);
        if (captionPanel != null) captionPanel.SetActive(false);
        if (sendPanel != null) sendPanel.SetActive(false);

        switch (currentStep)
        {
            case PostingStep.Scrolling:
                if (scrollingFeedPanel != null) scrollingFeedPanel.SetActive(true);
                break;
            case PostingStep.ChooseToProcess:
                if (chooseToProcessPanel != null) chooseToProcessPanel.SetActive(true);
                break;
            case PostingStep.ChoosePlatform:
                if (choosePlatformPanel != null) choosePlatformPanel.SetActive(true);
                break;
            case PostingStep.Tagging:
                if (taggingPanel != null) taggingPanel.SetActive(true);
                break;
            case PostingStep.Caption:
                if (captionPanel != null) captionPanel.SetActive(true);
                break;
            case PostingStep.Send:
                if (sendPanel != null) sendPanel.SetActive(true);
                break;
        }
    }

    private void UpdateNavigationButtons()
    {
        if (nextButton != null)
        {
            nextButton.gameObject.SetActive(currentStep != PostingStep.Send);
        }

        if (backButton != null)
        {
            backButton.gameObject.SetActive(ShowBackButton());
        }
    }

    private bool ShowBackButton()
    {
        bool Show =
            currentStep != PostingStep.ChooseToProcess &&
            currentStep != PostingStep.Scrolling &&
            currentStep != PostingStep.ChoosePlatform;

        return Show;
    }

    public void TransitionFromScrollToProcess(PostData postData)
    {
        if (postData == null)
        {
            LogWarning("嘗試跳轉到處理界面，但PostData為空");
            return;
        }

        Log($"從滾動界面跳轉到處理界面，PostData: {postData.name}");
        currentPostData = postData;
        JumpToStep(PostingStep.ChooseToProcess);
    }

    public void TransitionFromProcessToPlatform()
    {
        if (currentPostData == null)
        {
            LogWarning("嘗試跳轉到平台選擇界面，但CurrentPostData為空");
            return;
        }
        if (ProcessingUIPanel != null && platformManager.hasInit)
        {
            ProcessingUIPanel.SetActive(true);
            return;
        }

        Log("從處理界面跳轉到平台選擇界面");

        // Fresh copy for each posting flow
        if (postDataLoader != null)
        {
            postDataLoader.ClearPostDataInstance();
            postDataLoader.InstantiatePostData(currentPostData);
            postDataLoader.HasInit = true;

            tagUIInitialized = false;
            captionUIInitialized = false;

            Log("已創建新的PostData實例");
        }
        else
        {
            LogWarning("PostDataLoader未設置");
        }

        UpdateAllEditPostUIManagerReferences();

        if (platformManager != null && !platformManager.hasInit)
        {
            platformManager.postDataLoader = postDataLoader;
            platformManager.Reset();
            platformManager.Init();
            Log("已重置並初始化平台選擇UI");
        }
        ProcessingUIPanel.SetActive(true);

        JumpToStep(PostingStep.ChoosePlatform);
    }

    public void TransitionFromPlatformToTag()
    {
        Log("從平台選擇界面轉換到標籤編輯界面");

        if (tagManager != null && postDataLoader != null)
        {
            if (!tagUIInitialized)
            {
                tagManager.Invoke(postDataLoader);
                tagUIInitialized = true;
                Log("標籤UI被首次初始化");
            }
            else
            {
                tagManager.gameObject.SetActive(true);
                Log("標籤UI被切換為可見");
            }
        }

        JumpToStep(PostingStep.Tagging);
    }

    public void TransitionFromTagToCaption()
    {
        Log("從標籤編輯界面轉換到引文編輯界面");

        if (captionManager != null && postDataLoader != null)
        {
            if (!captionUIInitialized)
            {
                captionManager.Invoke(postDataLoader);
                captionUIInitialized = true;
                Log("引文UI被首次初始化");
            }
            else
            {
                captionManager.gameObject.SetActive(true);
                Log("引文UI被切換為可見");
            }
        }

        JumpToStep(PostingStep.Caption);
    }

    public void TransitionFromCaptionToSend()
    {
        Log("從引文編輯界面轉換到發送界面");

        if (postingManager != null && postDataLoader != null && postDataLoader.postDataInstance != null)
        {
            postingManager.SetPostData(postDataLoader.postDataInstance);
            Log("已設置要發送的PostData");
        }

        Debug.Log(postingManager.ToString() + "|" + postDataLoader.ToString() + "|" + postDataLoader.postDataInstance.ToString());

        JumpToStep(PostingStep.Send);
    }

    public void CompleteFlow()
    {
        Log("完成整個發帖流程，返回到滾動界面");

        ResetPosts();

        JumpToStep(PostingStep.Scrolling);

        // Posting cost, in minutes
        if (timeManager != null)
        {
            timeManager.AdvanceTime(AdvanceTimeAfterPosted);
            Log($"發帖流程完成後，時間推進了" + AdvanceTimeAfterPosted + "分鐘");
        }
    }

    private void ResetPosts()
    {
        if (postDataLoader != null)
        {
            postDataLoader.Reset();
        }

        if (platformManager != null)
        {
            platformManager.Reset();
        }

        if (tagManager != null)
        {
            tagManager.Reset();
        }

        if (captionManager != null)
        {
            captionManager.Reset();
        }

        tagUIInitialized = false;
        captionUIInitialized = false;

        currentPostData = null;
    }


    public void OnConfirmButtonClick()
    {
        int step = ((int)currentStep) + 1;

        JumpToStep((PostingStep)step);
        LookforSteps(step);
    }

    public void OnReturnButtonClick()
    {
        int step = ((int)currentStep) - 1;

        JumpToStep((PostingStep)step);
        LookforSteps(step);
    }

    private void LookforSteps(int Step)
    {
        PostingStep NewStep = (PostingStep)Step;
        GameUtils.Log("Now looking to call steps related to: " + NewStep.ToString(), debugLog);
        switch (NewStep)
        {
            case PostingStep.Scrolling:
                break;
            case PostingStep.ChooseToProcess:
                break;
            case PostingStep.ChoosePlatform:
                TransitionFromProcessToPlatform();
                break;
            case PostingStep.Tagging:
                TransitionFromPlatformToTag();
                break;
            case PostingStep.Caption:
                TransitionFromTagToCaption();
                break;
            case PostingStep.Send:
                TransitionFromCaptionToSend();
                break;

            default:
                break;
        }
    }


    private void UpdateAllEditPostUIManagerReferences()
    {
        if (postDataLoader == null || postDataLoader.postDataInstance == null)
        {
            LogWarning("無法更新 EditPostUIManager 引用，因為 postDataLoader 或 postDataInstance 為空");
            return;
        }

        EditPostUIManager[] allEditors = FindObjectsOfType<EditPostUIManager>();
        foreach (var editor in allEditors)
        {
            editor.SetTargetPostData(false, postDataLoader.postDataInstance);
            Log($"Updated EditPostUIManager reference for: {editor.gameObject.name}");
        }

    }


    #region Utility
    private void Log(string message)
    {
        if (debugLog)
        {
            Debug.Log($"[PostingFlowManager] {message}");
        }
    }

    private void LogWarning(string message)
    {
        if (debugLog)
        {
            Debug.LogWarning($"[PostingFlowManager] {message}");
        }
    }
    #endregion
}