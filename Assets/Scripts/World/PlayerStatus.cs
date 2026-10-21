using UnityEngine;
using System.Collections.Generic;
using System;
using UnityEngine.SceneManagement;

[Serializable]
public class PlayerStatus : MonoBehaviour
{
    [Header("Core Metrics")]
    public int followers = 50;
    public float influence = 10f;
    public float engagement = 5f;
    public float credibility = 50f;       // Audience trust, 0-100
    [HideInInspector] bool isBanned = false;

    [Header("Risk Metrics")]
    public float riskLevel = 0f;          // 0-100
    public float riskDecayRate = 0.5f;    // Risk lost per game hour
    public float riskThreshold = 80f;
    public int watchlistLevel = 0;        // Surveillance tier, 0-3

    [Header("Resources")]
    public int supportPoints = 0;         // Spent on special actions
    public int networkStrength = 1;
    public int securityLevel = 1;

    [SerializeField] private List<GameEvent> pendingEvents = new List<GameEvent>();

    [Header("UI")]
    public TMPro.TextMeshProUGUI followersText;
    public TMPro.TextMeshProUGUI influenceText;
    public TMPro.TextMeshProUGUI riskLevelText;
    public GameObject riskWarningIcon;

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

    private void HourlyUpdate(int hour)
    {
        riskLevel = Mathf.Max(0, riskLevel - riskDecayRate);

        UpdateUI();

        CheckSurveillanceStatus();
    }

    private void DailyUpdate()
    {
        // Daily audience drift
        float dailyChange = UnityEngine.Random.Range(-0.02f, 0.03f);
        int followerChange = Mathf.FloorToInt(followers * dailyChange);
        ChangeFollowers(followerChange);

        ProcessPendingEvents();

        UpdateWatchlistLevel();
    }

    public void ChangeFollowers(int amount)
    {
        followers += amount;
        followers = Mathf.Max(0, followers);


        UpdateUI();
    }

    public void IncreaseRisk(float amount)
    {
        float oldRisk = riskLevel;
        riskLevel += amount;
        riskLevel = Mathf.Clamp(riskLevel, 0f, 100f);

        if (oldRisk < 100f && riskLevel >= 99.9f)
        {
            isBanned = true;
            PopupManager.Instance.ShowWarning(
                "Your account has been banned! Authorities have tracked your activities.",
                "RESTART GAME",
                () => {
                    SceneManager.LoadScene("ZooScene");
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


        if (riskLevel > riskThreshold && watchlistLevel < 3 && !isBanned)
        {
            watchlistLevel++;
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

    private void UpdateWatchlistLevel()
    {
        int newLevel = 0;

        if (riskLevel > 30f) newLevel = 1;
        if (riskLevel > 60f) newLevel = 2;
        if (riskLevel > 85f) newLevel = 3;

        if (newLevel > watchlistLevel)
        {
            watchlistLevel = newLevel;
        }
        else
        {
            watchlistLevel = newLevel;
        }
    }

    private void CheckSurveillanceStatus()
    {
        if (watchlistLevel >= 3 && riskLevel > 90f)
        {
            float consequenceChance = 0.05f; // 5% chance per hour
            if (UnityEngine.Random.value < consequenceChance)
            {
                GameEvent severeEvent = new GameEvent(
                    "Authorities Raid",
                    "Your activities have drawn serious attention. Authorities have conducted a raid.",
                    GameEvent.EventType.Raid,
                    -50,
                    15f,
                    30f
                );

                AddPendingEvent(severeEvent);
            }
        }
        else if (watchlistLevel >= 2 && riskLevel > 70f)
        {
            float restrictionChance = 0.02f; // 2% chance per hour
            if (UnityEngine.Random.value < restrictionChance)
            {
                GameEvent restrictionEvent = new GameEvent(
                    "Account Restricted",
                    "Your account has been temporarily restricted due to 'suspicious activity'.",
                    GameEvent.EventType.AccountRestriction,
                    -25,
                    -5f,
                    0f
                );

                AddPendingEvent(restrictionEvent);
            }
        }
    }

    // Queued until the daily update
    public void AddPendingEvent(GameEvent gameEvent)
    {
        pendingEvents.Add(gameEvent);
    }

    private void ProcessPendingEvents()
    {
        foreach (var gameEvent in pendingEvents)
        {
            ChangeFollowers(gameEvent.followerImpact);
            influence += gameEvent.influenceImpact;
            riskLevel += gameEvent.riskImpact;

            influence = Mathf.Max(0, influence);
            riskLevel = Mathf.Clamp(riskLevel, 0f, 100f);

        }

        pendingEvents.Clear();
    }

    private void UpdateUI()
    {
        if (followersText != null)
            followersText.text = followers.ToString();

        if (influenceText != null)
            influenceText.text = influence.ToString("F1");

        if (riskLevelText != null)
            riskLevelText.text = riskLevel.ToString("F1") + "%";

        if (riskWarningIcon != null)
            riskWarningIcon.SetActive(riskLevel > 70f);
    }

    public void ApplyPostEffects(PostData post, PostStatistics stats)
    {
        int followerGain = CalculateFollowerGain(post, stats);
        ChangeFollowers(followerGain);

        float influenceGain = stats.viralityScore * 0.1f;
        if (stats.isRestricted) influenceGain *= 0.5f;
        if (stats.isShadowBanned) influenceGain *= 0.2f;
        influence += influenceGain;

        float engagementGain = (stats.comments / (float)stats.views) * 10f;
        engagement += engagementGain;

        float riskGain = post.riskLevel * (stats.shares / 100f) * 0.2f;
        IncreaseRisk(riskGain);

        int supportGain = Mathf.FloorToInt(stats.likes / 100f);
        supportPoints += supportGain;
    }

    private int CalculateFollowerGain(PostData post, PostStatistics stats)
    {
        float baseGain = (stats.shares * 0.2f) + (stats.views * 0.01f);

        float contentMultiplier = 1.0f;
        switch (post.contentDirection)
        {
            case TagCaptionDictionary.ContentDirection.EyewitnessReport:
                contentMultiplier = 1.5f;
                break;
            case TagCaptionDictionary.ContentDirection.ProtestOrganization:
                contentMultiplier = 1.3f;
                break;
        }

        if (stats.isRestricted) baseGain *= 0.6f;
        if (stats.isShadowBanned) baseGain *= 0.2f;

        int followerGain = Mathf.FloorToInt(baseGain * contentMultiplier * UnityEngine.Random.Range(0.8f, 1.2f));

        return followerGain;
    }
}