using System.Collections.Generic;
using System;
using UnityEngine;

public class FeedManager : MonoBehaviour
{
    public TimeManager timeManager;
    public PlayerStatus playerStatus;
    public MorningReportUI morningReportUI;
    public ScrollingFeed scrollingFeed;

    [SerializeField] private float postCheckInterval = 15f; // In-game minutes
    private float timeAccumulator = 0f;


    public List<PostInstance> postedList = new List<PostInstance>();
    private Dictionary<PostInstance, PostStatistics> postStatsDictionary = new Dictionary<PostInstance, PostStatistics>();

    // True after a consequence has been queued
    private Dictionary<PostInstance, bool> postEventTracking = new Dictionary<PostInstance, bool>();

    [Header("Daily Summary")]
    public List<PostSummary> dailyPostSummaries = new List<PostSummary>();

    [Header("Post Consequences")]
    [Tooltip("Controls whether certain posts can have negative consequences")]
    public bool enablePostConsequences = true;

    [Tooltip("Set the minimum risk level for a post to potentially have consequences")]
    [Range(0, 100)]
    public float minRiskForConsequence = 60f;

    [Tooltip("Chance of generating a negative consequence for a risky post")]
    [Range(0, 1)]
    public float consequenceChance = 0.3f;

    [System.Serializable]
    public class PostSummary
    {
        public string postContent;
        public int likes;
        public int shares;
        public int commentCount;
        public int followersGained;
        public float riskAdded;

        public bool hasGeneratedConsequence = false;
        public PostData.Platforms platform;
        public TagCaptionDictionary.ContentDirection contentDirection;
    }

    private void Start()
    {
        if (timeManager == null)
            timeManager = FindObjectOfType<TimeManager>();

        if (playerStatus == null)
            playerStatus = FindObjectOfType<PlayerStatus>();

        if (morningReportUI == null)
            morningReportUI = FindObjectOfType<MorningReportUI>();

        if (timeManager != null)
        {
            timeManager.OnMinutesChanged += OnMinutesChanged;
            timeManager.OnDayPassed += OnDayPassed;
            timeManager.OnDayStarted += OnDayStarted;
        }

        if (scrollingFeed == null)
        {
            scrollingFeed = FindObjectOfType<ScrollingFeed>();
            if (scrollingFeed != null)
            {
                GameUtils.Log("[FeedManager] Found ScrollingFeed in scene.");
            }
            else
            {
                GameUtils.LogWarning("[FeedManager] Could not find ScrollingFeed in scene. User posted content will not be visible in feed.");
            }
        }
    }

    private void OnDestroy()
    {
        if (timeManager != null)
        {
            timeManager.OnMinutesChanged -= OnMinutesChanged;
            timeManager.OnDayPassed -= OnDayPassed;
            timeManager.OnDayStarted -= OnDayStarted;
        }
    }

    private void OnDayStarted()
    {
        PrepareEventsForMorningReport();
    }

    private void OnMinutesChanged(int minute)
    {
        timeAccumulator += 1;

        if (timeAccumulator >= postCheckInterval)
        {
            UpdateAllPostStats();
            timeAccumulator = 0;
        }
    }

    private void OnDayPassed()
    {
        dailyPostSummaries.Clear();

        OnNewDay();
    }

    private void UpdateAllPostStats()
    {
        for (int i = postedList.Count - 1; i >= 0; i--)
        {
            var post = postedList[i];

            if (post.state != PostInstance.PostState.Live)
                continue;

            PostStatistics stats;
            if (!postStatsDictionary.TryGetValue(post, out stats))
            {
                stats = new PostStatistics(post.dataRef);
                postStatsDictionary[post] = stats;
            }

            float growthMultiplier = CalculateGrowthMultiplier(post);
            stats.UpdateStats(growthMultiplier);

            int followerGain = CalculateFollowerGain(post.dataRef, stats, growthMultiplier);

            if (followerGain != 0 && playerStatus != null)
            {
                playerStatus.ChangeFollowers(followerGain);

                Debug.Log($"[FeedManager] Post '{post.dataRef.QuoteFromTheSource}' gained {followerGain} followers.");
            }

            if (playerStatus != null)
            {
                playerStatus.ApplyPostEffects(post.dataRef, stats);
            }

            CheckPostStatus(post, stats);

            post.EvaluateHourly();

            UpdateDailySummary(post, stats, followerGain);

            if (IsPostInactive(post, stats))
            {
                post.state = PostInstance.PostState.Hidden;
            }
        }
    }

