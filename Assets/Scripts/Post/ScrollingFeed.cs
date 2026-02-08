using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

[RequireComponent(typeof(ScrollRect))]
public class ScrollingFeed : MonoBehaviour
{
    [Header("References")]
    public RectTransform content;
    public ScrollRect scrollRect;
    public VerticalLayoutGroup layoutGroup;
    public GameObject ScrollHintPannel;

    [Header("Prefabs")]
    public GameObject normalContentPrefab;
    public GameObject specialContentPrefab;

    [Header("Transition")]
    public CanvasGroup FeedCanvasGroup;
    public RectTransform OverlayRectTransform;

    [Header("Mouse Wheel Settings")]
    [Tooltip("How fast the scroll responds to mouse wheel input")]
    public float scrollWheelSensitivity = 10.0f;

    [Tooltip("Enable/disable mouse wheel scrolling")]
    public bool enableMouseWheel = true;

    [Header("Manager References")]
    public PostingFlowManager flowManager;
    public TimeManager timeManager;

    [Header("Spawn Config")]
    [Range(0f, 1f)]
    public float spawnTriggerPercent = 0.1f;
    public int initSpawnBatchCount = 3;
    public int spawnBatchCount = 2;
    public float spawningPostChance = 0.3f;
    [HideInInspector]public bool isSpawningSpecial = false;

    [Header("Remove Top Config")]
    public bool removeTopItem = false;
    public float removeOffset = 100f;

    [Header("Special Trigger (No bounding detection)")]
    [Range(0f, 1f)]
    public float specialTriggerPos = 0.5f;  // 當捲到 50% 高度時，執行彈出
    private bool isLoading = false;

    [Header("Post Templates")]
    [Tooltip("All available post templates that will be filtered by day")]
    public PostData[] availablePostDataTemplates;
    private List<PostData> currentlyAvailableTemplates = new List<PostData>();

    // 添加到ScrollingFeed.cs
    [Header("User Posted Content")]
    public List<PostData> userPostedTemplates = new List<PostData>();

    [Header("Variables")]
    public int timeAddWhenAddNormal = 1;
    public int timeAddWhenAddSpecial = 3;

    void Start()
    {
        if (scrollRect == null)
            scrollRect = GetComponent<ScrollRect>();

        // 查找 TimeManager 若未指定
        if (timeManager == null)
        {
            timeManager = FindObjectOfType<TimeManager>();
            if (timeManager == null)
            {
                Debug.LogWarning("ScrollingFeed: TimeManager not found, day-based filtering disabled.");
            }
            else
            {
                // 訂閱日期變化事件
                timeManager.OnDayPassed += UpdateAvailablePostTemplates;
                Debug.Log("ScrollingFeed: TimeManager found, Filter event subscribed.");
            }
        }
        else
        {
            // 訂閱日期變化事件
            timeManager.OnDayPassed += UpdateAvailablePostTemplates;
            timeManager.OnBeforeDayStarts += () => SetSpawnSpecial(true);
            timeManager.OnBeforeDayEnds += () => SetSpawnSpecial(false);

            Debug.Log("ScrollingFeed: TimeManager found, Filter event subscribed.");
        }

        // 初始化當前可用的帖子模板
        UpdateAvailablePostTemplates();

        // 監聽滾動事件
        scrollRect.onValueChanged.AddListener(OnScrollValueChanged);

        // 初始生成
        for (int i = 0; i < initSpawnBatchCount; i++)
        {
            AddNormalContent();
        }

        // 如果沒有指定flowManager，則在場景中查找
        if (flowManager == null)
        {
            flowManager = FindFirstObjectByType<PostingFlowManager>();
        }
    }

