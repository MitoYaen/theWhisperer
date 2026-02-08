using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// 管理整個發帖流程，控制不同UI界面之間的切換
/// </summary>
public class PostingFlowManager : MonoBehaviour
{
    // 定義發帖流程的步驟
    public enum PostingStep
    {
        Scrolling,           // 滾動選擇不同的PostData
        ChooseToProcess,     // 對PostData進行篩選
        ChoosePlatform,      // 選擇平台
        Tagging,             // 編輯Tag
        Caption,             // 編輯Caption
        Send                 // 發送
    }

    [Header("當前狀態")]
    public PostingStep currentStep = PostingStep.Scrolling;

    [Header("UI面板引用")]
    public GameObject scrollingFeedPanel;        // 對應Scrolling步驟
    public GameObject chooseToProcessPanel;      // 對應ChooseToProcess步驟
    public GameObject ProcessingUIPanel;         // 對應整個Processing相關的UI
    public GameObject choosePlatformPanel;       // 對應ChoosePlatform步驟
    public GameObject taggingPanel;              // 對應Tagging步驟
    public GameObject captionPanel;              // 對應Caption步驟
    public GameObject sendPanel;                 // 對應Send步驟

    [Header("導航按鈕")]
    public Button nextButton;                    // 下一步按鈕
    public Button backButton;                    // 上一步按鈕

    [Header("組件引用")]
    public UIM_PostDataLoader postDataLoader;    // PostData實例管理器
    public SwipeReceiver swipeReceiver;          // 滑動接收器
    public UIM_Platform platformManager;         // 平台選擇管理器
    public UIM_TagCaption tagManager;            // 標籤管理器
    public UIM_TagCaption captionManager;        // 引文管理器
    public UIM_Posting postingManager;           // 發送管理器

    [Header("Time Management")]
    public TimeManager timeManager;
    public int AdvanceTimeAfterPosted = 30;

    [Header("Debug")]
    [SerializeField] private bool debugLog = true;

    // 當前正在處理的PostData
    private PostData currentPostData;

    // 追蹤各UI是否已初始化的標誌
    private bool tagUIInitialized = false;
    private bool captionUIInitialized = false;

    private void Awake()
    {
        // 確保swipeReceiver可以訪問到FlowManager
        if (swipeReceiver != null)
        {
            swipeReceiver.flowManager = this;
        }
    }

    private void Start()
    {
        // 初始化界面
        JumpToStep(PostingStep.Scrolling);

        // 設置導航按鈕事件
        if (nextButton != null)
        {
            //nextButton.onClick.AddListener(OnNextButtonClicked);
            nextButton.onClick.AddListener(OnConfirmButtonClick);
        }

        if (backButton != null)
        {
            //backButton.onClick.AddListener(OnBackButtonClicked);
            backButton.onClick.AddListener(OnReturnButtonClick);

        }

        if (ProcessingUIPanel != null && ProcessingUIPanel.active)
        {
            ProcessingUIPanel.SetActive(false);
        }

        // 查找 TimeManager 如果未指定
        if (timeManager == null)
        {
            timeManager = FindObjectOfType<TimeManager>();
        } 

        Log("PostingFlowManager已初始化");
    }

    /// <summary>
    /// 跳轉到指定的步驟
    /// </summary>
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