    private float CalculateGrowthMultiplier(PostInstance post)
    {
        int hoursSincePosted = (timeManager.currentDay - post.postedDay) * 24 +
                               (timeManager.currentHour - post.postedHour);

        float ageFactor = Mathf.Pow(0.95f, Mathf.Min(hoursSincePosted, 48)); // Decay capped at 48 hours

        int currentHour = timeManager.currentHour;
        float timeOfDayFactor = 1.0f;

        // Peak hours
        if ((currentHour >= 7 && currentHour <= 9) ||
            (currentHour >= 12 && currentHour <= 14) ||
            (currentHour >= 19 && currentHour <= 23))
        {
            timeOfDayFactor = 1.5f;
        }
        // Overnight lull
        else if (currentHour >= 2 && currentHour <= 6)
        {
            timeOfDayFactor = 0.5f;
        }

        float influenceFactor = 1.0f + (playerStatus.influence / 100.0f);

        float contentFactor = GetContentFactor(post.dataRef);

        return ageFactor * timeOfDayFactor * influenceFactor * contentFactor;
    }

    private float GetContentFactor(PostData data)
    {
        float factor = 1.0f;

        switch (data.contentDirection)
        {
            case TagCaptionDictionary.ContentDirection.ProtestOrganization:
                factor = 1.2f;
                break;
            case TagCaptionDictionary.ContentDirection.Martyrdom:
                factor = 1.5f; // Martyrdom spreads fast
                break;
            case TagCaptionDictionary.ContentDirection.Disinformation:
                factor = 0.8f; // Lower real engagement
                break;
        }

        // Risky posts can spread faster
        if (data.riskLevel > 60)
        {
            factor *= 1.1f;
        }

        return factor;
    }

    private int CalculateFollowerGain(PostData post, PostStatistics stats, float growthMultiplier)
    {
        // Estimate this update's engagement
        int newViews = Mathf.FloorToInt(stats.views * 0.1f * growthMultiplier);
        int newLikes = Mathf.FloorToInt(newViews * 0.08f);
        int newShares = Mathf.FloorToInt(newLikes * 0.15f);

        float baseGain = (newShares * 0.5f) + (newLikes * 0.02f);

        float contentMultiplier = 1.0f;
        switch (post.contentDirection)
        {
            case TagCaptionDictionary.ContentDirection.EyewitnessReport:
                contentMultiplier = 1.5f;
                break;
            case TagCaptionDictionary.ContentDirection.ProtestOrganization:
                contentMultiplier = 1.3f;
                break;
            case TagCaptionDictionary.ContentDirection.Martyrdom:
                contentMultiplier = 1.8f;
                break;
            case TagCaptionDictionary.ContentDirection.InternationalSolidarity:
                contentMultiplier = 1.4f;
                break;
        }

        float platformMultiplier = 1.0f;
        switch (post.SourcePlatform)
        {
            case PostData.Platforms.instagram:
            case PostData.Platforms.tiktok:
                platformMultiplier = 1.3f; // Better conversion on visual platforms
                break;
            case PostData.Platforms.twitter:
                platformMultiplier = 1.2f; // Network effects
                break;
            case PostData.Platforms.youtube:
                platformMultiplier = 1.1f;
                break;
        }

        if (stats.isRestricted)
            baseGain *= 0.6f;
        if (stats.isShadowBanned)
            baseGain *= 0.2f;

        // Larger following, capped growth
        float networkEffect = Mathf.Min(1.5f, 1.0f + (playerStatus.followers / 10000f));

        float riskFactor = 1.0f;
        if (post.riskLevel > 70f && post.riskLevel < 90f)
            riskFactor = 1.2f; // Controversial, still accessible
        else if (post.riskLevel >= 90f)
            riskFactor = 0.5f; // Likely to be censored

        int followerGain = Mathf.FloorToInt(
            baseGain *
            contentMultiplier *
            platformMultiplier *
            networkEffect *
            riskFactor *
            UnityEngine.Random.Range(0.8f, 1.2f)
        );

        // Rare viral spike
        if (UnityEngine.Random.value < 0.01f * growthMultiplier)
        {
            followerGain *= Mathf.FloorToInt(UnityEngine.Random.Range(3f, 10f));
            Debug.Log($"[FeedManager] Post '{post.QuoteFromTheSource}' has gone viral!");
        }

        return followerGain;
    }

    private bool IsPostInactive(PostInstance post, PostStatistics stats)
    {
        int hoursSincePosted = (timeManager.currentDay - post.postedDay) * 24 +
                               (timeManager.currentHour - post.postedHour);

        if (post.state == PostInstance.PostState.Banned)
            return true;

        // Retire quiet posts after three days
        if (hoursSincePosted > 72 && stats.viralityScore < 5f)
            return true;

        return false;
    }

