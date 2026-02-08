using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

[RequireComponent(typeof(RectTransform))]
public class SpecialItemTransition : MonoBehaviour
{
    [Header("References")]
    public CanvasGroup feedCanvasGroup;       // 用於背景淡出的 Feed CanvasGroup (可選)
    public RectTransform transitionTargetParent;
    // ↑ 當彈出時，要把特殊貼文移到哪個 UI 容器下 (例如一個 Overlay 或單獨的 Canvas)

    // 添加PostData和PostingFlowManager引用
    public PostData associatedPostData;
    private PostingFlowManager flowManager;

    [Header("Transition Settings")]
    public float fadeFeedTo = 0.6f;          // Feed 背景要 fade 到的透明度
    public float transitionDuration = 0.5f;  // 動畫時長

    // 如果需要外部判斷「是否已經彈出過」，可用 public 讓外部檢查
    public bool hasTransitioned { get; private set; } = false;

    private RectTransform myRect;

    void Awake()
    {
        myRect = GetComponent<RectTransform>();
        // 查找場景中的PostingFlowManager
        flowManager = FindObjectOfType<PostingFlowManager>();
    }

    /// <summary>
    /// 由外部呼叫，執行「背景變暗 + 貼文彈出」的過場動畫
    /// </summary>
    public void TriggerTransition(ScrollingFeed Caller)
    {
        if (hasTransitioned) return;
        hasTransitioned = true;
        Caller.isSpawningSpecial = true;


        transitionTargetParent.gameObject.SetActive(true);

        // 1. 背景 Feed 變暗 (可選)
        if (feedCanvasGroup != null)
        {
            feedCanvasGroup.DOFade(fadeFeedTo, transitionDuration).SetEase(Ease.OutCubic);
        }

        // 2. 把此貼文移到另一個UI容器 (例如全屏Overlay)
        if (transitionTargetParent != null)
        {
            Vector3 worldPos = transform.position; // 保留世界座標
            transform.SetParent(transitionTargetParent, true);
            transform.position = worldPos;         // 避免SetParent後因布局被改變
        }

        // 3. 貼文移動到螢幕中心 + 放大 (視你的 UI 排版而定)
        //    假設 transitionTargetParent 的 pivot = (0.5, 0.5)
        myRect.anchoredPosition = new Vector2(0,-1200); //Hard-coded pos (i know it's bad...)
        Vector2 GoalLoc = new Vector2(0, -400);

        myRect.DOAnchorPos(GoalLoc, transitionDuration).SetEase(Ease.OutCubic);
        myRect.DOScale(Vector3.one * 0.9f, transitionDuration).SetEase(Ease.OutCubic)
             .OnComplete(() =>
             {
                 // 動畫結束後，通知FlowManager切換到處理步驟
                 if (flowManager != null && associatedPostData != null)
                 {
                     flowManager.TransitionFromScrollToProcess(associatedPostData);
                 }

                 // 添加SwipeHandlerUI組件以支持滑動操作
                 AddSwipeHandler();
                 //Caller.isSpawningSpecial = false;
             });

    }

    /// <summary>
    /// 添加SwipeHandlerUI組件用於貼文處理
    /// </summary>
    private void AddSwipeHandler()
    {
        // 檢查是否已有SwipeHandlerUI
        SwipeHandlerUI existingHandler = GetComponent<SwipeHandlerUI>();
        if (existingHandler == null)
        {
            // 添加新的SwipeHandlerUI
            SwipeHandlerUI newHandler = gameObject.AddComponent<SwipeHandlerUI>();
            if (newHandler != null && associatedPostData != null)
            {
                newHandler.postData = associatedPostData;
                Debug.Log("已添加SwipeHandlerUI並設置PostData");
            }
        }
        else if (associatedPostData != null)
        {
            // 更新現有的SwipeHandlerUI
            existingHandler.postData = associatedPostData;
            Debug.Log("已更新現有SwipeHandlerUI的PostData");
        }
    }
}