    /// <summary>
    /// 更新各個UI面板的可見性
    /// </summary>
    private void UpdateUIVisibility()
    {
        // 先隱藏所有面板
        if (scrollingFeedPanel != null && CanHideFeedPanel()) scrollingFeedPanel.SetActive(false);
        if (chooseToProcessPanel != null) chooseToProcessPanel.SetActive(false);
        if (choosePlatformPanel != null) choosePlatformPanel.SetActive(false);
        if (taggingPanel != null) taggingPanel.SetActive(false);
        if (captionPanel != null) captionPanel.SetActive(false);
        if (sendPanel != null) sendPanel.SetActive(false);

        // 根據當前步驟顯示對應面板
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

    /// <summary>
    /// 更新導航按鈕的狀態（可見性和可交互性）
    /// </summary>
    private void UpdateNavigationButtons()
    {
        if (nextButton != null)
        {
            // 在Send步驟不需要顯示下一步按鈕
            nextButton.gameObject.SetActive(currentStep != PostingStep.Send);
        }

        if (backButton != null)
        {
            // 在Scrolling步驟不需要顯示上一步按鈕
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

    /// <summary>
    /// 從滾動界面轉換到處理選擇界面
    /// </summary>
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

    /// <summary>
    /// 從處理選擇轉換到平台選擇
    /// </summary>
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

        // 這裡必須重新創建PostData實例，因為這是流程的開始
        if (postDataLoader != null)
        {
            // 清理舊的實例
            postDataLoader.ClearPostDataInstance();
            // 創建新的實例
            postDataLoader.InstantiatePostData(currentPostData);
            postDataLoader.HasInit = true;

            // 重置UI初始化標誌
            tagUIInitialized = false;
            captionUIInitialized = false;

            Log("已創建新的PostData實例");
        }
        else
        {
            LogWarning("PostDataLoader未設置");
        }

        // 更新所有EditPostUIManager組件的引用
        UpdateAllEditPostUIManagerReferences();

        // 初始化平台選擇UI
        if (platformManager != null && !platformManager.hasInit)
        {
            // 確保 platformManager 引用了正確的 PostDataLoader
            platformManager.postDataLoader = postDataLoader;
            platformManager.Reset();  // 先重置
            platformManager.Init();   // 再初始化
            Log("已重置並初始化平台選擇UI");
        }
        ProcessingUIPanel.SetActive(true);

        JumpToStep(PostingStep.ChoosePlatform);
    }

    /// <summary>
    /// 從平台選擇轉換到標籤編輯
    /// </summary>
    public void TransitionFromPlatformToTag()
    {
        Log("從平台選擇界面轉換到標籤編輯界面");

        // 初始化標籤UI
        if (tagManager != null && postDataLoader != null)
        {
            if (!tagUIInitialized)
            {
                // 第一次需要初始化
                tagManager.Invoke(postDataLoader);
                tagUIInitialized = true;
                Log("標籤UI被首次初始化");
            }
            else
            {
                // 後續只需要設置active
                tagManager.gameObject.SetActive(true);
                Log("標籤UI被切換為可見");
            }
        }

        JumpToStep(PostingStep.Tagging);
    }

    /// <summary>
    /// 從標籤編輯轉換到引文編輯
    /// </summary>
    public void TransitionFromTagToCaption()
    {
        Log("從標籤編輯界面轉換到引文編輯界面");

        // 初始化引文UI
        if (captionManager != null && postDataLoader != null)
        {
            if (!captionUIInitialized)
            {
                // 第一次需要初始化
                captionManager.Invoke(postDataLoader);
                captionUIInitialized = true;
                Log("引文UI被首次初始化");
            }
            else
            {
                // 後續只需要設置active
                captionManager.gameObject.SetActive(true);
                Log("引文UI被切換為可見");
            }
        }

        JumpToStep(PostingStep.Caption);
    }

    /// <summary>
    /// 從引文編輯轉換到發送界面
    /// </summary>
    public void TransitionFromCaptionToSend()
    {
        Log("從引文編輯界面轉換到發送界面");

        // 設置要發送的PostData
        if (postingManager != null && postDataLoader != null && postDataLoader.postDataInstance != null)
        {
            postingManager.SetPostData(postDataLoader.postDataInstance);
            Log("已設置要發送的PostData");
        }

        Debug.Log(postingManager.ToString() + "|" + postDataLoader.ToString() + "|" + postDataLoader.postDataInstance.ToString());

        JumpToStep(PostingStep.Send);
    }

    /// <summary>
    /// 整個流程完成，返回到滾動界面
    /// </summary>
    public void CompleteFlow()
    {
        Log("完成整個發帖流程，返回到滾動界面");

        // 徹底清理所有狀態
        ResetPosts();

        // 跳轉到滾動界面
        JumpToStep(PostingStep.Scrolling);

        // 發帖流程結束後，推進時間（例如30分鐘）
        if (timeManager != null)
        {
            timeManager.AdvanceTime(AdvanceTimeAfterPosted);
            Log($"發帖流程完成後，時間推進了" + AdvanceTimeAfterPosted + "分鐘");
        }
    }

    private void ResetPosts()
    {
        // 徹底清理所有狀態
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

        // 重置UI初始化標誌
        tagUIInitialized = false;
        captionUIInitialized = false;

        // 清空當前處理的PostData引用
        currentPostData = null;
    }


    /// <summary>
    /// 前往下一步
    /// </summary>
    public void OnConfirmButtonClick()
    {
        int step = ((int)currentStep) + 1;
        //GameUtils.Log(step.ToString(), debugLog);

        JumpToStep((PostingStep)step);
        LookforSteps(step);
    }

    /// <summary>
    /// 返回上一步
    /// </summary>
    public void OnReturnButtonClick()
    {
        int step = ((int)currentStep) - 1;
        //GameUtils.Log(step.ToString(),debugLog);

        JumpToStep((PostingStep)step);
        LookforSteps(step);
    }

    private void LookforSteps(int Step)
    {
        PostingStep NewStep = (PostingStep)Step;    //Init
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

        // 查找所有場景中的 EditPostUIManager 組件
        EditPostUIManager[] allEditors = FindObjectsOfType<EditPostUIManager>();
        foreach (var editor in allEditors)
        {
            // 更新引用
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