    private void CheckPostStatus(PostInstance post, PostStatistics stats)
    {
        if (post.state == PostInstance.PostState.Banned)
            return;

        if (post.dataRef.riskLevel > 85f)
        {
            float banChance = (post.dataRef.riskLevel - 85f) / 15f * 0.1f; // Up to 10% before visibility
            banChance *= stats.shares / 100f; // More shares, more exposure

            if (UnityEngine.Random.value < banChance)
            {
                post.state = PostInstance.PostState.Banned;

                GameEvent censorshipEvent = new GameEvent(
                    "Post Censored",
                    "Your post about " + post.dataRef.BriefDescriptionText + " has been removed.",
                    GameEvent.EventType.Censorship,
                    -5,
                    0f,
                    -5f // Less evidence left online
                );

                playerStatus.AddPendingEvent(censorshipEvent);

                if (PopupManager.Instance != null)
                {
                    PopupManager.Instance.ShowWarning(
                        $"Your post about {post.dataRef.BriefDescriptionText} has been censored and removed by authorities.",
                        "I UNDERSTAND"
                    );
                }

                return;
            }
        }

        if (!stats.isShadowBanned && post.dataRef.riskLevel > 70f)
        {
            float shadowBanChance = (post.dataRef.riskLevel - 70f) / 30f * 0.15f; // Up to 15% per check

            if (UnityEngine.Random.value < shadowBanChance)
            {
                stats.isShadowBanned = true;

                stats.views = Mathf.FloorToInt(stats.views * 0.2f);
                stats.likes = Mathf.FloorToInt(stats.likes * 0.2f);
                stats.shares = Mathf.FloorToInt(stats.shares * 0.1f);
                stats.reachPercentage *= 0.2f;

                if (PopupManager.Instance != null && !stats.hasNotifiedShadowBanned)
                {
                    stats.hasNotifiedShadowBanned = true;
                    PopupManager.Instance.ShowWarning(
                        $"Your post about {post.dataRef.BriefDescriptionText} appears to be shadow banned. Its reach has been significantly reduced.",
                        "NOTED"
                    );
                }
            }
        }

        if (post.state == PostInstance.PostState.Hidden && !stats.hasNotifiedHidden)
        {
            stats.hasNotifiedHidden = true;

            if (PopupManager.Instance != null)
            {
                PopupManager.Instance.ShowMessage(
                    $"Your post about {post.dataRef.BriefDescriptionText} is no longer active in feeds due to low engagement.",
                    "Algorithm",
                    "OK"
                );
            }
        }
    }

    private void UpdateDailySummary(PostInstance post, PostStatistics stats, int followerGain)
    {
        PostSummary summary = dailyPostSummaries.Find(s => s.postContent == post.dataRef.QuoteFromTheSource);

        if (summary == null)
        {
            summary = new PostSummary
            {
                postContent = post.dataRef.QuoteFromTheSource,
                likes = stats.likes,
                shares = stats.shares,
                commentCount = stats.comments,
                followersGained = followerGain,
                riskAdded = post.dataRef.riskLevel,
                platform = post.dataRef.SourcePlatform,
                contentDirection = post.dataRef.contentDirection
            };

            dailyPostSummaries.Add(summary);
        }
        else
        {
            summary.likes = stats.likes;
            summary.shares = stats.shares;
            summary.commentCount = stats.comments;
            summary.followersGained += followerGain;
            summary.platform = post.dataRef.SourcePlatform;
            summary.contentDirection = post.dataRef.contentDirection;
        }
    }

    public void PostNow(PostData data)
    {
        PostInstance pi = new PostInstance(data, timeManager.currentDay, timeManager.currentHour);
        postedList.Add(pi);

        PostStatistics stats = new PostStatistics(data);
        postStatsDictionary[pi] = stats;

        int initialFollowerGain = CalculateInitialFollowerImpact(data, stats);

        if (playerStatus != null)
        {
            playerStatus.ChangeFollowers(initialFollowerGain);
            playerStatus.ApplyPostEffects(data, stats);
        }

        Debug.Log($"[FeedManager] PostNow => {data.QuoteFromTheSource} at day {timeManager.currentDay} hour {timeManager.currentHour} with initial follower impact: {initialFollowerGain}");

        UpdateDailySummary(pi, stats, initialFollowerGain);

        postEventTracking[pi] = false;

        data.IsTag1Changed = false;
        data.IsTag2Changed = false;
        data.IsTag3Changed = false;


        if (scrollingFeed != null)
        {
            scrollingFeed.AddUserPostedContent(data, pi);
            AddToUserPostedTemplates(data);
        }
    }

