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
    public MorningReportUI morningReportUI; // Reference to morning report

    [Header("Events Panel")]
    public GameObject eventsPanel;
    public Transform eventContainer;
    public GameObject eventCardPrefab;

    // Event queue for the next day
    private List<GameEvent> scheduledEvents = new List<GameEvent>();

    private void Start()
    {
        // Find references if not assigned
        if (feedManager == null) feedManager = FindObjectOfType<FeedManager>();
        if (playerStatus == null) playerStatus = FindObjectOfType<PlayerStatus>();
        if (timeManager == null) timeManager = FindObjectOfType<TimeManager>();
        if (morningReportUI == null) morningReportUI = FindObjectOfType<MorningReportUI>();

        // Set up the continue button
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueClicked);
        }

        // Subscribe to time events
        if (timeManager != null)
        {
            timeManager.OnHourPassed += CheckForDayEnd;
        }

        // Hide panels at start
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

    // Check if it's time to show the day summary
    private void CheckForDayEnd(int hour)
    {
        if (timeManager.IsDailySummaryTime())
        {
            ShowDailySummary();

            // Pause time progression while summary is showing
            if (timeManager != null)
            {
                timeManager.enableAutoTimeAdvance = false;
            }
        }
    }

    // Show the daily summary UI
    public void ShowDailySummary()
    {
        if (summaryPanel == null || feedManager == null || playerStatus == null)
            return;

        // Activate the summary panel
        summaryPanel.SetActive(true);

        // Update summary text fields
        if (dayText != null)
            dayText.text = "Day " + timeManager.currentDay.ToString();

        // Calculate totals from all posts today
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

        // Update UI fields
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
            // Set color based on positive/negative
            followerChangeText.color = followerChange >= 0 ? Color.green : Color.red;
        }

        if (riskLevelText != null)
            riskLevelText.text = playerStatus.riskLevel.ToString("F1") + "%";

        // Clear existing summary items
        foreach (Transform child in postSummaryContainer)
        {
            Destroy(child.gameObject);
        }

        // Create a summary item for each post
        foreach (var summary in feedManager.dailyPostSummaries)
        {
            CreatePostSummaryItem(summary);
        }

        // Generate events for tomorrow based on today's posts
        GenerateEventsForNextDay();
    }

    // Create a visual summary item for a post
    private void CreatePostSummaryItem(FeedManager.PostSummary summary)
    {
        if (postSummaryPrefab == null || postSummaryContainer == null)
            return;

        GameObject summaryItem = Instantiate(postSummaryPrefab, postSummaryContainer);

        // Set up the summary item UI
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

    // Generate events that will happen on the next day
    private void GenerateEventsForNextDay()
    {
        scheduledEvents.Clear();

        // 1. Generate events based on player's status
        GenerateStatusEvents();

        // 2. Generate events based on today's posts
        GeneratePostRelatedEvents();

        // 3. Generate random events
        GenerateRandomEvents();

        // Forward events to the morning report UI if available
        if (morningReportUI != null && scheduledEvents.Count > 0)
        {
            morningReportUI.AddEventsForMorningReport(scheduledEvents);
        }
    }

    // Generate events based on player status
    private void GenerateStatusEvents()
    {
        // High risk level events
        if (playerStatus.riskLevel > 80)
        {
            // High chance of surveillance
            if (Random.value < 0.6f)
            {
                GameEvent surveillanceEvent = new GameEvent(
                    "Increased Surveillance",
                    "Your online activities are being monitored more closely. Exercise caution in your communications.",
                    GameEvent.EventType.Surveillance,
                    0, // No direct follower impact
                    0f, // No influence impact
                    10f // Increased risk
                );
                scheduledEvents.Add(surveillanceEvent);
            }

            // Chance of account restriction
            if (Random.value < 0.4f)
            {
                GameEvent restrictionEvent = new GameEvent(
                    "Account Flagged",
                    "One of your social media accounts has been flagged for review. Some features may be limited.",
                    GameEvent.EventType.AccountRestriction,
                    -15, // Loss of followers
                    -5f, // Decreased influence
                    0f // No additional risk
                );
                scheduledEvents.Add(restrictionEvent);
            }
        }

        // Medium risk level events
        else if (playerStatus.riskLevel > 50)
        {
            // Warning messages
            if (Random.value < 0.3f)
            {
                GameEvent warningEvent = new GameEvent(
                    "Platform Warning",
                    "You've received a warning from the platform about 'community guideline violations'.",
                    GameEvent.EventType.Warning,
                    0, // No follower impact
                    0f, // No influence impact
                    5f // Small risk increase
                );
                scheduledEvents.Add(warningEvent);
            }
        }

        // High follower count events
        if (playerStatus.followers > 1000)
        {
            // Chance of journalist contact
            if (Random.value < 0.2f)
            {
                GameEvent journalistEvent = new GameEvent(
                    "Journalist Contact",
                    "An international journalist wants to interview you about the situation.",
                    GameEvent.EventType.Opportunity,
                    50, // Follower gain
                    10f, // Influence gain
                    15f // Risk increase
                );
                scheduledEvents.Add(journalistEvent);
            }
        }
    }

    // Generate events based on posts made today
    private void GeneratePostRelatedEvents()
    {
        foreach (var summary in feedManager.dailyPostSummaries)
        {
            // Skip posts with low engagement
            if (summary.likes < 50 && summary.shares < 10)
                continue;

            // Generate responses based on post content and engagement
            float eventChance = (summary.likes / 1000f) + (summary.shares / 200f);
            eventChance = Mathf.Clamp01(eventChance); // Cap at 100%

            if (Random.value < eventChance)
            {
                // Choose an event type based on post content keywords
                string content = summary.postContent.ToLower();
                GameEvent postEvent;

                // Generate different events based on content type
                if (content.Contains("protest") || content.Contains("organize") || content.Contains("gather"))
                {
                    postEvent = new GameEvent(
                        "Protest Organized",
                        "Your call to action has led to a small protest. The authorities are monitoring.",
                        GameEvent.EventType.Protest,
                        Random.Range(20, 100), // Follower gain
                        Random.Range(5f, 15f), // Influence gain
                        Random.Range(10f, 25f) // Risk increase
                    );
                }
                else if (content.Contains("police") || content.Contains("brutal") || content.Contains("arrest"))
                {
                    postEvent = new GameEvent(
                        "International Attention",
                        "Your documentation of authorities' actions has gained international attention.",
                        GameEvent.EventType.InternationalAttention,
                        Random.Range(50, 200), // Follower gain
                        Random.Range(10f, 20f), // Influence gain
                        Random.Range(15f, 30f) // Risk increase
                    );
                }
                else
                {
                    postEvent = new GameEvent(
                        "Community Response",
                        "Your post has resonated with the community, strengthening your network.",
                        GameEvent.EventType.CommunityResponse,
                        Random.Range(10, 50), // Follower gain
                        Random.Range(2f, 8f), // Influence gain
                        Random.Range(5f, 15f) // Risk increase
                    );
                }

                scheduledEvents.Add(postEvent);
            }
        }
    }

    // Generate random events
    private void GenerateRandomEvents()
    {
        // Base chance for random events
        float randomEventChance = 0.3f;

        if (Random.value < randomEventChance)
        {
            // Choose a random event from predefined list
            GameEvent randomEvent = GetRandomEvent();
            if (randomEvent != null)
            {
                scheduledEvents.Add(randomEvent);
            }
        }
    }

    // Get a random event from a predefined list
    private GameEvent GetRandomEvent()
    {
        // Define a pool of possible random events
        GameEvent[] eventPool = new GameEvent[]
        {
            new GameEvent(
                "Internet Disruption",
                "Authorities have slowed internet connections in your area to limit communication.",
                GameEvent.EventType.TechnicalIssue,
                -10, // Follower loss 
                -5f, // Influence loss
                -5f // Risk decrease due to reduced visibility
            ),

            new GameEvent(
                "VPN Crackdown",
                "Authorities are targeting VPN users. Be careful with your connections.",
                GameEvent.EventType.Surveillance,
                0, // No direct follower impact
                0f, // No influence impact
                15f // Risk increase
            ),

            new GameEvent(
                "Protest in Neighboring City",
                "A large protest has broken out in a neighboring city. This could increase attention to your posts.",
                GameEvent.EventType.ExternalEvent,
                20, // Follower gain
                5f, // Influence gain
                0f // No risk change
            ),

            new GameEvent(
                "Solidarity Message",
                "An activist group abroad has shared your content in solidarity.",
                GameEvent.EventType.Opportunity,
                40, // Follower gain
                8f, // Influence gain
                5f // Small risk increase
            )
        };

        // Return a random event from the pool
        if (eventPool.Length > 0)
        {
            return eventPool[Random.Range(0, eventPool.Length)];
        }

        return null;
    }

    // Handle continue button click
    private void OnContinueClicked()
    {
        // Hide summary panel
        if (summaryPanel != null)
            summaryPanel.SetActive(false);

        // Check if we have events to show in the UI (not needed for morning report)
        if (scheduledEvents.Count > 0)
        {
            ShowEventsPanel();
        }
        else
        {
            // No events, resume time
            ResumeGameAfterSummary();
        }

        timeManager.AdvanceTime(timeManager.GetTimeBetweenStartEnd());
    }

    // Show the events panel with all scheduled events
    private void ShowEventsPanel()
    {
        if (eventsPanel == null || eventContainer == null)
        {
            ResumeGameAfterSummary();
            return;
        }

        // Activate the events panel
        eventsPanel.SetActive(true);

        // Clear existing event cards
        foreach (Transform child in eventContainer)
        {
            Destroy(child.gameObject);
        }

        // Create a card for each event
        foreach (var gameEvent in scheduledEvents)
        {
            CreateEventCard(gameEvent);
        }

        // Set up continue button on events panel
        var continueEventsButton = eventsPanel.GetComponentInChildren<Button>();
        if (continueEventsButton != null)
        {
            continueEventsButton.onClick.RemoveAllListeners();
            continueEventsButton.onClick.AddListener(OnEventsContinueClicked);
        }
    }

    // Create a visual card for an event
    private void CreateEventCard(GameEvent gameEvent)
    {
        if (eventCardPrefab == null)
            return;

        GameObject eventCard = Instantiate(eventCardPrefab, eventContainer);

        // Set up the event card UI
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

        // Set the event type icon (if applicable)
        var eventIcon = eventCard.transform.Find("EventIcon")?.GetComponent<Image>();
        if (eventIcon != null)
        {
            // TODO: Set icon based on event type
            switch (gameEvent.eventType)
            {
                case GameEvent.EventType.Surveillance:
                    // Set surveillance icon
                    break;
                case GameEvent.EventType.Protest:
                    // Set protest icon
                    break;
                    // Add more cases as needed
            }
        }
    }

    // Handle continue button click on events panel
    private void OnEventsContinueClicked()
    {
        // Hide events panel
        if (eventsPanel != null)
            eventsPanel.SetActive(false);

        // Apply all event effects to player status
        foreach (var gameEvent in scheduledEvents)
        {
            // We don't apply effects here anymore because they will be applied in the morning report
            // Just making sure they're passed to the morning report UI
            if (morningReportUI != null)
            {
                morningReportUI.AddEventForMorningReport(gameEvent);
            }
        }

        // Clear scheduled events from this UI (they're now in morning report)
        scheduledEvents.Clear();

        // Resume the game
        ResumeGameAfterSummary();
    }

    // Resume normal game flow after summary
    private void ResumeGameAfterSummary()
    {
        // Resume time progression
        if (timeManager != null)
        {
            timeManager.enableAutoTimeAdvance = true;
        }
    }
}