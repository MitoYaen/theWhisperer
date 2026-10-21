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
    public float specialTriggerPos = 0.5f;
    private bool isLoading = false;

    [Header("Post Templates")]
    [Tooltip("All available post templates that will be filtered by day")]
    public PostData[] availablePostDataTemplates;
    private List<PostData> currentlyAvailableTemplates = new List<PostData>();

    [Header("User Posted Content")]
    public List<PostData> userPostedTemplates = new List<PostData>();

    [Header("Variables")]
    public int timeAddWhenAddNormal = 1;
    public int timeAddWhenAddSpecial = 3;

    void Start()
    {
        if (scrollRect == null)
            scrollRect = GetComponent<ScrollRect>();

        if (timeManager == null)
        {
            timeManager = FindObjectOfType<TimeManager>();
            if (timeManager == null)
            {
                Debug.LogWarning("ScrollingFeed: TimeManager not found, day-based filtering disabled.");
            }
            else
            {
                timeManager.OnDayPassed += UpdateAvailablePostTemplates;
                Debug.Log("ScrollingFeed: TimeManager found, Filter event subscribed.");
            }
        }
        else
        {
            timeManager.OnDayPassed += UpdateAvailablePostTemplates;
            timeManager.OnBeforeDayStarts += () => SetSpawnSpecial(true);
            timeManager.OnBeforeDayEnds += () => SetSpawnSpecial(false);

            Debug.Log("ScrollingFeed: TimeManager found, Filter event subscribed.");
        }

        UpdateAvailablePostTemplates();

        scrollRect.onValueChanged.AddListener(OnScrollValueChanged);

        for (int i = 0; i < initSpawnBatchCount; i++)
        {
            AddNormalContent();
        }

        if (flowManager == null)
        {
            flowManager = FindFirstObjectByType<PostingFlowManager>();
        }
    }

    void Update()
    {
        if (enableMouseWheel && !isSpawningSpecial)
        {
            float scrollDelta = Input.GetAxis("Mouse ScrollWheel");
            if (scrollDelta != 0)
            {
                // Downward wheel input moves content upward
                Vector2 position = content.anchoredPosition;
                position.y += -scrollDelta * scrollWheelSensitivity * 100f;

                float contentHeight = content.rect.height;
                float viewportHeight = scrollRect.viewport.rect.height;
                float maxY = contentHeight - viewportHeight;

                position.y = Mathf.Clamp(position.y, 0, maxY > 0 ? maxY : 0);
                content.anchoredPosition = position;

                // Keep ScrollRect callbacks in sync with manual scrolling
                scrollRect.verticalNormalizedPosition = 1 - (position.y / (maxY > 0 ? maxY : 1));
            }
        }
    }

    private void OnScrollValueChanged(Vector2 scrollPos)
    {
        if (removeTopItem) CheckAndRemoveTopItem();

        if (!isLoading && scrollRect.verticalNormalizedPosition <= spawnTriggerPercent)
        {
            StartCoroutine(SpawnItems());
        }

        // Scroll position triggers the first untouched special post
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

        // Content pivot (0, 1); lower items have negative y
        float contentPosY = content.anchoredPosition.y;
        float itemPosY = firstItem.anchoredPosition.y;
        float itemHeight = firstItem.rect.height;

        float itemTopInScroll = contentPosY + itemPosY;
        float itemBottomInScroll = itemTopInScroll - itemHeight;

        // Viewport top is y = 0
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

        PostData selectedTemplate = GetRandomPostDataTemplate();

        if (loader != null)
        {
            loader.postDataInstance = selectedTemplate;
        }

        SpecialItemTransition trans = newItem.GetComponent<SpecialItemTransition>();
        if (trans != null)
        {
            trans.feedCanvasGroup = FeedCanvasGroup;
            trans.transitionTargetParent = OverlayRectTransform;

            if (selectedTemplate != null)
            {
                trans.associatedPostData = selectedTemplate;
            }
        }
        timeManager.AdvanceTime(timeAddWhenAddSpecial,false);
    }

    private void TriggerFirstSpecialItem()
    {
        for (int i = 0; i < content.childCount; i++)
        {
            SpecialItemTransition trans = content.GetChild(i).GetComponent<SpecialItemTransition>();
            if (trans != null && !trans.hasTransitioned)
            {
                trans.TriggerTransition(this);
                
                break;
            }
        }
    }
    public void UpdateAvailablePostTemplates()
    {
        if (timeManager == null || (availablePostDataTemplates == null || availablePostDataTemplates.Length == 0) && userPostedTemplates.Count == 0)
        {
            return;
        }

        int currentDay = timeManager.currentDay;

        currentlyAvailableTemplates.Clear();

        foreach (var template in availablePostDataTemplates)
        {
            if (template != null && template.availableFromDay <= currentDay)
            {
                currentlyAvailableTemplates.Add(template);
            }
        }

        foreach (var template in userPostedTemplates)
        {
            if (template != null && template.availableFromDay <= currentDay)
            {
                currentlyAvailableTemplates.Add(template);
            }
        }

        Debug.Log($"Day {currentDay}: Updated available post templates. {currentlyAvailableTemplates.Count} templates available.");
    }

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
        if (timeManager != null)
        {
            timeManager.OnDayPassed -= UpdateAvailablePostTemplates;
        }
    }

    public void AddUserPostedContent(PostData postData, PostInstance postInstance)
    {
        GameObject newItem = Instantiate(specialContentPrefab, content);

        newItem.transform.SetAsLastSibling();

        UIM_PostDataLoader loader = newItem.GetComponent<UIM_PostDataLoader>();
        if (loader != null)
        {
            // Keep the feed copy separate from the posted instance
            loader.InstantiatePostData(postData);
        }

        // Posted content stays read-only in the feed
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


        Debug.Log($"[ScrollingFeed] Added user posted content to feed: {postData.QuoteFromTheSource}");
    }

}