    void Update()
    {
        // Handle mouse wheel input
        if (enableMouseWheel && !isSpawningSpecial)
        {
            float scrollDelta = Input.GetAxis("Mouse ScrollWheel");
            if (scrollDelta != 0)
            {
                // Apply the scroll wheel delta to the content position
                // Note: Negative value because scrolling down should move content up
                Vector2 position = content.anchoredPosition;
                position.y += -scrollDelta * scrollWheelSensitivity * 100f;

                // Clamp the position so we don't scroll beyond content bounds
                float contentHeight = content.rect.height;
                float viewportHeight = scrollRect.viewport.rect.height;
                float maxY = contentHeight - viewportHeight;

                position.y = Mathf.Clamp(position.y, 0, maxY > 0 ? maxY : 0);
                content.anchoredPosition = position;

                // Force the ScrollRect to update its value so that our OnScrollValueChanged gets called
                scrollRect.verticalNormalizedPosition = 1 - (position.y / (maxY > 0 ? maxY : 1));
            }
        }
    }

    private void OnScrollValueChanged(Vector2 scrollPos)
    {
        // 1. 若需要移除最上方貼文
        if (removeTopItem) CheckAndRemoveTopItem();

        // 2. 檢查是否到底部，生成更多
        if (!isLoading && scrollRect.verticalNormalizedPosition <= spawnTriggerPercent)
        {
            StartCoroutine(SpawnItems());
        }

        // 3. [重點] 不用 bounding，直接用 verticalNormalizedPosition 觸發特殊貼文彈出
        //    假設你只想在捲到 0.5f 以下時，強制讓「第一個 (或全部) 特殊貼文」彈出
        if (scrollRect.verticalNormalizedPosition <= specialTriggerPos)
        {
            TriggerFirstSpecialItem();
        }

            if (ScrollHintPannel != null)
            {
                ScrollHintPannel.SetActive(!isSpawningSpecial);
            }
    }

    public void SetSpawnSpecial (bool Enable)
    {
        isSpawningSpecial = !Enable;
        GameUtils.Log("Set to " + Enable);
    }

    private IEnumerator SpawnItems()
    {
        isLoading = true;
        // 模擬 API 請求
        // yield return new WaitForSeconds(1f);

        for (int i = 0; i < spawnBatchCount; i++)
        {
            if (Random.value < spawningPostChance && !isSpawningSpecial)
                AddSpecialContent();
            else
                AddNormalContent();
        }
        GameUtils.Log(isSpawningSpecial.ToString());
        isLoading = false;
        yield break;
    }

    private void CheckAndRemoveTopItem()
    {
        if (content.childCount == 0) return;
        RectTransform firstItem = content.GetChild(0).GetComponent<RectTransform>();
        if (!firstItem) return;

        // 以下假設：Content pivot=(0,1)，越往下 y 越負
        float contentPosY = content.anchoredPosition.y;
        float itemPosY = firstItem.anchoredPosition.y;
        float itemHeight = firstItem.rect.height;

        float itemTopInScroll = contentPosY + itemPosY;
        float itemBottomInScroll = itemTopInScroll - itemHeight;

        // 0是視窗頂，如果 itemBottom 大於 0+removeOffset => 移除
        if (itemBottomInScroll > removeOffset)
        {
            Destroy(firstItem.gameObject);
        }
    }

    public void AddNormalContent()
    {
        GameObject newItem = Instantiate(normalContentPrefab, content);
        newItem.transform.SetAsLastSibling();
        int addtime = Random.RandomRange(1, timeAddWhenAddNormal);
        timeManager.AdvanceTime(addtime,false);
    }

    public void AddSpecialContent()
    {
        GameObject newItem = Instantiate(specialContentPrefab, content);
        newItem.transform.SetAsLastSibling();
        UIM_PostDataLoader loader = newItem.GetComponent<UIM_PostDataLoader>();

        // 隨機選擇一個可用的PostData模板
        PostData selectedTemplate = GetRandomPostDataTemplate();

        if (loader != null)
        {
            loader.postDataInstance = selectedTemplate;
        }

        // 這步很重要：把對應參數塞到 SpecialItemTransition
        SpecialItemTransition trans = newItem.GetComponent<SpecialItemTransition>();
        if (trans != null)
        {
            trans.feedCanvasGroup = FeedCanvasGroup;
            trans.transitionTargetParent = OverlayRectTransform;

            // 設置關聯的PostData
            if (selectedTemplate != null)
            {
                trans.associatedPostData = selectedTemplate;
            }
        }
        timeManager.AdvanceTime(timeAddWhenAddSpecial,false);
    }

