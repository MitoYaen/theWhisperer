using UnityEngine;
using System.Collections.Generic;
using System;
using UnityEngine.SceneManagement;

[Serializable]
public class PlayerStatus : MonoBehaviour
{
    // Core player metrics
    [Header("Core Metrics")]
    public int followers = 50;            // Starting with some followers
    public float influence = 10f;         // How much impact player's posts have
    public float engagement = 5f;         // How engaging player's content is
    public float credibility = 50f;       // Trust from audience (0-100)
    [HideInInspector] bool isBanned = false;

    // Risk related
    [Header("Risk Metrics")]
    public float riskLevel = 0f;          // Current risk level (0-100)
    public float riskDecayRate = 0.5f;    // How fast risk decays per hour
    public float riskThreshold = 80f;     // Risk level that triggers consequences
    public int watchlistLevel = 0;        // How closely being monitored (0-3)

    // Resources
    [Header("Resources")]
    public int supportPoints = 0;         // Can be used for special actions
    public int networkStrength = 1;       // Connections with others in movement
    public int securityLevel = 1;         // Protection against surveillance

    // Events
    [SerializeField] private List<GameEvent> pendingEvents = new List<GameEvent>();

    // UI References
    [Header("UI")]
    public TMPro.TextMeshProUGUI followersText;
    public TMPro.TextMeshProUGUI influenceText;
    public TMPro.TextMeshProUGUI riskLevelText;
    public GameObject riskWarningIcon;

    // References
    private TimeManager timeManager;

    private void Start()
    {
        timeManager = FindObjectOfType<TimeManager>();
        if (timeManager != null)
        {
            timeManager.OnHourPassed += HourlyUpdate;
            timeManager.OnDayPassed += DailyUpdate;
        }

        UpdateUI();
    }

    private void OnDestroy()
    {
        if (timeManager != null)
        {
            timeManager.OnHourPassed -= HourlyUpdate;
            timeManager.OnDayPassed -= DailyUpdate;
        }
    }

    // Called every hour to update stats
    private void HourlyUpdate(int hour)
    {
        // Risk decays over time
        riskLevel = Mathf.Max(0, riskLevel - riskDecayRate);

        // Apply any time-based effects
        UpdateUI();

        // Check for surveillance consequences
        CheckSurveillanceStatus();
    }

    // Called every day to process daily effects
    private void DailyUpdate()
    {
        // Natural follower fluctuation (small percentage)
        float dailyChange = UnityEngine.Random.Range(-0.02f, 0.03f); // -2% to +3%
        int followerChange = Mathf.FloorToInt(followers * dailyChange);
        ChangeFollowers(followerChange);

        // Process any pending events
        ProcessPendingEvents();

        // Adjust watchlist level based on risk
        UpdateWatchlistLevel();
    }

    // Add followers with a notification effect
    public void ChangeFollowers(int amount)
    {
        followers += amount;
        followers = Mathf.Max(0, followers); // Cannot go below zero

        // TODO: Show a follower change notification

        UpdateUI();
    }

    // Increase risk level
    public void IncreaseRisk(float amount)
    {
        float oldRisk = riskLevel;
        riskLevel += amount;
        riskLevel = Mathf.Clamp(riskLevel, 0f, 100f);

        // Risk threshold notifications
        if (oldRisk < 100f && riskLevel >= 99.9f)
        {
            isBanned = true;
            PopupManager.Instance.ShowWarning(
                "Your account has been banned! Authorities have tracked your activities.",
                "RESTART GAME",
                () => {
                    // Reset game code
                    SceneManager.LoadScene("ZooScene"); // Or other method to restart the game
                });
        }
        else if (oldRisk < 90f && riskLevel >= 90f && riskLevel < 99.9f)
        {
            PopupManager.Instance.ShowWarning(
                "Your risk level has reached 90%! Your account is at serious risk of being banned!",
                "I UNDERSTAND");
        }
        else if (oldRisk < 60f && riskLevel >= 60f && riskLevel < 90f)
        {
            PopupManager.Instance.ShowWarning(
                "Your risk level has reached 60%! Authorities may be monitoring your activities.",
                "BE CAREFUL");
        }


        // If risk exceeds threshold, increase watchlist level
        if (riskLevel > riskThreshold && watchlistLevel < 3 && !isBanned)
        {
            watchlistLevel++;
            // Now we can show a notification about watchlist level increase
            if (watchlistLevel == 1)
            {
                PopupManager.Instance.ShowWarning(
                    "You've been added to the watchlist. Basic monitoring of your activities has begun.",
                    "UNDERSTOOD");
            }
            else if (watchlistLevel == 2)
            {
                PopupManager.Instance.ShowWarning(
                    "Watchlist level increased. Your online activities are now under closer scrutiny.",
                    "STAY CAUTIOUS");
            }
            else if (watchlistLevel == 3)
            {
                PopupManager.Instance.ShowWarning(
                    "You are now under maximum surveillance. Your every action online is being monitored.",
                    "PROCEED CAREFULLY");
            }
        }

        UpdateUI();
    }