    private int CalculateInitialFollowerImpact(PostData data, PostStatistics stats)
    {
        // Takes time for a post to spread
        float baseImpact = data.initialEngagement * 0.1f;

        float platformFactor = 1.0f;
        switch (data.SourcePlatform)
        {
            case PostData.Platforms.instagram:
            case PostData.Platforms.tiktok:
                platformFactor = 1.2f;
                break;
            case PostData.Platforms.telegram:
                platformFactor = 0.8f; // Limited initial reach
                break;
            default:
                platformFactor = 1.0f;
                break;
        }

        float contentFactor = 1.0f;
        switch (data.contentDirection)
        {
            case TagCaptionDictionary.ContentDirection.Martyrdom:
                contentFactor = 1.5f;
                break;
            case TagCaptionDictionary.ContentDirection.ProtestOrganization:
                contentFactor = 1.3f;
                break;
            default:
                contentFactor = 1.0f;
                break;
        }

        // Moderate risk drives engagement
        float riskFactor = (data.riskLevel > 40f && data.riskLevel < 80f) ?
            1.2f : (data.riskLevel >= 80f ? 0.8f : 1.0f);

        int impact = Mathf.FloorToInt(
            baseImpact *
            platformFactor *
            contentFactor *
            riskFactor *
            UnityEngine.Random.Range(0.9f, 1.1f)
        );

        return impact;
    }

    public void SchedulePost(PostData data, DateTime targetTime)
    {
        timeManager.ScheduleTask(targetTime, () => { PostNow(data); });
        Debug.Log($"[FeedManager] scheduled post => {data.QuoteFromTheSource} at {targetTime}");
    }

    public PostStatistics GetPostStats(PostInstance post)
    {
        if (postStatsDictionary.TryGetValue(post, out PostStatistics stats))
        {
            return stats;
        }

        stats = new PostStatistics(post.dataRef);
        postStatsDictionary[post] = stats;
        return stats;
    }

    private void GeneratePostConsequences()
    {
        if (!enablePostConsequences || morningReportUI == null)
            return;

        List<PostInstance> postsToProcess = new List<PostInstance>();
        foreach (var entry in postEventTracking)
        {
            if (!entry.Value && entry.Key.state == PostInstance.PostState.Live)
            {
                postsToProcess.Add(entry.Key);
            }
        }

        if (postsToProcess.Count == 0)
            return;

        List<GameEvent> consequences = new List<GameEvent>();

        foreach (var post in postsToProcess)
        {
            if (post.dataRef.riskLevel < minRiskForConsequence)
                continue;

            if (UnityEngine.Random.value > consequenceChance)
                continue;

            GameEvent consequence = GenerateConsequenceForPost(post);
            if (consequence != null)
            {
                consequences.Add(consequence);
                postEventTracking[post] = true;
            }
        }

        if (consequences.Count > 0)
        {
            foreach (var consequence in consequences)
            {
                morningReportUI.AddEventForMorningReport(consequence);
            }
        }
    }


    public void AddToUserPostedTemplates(PostData dataToAdd)
    {
        if (scrollingFeed != null)
        {
            PostData templateCopy = ScriptableObject.Instantiate(dataToAdd);

            if (timeManager != null)
            {
                templateCopy.availableFromDay = timeManager.currentDay;
            }

            scrollingFeed.userPostedTemplates.Add(templateCopy);

            scrollingFeed.UpdateAvailablePostTemplates();

            Debug.Log($"[FeedManager] Added user post to templates: {templateCopy.QuoteFromTheSource}");
        }
    }

