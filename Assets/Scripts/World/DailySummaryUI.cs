using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class DailySummaryUI : MonoBehaviour
{
    [Header("References")]
    public GameObject summaryPanel;
    public Transform postSummaryContainer;
    public GameObject postSummaryPrefab;
    public Button continueButton;

    [Header("Summary Text Fields")]
    public TextMeshProUGUI dayText;
    public TextMeshProUGUI totalPostsText;
    public TextMeshProUGUI totalLikesText;
    public TextMeshProUGUI totalSharesText;
    public TextMeshProUGUI followerChangeText;
    public TextMeshProUGUI riskLevelText;

    [Header("Dependencies")]
    public FeedManager feedManager;
    public PlayerStatus playerStatus;
    public TimeManager timeManager;
    public MorningReportUI morningReportUI;

    [Header("Events Panel")]
    public GameObject eventsPanel;
    public Transform eventContainer;
    public GameObject eventCardPrefab;

    // Next morning's queue
    private List<GameEvent> scheduledEvents = new List<GameEvent>();

    private void Start()
    {
        if (feedManager == null) feedManager = FindObjectOfType<FeedManager>();
        if (playerStatus == null) playerStatus = FindObjectOfType<PlayerStatus>();
        if (timeManager == null) timeManager = FindObjectOfType<TimeManager>();
        if (morningReportUI == null) morningReportUI = FindObjectOfType<MorningReportUI>();

        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueClicked);
        }

        if (timeManager != null)
        {
            timeManager.OnHourPassed += CheckForDayEnd;
        }

        if (summaryPanel != null) summaryPanel.SetActive(false);
        if (eventsPanel != null) eventsPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (timeManager != null)
        {
            timeManager.OnHourPassed -= CheckForDayEnd;
        }
    }

    private void CheckForDayEnd(int hour)
    {
        if (timeManager.IsDailySummaryTime())
        {
            ShowDailySummary();

            if (timeManager != null)
            {
                timeManager.enableAutoTimeAdvance = false;
            }
        }
    }

    public void ShowDailySummary()
    {
        if (summaryPanel == null || feedManager == null || playerStatus == null)
            return;

        summaryPanel.SetActive(true);

        if (dayText != null)
            dayText.text = "Day " + timeManager.currentDay.ToString();

        int totalPosts = feedManager.dailyPostSummaries.Count;
        int totalLikes = 0;
        int totalShares = 0;
        int followerChange = 0;

        foreach (var summary in feedManager.dailyPostSummaries)
        {
            totalLikes += summary.likes;
            totalShares += summary.shares;
            followerChange += summary.followersGained;
        }

        if (totalPostsText != null)
            totalPostsText.text = totalPosts.ToString();

        if (totalLikesText != null)
            totalLikesText.text = totalLikes.ToString();

        if (totalSharesText != null)
            totalSharesText.text = totalShares.ToString();

        if (followerChangeText != null)
        {
            string prefix = followerChange >= 0 ? "+" : "";
            followerChangeText.text = prefix + followerChange.ToString();
            followerChangeText.color = followerChange >= 0 ? Color.green : Color.red;
        }

        if (riskLevelText != null)
            riskLevelText.text = playerStatus.riskLevel.ToString("F1") + "%";

        foreach (Transform child in postSummaryContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (var summary in feedManager.dailyPostSummaries)
        {
            CreatePostSummaryItem(summary);
        }

        GenerateEventsForNextDay();
    }

    private void CreatePostSummaryItem(FeedManager.PostSummary summary)
    {
        if (postSummaryPrefab == null || postSummaryContainer == null)
            return;

        GameObject summaryItem = Instantiate(postSummaryPrefab, postSummaryContainer);

        var contentText = summaryItem.transform.Find("ContentText")?.GetComponent<TextMeshProUGUI>();
        var likesText = summaryItem.transform.Find("LikesText")?.GetComponent<TextMeshProUGUI>();
        var sharesText = summaryItem.transform.Find("SharesText")?.GetComponent<TextMeshProUGUI>();
        var commentsText = summaryItem.transform.Find("CommentsText")?.GetComponent<TextMeshProUGUI>();
        var followersGainedText = summaryItem.transform.Find("FollowersGainedText")?.GetComponent<TextMeshProUGUI>();

        if (contentText != null)
            contentText.text = summary.postContent.Length > 50 ?
                summary.postContent.Substring(0, 50) + "..." :
                summary.postContent;

        if (likesText != null)
            likesText.text = summary.likes.ToString();

        if (sharesText != null)
            sharesText.text = summary.shares.ToString();

        if (commentsText != null)
            commentsText.text = summary.commentCount.ToString();

        if (followersGainedText != null)
        {
            string prefix = summary.followersGained >= 0 ? "+" : "";
            followersGainedText.text = prefix + summary.followersGained.ToString();
            followersGainedText.color = summary.followersGained >= 0 ? Color.green : Color.red;
        }
    }

    private void GenerateEventsForNextDay()
    {
        scheduledEvents.Clear();

        GenerateStatusEvents();

        GeneratePostRelatedEvents();

        GenerateRandomEvents();

        if (morningReportUI != null && scheduledEvents.Count > 0)
        {
            morningReportUI.AddEventsForMorningReport(scheduledEvents);
        }
    }

    private void GenerateStatusEvents()
    {
        if (playerStatus.riskLevel > 80)
        {
            if (Random.value < 0.6f)
            {
                GameEvent surveillanceEvent = new GameEvent(
                    "Increased Surveillance",
                    "Your online activities are being monitored more closely. Exercise caution in your communications.",
                    GameEvent.EventType.Surveillance,
                    0,
                    0f,
                    10f
                );
                scheduledEvents.Add(surveillanceEvent);
            }

            if (Random.value < 0.4f)
            {
                GameEvent restrictionEvent = new GameEvent(
                    "Account Flagged",
                    "One of your social media accounts has been flagged for review. Some features may be limited.",
                    GameEvent.EventType.AccountRestriction,
                    -15,
                    -5f,
                    0f
                );
                scheduledEvents.Add(restrictionEvent);
            }
        }

        else if (playerStatus.riskLevel > 50)
        {
            if (Random.value < 0.3f)
            {
                GameEvent warningEvent = new GameEvent(
                    "Platform Warning",
                    "You've received a warning from the platform about 'community guideline violations'.",
                    GameEvent.EventType.Warning,
                    0,
                    0f,
                    5f
                );
                scheduledEvents.Add(warningEvent);
            }
        }

        if (playerStatus.followers > 1000)
        {
            if (Random.value < 0.2f)
            {
                GameEvent journalistEvent = new GameEvent(
                    "Journalist Contact",
                    "An international journalist wants to interview you about the situation.",
                    GameEvent.EventType.Opportunity,
                    50,
                    10f,
                    15f
                );
                scheduledEvents.Add(journalistEvent);
            }
        }
    }

    private void GeneratePostRelatedEvents()
    {
        foreach (var summary in feedManager.dailyPostSummaries)
        {
            if (summary.likes < 50 && summary.shares < 10)
                continue;

            float eventChance = (summary.likes / 1000f) + (summary.shares / 200f);
            eventChance = Mathf.Clamp01(eventChance);

            if (Random.value < eventChance)
            {
                string content = summary.postContent.ToLower();
                GameEvent postEvent;

                if (content.Contains("protest") || content.Contains("organize") || content.Contains("gather"))
                {
                    postEvent = new GameEvent(
                        "Protest Organized",
                        "Your call to action has led to a small protest. The authorities are monitoring.",
                        GameEvent.EventType.Protest,
                        Random.Range(20, 100),
                        Random.Range(5f, 15f),
                        Random.Range(10f, 25f)
                    );
                }
                else if (content.Contains("police") || content.Contains("brutal") || content.Contains("arrest"))
                {
                    postEvent = new GameEvent(
                        "International Attention",
                        "Your documentation of authorities' actions has gained international attention.",
                        GameEvent.EventType.InternationalAttention,
                        Random.Range(50, 200),
                        Random.Range(10f, 20f),
                        Random.Range(15f, 30f)
                    );
                }
                else
                {
                    postEvent = new GameEvent(
                        "Community Response",
                        "Your post has resonated with the community, strengthening your network.",
                        GameEvent.EventType.CommunityResponse,
                        Random.Range(10, 50),
                        Random.Range(2f, 8f),
                        Random.Range(5f, 15f)
                    );
                }

                scheduledEvents.Add(postEvent);
            }
        }
    }

    private void GenerateRandomEvents()
    {
        float randomEventChance = 0.3f;

        if (Random.value < randomEventChance)
        {
            GameEvent randomEvent = GetRandomEvent();
            if (randomEvent != null)
            {
                scheduledEvents.Add(randomEvent);
            }
        }
    }

    private GameEvent GetRandomEvent()
    {
        GameEvent[] eventPool = new GameEvent[]
        {
            new GameEvent(
                "Internet Disruption",
                "Authorities have slowed internet connections in your area to limit communication.",
                GameEvent.EventType.TechnicalIssue,
                -10,
                -5f,
                -5f // Less visible after the slowdown
            ),

            new GameEvent(
                "VPN Crackdown",
                "Authorities are targeting VPN users. Be careful with your connections.",
                GameEvent.EventType.Surveillance,
                0,
                0f,
                15f
            ),

            new GameEvent(
                "Protest in Neighboring City",
                "A large protest has broken out in a neighboring city. This could increase attention to your posts.",
                GameEvent.EventType.ExternalEvent,
                20,
                5f,
                0f
            ),

            new GameEvent(
                "Solidarity Message",
                "An activist group abroad has shared your content in solidarity.",
                GameEvent.EventType.Opportunity,
                40,
                8f,
                5f
            )
        };

        if (eventPool.Length > 0)
        {
            return eventPool[Random.Range(0, eventPool.Length)];
        }

        return null;
    }

    private void OnContinueClicked()
    {
        if (summaryPanel != null)
            summaryPanel.SetActive(false);

        if (scheduledEvents.Count > 0)
        {
            ShowEventsPanel();
        }
        else
        {
            ResumeGameAfterSummary();
        }

        timeManager.AdvanceTime(timeManager.GetTimeBetweenStartEnd());
    }

    private void ShowEventsPanel()
    {
        if (eventsPanel == null || eventContainer == null)
        {
            ResumeGameAfterSummary();
            return;
        }

        eventsPanel.SetActive(true);

        foreach (Transform child in eventContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (var gameEvent in scheduledEvents)
        {
            CreateEventCard(gameEvent);
        }

        var continueEventsButton = eventsPanel.GetComponentInChildren<Button>();
        if (continueEventsButton != null)
        {
            continueEventsButton.onClick.RemoveAllListeners();
            continueEventsButton.onClick.AddListener(OnEventsContinueClicked);
        }
    }

    private void CreateEventCard(GameEvent gameEvent)
    {
        if (eventCardPrefab == null)
            return;

        GameObject eventCard = Instantiate(eventCardPrefab, eventContainer);

        var titleText = eventCard.transform.Find("TitleText")?.GetComponent<TextMeshProUGUI>();
        var descriptionText = eventCard.transform.Find("DescriptionText")?.GetComponent<TextMeshProUGUI>();
        var impactText = eventCard.transform.Find("ImpactText")?.GetComponent<TextMeshProUGUI>();

        if (titleText != null)
            titleText.text = gameEvent.title;

        if (descriptionText != null)
            descriptionText.text = gameEvent.description;

        if (impactText != null)
        {
            string impactStr = "";

            if (gameEvent.followerImpact != 0)
                impactStr += "Followers: " + (gameEvent.followerImpact >= 0 ? "+" : "") + gameEvent.followerImpact + "\n";

            if (gameEvent.influenceImpact != 0)
                impactStr += "Influence: " + (gameEvent.influenceImpact >= 0 ? "+" : "") + gameEvent.influenceImpact.ToString("F1") + "\n";

            if (gameEvent.riskImpact != 0)
                impactStr += "Risk: " + (gameEvent.riskImpact >= 0 ? "+" : "") + gameEvent.riskImpact.ToString("F1") + "%";

            impactText.text = impactStr;
        }

        var eventIcon = eventCard.transform.Find("EventIcon")?.GetComponent<Image>();
        if (eventIcon != null)
        {
            switch (gameEvent.eventType)
            {
                case GameEvent.EventType.Surveillance:
                    break;
                case GameEvent.EventType.Protest:
                    break;
            }
        }
    }

    private void OnEventsContinueClicked()
    {
        if (eventsPanel != null)
            eventsPanel.SetActive(false);

        foreach (var gameEvent in scheduledEvents)
        {
            // Effects wait for the morning report
            if (morningReportUI != null)
            {
                morningReportUI.AddEventForMorningReport(gameEvent);
            }
        }

        scheduledEvents.Clear();

        ResumeGameAfterSummary();
    }

    private void ResumeGameAfterSummary()
    {
        if (timeManager != null)
        {
            timeManager.enableAutoTimeAdvance = true;
        }
    }
}