    /// <summary>
    /// 找到「第一個還沒彈出的特別貼文」，呼叫它的 TriggerTransition()
    /// </summary>
    private void TriggerFirstSpecialItem()
    {
        // 從上到下找第一個帶有SpecialItemTransition且尚未彈出的
        for (int i = 0; i < content.childCount; i++)
        {
            SpecialItemTransition trans = content.GetChild(i).GetComponent<SpecialItemTransition>();
            if (trans != null && !trans.hasTransitioned)
            {
                // 讓它執行過場動畫
                trans.TriggerTransition(this);
                
                break; // 只彈出一個
            }
        }
    }
    // 根據當前天數更新可用的帖子模板
    public void UpdateAvailablePostTemplates()
    {
        if (timeManager == null || (availablePostDataTemplates == null || availablePostDataTemplates.Length == 0) && userPostedTemplates.Count == 0)
        {
            return;
        }

        int currentDay = timeManager.currentDay;

        // 更新當前可用的模板列表
        currentlyAvailableTemplates.Clear();

        // 添加預設模板
        foreach (var template in availablePostDataTemplates)
        {
            if (template != null && template.availableFromDay <= currentDay)
            {
                currentlyAvailableTemplates.Add(template);
            }
        }

        // 添加用戶發送的模板
        foreach (var template in userPostedTemplates)
        {
            if (template != null && template.availableFromDay <= currentDay)
            {
                currentlyAvailableTemplates.Add(template);
            }
        }

        Debug.Log($"Day {currentDay}: Updated available post templates. {currentlyAvailableTemplates.Count} templates available.");
    }

    /// <summary>
    /// 從可用模板中隨機選擇一個PostData
    /// </summary>
    private PostData GetRandomPostDataTemplate()
    {
        if (currentlyAvailableTemplates.Count == 0)
        {
            Debug.LogWarning("No available post templates for the current day!");
            return null;
        }

        int randomIndex = Random.Range(0, currentlyAvailableTemplates.Count);
        return currentlyAvailableTemplates[randomIndex];
    }

    private void OnDestroy()
    {
        // 取消訂閱事件
        if (timeManager != null)
        {
            timeManager.OnDayPassed -= UpdateAvailablePostTemplates;
        }
    }

    public void AddUserPostedContent(PostData postData, PostInstance postInstance)
    {
        // Create a new item using the special content prefab
        GameObject newItem = Instantiate(specialContentPrefab, content);

        // Set it as the last child (display at the bottom)
        newItem.transform.SetAsLastSibling();

        // Set the post data
        UIM_PostDataLoader loader = newItem.GetComponent<UIM_PostDataLoader>();
        if (loader != null)
        {
            // Create a runtime copy of the PostData
            loader.InstantiatePostData(postData);
        }

        // Disable SwipeHandlerUI to make it non-interactive
        SwipeHandlerUI swipeHandler = newItem.GetComponent<SwipeHandlerUI>();
        if (swipeHandler != null)
        {
            swipeHandler.enabled = false;
            Destroy(swipeHandler);
        }

        SpecialItemTransition specialTrans = newItem.GetComponent<SpecialItemTransition>();
        if (specialTrans != null)
        {
            specialTrans.enabled = false;
            Destroy(specialTrans);
        }

        // Optionally, add a visual indicator that this is a user's post
        // For example, you could add a small badge or change the background color

        Debug.Log($"[ScrollingFeed] Added user posted content to feed: {postData.QuoteFromTheSource}");
    }

}