    // Update watchlist level based on risk
    private void UpdateWatchlistLevel()
    {
        int newLevel = 0;

        if (riskLevel > 30f) newLevel = 1;
        if (riskLevel > 60f) newLevel = 2;
        if (riskLevel > 85f) newLevel = 3;

        // Only show notification if increasing
        if (newLevel > watchlistLevel)
        {
            watchlistLevel = newLevel;
            // TODO: Show watchlist increase notification
        }
        else
        {
            watchlistLevel = newLevel;
        }
    }

    // Check for surveillance consequences
    private void CheckSurveillanceStatus()
    {
        if (watchlistLevel >= 3 && riskLevel > 90f)
        {
            // High chance of serious consequences
            float consequenceChance = 0.05f; // 5% chance per hour
            if (UnityEngine.Random.value < consequenceChance)
            {
                // Schedule a raid or arrest event
                GameEvent severeEvent = new GameEvent(
                    "Authorities Raid",
                    "Your activities have drawn serious attention. Authorities have conducted a raid.",
                    GameEvent.EventType.Raid,
                    -50, // follower impact
                    15f, // influence impact
                    30f  // risk increase
                );

                AddPendingEvent(severeEvent);
            }
        }
        else if (watchlistLevel >= 2 && riskLevel > 70f)
        {
            // Moderate chance of restriction
            float restrictionChance = 0.02f; // 2% chance per hour
            if (UnityEngine.Random.value < restrictionChance)
            {
                // Schedule account restriction event
                GameEvent restrictionEvent = new GameEvent(
                    "Account Restricted",
                    "Your account has been temporarily restricted due to 'suspicious activity'.",
                    GameEvent.EventType.AccountRestriction,
                    -25, // follower impact
                    -5f, // influence impact
                    0f   // risk stays the same
                );

                AddPendingEvent(restrictionEvent);
            }
        }
    }

    // Schedule an event to be processed during daily update
    public void AddPendingEvent(GameEvent gameEvent)
    {
        pendingEvents.Add(gameEvent);
    }

    // Process all pending events
    private void ProcessPendingEvents()
    {
        foreach (var gameEvent in pendingEvents)
        {
            // Apply event effects
            ChangeFollowers(gameEvent.followerImpact);
            influence += gameEvent.influenceImpact;
            riskLevel += gameEvent.riskImpact;

            // Clamp values
            influence = Mathf.Max(0, influence);
            riskLevel = Mathf.Clamp(riskLevel, 0f, 100f);

            // TODO: Add event to daily summary
        }

        // Clear the list after processing
        pendingEvents.Clear();
    }

    // Update UI elements with current values
    private void UpdateUI()
    {
        if (followersText != null)
            followersText.text = followers.ToString();

        if (influenceText != null)
            influenceText.text = influence.ToString("F1");

        if (riskLevelText != null)
            riskLevelText.text = riskLevel.ToString("F1") + "%";

        // Show risk warning icon if risk is high
        if (riskWarningIcon != null)
            riskWarningIcon.SetActive(riskLevel > 70f);
    }

    // Apply post effects to player status
    public void ApplyPostEffects(PostData post, PostStatistics stats)
    {
        // Calculate follower gain based on post performance
        int followerGain = CalculateFollowerGain(post, stats);
        ChangeFollowers(followerGain);

        // Update influence based on post impact
        float influenceGain = stats.viralityScore * 0.1f;
        if (stats.isRestricted) influenceGain *= 0.5f;
        if (stats.isShadowBanned) influenceGain *= 0.2f;
        influence += influenceGain;

        // Update engagement 
        float engagementGain = (stats.comments / (float)stats.views) * 10f;
        engagement += engagementGain;

        // Risk increases based on post's risk level and visibility
        float riskGain = post.riskLevel * (stats.shares / 100f) * 0.2f;
        IncreaseRisk(riskGain);

        // Support points gain
        int supportGain = Mathf.FloorToInt(stats.likes / 100f);
        supportPoints += supportGain;
    }

    // Calculate follower gain from a post
    private int CalculateFollowerGain(PostData post, PostStatistics stats)
    {
        // Base gain is proportional to shares and views
        float baseGain = (stats.shares * 0.2f) + (stats.views * 0.01f);

        // Adjust for content type and platform
        float contentMultiplier = 1.0f;
        switch (post.contentDirection)
        {
            case TagCaptionDictionary.ContentDirection.EyewitnessReport:
                contentMultiplier = 1.5f; // Eyewitness reports are powerful
                break;
            case TagCaptionDictionary.ContentDirection.ProtestOrganization:
                contentMultiplier = 1.3f; // Organizing content is engaging
                break;
                // Add more cases as needed
        }

        // Penalties for restricted or shadow banned content
        if (stats.isRestricted) baseGain *= 0.6f;
        if (stats.isShadowBanned) baseGain *= 0.2f;

        // Final calculation with some randomness
        int followerGain = Mathf.FloorToInt(baseGain * contentMultiplier * UnityEngine.Random.Range(0.8f, 1.2f));

        return followerGain;
    }
}