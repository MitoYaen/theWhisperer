using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

[RequireComponent(typeof(RectTransform))]
public class SpecialItemTransition : MonoBehaviour
{
    [Header("References")]
    public CanvasGroup feedCanvasGroup;       // Optional feed fade
    public RectTransform transitionTargetParent;

    public PostData associatedPostData;
    private PostingFlowManager flowManager;

    [Header("Transition Settings")]
    public float fadeFeedTo = 0.6f;
    public float transitionDuration = 0.5f;

    public bool hasTransitioned { get; private set; } = false;

    private RectTransform myRect;

    void Awake()
    {
        myRect = GetComponent<RectTransform>();
        flowManager = FindObjectOfType<PostingFlowManager>();
    }

    public void TriggerTransition(ScrollingFeed Caller)
    {
        if (hasTransitioned) return;
        hasTransitioned = true;
        Caller.isSpawningSpecial = true;


        transitionTargetParent.gameObject.SetActive(true);

        if (feedCanvasGroup != null)
        {
            feedCanvasGroup.DOFade(fadeFeedTo, transitionDuration).SetEase(Ease.OutCubic);
        }

        if (transitionTargetParent != null)
        {
            Vector3 worldPos = transform.position;
            transform.SetParent(transitionTargetParent, true);
            transform.position = worldPos;
        }

        // Overlay pivot (0.5, 0.5)
        myRect.anchoredPosition = new Vector2(0,-1200); // Start below the overlay
        Vector2 GoalLoc = new Vector2(0, -400);

        myRect.DOAnchorPos(GoalLoc, transitionDuration).SetEase(Ease.OutCubic);
        myRect.DOScale(Vector3.one * 0.9f, transitionDuration).SetEase(Ease.OutCubic)
             .OnComplete(() =>
             {
                 if (flowManager != null && associatedPostData != null)
                 {
                     flowManager.TransitionFromScrollToProcess(associatedPostData);
                 }

                 // Enable swiping after the transition
                 AddSwipeHandler();
             });

    }

    private void AddSwipeHandler()
    {
        SwipeHandlerUI existingHandler = GetComponent<SwipeHandlerUI>();
        if (existingHandler == null)
        {
            SwipeHandlerUI newHandler = gameObject.AddComponent<SwipeHandlerUI>();
            if (newHandler != null && associatedPostData != null)
            {
                newHandler.postData = associatedPostData;
                Debug.Log("已添加SwipeHandlerUI並設置PostData");
            }
        }
        else if (associatedPostData != null)
        {
            existingHandler.postData = associatedPostData;
            Debug.Log("已更新現有SwipeHandlerUI的PostData");
        }
    }
}