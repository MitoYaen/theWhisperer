using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Collections;

public class MorningReportUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject reportPanel;
    public GameObject eventPanel;
    public GameObject eventCardPrefab;
    public Button continueButton;
    public Button closeButton;           // Skips cards, still applies effects
    public TextMeshProUGUI dayText;
    public TextMeshProUGUI headlineText;

    public TextMeshProUGUI eventTitleText;
    public TextMeshProUGUI eventDescriptionText;
    public TextMeshProUGUI eventImpactText;
    public TextMeshProUGUI eventCountText;
    public Image eventTypeIcon;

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

    private List<GameEvent> dailyReportEvents = new List<GameEvent>();

    private int currentEventIndex = 0;

    private bool tutorialPopupsShown = false;

    [Header("Event Generation Options")]
    public bool generateEventsFromPosts = true;
    public float minPostRiskForEvent = 60f;
    public float eventChancePerPost = 0.7f;

    private void Start()
    {
        if (feedManager == null) feedManager = FindObjectOfType<FeedManager>();
        if (playerStatus == null) playerStatus = FindObjectOfType<PlayerStatus>();
        if (timeManager == null) timeManager = FindObjectOfType<TimeManager>();
        if (scrollingFeed == null) scrollingFeed = FindObjectOfType<ScrollingFeed>();

        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueClicked);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(OnCloseClicked);
        }

        if (timeManager != null)
        {
            timeManager.OnDayStarted += ShowMorningReport;
        }

        if (reportPanel != null) reportPanel.SetActive(false);
        if (eventPanel != null) eventPanel.SetActive(false);
        if (relatedPostPanel != null) relatedPostPanel.SetActive(false);

        // Let the other components initialize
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

    public void ShowMorningReport()
    {
        GameUtils.Log("ShowMorningReport called");
        GameUtils.Log($"Current day: {timeManager.currentDay}, showReportOnFirstDay: {showReportOnFirstDay}");

        if (timeManager.currentDay == 1 && !showReportOnFirstDay)
        {
            GameUtils.Log("Choosed not to show events!");
            return;
        }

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

        if (dailyReportEvents.Count == 0)
        {
            GameUtils.Log("No events to show!");
            return;
        }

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

        if (timeManager != null)
        {
            timeManager.enableAutoTimeAdvance = false;
        }

        currentEventIndex = 0;

        reportPanel.SetActive(true);
        GameUtils.Log($"reportPanel activated: {reportPanel.activeSelf}");

        if (dayText != null)
        {
            dayText.text = "2022/09/" + (15 + timeManager.currentDay);
        }

        if (headlineText != null)
        {
            headlineText.text = GenerateHeadline();
        }

        ShowCurrentEvent();
        GameUtils.Log("Started showing events!");
    }

    private void ShowFirstDayReport()
    {
        GameUtils.Log("ShowFirstDayReport called");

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

    private void ShowCurrentEvent()
    {

        GameUtils.Log($"ShowCurrentEvent called. currentEventIndex={currentEventIndex}, dailyReportEvents.Count={dailyReportEvents.Count}");

        if (currentEventIndex >= dailyReportEvents.Count)
        {
            GameUtils.Log("No events to show, closing panel");
            OnCloseClicked();
            return;
        }

        GameEvent currentEvent = dailyReportEvents[currentEventIndex];
        GameUtils.Log($"Current event: {currentEvent.title}");


        if (eventPanel == null)
        {
            GameUtils.LogWarning("eventPanel is null!");
            return;
        }

        eventPanel.SetActive(true);
        GameUtils.Log($"eventPanel activated: {eventPanel.activeSelf}");

        if (eventTitleText != null)
            eventTitleText.text = currentEvent.title;

        if (eventDescriptionText != null)
            eventDescriptionText.text = currentEvent.description;

        if (eventImpactText != null)
            eventImpactText.text = currentEvent.GetImpactDescription();

        if (eventCountText != null)
            eventCountText.text = $"Event {currentEventIndex + 1} of {dailyReportEvents.Count}";

        if (eventTypeIcon != null)
        {
        }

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

        if (continueButton != null && continueButton.GetComponentInChildren<TextMeshProUGUI>() != null)
        {
            if (currentEventIndex < dailyReportEvents.Count - 1)
                continueButton.GetComponentInChildren<TextMeshProUGUI>().text = "Next Event";
            else
                continueButton.GetComponentInChildren<TextMeshProUGUI>().text = "Continue";
        }
    }

    public void GenerateEventsFromActivePosts()
    {
        if (feedManager == null || !generateEventsFromPosts)
            return;

        foreach (var post in feedManager.postedList)
        {
            if (post.state != PostInstance.PostState.Live || post.dataRef.riskLevel < minPostRiskForEvent)
                continue;

            if (UnityEngine.Random.value > eventChancePerPost)
                continue;

            GameEvent postEvent = GenerateEventForPost(post);
            if (postEvent != null)
            {
                dailyReportEvents.Add(postEvent);
            }
        }
    }

    private GameEvent GenerateEventForPost(PostInstance post)
    {
        string content = post.dataRef.QuoteFromTheSource.ToLower();
        TagCaptionDictionary.ContentDirection direction = post.dataRef.contentDirection;
        float risk = post.dataRef.riskLevel;

        switch (direction)
        {
            case TagCaptionDictionary.ContentDirection.ProtestOrganization:
                if (risk > 75f)
                {
                    GameEvent protestEvent = new GameEvent(
                        "Protest Suppressed",
                        "Authorities were monitoring your post about organizing protests. They've deployed forces to suppress the gathering.",
                        GameEvent.EventType.Raid,
                        -UnityEngine.Random.Range(20, 50),
                        UnityEngine.Random.Range(10f, 20f),
                        UnityEngine.Random.Range(15f, 25f)
                    );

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
                        UnityEngine.Random.Range(30, 80),
                        UnityEngine.Random.Range(15f, 25f),
                        UnityEngine.Random.Range(10f, 20f)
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
                    UnityEngine.Random.Range(40, 100),
                    UnityEngine.Random.Range(10f, 20f),
                    UnityEngine.Random.Range(5f, 15f)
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
                        -UnityEngine.Random.Range(30, 80),
                        -UnityEngine.Random.Range(15f, 25f),
                        UnityEngine.Random.Range(5f, 15f)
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
                    UnityEngine.Random.Range(50, 120),
                    UnityEngine.Random.Range(15f, 30f),
                    UnityEngine.Random.Range(10f, 25f)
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
                    UnityEngine.Random.Range(60, 150),
                    UnityEngine.Random.Range(20f, 35f),
                    UnityEngine.Random.Range(5f, 15f)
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
                        -UnityEngine.Random.Range(10, 30),
                        UnityEngine.Random.Range(10f, 20f),
                        UnityEngine.Random.Range(20f, 35f)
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
                    UnityEngine.Random.Range(30, 70),
                    UnityEngine.Random.Range(15f, 25f),
                    UnityEngine.Random.Range(15f, 30f)
                );

                censorshipEvent.governmentPowerImpact = -UnityEngine.Random.Range(10f, 20f);
                censorshipEvent.peoplePowerImpact = UnityEngine.Random.Range(10f, 20f);
                censorshipEvent.relatedPost = post.dataRef;
                censorshipEvent.postSummary = post.dataRef.QuoteFromTheSource;

                return censorshipEvent;

            default:
                if (content.Contains("protest") || content.Contains("gather"))
                {
                    GameEvent communityEvent = new GameEvent(
                        "Community Response",
                        "Your post has resonated with the community, driving increased awareness and action.",
                        GameEvent.EventType.CommunityResponse,
                        UnityEngine.Random.Range(20, 50),
                        UnityEngine.Random.Range(5f, 15f),
                        UnityEngine.Random.Range(5f, 10f)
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
                        UnityEngine.Random.Range(30, 70),
                        UnityEngine.Random.Range(10f, 20f),
                        UnityEngine.Random.Range(10f, 20f)
                    );

                    documentEvent.governmentPowerImpact = -UnityEngine.Random.Range(5f, 10f);
                    documentEvent.peoplePowerImpact = UnityEngine.Random.Range(5f, 15f);
                    documentEvent.relatedPost = post.dataRef;
                    documentEvent.postSummary = post.dataRef.QuoteFromTheSource;

                    return documentEvent;
                }
                break;
        }

        return null;
    }

    private string GenerateHeadline()
    {
        if (dailyReportEvents.Count == 0)
            return "A New Day Begins";

        GameEvent significantEvent = GetMostSignificantEvent();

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

    private GameEvent GetMostSignificantEvent()
    {
        if (dailyReportEvents.Count == 0)
            return null;

        // Headline priority, highest first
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

        GameEvent highestPriorityEvent = dailyReportEvents
            .OrderByDescending(e => priorityMap.ContainsKey(e.eventType) ? priorityMap[e.eventType] : 0)
            .FirstOrDefault();

        return highestPriorityEvent ?? dailyReportEvents[0];
    }

    public void AddEventsForMorningReport(List<GameEvent> events)
    {
        if (events == null || events.Count == 0)
            return;

        dailyReportEvents.AddRange(events);
    }

    public void AddEventForMorningReport(GameEvent gameEvent)
    {
        if (gameEvent == null)
            return;

        dailyReportEvents.Add(gameEvent);
    }

    public void ClearEvents()
    {
        dailyReportEvents.Clear();
    }

    private void OnContinueClicked()
    {
        currentEventIndex++;

        if (currentEventIndex >= dailyReportEvents.Count)
        {
            ApplyEventEffects();

            if (reportPanel != null)
                reportPanel.SetActive(false);

            dailyReportEvents.Clear();

            ResumeGameAfterReport();
        }
        else
        {
            ShowCurrentEvent();
        }
    }

    private void OnCloseClicked()
    {
        ApplyEventEffects();

        if (reportPanel != null)
            reportPanel.SetActive(false);

        dailyReportEvents.Clear();

        ResumeGameAfterReport();
    }

    private void ApplyEventEffects()
    {
        if (playerStatus == null)
            return;

        foreach (var gameEvent in dailyReportEvents)
        {
            playerStatus.ChangeFollowers(gameEvent.followerImpact);

            playerStatus.influence += gameEvent.influenceImpact;

            playerStatus.IncreaseRisk(gameEvent.riskImpact);

        }
    }

    private void ResumeGameAfterReport()
    {
        if (timeManager != null)
        {
            timeManager.enableAutoTimeAdvance = true;
        }

        if (timeManager != null && timeManager.currentDay == 1 && !tutorialPopupsShown)
        {
            tutorialPopupsShown = true;

            StartCoroutine(ShowTutorialPopupsAfterDelay());
        }
    }


    private IEnumerator ShowTutorialPopupsAfterDelay()
    {
        // Let the report UI settle
        yield return new WaitForSeconds(0.5f);

        if (PopupManager.Instance != null)
        {
            PopupManager.Instance.ShowMessage(
                "I'm Hadis, a university student, trying to make a difference in these difficult times. My voice is my only weapon.",
                "Yourself",
                "NEXT"
            );

            PopupManager.Instance.ShowMessage(
                "Hadis, I've seen your posts. With what happened to Mahsa, we need people like you to spread the truth. Be careful who you trust.",
                "Anonymous",
                "NEXT"
            );

            PopupManager.Instance.ShowMessage(
                "Use social media to share what's happening. Choose platforms wisely. Some reach more people but carry greater risks.",
                "Anonymous",
                "NEXT"
            );

            PopupManager.Instance.ShowMessage(
                "Use hashtags strategically. Match content with appropriate tags and captions to maximize impact without attracting authorities.",
                "Anonymous",
                "NEXT"
            );

            PopupManager.Instance.ShowWarning(
                "Your risk level increases with each post. If authorities identify you, you'll be detained. Stay under the radar.",
                "I UNDERSTAND",
                () => {
                    PopupManager.Instance.ShowMessage(
                        "Your voice matters. What started with Mahsa could be the spark we need. Woman. Life. Freedom.",
                        "Anonymous",
                        "BEGIN",
                        () => {
                        }
                    );
                }
            );
        }
    }

    public void TestShowReport()
    {
        GameUtils.Log("Test button clicked");

        dailyReportEvents.Clear();
        if (firstDayEvents != null && firstDayEvents.Length > 0)
        {
            dailyReportEvents.AddRange(firstDayEvents);
            GameUtils.Log($"Added {firstDayEvents.Length} events for testing");
        }
        else
        {
            GameEvent testEvent = new GameEvent(
                "Test Event",
                "This is a test event for debugging purposes.",
                GameEvent.EventType.ExternalEvent,
                50,
                10f,
                5f
            );
            dailyReportEvents.Add(testEvent);
            GameUtils.Log("Added test event");
        }

        ShowMorningReport();
    }

}