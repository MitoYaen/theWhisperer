using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Collections;

/// <summary>
/// Handles the Morning Report UI that shows consequences of the previous day's posts
/// </summary>
public class MorningReportUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject reportPanel;
    public GameObject eventPanel;        // Panel for displaying one event at a time
    public GameObject eventCardPrefab;
    public Button continueButton;        // Continue to next event or close report
    public Button closeButton;           // Optional skip all events button
    public TextMeshProUGUI dayText;
    public TextMeshProUGUI headlineText;

    // UI references for displaying a single event (new)
    public TextMeshProUGUI eventTitleText;
    public TextMeshProUGUI eventDescriptionText;
    public TextMeshProUGUI eventImpactText;
    public TextMeshProUGUI eventCountText;  // Shows "Event X of Y"
    public Image eventTypeIcon;

    // Optional UI for displaying related post info (new)
    public GameObject relatedPostPanel;
    public TextMeshProUGUI relatedPostContentText;
    public TextMeshProUGUI relatedPostPlatformText;

    [Header("First Day Report")]
    public bool showReportOnFirstDay = false;
    public GameEvent[] firstDayEvents;

    [Header("Dependencies")]
    public FeedManager feedManager;
    public PlayerStatus playerStatus;
    public TimeManager timeManager;
    public ScrollingFeed scrollingFeed;

    // Events that will be shown in the report
    private List<GameEvent> dailyReportEvents = new List<GameEvent>();

    // Tracking which event is currently being shown (new)
    private int currentEventIndex = 0;

    // 添加一個標記來追蹤是否已經顯示過教程彈窗
    private bool tutorialPopupsShown = false;

    // Event generation options (new)
    [Header("Event Generation Options")]
    public bool generateEventsFromPosts = true;
    public float minPostRiskForEvent = 60f;
    public float eventChancePerPost = 0.7f;

    private void Start()
    {    // 找到引用
        if (feedManager == null) feedManager = FindObjectOfType<FeedManager>();
        if (playerStatus == null) playerStatus = FindObjectOfType<PlayerStatus>();
        if (timeManager == null) timeManager = FindObjectOfType<TimeManager>();
        if (scrollingFeed == null) scrollingFeed = FindObjectOfType<ScrollingFeed>();

        // 設置按鈕
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueClicked);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(OnCloseClicked);
        }

        // 訂閱日開始事件
        if (timeManager != null)
        {
            timeManager.OnDayStarted += ShowMorningReport;
        }

        // 隱藏面板
        if (reportPanel != null) reportPanel.SetActive(false);
        if (eventPanel != null) eventPanel.SetActive(false);
        if (relatedPostPanel != null) relatedPostPanel.SetActive(false);

        // 使用Invoke延遲調用，確保其他組件已初始化
        if (showReportOnFirstDay)
        {
            GameUtils.Log("Scheduling ShowMorningReport for first day");
            Invoke("ShowFirstDayReport", 0.5f);
        }
    }

    private void OnDestroy()
    {
        if (timeManager != null)
        {
            timeManager.OnDayStarted -= ShowMorningReport;
        }
    }

    /// <summary>
    /// Called at the start of a new day to show consequences
    /// </summary>
    public void ShowMorningReport()
    {
        GameUtils.Log("ShowMorningReport called");
        GameUtils.Log($"Current day: {timeManager.currentDay}, showReportOnFirstDay: {showReportOnFirstDay}");

        // 跳過第一天報告
        if (timeManager.currentDay == 1 && !showReportOnFirstDay)
        {
            GameUtils.Log("Choosed not to show events!");
            return;
        }

        // 第一天顯示預設事件
        if (timeManager.currentDay == 1 && showReportOnFirstDay)
        {
            if (firstDayEvents != null && firstDayEvents.Length > 0)
            {
                dailyReportEvents.Clear();
                dailyReportEvents.AddRange(firstDayEvents);
                GameUtils.Log($"Day1: Added {firstDayEvents.Length} events to dailyReportEvents");
            }
            else
            {
                GameUtils.LogWarning("First day events not set properly!");
            }
        }

        // 檢查是否有事件要顯示
        if (dailyReportEvents.Count == 0)
        {
            GameUtils.Log("No events to show!");
            return;
        }

        // 檢查UI面板
        if (reportPanel == null)
        {
            GameUtils.LogWarning("reportPanel is null!");
            return;
        }
        if (eventPanel == null)
        {
            GameUtils.LogWarning("eventPanel is null!");
            return;
        }

        // 暫停時間進程
        if (timeManager != null)
        {
            timeManager.enableAutoTimeAdvance = false;
        }

        // 重置當前事件索引
        currentEventIndex = 0;

        // 激活主報告面板
        reportPanel.SetActive(true);
        GameUtils.Log($"reportPanel activated: {reportPanel.activeSelf}");

        // 更新日期文本
        if (dayText != null)
        {
            dayText.text = "2022/09/" + (15 + timeManager.currentDay);
        }

        // 更新標題
        if (headlineText != null)
        {
            headlineText.text = GenerateHeadline();
        }

        // 顯示第一個事件
        ShowCurrentEvent();
        GameUtils.Log("Started showing events!");
    }

    // 新增方法為第一天報告專用
    private void ShowFirstDayReport()
    {
        GameUtils.Log("ShowFirstDayReport called");

        // 檢查firstDayEvents
        if (firstDayEvents != null)
        {
            GameUtils.Log($"First day events count: {firstDayEvents.Length}");
        }
        else
        {
            GameUtils.LogWarning("firstDayEvents is null!");
        }

        ShowMorningReport();
    }

    /// <summary>
    /// Show the current event in the sequence (new)
    /// </summary>
    private void ShowCurrentEvent()
    {

        // 添加調試輸出
        GameUtils.Log($"ShowCurrentEvent called. currentEventIndex={currentEventIndex}, dailyReportEvents.Count={dailyReportEvents.Count}");

        if (currentEventIndex >= dailyReportEvents.Count)
        {
            GameUtils.Log("No events to show, closing panel");
            OnCloseClicked();
            return;
        }

        // Get the current event
        GameEvent currentEvent = dailyReportEvents[currentEventIndex];
        GameUtils.Log($"Current event: {currentEvent.title}");


        // 檢查UI面板
        if (eventPanel == null)
        {
            GameUtils.LogWarning("eventPanel is null!");
            return;
        }

        // Activate the event panel
        eventPanel.SetActive(true);
        GameUtils.Log($"eventPanel activated: {eventPanel.activeSelf}");

        // Update event display
        if (eventTitleText != null)
            eventTitleText.text = currentEvent.title;

        if (eventDescriptionText != null)
            eventDescriptionText.text = currentEvent.description;

        if (eventImpactText != null)
            eventImpactText.text = currentEvent.GetImpactDescription();

        if (eventCountText != null)
            eventCountText.text = $"Event {currentEventIndex + 1} of {dailyReportEvents.Count}";

        // Set event type icon if available
        if (eventTypeIcon != null)
        {
            // TODO: Set appropriate icon based on event type
            // This would require a mapping of event types to sprite assets
        }

        // Show related post info if available
        if (relatedPostPanel != null && !string.IsNullOrEmpty(currentEvent.postSummary))
        {
            relatedPostPanel.SetActive(true);

            if (relatedPostContentText != null)
                relatedPostContentText.text = currentEvent.postSummary;

            if (relatedPostPlatformText != null && currentEvent.relatedPost != null)
                relatedPostPlatformText.text = currentEvent.relatedPost.SourcePlatform.ToString();
        }
        else if (relatedPostPanel != null)
        {
            relatedPostPanel.SetActive(false);
        }

        // Update continue button text
        if (continueButton != null && continueButton.GetComponentInChildren<TextMeshProUGUI>() != null)
        {
            if (currentEventIndex < dailyReportEvents.Count - 1)
                continueButton.GetComponentInChildren<TextMeshProUGUI>().text = "Next Event";
            else
                continueButton.GetComponentInChildren<TextMeshProUGUI>().text = "Continue";
        }
    }

    /// <summary>
    /// Generate events from active posts (new)
    /// </summary>
    public void GenerateEventsFromActivePosts()
    {
        if (feedManager == null || !generateEventsFromPosts)
            return;

        foreach (var post in feedManager.postedList)
        {
            // Skip posts that aren't live or are low risk
            if (post.state != PostInstance.PostState.Live || post.dataRef.riskLevel < minPostRiskForEvent)
                continue;

            // Random chance to generate an event for this post
            if (UnityEngine.Random.value > eventChancePerPost)
                continue;

            // Generate an event based on post content and risk
            GameEvent postEvent = GenerateEventForPost(post);
            if (postEvent != null)
            {
                dailyReportEvents.Add(postEvent);
            }
        }
    }

    /// <summary>
    /// Generate an event based on a specific post (new)
    /// </summary>
    private GameEvent GenerateEventForPost(PostInstance post)
    {
        string content = post.dataRef.QuoteFromTheSource.ToLower();
        TagCaptionDictionary.ContentDirection direction = post.dataRef.contentDirection;
        float risk = post.dataRef.riskLevel;

        // Generate different events based on content direction
        switch (direction)
        {
            case TagCaptionDictionary.ContentDirection.ProtestOrganization:
                if (risk > 75f)
                {
                    GameEvent protestEvent = new GameEvent(
                        "Protest Suppressed",
                        "Authorities were monitoring your post about organizing protests. They've deployed forces to suppress the gathering.",
                        GameEvent.EventType.Raid,
                        -UnityEngine.Random.Range(20, 50), // follower loss
                        UnityEngine.Random.Range(10f, 20f), // influence gain
                        UnityEngine.Random.Range(15f, 25f) // risk increase
                    );

                    // Set properties directly instead of using constructor
                    protestEvent.governmentPowerImpact = UnityEngine.Random.Range(10f, 20f);
                    protestEvent.peoplePowerImpact = -UnityEngine.Random.Range(5f, 15f);
                    protestEvent.relatedPost = post.dataRef;
                    protestEvent.postSummary = post.dataRef.QuoteFromTheSource;

                    return protestEvent;
                }
                else
                {
                    GameEvent successEvent = new GameEvent(
                        "Successful Protest",
                        "Your protest organization post has led to a successful gathering. People are sharing images of the event.",
                        GameEvent.EventType.Protest,
                        UnityEngine.Random.Range(30, 80), // follower gain
                        UnityEngine.Random.Range(15f, 25f), // influence gain
                        UnityEngine.Random.Range(10f, 20f) // risk increase
                    );

                    successEvent.governmentPowerImpact = -UnityEngine.Random.Range(5f, 15f);
                    successEvent.peoplePowerImpact = UnityEngine.Random.Range(10f, 20f);
                    successEvent.relatedPost = post.dataRef;
                    successEvent.postSummary = post.dataRef.QuoteFromTheSource;

                    return successEvent;
                }

            case TagCaptionDictionary.ContentDirection.EyewitnessReport:
                GameEvent reportEvent = new GameEvent(
                    "Report Goes Viral",
                    "Your eyewitness report has been shared widely, bringing attention to events on the ground.",
                    GameEvent.EventType.InternationalAttention,
                    UnityEngine.Random.Range(40, 100), // follower gain
                    UnityEngine.Random.Range(10f, 20f), // influence gain
                    UnityEngine.Random.Range(5f, 15f) // risk increase
                );

                reportEvent.governmentPowerImpact = -UnityEngine.Random.Range(5f, 10f);
                reportEvent.peoplePowerImpact = UnityEngine.Random.Range(5f, 15f);
                reportEvent.relatedPost = post.dataRef;
                reportEvent.postSummary = post.dataRef.QuoteFromTheSource;

                return reportEvent;

            case TagCaptionDictionary.ContentDirection.Disinformation:
                if (risk > 70f)
                {
                    GameEvent disInfoEvent = new GameEvent(
                        "Misleading Information Consequences",
                        "The disinformation in your post led several people to take dangerous actions. They've been identified by authorities.",
                        GameEvent.EventType.Censorship,
                        -UnityEngine.Random.Range(30, 80), // follower loss
                        -UnityEngine.Random.Range(15f, 25f), // influence loss
                        UnityEngine.Random.Range(5f, 15f) // risk increase
                    );

                    disInfoEvent.governmentPowerImpact = UnityEngine.Random.Range(10f, 20f);
                    disInfoEvent.peoplePowerImpact = -UnityEngine.Random.Range(15f, 25f);
                    disInfoEvent.relatedPost = post.dataRef;
                    disInfoEvent.postSummary = post.dataRef.QuoteFromTheSource;

                    return disInfoEvent;
                }
                break;

            case TagCaptionDictionary.ContentDirection.Martyrdom:
                GameEvent martyrEvent = new GameEvent(
                    "Memorial Movement",
                    "Your post about martyrs has sparked memorial gatherings across several cities.",
                    GameEvent.EventType.Protest,
                    UnityEngine.Random.Range(50, 120), // follower gain
                    UnityEngine.Random.Range(15f, 30f), // influence gain
                    UnityEngine.Random.Range(10f, 25f) // risk increase
                );

                martyrEvent.governmentPowerImpact = -UnityEngine.Random.Range(10f, 20f);
                martyrEvent.peoplePowerImpact = UnityEngine.Random.Range(15f, 30f);
                martyrEvent.relatedPost = post.dataRef;
                martyrEvent.postSummary = post.dataRef.QuoteFromTheSource;

                return martyrEvent;

            case TagCaptionDictionary.ContentDirection.InternationalSolidarity:
                GameEvent solidarityEvent = new GameEvent(
                    "Global Support",
                    "International activists have amplified your message, bringing global attention to the cause.",
                    GameEvent.EventType.InternationalAttention,
                    UnityEngine.Random.Range(60, 150), // follower gain
                    UnityEngine.Random.Range(20f, 35f), // influence gain
                    UnityEngine.Random.Range(5f, 15f) // risk increase
                );

                solidarityEvent.governmentPowerImpact = -UnityEngine.Random.Range(5f, 15f);
                solidarityEvent.peoplePowerImpact = UnityEngine.Random.Range(10f, 25f);
                solidarityEvent.relatedPost = post.dataRef;
                solidarityEvent.postSummary = post.dataRef.QuoteFromTheSource;

                return solidarityEvent;

            case TagCaptionDictionary.ContentDirection.PoliticalCommentary:
                if (risk > 80f)
                {
                    GameEvent politicalEvent = new GameEvent(
                        "Political Backlash",
                        "Your critical political commentary has been noticed by officials. Your online activities are now being monitored.",
                        GameEvent.EventType.Surveillance,
                        -UnityEngine.Random.Range(10, 30), // follower loss
                        UnityEngine.Random.Range(10f, 20f), // influence gain
                        UnityEngine.Random.Range(20f, 35f) // risk increase
                    );

                    politicalEvent.governmentPowerImpact = UnityEngine.Random.Range(5f, 15f);
                    politicalEvent.peoplePowerImpact = UnityEngine.Random.Range(5f, 10f);
                    politicalEvent.relatedPost = post.dataRef;
                    politicalEvent.postSummary = post.dataRef.QuoteFromTheSource;

                    return politicalEvent;
                }
                break;

            case TagCaptionDictionary.ContentDirection.CensorshipAwareness:
                GameEvent censorshipEvent = new GameEvent(
                    "Censorship Tactics Exposed",
                    "Your post about avoiding censorship has helped many stay connected. Authorities are scrambling to adapt.",
                    GameEvent.EventType.TechnicalIssue,
                    UnityEngine.Random.Range(30, 70), // follower gain
                    UnityEngine.Random.Range(15f, 25f), // influence gain
                    UnityEngine.Random.Range(15f, 30f) // risk increase
                );

                censorshipEvent.governmentPowerImpact = -UnityEngine.Random.Range(10f, 20f);
                censorshipEvent.peoplePowerImpact = UnityEngine.Random.Range(10f, 20f);
                censorshipEvent.relatedPost = post.dataRef;
                censorshipEvent.postSummary = post.dataRef.QuoteFromTheSource;

                return censorshipEvent;

            default:
                // Generate a generic event based on content keywords
                if (content.Contains("protest") || content.Contains("gather"))
                {
                    GameEvent communityEvent = new GameEvent(
                        "Community Response",
                        "Your post has resonated with the community, driving increased awareness and action.",
                        GameEvent.EventType.CommunityResponse,
                        UnityEngine.Random.Range(20, 50), // follower gain
                        UnityEngine.Random.Range(5f, 15f), // influence gain
                        UnityEngine.Random.Range(5f, 10f) // risk increase
                    );

                    communityEvent.peoplePowerImpact = UnityEngine.Random.Range(5f, 10f);
                    communityEvent.relatedPost = post.dataRef;
                    communityEvent.postSummary = post.dataRef.QuoteFromTheSource;

                    return communityEvent;
                }
                else if (content.Contains("police") || content.Contains("arrest"))
                {
                    GameEvent documentEvent = new GameEvent(
                        "Documentation Shared",
                        "Your documentation of authorities' actions has been shared widely in activist circles.",
                        GameEvent.EventType.InternationalAttention,
                        UnityEngine.Random.Range(30, 70), // follower gain
                        UnityEngine.Random.Range(10f, 20f), // influence gain
                        UnityEngine.Random.Range(10f, 20f) // risk increase
                    );

                    documentEvent.governmentPowerImpact = -UnityEngine.Random.Range(5f, 10f);
                    documentEvent.peoplePowerImpact = UnityEngine.Random.Range(5f, 15f);
                    documentEvent.relatedPost = post.dataRef;
                    documentEvent.postSummary = post.dataRef.QuoteFromTheSource;

                    return documentEvent;
                }
                break;
        }

        // If no specific event was generated, return null
        return null;
    }

    /// <summary>
    /// Generate a headline based on the events
    /// </summary>
    private string GenerateHeadline()
    {
        // If there are no events, return a default headline
        if (dailyReportEvents.Count == 0)
            return "A New Day Begins";

        // Look for the most significant event
        GameEvent significantEvent = GetMostSignificantEvent();

        // Generate headline based on event type
        switch (significantEvent.eventType)
        {
            case GameEvent.EventType.Protest:
                return "PROTESTS SPREAD ACROSS CITIES";
            case GameEvent.EventType.InternationalAttention:
                return "INTERNATIONAL MEDIA SPOTLIGHT ON IRAN";
            case GameEvent.EventType.Raid:
                return "AUTHORITIES CONDUCT RAIDS ACROSS THE CITY";
            case GameEvent.EventType.Censorship:
                return "GOVERNMENT TIGHTENS INTERNET CENSORSHIP";
            case GameEvent.EventType.AccountRestriction:
                return "SOCIAL MEDIA ACCOUNTS FACE RESTRICTIONS";
            case GameEvent.EventType.Surveillance:
                return "SURVEILLANCE INTENSIFIES IN URBAN AREAS";
            case GameEvent.EventType.Warning:
                return "GOVERNMENT ISSUES WARNING TO ONLINE ACTIVISTS";
            case GameEvent.EventType.TechnicalIssue:
                return "INTERNET DISRUPTIONS REPORTED NATIONWIDE";
            case GameEvent.EventType.Opportunity:
                return "NEW OPPORTUNITIES FOR ACTIVISM EMERGE";
            case GameEvent.EventType.CommunityResponse:
                return "COMMUNITY RALLIES BEHIND ONLINE MOVEMENT";
            case GameEvent.EventType.ExternalEvent:
                return "EXTERNAL EVENTS IMPACT LOCAL SITUATION";
            default:
                return "MORNING REPORT: DAY " + timeManager.currentDay;
        }
    }

    /// <summary>
    /// Find the most significant event to generate a headline
    /// </summary>
    private GameEvent GetMostSignificantEvent()
    {
        if (dailyReportEvents.Count == 0)
            return null;

        // Define priority order for event types
        Dictionary<GameEvent.EventType, int> priorityMap = new Dictionary<GameEvent.EventType, int>
        {
            { GameEvent.EventType.Raid, 10 },
            { GameEvent.EventType.Protest, 9 },
            { GameEvent.EventType.InternationalAttention, 8 },
            { GameEvent.EventType.Censorship, 7 },
            { GameEvent.EventType.Surveillance, 6 },
            { GameEvent.EventType.AccountRestriction, 5 },
            { GameEvent.EventType.Warning, 4 },
            { GameEvent.EventType.Opportunity, 3 },
            { GameEvent.EventType.CommunityResponse, 2 },
            { GameEvent.EventType.TechnicalIssue, 1 },
            { GameEvent.EventType.ExternalEvent, 0 }
        };

        // First, try to find by priority
        GameEvent highestPriorityEvent = dailyReportEvents
            .OrderByDescending(e => priorityMap.ContainsKey(e.eventType) ? priorityMap[e.eventType] : 0)
            .FirstOrDefault();

        // If no event with priority, return the first one
        return highestPriorityEvent ?? dailyReportEvents[0];
    }

    /// <summary>
    /// Add events to be shown in the next morning report
    /// </summary>
    public void AddEventsForMorningReport(List<GameEvent> events)
    {
        if (events == null || events.Count == 0)
            return;

        dailyReportEvents.AddRange(events);
    }

    /// <summary>
    /// Add a single event to the morning report
    /// </summary>
    public void AddEventForMorningReport(GameEvent gameEvent)
    {
        if (gameEvent == null)
            return;

        dailyReportEvents.Add(gameEvent);
    }

    /// <summary>
    /// Clear all pending events
    /// </summary>
    public void ClearEvents()
    {
        dailyReportEvents.Clear();
    }

    /// <summary>
    /// Handle continue button click - proceed to next event or close
    /// </summary>
    private void OnContinueClicked()
    {
        // Move to the next event
        currentEventIndex++;

        // Check if we've shown all events
        if (currentEventIndex >= dailyReportEvents.Count)
        {
            // Apply all event effects and close
            ApplyEventEffects();

            // Hide report panel
            if (reportPanel != null)
                reportPanel.SetActive(false);

            // Clear events
            dailyReportEvents.Clear();

            // Resume game
            ResumeGameAfterReport();
        }
        else
        {
            // Show the next event
            ShowCurrentEvent();
        }
    }

    /// <summary>
    /// Handle close button click - skip all events and apply effects
    /// </summary>
    private void OnCloseClicked()
    {
        // Apply all event effects
        ApplyEventEffects();

        // Hide report panel
        if (reportPanel != null)
            reportPanel.SetActive(false);

        // Clear events
        dailyReportEvents.Clear();

        // Resume game
        ResumeGameAfterReport();
    }

    /// <summary>
    /// Apply the effects of all events to player status
    /// </summary>
    private void ApplyEventEffects()
    {
        if (playerStatus == null)
            return;

        foreach (var gameEvent in dailyReportEvents)
        {
            // Change followers
            playerStatus.ChangeFollowers(gameEvent.followerImpact);

            // Update influence
            playerStatus.influence += gameEvent.influenceImpact;

            // Update risk
            playerStatus.IncreaseRisk(gameEvent.riskImpact);

            // Apply narrative power changes (would need to be implemented in game system)
            // if (narrativePowerSystem != null)
            // {
            //     narrativePowerSystem.ChangeGovernmentPower(gameEvent.governmentPowerImpact);
            //     narrativePowerSystem.ChangePeoplePower(gameEvent.peoplePowerImpact);
            // }
        }
    }

    /// <summary>
    /// Resume normal game flow after report
    /// </summary>
    private void ResumeGameAfterReport()
    {
        // Resume time progression
        if (timeManager != null)
        {
            timeManager.enableAutoTimeAdvance = true;
        }

        // 如果是第一天，且剛展示完事件，且尚未顯示過教程彈窗，則顯示教程彈窗
        if (timeManager != null && timeManager.currentDay == 1 && !tutorialPopupsShown)
        {
            tutorialPopupsShown = true; // 設置標記，避免重複顯示

            // 延遲一點顯示指導彈窗，讓界面有時間轉換
            StartCoroutine(ShowTutorialPopupsAfterDelay());
        }
    }


    // 添加顯示教程彈窗的協程
    private IEnumerator ShowTutorialPopupsAfterDelay()
    {
        // 等待0.5秒讓界面轉換
        yield return new WaitForSeconds(0.5f);

        // 顯示一系列指導彈窗
        if (PopupManager.Instance != null)
        {
            // 第一條消息 - 自我介紹
            PopupManager.Instance.ShowMessage(
                "I'm Hadis, a university student, trying to make a difference in these difficult times. My voice is my only weapon.",
                "Yourself",
                "NEXT"
            );

            // 第二條消息 - 神秘聯繫人
            PopupManager.Instance.ShowMessage(
                "Hadis, I've seen your posts. With what happened to Mahsa, we need people like you to spread the truth. Be careful who you trust.",
                "Anonymous",
                "NEXT"
            );

            // 第三條消息 - 遊戲目標
            PopupManager.Instance.ShowMessage(
                "Use social media to share what's happening. Choose platforms wisely. Some reach more people but carry greater risks.",
                "Anonymous",
                "NEXT"
            );

            // 第四條消息 - 標籤和內容
            PopupManager.Instance.ShowMessage(
                "Use hashtags strategically. Match content with appropriate tags and captions to maximize impact without attracting authorities.",
                "Anonymous",
                "NEXT"
            );

            // 警告信息 - 風險管理
            PopupManager.Instance.ShowWarning(
                "Your risk level increases with each post. If authorities identify you, you'll be detained. Stay under the radar.",
                "I UNDERSTAND",
                () => {
                    // 最後一條鼓勵信息
                    PopupManager.Instance.ShowMessage(
                        "Your voice matters. What started with Mahsa could be the spark we need. Woman. Life. Freedom.",
                        "Anonymous",
                        "BEGIN",
                        () => {
                            // 可以在這裡添加引導玩家開始遊戲的代碼
                        }
                    );
                }
            );
        }
    }

    public void TestShowReport()
    {
        GameUtils.Log("Test button clicked");

        // 手動清理並設置第一天事件
        dailyReportEvents.Clear();
        if (firstDayEvents != null && firstDayEvents.Length > 0)
        {
            dailyReportEvents.AddRange(firstDayEvents);
            GameUtils.Log($"Added {firstDayEvents.Length} events for testing");
        }
        else
        {
            // 如果沒有預設事件，創建一個測試事件
            GameEvent testEvent = new GameEvent(
                "Test Event",
                "This is a test event for debugging purposes.",
                GameEvent.EventType.ExternalEvent,
                50,  // follower impact
                10f, // influence impact
                5f   // risk impact
            );
            dailyReportEvents.Add(testEvent);
            GameUtils.Log("Added test event");
        }

        // 顯示報告
        ShowMorningReport();
    }

}