    private GameEvent GenerateConsequenceForPost(PostInstance post)
    {
        PostData data = post.dataRef;
        string content = data.QuoteFromTheSource;
        TagCaptionDictionary.ContentDirection contentDirection = data.contentDirection;
        PostData.Platforms platform = data.SourcePlatform;
        float risk = data.riskLevel;

        switch (contentDirection)
        {
            case TagCaptionDictionary.ContentDirection.ProtestOrganization:
                if (risk > 80f)
                {
                    GameEvent protestEvent = new GameEvent(
                        "Protest Crackdown",
                        "Authorities were monitoring your protest organization post. They've deployed forces to the planned location.",
                        GameEvent.EventType.Raid,
                        -UnityEngine.Random.Range(20, 80),
                        UnityEngine.Random.Range(5f, 15f),
                        UnityEngine.Random.Range(10f, 20f)
                    );

                    protestEvent.governmentPowerImpact = UnityEngine.Random.Range(10f, 20f);
                    protestEvent.peoplePowerImpact = -UnityEngine.Random.Range(5f, 15f);
                    protestEvent.relatedPost = data;
                    protestEvent.postSummary = data.QuoteFromTheSource;

                    return protestEvent;
                }
                break;

            case TagCaptionDictionary.ContentDirection.EyewitnessReport:
                if (risk > 75f)
                {
                    GameEvent witnessEvent = new GameEvent(
                        "Witness Identified",
                        "Authorities have identified the source of your eyewitness report. They're now being questioned.",
                        GameEvent.EventType.Surveillance,
                        -UnityEngine.Random.Range(10, 30),
                        -UnityEngine.Random.Range(5f, 10f),
                        UnityEngine.Random.Range(5f, 10f)
                    );

                    witnessEvent.governmentPowerImpact = UnityEngine.Random.Range(5f, 15f);
                    witnessEvent.peoplePowerImpact = -UnityEngine.Random.Range(5f, 10f);
                    witnessEvent.relatedPost = data;
                    witnessEvent.postSummary = data.QuoteFromTheSource;

                    return witnessEvent;
                }
                break;

            case TagCaptionDictionary.ContentDirection.Disinformation:
                if (platform == PostData.Platforms.telegram)
                {
                    GameEvent telegramEvent = new GameEvent(
                        "Telegram Group Infiltrated",
                        "Your disinformation post led to a Telegram group being infiltrated by government agents.",
                        GameEvent.EventType.Surveillance,
                        -UnityEngine.Random.Range(30, 80),
                        -UnityEngine.Random.Range(5f, 15f),
                        UnityEngine.Random.Range(1f, 15f)
                    );

                    telegramEvent.governmentPowerImpact = UnityEngine.Random.Range(10f, 20f);
                    telegramEvent.peoplePowerImpact = -UnityEngine.Random.Range(15f, 25f);
                    telegramEvent.relatedPost = data;
                    telegramEvent.postSummary = data.QuoteFromTheSource;

                    return telegramEvent;
                }
                else if (platform == PostData.Platforms.twitter || platform == PostData.Platforms.instagram)
                {
                    GameEvent accountEvent = new GameEvent(
                        "Account Compromised",
                        "Your disinformation has been traced back to your account. It has been temporarily restricted.",
                        GameEvent.EventType.AccountRestriction,
                        -UnityEngine.Random.Range(20, 50),
                        -UnityEngine.Random.Range(5f, 10f),
                        UnityEngine.Random.Range(1f, 4f)
                    );

                    accountEvent.governmentPowerImpact = UnityEngine.Random.Range(5f, 10f);
                    accountEvent.peoplePowerImpact = -UnityEngine.Random.Range(10f, 15f);
                    accountEvent.relatedPost = data;
                    accountEvent.postSummary = data.QuoteFromTheSource;

                    return accountEvent;
                }
                break;

            case TagCaptionDictionary.ContentDirection.Martyrdom:
                GameEvent martyrEvent = new GameEvent(
                    "Memorial Movement Grows",
                    "Your martyrdom post has sparked a growing memorial movement. More people are joining the cause.",
                    GameEvent.EventType.Protest,
                    UnityEngine.Random.Range(40, 100),
                    UnityEngine.Random.Range(10f, 25f),
                    UnityEngine.Random.Range(10f, 20f)
                );

                martyrEvent.governmentPowerImpact = -UnityEngine.Random.Range(5f, 15f);
                martyrEvent.peoplePowerImpact = UnityEngine.Random.Range(15f, 25f);
                martyrEvent.relatedPost = data;
                martyrEvent.postSummary = data.QuoteFromTheSource;

                return martyrEvent;

            case TagCaptionDictionary.ContentDirection.InternationalSolidarity:
                GameEvent solidarityEvent = new GameEvent(
                    "International Support Campaign",
                    "Your solidarity post has been amplified by international activists. A support campaign has begun.",
                    GameEvent.EventType.InternationalAttention,
                    UnityEngine.Random.Range(50, 120),
                    UnityEngine.Random.Range(15f, 30f),
                    UnityEngine.Random.Range(5f, 15f)
                );

                solidarityEvent.governmentPowerImpact = -UnityEngine.Random.Range(10f, 20f);
                solidarityEvent.peoplePowerImpact = UnityEngine.Random.Range(20f, 30f);
                solidarityEvent.relatedPost = data;
                solidarityEvent.postSummary = data.QuoteFromTheSource;

                return solidarityEvent;
        }

        if (risk > 90f)
        {
            if (platform == PostData.Platforms.youtube)
            {
                GameEvent youtubeEvent = new GameEvent(
                    "Video Evidence Used Against Activists",
                    "Your high-risk Aparat content has been used to identify and arrest several activists.",
                    GameEvent.EventType.Raid,
                    -UnityEngine.Random.Range(50, 150),
                    -UnityEngine.Random.Range(10f, 20f),
                    UnityEngine.Random.Range(0f, 30f)
                );

                youtubeEvent.governmentPowerImpact = UnityEngine.Random.Range(15f, 30f);
                youtubeEvent.peoplePowerImpact = -UnityEngine.Random.Range(20f, 35f);
                youtubeEvent.relatedPost = data;
                youtubeEvent.postSummary = data.QuoteFromTheSource;

                return youtubeEvent;
            }
            else if (platform == PostData.Platforms.telegram)
            {
                GameEvent telegramEvent = new GameEvent(
                    "Secure Channel Compromised",
                    "The supposedly secure TeleM channel mentioned in your post has been compromised.",
                    GameEvent.EventType.Surveillance,
                    -UnityEngine.Random.Range(30, 100),
                    -UnityEngine.Random.Range(5f, 15f),
                    UnityEngine.Random.Range(5f, 10f)
                );

                telegramEvent.governmentPowerImpact = UnityEngine.Random.Range(10f, 20f);
                telegramEvent.peoplePowerImpact = -UnityEngine.Random.Range(15f, 25f);
                telegramEvent.relatedPost = data;
                telegramEvent.postSummary = data.QuoteFromTheSource;

                return telegramEvent;
            }
        }

        if (content.Contains("VPN") || content.Contains("proxy"))
        {
            GameEvent vpnEvent = new GameEvent(
                "Users Compromised",
                "The VPN or proxy information you shared was monitored. Several users who followed your advice have been identified.",
                GameEvent.EventType.Surveillance,
                -UnityEngine.Random.Range(20, 60),
                -UnityEngine.Random.Range(10f, 20f),
                UnityEngine.Random.Range(15f, 25f)
            );

            vpnEvent.governmentPowerImpact = UnityEngine.Random.Range(10f, 20f);
            vpnEvent.peoplePowerImpact = -UnityEngine.Random.Range(15f, 25f);
            vpnEvent.relatedPost = data;
            vpnEvent.postSummary = data.QuoteFromTheSource;

            return vpnEvent;
        }
        else if (content.Contains("police") || content.Contains("security forces"))
        {
            GameEvent policeEvent = new GameEvent(
                "Documentation Spreads",
                "Your documentation of police actions has spread widely and brought international attention.",
                GameEvent.EventType.InternationalAttention,
                UnityEngine.Random.Range(40, 100),
                UnityEngine.Random.Range(15f, 25f),
                UnityEngine.Random.Range(10f, 15f)
            );

            policeEvent.governmentPowerImpact = -UnityEngine.Random.Range(10f, 20f);
            policeEvent.peoplePowerImpact = UnityEngine.Random.Range(15f, 30f);
            policeEvent.relatedPost = data;
            policeEvent.postSummary = data.QuoteFromTheSource;

            return policeEvent;
        }


        // Day 2, post 1
        if (content.ToLower().Contains("vpn") && platform == PostData.Platforms.telegram)
        {
            GameEvent vpnCompromisedEvent = new GameEvent(
                "VPN Security Breach",
                "The VPN you shared was compromised and led to the government spying on conversations and hundreds of new missing protesters.",
                GameEvent.EventType.Surveillance,
                -UnityEngine.Random.Range(50, 120),
                -UnityEngine.Random.Range(10f, 20f),
                UnityEngine.Random.Range(20f, 35f)
            );

            vpnCompromisedEvent.governmentPowerImpact = UnityEngine.Random.Range(15f, 30f);
            vpnCompromisedEvent.peoplePowerImpact = -UnityEngine.Random.Range(20f, 40f);
            vpnCompromisedEvent.relatedPost = data;
            vpnCompromisedEvent.postSummary = data.QuoteFromTheSource;

            return vpnCompromisedEvent;
        }

        // Day 2, post 2
        if (content.ToLower().Contains("morality police") || content.ToLower().Contains("moralitypolice"))
        {
            GameEvent protestStrengthEvent = new GameEvent(
                "Protest Movement Grows",
                "The protests are now stronger than ever and your posts have contributed to new demonstrations popping up all over the country!",
                GameEvent.EventType.Protest,
                UnityEngine.Random.Range(70, 150),
                UnityEngine.Random.Range(15f, 30f),
                UnityEngine.Random.Range(10f, 25f)
            );

            protestStrengthEvent.governmentPowerImpact = -UnityEngine.Random.Range(15f, 30f);
            protestStrengthEvent.peoplePowerImpact = UnityEngine.Random.Range(20f, 40f);
            protestStrengthEvent.relatedPost = data;
            protestStrengthEvent.postSummary = data.QuoteFromTheSource;

            return protestStrengthEvent;
        }

        if (content.ToLower().Contains("niloufar"))
        {
            if (content.ToLower().Contains("dancing") || content.ToLower().Contains("dance"))
            {
                // Day 2, post 3
                GameEvent trendingEvent = new GameEvent(
                    "Dancing Trend Takes Off",
                    "Niloufar thanks you for sharing her dancing and is ecstatic to have started a trend.",
                    GameEvent.EventType.CommunityResponse,
                    UnityEngine.Random.Range(40, 80),
                    UnityEngine.Random.Range(10f, 20f),
                    UnityEngine.Random.Range(5f, 10f)
                );

                trendingEvent.governmentPowerImpact = -UnityEngine.Random.Range(5f, 10f);
                trendingEvent.peoplePowerImpact = UnityEngine.Random.Range(10f, 20f);
                trendingEvent.relatedPost = data;
                trendingEvent.postSummary = data.QuoteFromTheSource;

                return trendingEvent;
            }
            else if (content.ToLower().Contains("memory") || content.ToLower().Contains("gone"))
            {
                // Day 3, post 1
                GameEvent martyrEvent = new GameEvent(
                    "Martyrdom Backlash",
                    "You receive many messages blaming you for Niloufar's death. Although, her mother seems to be grateful that you have still decided to share her story both in life and death.",
                    GameEvent.EventType.Martyrdom,
                    UnityEngine.Random.Range(-30, 60),
                    UnityEngine.Random.Range(15f, 25f),
                    UnityEngine.Random.Range(10f, 20f)
                );

                martyrEvent.governmentPowerImpact = UnityEngine.Random.Range(5f, 10f);
                martyrEvent.peoplePowerImpact = UnityEngine.Random.Range(15f, 25f);
                martyrEvent.relatedPost = data;
                martyrEvent.postSummary = data.QuoteFromTheSource;

                return martyrEvent;
            }
        }

        // Day 3, post 2
        if (content.ToLower().Contains("economy") || content.ToLower().Contains("economic") ||
            (content.ToLower().Contains("real") && content.ToLower().Contains("problems")))
        {
            GameEvent economicRepression = new GameEvent(
                "Regime Exploits Economic Narrative",
                "The regime uses your post to justify further repression, framing it as a necessary evil to restore economic stability. Your message has been co-opted to support the government's agenda.",
                GameEvent.EventType.Censorship,
                -UnityEngine.Random.Range(60, 120),
                -UnityEngine.Random.Range(20f, 35f),
                UnityEngine.Random.Range(10f, 20f)
            );

            economicRepression.governmentPowerImpact = UnityEngine.Random.Range(20f, 40f);
            economicRepression.peoplePowerImpact = -UnityEngine.Random.Range(15f, 30f);
            economicRepression.relatedPost = data;
            economicRepression.postSummary = data.QuoteFromTheSource;

            return economicRepression;
        }

        // Day 3, post 3
        if (content.ToLower().Contains("unity") || content.ToLower().Contains("unite") ||
            content.ToLower().Contains("together"))
        {
            GameEvent protestFatigue = new GameEvent(
                "Protest Momentum Slowing",
                "Some protests are stronger than ever, although people seem to be getting tired of getting nowhere and seeing no change.",
                GameEvent.EventType.CommunityResponse,
                UnityEngine.Random.Range(10, 40),
                UnityEngine.Random.Range(5f, 15f),
                -UnityEngine.Random.Range(5f, 10f)
            );

            protestFatigue.governmentPowerImpact = UnityEngine.Random.Range(5f, 10f);
            protestFatigue.peoplePowerImpact = -UnityEngine.Random.Range(5f, 15f);
            protestFatigue.relatedPost = data;
            protestFatigue.postSummary = data.QuoteFromTheSource;

            return protestFatigue;
        }

        // Day 1, post 3
        if (content.ToLower().Contains("international") || content.ToLower().Contains("global") ||
            content.ToLower().Contains("bbc") || content.ToLower().Contains("media coverage"))
        {
            GameEvent internationalAttention = new GameEvent(
                "Global Media Spotlight",
                "Your post created international media coverage - now some view you as a critical figure pushing the cause globally, while others feel it compromises the anonymity and safety of those involved.",
                GameEvent.EventType.InternationalAttention,
                UnityEngine.Random.Range(40, 100),
                UnityEngine.Random.Range(15f, 30f),
                UnityEngine.Random.Range(15f, 25f)
            );

            internationalAttention.governmentPowerImpact = -UnityEngine.Random.Range(10f, 25f);
            internationalAttention.peoplePowerImpact = UnityEngine.Random.Range(15f, 30f);
            internationalAttention.relatedPost = data;
            internationalAttention.postSummary = data.QuoteFromTheSource;

            return internationalAttention;
        }

        // Day 1, post 2
        if (contentDirection == TagCaptionDictionary.ContentDirection.Disinformation &&
            (content.ToLower().Contains("peaceful protests") || content.ToLower().Contains("chaos")))
        {
            GameEvent propagandaBacklash = new GameEvent(
                "Propaganda Attempt Backfires",
                "You spread misinformation and propaganda, people aren't very happy with you and you have lost followers.",
                GameEvent.EventType.CommunityResponse,
                -UnityEngine.Random.Range(40, 80),
                -UnityEngine.Random.Range(10f, 20f),
                UnityEngine.Random.Range(5f, 10f)
            );

            propagandaBacklash.governmentPowerImpact = UnityEngine.Random.Range(5f, 10f);
            propagandaBacklash.peoplePowerImpact = -UnityEngine.Random.Range(10f, 20f);
            propagandaBacklash.relatedPost = data;
            propagandaBacklash.postSummary = data.QuoteFromTheSource;

            return propagandaBacklash;
        }

        // Day 1, post 1
        if (postStatsDictionary.TryGetValue(post, out PostStatistics stats))
        {
            if (stats.views > 5000 && stats.shares > 200 && risk > 65f)
            {
                GameEvent governmentSurveillance = new GameEvent(
                    "Government Surveillance Alert",
                    "Your post got a lot of traction, looks like the government is on your tail now. Better be careful.",
                    GameEvent.EventType.Surveillance,
                    UnityEngine.Random.Range(20, 60),
                    UnityEngine.Random.Range(10f, 15f),
                    UnityEngine.Random.Range(20f, 30f)
                );

                governmentSurveillance.governmentPowerImpact = UnityEngine.Random.Range(10f, 20f);
                governmentSurveillance.peoplePowerImpact = UnityEngine.Random.Range(5f, 15f);
                governmentSurveillance.relatedPost = data;
                governmentSurveillance.postSummary = data.QuoteFromTheSource;

                return governmentSurveillance;
            }
        }


        if (risk > 85f && UnityEngine.Random.value < 0.5f)
        {
            GameEvent trackingEvent = new GameEvent(
                "Authorities Tracking Your Posts",
                "Your high-risk content has attracted attention from authorities who are now actively tracking your online activity.",
                GameEvent.EventType.Surveillance,
                -UnityEngine.Random.Range(10, 30),
                -UnityEngine.Random.Range(2f, 8f),
                UnityEngine.Random.Range(0f, 15f)
            );

            trackingEvent.governmentPowerImpact = UnityEngine.Random.Range(5f, 15f);
            trackingEvent.peoplePowerImpact = -UnityEngine.Random.Range(5f, 10f);
            trackingEvent.relatedPost = data;
            trackingEvent.postSummary = data.QuoteFromTheSource;

            return trackingEvent;
        }

        return null;
    }

    public void PrepareEventsForMorningReport()
    {
        if (morningReportUI != null)
        {
            if (morningReportUI.GetType().GetMethod("GenerateEventsFromActivePosts") != null)
            {
                morningReportUI.SendMessage("GenerateEventsFromActivePosts", null, SendMessageOptions.DontRequireReceiver);
            }

            GeneratePostConsequences();
        }
    }

    public void OnNewDay()
    {
        Dictionary<PostInstance, bool> newTracking = new Dictionary<PostInstance, bool>();
        foreach (var pair in postEventTracking)
        {
            if (pair.Key.state == PostInstance.PostState.Live &&
                timeManager.currentDay - pair.Key.postedDay <= 1)
            {
                newTracking[pair.Key] = pair.Value;
            }
        }
        postEventTracking = newTracking;
    }
}