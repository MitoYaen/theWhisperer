using System.Collections.Generic;
using System;
using UnityEngine;

public class FeedManager : MonoBehaviour
{
    public TimeManager timeManager;
    public PlayerStatus playerStatus;
    public MorningReportUI morningReportUI; // Reference to morning report
    public ScrollingFeed scrollingFeed; // Reference to ScrollingFeed to display user's posts

    // Added fields for enhanced functionality
    [SerializeField] private float postCheckInterval = 15f; // Check posts every 15 minutes
    private float timeAccumulator = 0f;


    // Collection of active posts with their statistics
    public List<PostInstance> postedList = new List<PostInstance>();
    private Dictionary<PostInstance, PostStatistics> postStatsDictionary = new Dictionary<PostInstance, PostStatistics>();

    // New field to track posts and their potential consequences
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

        // Added fields for consequences
        public bool hasGeneratedConsequence = false;
        public PostData.Platforms platform;
        public TagCaptionDictionary.ContentDirection contentDirection;
    }

    private void Start()
    {
        // Find references if not assigned
        if (timeManager == null)
            timeManager = FindObjectOfType<TimeManager>();

        if (playerStatus == null)
            playerStatus = FindObjectOfType<PlayerStatus>();

        if (morningReportUI == null)
            morningReportUI = FindObjectOfType<MorningReportUI>();

        // Subscribe to time events
        if (timeManager != null)
        {
            timeManager.OnMinutesChanged += OnMinutesChanged;
            timeManager.OnDayPassed += OnDayPassed;
            timeManager.OnDayStarted += OnDayStarted;
        }

        // Find ScrollingFeed if not assigned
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
        // Unsubscribe from events
        if (timeManager != null)
        {
            timeManager.OnMinutesChanged -= OnMinutesChanged;
            timeManager.OnDayPassed -= OnDayPassed;
            timeManager.OnDayStarted -= OnDayStarted;
        }
    }

    // Called when a day starts
    private void OnDayStarted()
    {
        // Prepare events for morning report
        PrepareEventsForMorningReport();
    }

    // Called when minutes change in the game
    private void OnMinutesChanged(int minute)
    {
        timeAccumulator += 1; // Add 1 minute

        // Check if it's time to update post statistics
        if (timeAccumulator >= postCheckInterval)
        {
            UpdateAllPostStats();
            timeAccumulator = 0;
        }
    }

    // Called when a day changes
    private void OnDayPassed()
    {
        // Reset daily summary and prepare for new day
        dailyPostSummaries.Clear();

        // Clean up old posts in tracking
        OnNewDay();
    }

    // Update statistics for all active posts
    private void UpdateAllPostStats()
    {
        for (int i = postedList.Count - 1; i >= 0; i--)
        {
            var post = postedList[i];

            // Skip posts that aren't live
            if (post.state != PostInstance.PostState.Live)
                continue;

            // Get or create stats for this post
            PostStatistics stats;
            if (!postStatsDictionary.TryGetValue(post, out stats))
            {
                stats = new PostStatistics(post.dataRef);
                postStatsDictionary[post] = stats;
            }

            // Update post statistics
            float growthMultiplier = CalculateGrowthMultiplier(post);
            stats.UpdateStats(growthMultiplier);

            // Calculate follower gain from this post update
            int followerGain = CalculateFollowerGain(post.dataRef, stats, growthMultiplier);

            // Apply follower gain immediately to player status
            if (followerGain != 0 && playerStatus != null)
            {
                playerStatus.ChangeFollowers(followerGain);

                // Log follower changes for debugging
                Debug.Log($"[FeedManager] Post '{post.dataRef.QuoteFromTheSource}' gained {followerGain} followers.");
            }

            // Apply post effects to player status (for other attributes like influence)
            if (playerStatus != null)
            {
                playerStatus.ApplyPostEffects(post.dataRef, stats);
            }

            // Check for post status changes (censorship, etc.)
            CheckPostStatus(post, stats);

            // Update the PostInstance itself
            post.EvaluateHourly();

            // Record for daily summary
            UpdateDailySummary(post, stats, followerGain);

            // Decide whether to keep evaluating this post or consider it inactive
            if (IsPostInactive(post, stats))
            {
                // Post has become inactive - move to archived state
                post.state = PostInstance.PostState.Hidden;
            }
        }
    }

    // Calculate growth multiplier based on post age, time of day, etc.
    private float CalculateGrowthMultiplier(PostInstance post)
    {
        // Age factor - older posts grow slower
        int hoursSincePosted = (timeManager.currentDay - post.postedDay) * 24 +
                               (timeManager.currentHour - post.postedHour);

        float ageFactor = Mathf.Pow(0.95f, Mathf.Min(hoursSincePosted, 48)); // Decay over time

        // Time of day factor - more activity during certain hours
        int currentHour = timeManager.currentHour;
        float timeOfDayFactor = 1.0f;

        // Peak hours: 7-9am, 12-2pm, and 7-11pm
        if ((currentHour >= 7 && currentHour <= 9) ||
            (currentHour >= 12 && currentHour <= 14) ||
            (currentHour >= 19 && currentHour <= 23))
        {
            timeOfDayFactor = 1.5f;
        }
        // Low activity hours: 2-6am
        else if (currentHour >= 2 && currentHour <= 6)
        {
            timeOfDayFactor = 0.5f;
        }

        // Player's influence factor
        float influenceFactor = 1.0f + (playerStatus.influence / 100.0f);

        // Consider post platform and content
        float contentFactor = GetContentFactor(post.dataRef);

        // Final multiplier
        return ageFactor * timeOfDayFactor * influenceFactor * contentFactor;
    }

    // Get a factor based on content type
    private float GetContentFactor(PostData data)
    {
        float factor = 1.0f;

        // Adjust based on content direction
        switch (data.contentDirection)
        {
            case TagCaptionDictionary.ContentDirection.ProtestOrganization:
                factor = 1.2f; // Protest organization gets more engagement
                break;
            case TagCaptionDictionary.ContentDirection.Martyrdom:
                factor = 1.5f; // Martyrdom spreads fast
                break;
            case TagCaptionDictionary.ContentDirection.Disinformation:
                factor = 0.8f; // Disinformation may have less real engagement
                break;
                // Add more as needed
        }

        // Higher risk posts might spread faster in some contexts
        if (data.riskLevel > 60)
        {
            factor *= 1.1f;
        }

        return factor;
    }

    // Calculate follower gain from a post update
    private int CalculateFollowerGain(PostData post, PostStatistics stats, float growthMultiplier)
    {
        // Base gain is proportional to new engagement during this update period
        // We estimate this based on the current stats and growth
        int newViews = Mathf.FloorToInt(stats.views * 0.1f * growthMultiplier);
        int newLikes = Mathf.FloorToInt(newViews * 0.08f);
        int newShares = Mathf.FloorToInt(newLikes * 0.15f);

        // Followers gained are primarily from shares, with some from likes
        float baseGain = (newShares * 0.5f) + (newLikes * 0.02f);

        // Adjust for content type
        float contentMultiplier = 1.0f;
        switch (post.contentDirection)
        {
            case TagCaptionDictionary.ContentDirection.EyewitnessReport:
                contentMultiplier = 1.5f; // Eyewitness reports are powerful
                break;
            case TagCaptionDictionary.ContentDirection.ProtestOrganization:
                contentMultiplier = 1.3f; // Organizing content is engaging
                break;
            case TagCaptionDictionary.ContentDirection.Martyrdom:
                contentMultiplier = 1.8f; // Martyrdom content spreads rapidly
                break;
            case TagCaptionDictionary.ContentDirection.InternationalSolidarity:
                contentMultiplier = 1.4f; // International content has wide reach
                break;
                // Add more cases as needed
        }

        // Platform multiplier
        float platformMultiplier = 1.0f;
        switch (post.SourcePlatform)
        {
            case PostData.Platforms.instagram:
            case PostData.Platforms.tiktok:
                platformMultiplier = 1.3f; // Visual platforms have higher follower conversion
                break;
            case PostData.Platforms.twitter:
                platformMultiplier = 1.2f; // Twitter has good network effects
                break;
            case PostData.Platforms.youtube:
                platformMultiplier = 1.1f; // YouTube videos can attract subscribers
                break;
                // Add other platforms as needed
        }

        // Penalties for restricted or shadow banned content
        if (stats.isRestricted)
            baseGain *= 0.6f;
        if (stats.isShadowBanned)
            baseGain *= 0.2f;

        // Player's current following affects growth rate (network effect)
        // More followers = faster growth, up to a point
        float networkEffect = Mathf.Min(1.5f, 1.0f + (playerStatus.followers / 10000f));

        // Risk factor - very high risk can actually attract more followers
        // but extremely high risk can lead to censorship
        float riskFactor = 1.0f;
        if (post.riskLevel > 70f && post.riskLevel < 90f)
            riskFactor = 1.2f; // Controversial but still accessible content
        else if (post.riskLevel >= 90f)
            riskFactor = 0.5f; // Too risky, likely to be censored

        // Calculate final gain with some randomness
        int followerGain = Mathf.FloorToInt(
            baseGain *
            contentMultiplier *
            platformMultiplier *
            networkEffect *
            riskFactor *
            UnityEngine.Random.Range(0.8f, 1.2f)
        );

        // Add a small chance for a post to "go viral"
        if (UnityEngine.Random.value < 0.01f * growthMultiplier)
        {
            followerGain *= Mathf.FloorToInt(UnityEngine.Random.Range(3f, 10f));
            Debug.Log($"[FeedManager] Post '{post.QuoteFromTheSource}' has gone viral!");
        }

        return followerGain;
    }

    // Check if post should be considered inactive
    private bool IsPostInactive(PostInstance post, PostStatistics stats)
    {
        // Consider inactive if post is older than 3 days and has low recent engagement
        int hoursSincePosted = (timeManager.currentDay - post.postedDay) * 24 +
                               (timeManager.currentHour - post.postedHour);

        // If post is banned, it's inactive
        if (post.state == PostInstance.PostState.Banned)
            return true;

        // If post is very old (3+ days) and has low recent activity, consider inactive
        if (hoursSincePosted > 72 && stats.viralityScore < 5f)
            return true;

        return false;
    }

    // Check if post status should change (banned, restricted, etc.)
    private void CheckPostStatus(PostInstance post, PostStatistics stats)
    {
        // Skip if already banned
        if (post.state == PostInstance.PostState.Banned)
            return;

        // Check for banning based on risk and visibility
        if (post.dataRef.riskLevel > 85f)
        {
            float banChance = (post.dataRef.riskLevel - 85f) / 15f * 0.1f; // 0-10% chance per check
            banChance *= stats.shares / 100f; // More shares = more visibility = more risk

            if (UnityEngine.Random.value < banChance)
            {
                post.state = PostInstance.PostState.Banned;

                // Add a censorship event
                GameEvent censorshipEvent = new GameEvent(
                    "Post Censored",
                    "Your post about " + post.dataRef.BriefDescriptionText + " has been removed.",
                    GameEvent.EventType.Censorship,
                    -5, // Small follower impact
                    0f, // No influence impact
                    -5f // Small risk decrease (as evidence is removed)
                );

                playerStatus.AddPendingEvent(censorshipEvent);

                // 添加彈窗通知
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

        // Check for shadow banning 
        if (!stats.isShadowBanned && post.dataRef.riskLevel > 70f)
        {
            float shadowBanChance = (post.dataRef.riskLevel - 70f) / 30f * 0.15f; // 0-15% chance

            if (UnityEngine.Random.value < shadowBanChance)
            {
                stats.isShadowBanned = true;

                // Apply shadow ban effects
                stats.views = Mathf.FloorToInt(stats.views * 0.2f);
                stats.likes = Mathf.FloorToInt(stats.likes * 0.2f);
                stats.shares = Mathf.FloorToInt(stats.shares * 0.1f);
                stats.reachPercentage *= 0.2f;

                // 添加彈窗通知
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

        // 檢查帖子狀態變更為Hidden的情況
        if (post.state == PostInstance.PostState.Hidden && !stats.hasNotifiedHidden)
        {
            stats.hasNotifiedHidden = true; // 添加一個新標記防止重複通知

            // 添加彈窗通知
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

    // Update daily summary with post data
    private void UpdateDailySummary(PostInstance post, PostStatistics stats, int followerGain)
    {
        // Find existing summary or create new one
        PostSummary summary = dailyPostSummaries.Find(s => s.postContent == post.dataRef.QuoteFromTheSource);

        if (summary == null)
        {
            summary = new PostSummary
            {
                postContent = post.dataRef.QuoteFromTheSource,
                likes = stats.likes,
                shares = stats.shares,
                commentCount = stats.comments,
                followersGained = followerGain, // Initialize with this update's follower gain
                riskAdded = post.dataRef.riskLevel,
                platform = post.dataRef.SourcePlatform,
                contentDirection = post.dataRef.contentDirection
            };

            dailyPostSummaries.Add(summary);
        }
        else
        {
            // Update with latest stats
            summary.likes = stats.likes;
            summary.shares = stats.shares;
            summary.commentCount = stats.comments;
            summary.followersGained += followerGain; // Add this update's follower gain
            summary.platform = post.dataRef.SourcePlatform;
            summary.contentDirection = post.dataRef.contentDirection;
        }
    }

    // Post a new post immediately
    public void PostNow(PostData data)
    {
        // Create a PostInstance
        PostInstance pi = new PostInstance(data, timeManager.currentDay, timeManager.currentHour);
        postedList.Add(pi);

        // Create initial statistics
        PostStatistics stats = new PostStatistics(data);
        postStatsDictionary[pi] = stats;

        // Initial follower impact when posting
        int initialFollowerGain = CalculateInitialFollowerImpact(data, stats);

        // Apply immediate effects to player status including follower change
        if (playerStatus != null)
        {
            playerStatus.ChangeFollowers(initialFollowerGain);
            playerStatus.ApplyPostEffects(data, stats);
        }

        // Log the post
        Debug.Log($"[FeedManager] PostNow => {data.QuoteFromTheSource} at day {timeManager.currentDay} hour {timeManager.currentHour} with initial follower impact: {initialFollowerGain}");

        // Add to daily summary
        UpdateDailySummary(pi, stats, initialFollowerGain);

        // Track post for event generation
        postEventTracking[pi] = false; // Not yet processed for event generation

        // Change back the tag status
        data.IsTag1Changed = false;
        data.IsTag2Changed = false;
        data.IsTag3Changed = false;


        // Display the post in the scrolling feed
        if (scrollingFeed != null)
        {
            scrollingFeed.AddUserPostedContent(data, pi);
            AddToUserPostedTemplates(data);
        }
    }

    // Calculate initial follower impact when a post is first created
    private int CalculateInitialFollowerImpact(PostData data, PostStatistics stats)
    {
        // Initial follower impact is less than ongoing updates
        // as it takes time for posts to spread
        float baseImpact = data.initialEngagement * 0.1f;

        // Platform adjustment
        float platformFactor = 1.0f;
        switch (data.SourcePlatform)
        {
            case PostData.Platforms.instagram:
            case PostData.Platforms.tiktok:
                platformFactor = 1.2f;
                break;
            case PostData.Platforms.telegram:
                platformFactor = 0.8f; // More limited initial reach
                break;
            default:
                platformFactor = 1.0f;
                break;
        }

        // Content impact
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

        // Risk factor (moderate risk can drive engagement)
        float riskFactor = (data.riskLevel > 40f && data.riskLevel < 80f) ?
            1.2f : (data.riskLevel >= 80f ? 0.8f : 1.0f);

        // Calculate impact with randomness
        int impact = Mathf.FloorToInt(
            baseImpact *
            platformFactor *
            contentFactor *
            riskFactor *
            UnityEngine.Random.Range(0.9f, 1.1f)
        );

        return impact;
    }

    // Schedule a post for later
    public void SchedulePost(PostData data, DateTime targetTime)
    {
        // Schedule through TimeManager
        timeManager.ScheduleTask(targetTime, () => { PostNow(data); });
        Debug.Log($"[FeedManager] scheduled post => {data.QuoteFromTheSource} at {targetTime}");
    }

    // Get statistics for a specific post
    public PostStatistics GetPostStats(PostInstance post)
    {
        if (postStatsDictionary.TryGetValue(post, out PostStatistics stats))
        {
            return stats;
        }

        // Create new stats if none exist
        stats = new PostStatistics(post.dataRef);
        postStatsDictionary[post] = stats;
        return stats;
    }

    // Generate consequences for posts from the previous day
    private void GeneratePostConsequences()
    {
        if (!enablePostConsequences || morningReportUI == null)
            return;

        // Skip posts we've already processed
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
            // Skip posts with low risk
            if (post.dataRef.riskLevel < minRiskForConsequence)
                continue;

            // Random chance to generate a consequence
            if (UnityEngine.Random.value > consequenceChance)
                continue;

            // Generate a consequence based on post content
            GameEvent consequence = GenerateConsequenceForPost(post);
            if (consequence != null)
            {
                consequences.Add(consequence);
                postEventTracking[post] = true; // Mark as processed
            }
        }

        // Add all consequences to morning report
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
            // Create a copy of the PostData
            PostData templateCopy = ScriptableObject.Instantiate(dataToAdd);

            // Set availableFromDay to current day
            if (timeManager != null)
            {
                templateCopy.availableFromDay = timeManager.currentDay;
            }

            // Add to the user posted templates
            scrollingFeed.userPostedTemplates.Add(templateCopy);

            // Update the currently available templates
            scrollingFeed.UpdateAvailablePostTemplates();

            Debug.Log($"[FeedManager] Added user post to templates: {templateCopy.QuoteFromTheSource}");
        }
    }

    // Generate a consequence based on a specific post
    private GameEvent GenerateConsequenceForPost(PostInstance post)
    {
        // Get post data
        PostData data = post.dataRef;
        string content = data.QuoteFromTheSource;
        TagCaptionDictionary.ContentDirection contentDirection = data.contentDirection;
        PostData.Platforms platform = data.SourcePlatform;
        float risk = data.riskLevel;

        // Generate context-specific consequence based on content direction
        switch (contentDirection)
        {
            case TagCaptionDictionary.ContentDirection.ProtestOrganization:
                if (risk > 80f)
                {
                    GameEvent protestEvent = new GameEvent(
                        "Protest Crackdown",
                        "Authorities were monitoring your protest organization post. They've deployed forces to the planned location.",
                        GameEvent.EventType.Raid,
                        -UnityEngine.Random.Range(20, 80), // Follower loss
                        UnityEngine.Random.Range(5f, 15f), // Influence gain
                        UnityEngine.Random.Range(10f, 20f) // Risk increase
                    );

                    // Set additional properties instead of using a constructor
                    protestEvent.governmentPowerImpact = UnityEngine.Random.Range(10f, 20f); // Government power gain
                    protestEvent.peoplePowerImpact = -UnityEngine.Random.Range(5f, 15f); // People power loss
                    protestEvent.relatedPost = data; // Pass the related post data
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
                        -UnityEngine.Random.Range(10, 30), // Follower loss
                        -UnityEngine.Random.Range(5f, 10f), // Influence loss
                        UnityEngine.Random.Range(5f, 10f) // Risk increase
                    );

                    witnessEvent.governmentPowerImpact = UnityEngine.Random.Range(5f, 15f);
                    witnessEvent.peoplePowerImpact = -UnityEngine.Random.Range(5f, 10f);
                    witnessEvent.relatedPost = data;
                    witnessEvent.postSummary = data.QuoteFromTheSource;

                    return witnessEvent;
                }
                break;

            case TagCaptionDictionary.ContentDirection.Disinformation:
                // Different consequences based on platform
                if (platform == PostData.Platforms.telegram)
                {
                    GameEvent telegramEvent = new GameEvent(
                        "Telegram Group Infiltrated",
                        "Your disinformation post led to a Telegram group being infiltrated by government agents.",
                        GameEvent.EventType.Surveillance,
                        -UnityEngine.Random.Range(30, 80), // Follower loss
                        -UnityEngine.Random.Range(5f, 15f), // Influence loss
                        UnityEngine.Random.Range(1f, 15f) // Risk increase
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
                        -UnityEngine.Random.Range(20, 50), // Follower loss
                        -UnityEngine.Random.Range(5f, 10f), // Influence loss
                        UnityEngine.Random.Range(1f, 4f) // Risk increase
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
                    UnityEngine.Random.Range(40, 100), // Follower gain
                    UnityEngine.Random.Range(10f, 25f), // Influence gain
                    UnityEngine.Random.Range(10f, 20f) // Risk increase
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
                    UnityEngine.Random.Range(50, 120), // Follower gain
                    UnityEngine.Random.Range(15f, 30f), // Influence gain
                    UnityEngine.Random.Range(5f, 15f) // Risk increase
                );

                solidarityEvent.governmentPowerImpact = -UnityEngine.Random.Range(10f, 20f);
                solidarityEvent.peoplePowerImpact = UnityEngine.Random.Range(20f, 30f);
                solidarityEvent.relatedPost = data;
                solidarityEvent.postSummary = data.QuoteFromTheSource;

                return solidarityEvent;
        }

        // Generate consequences based on platform for high-risk posts
        if (risk > 90f)
        {
            if (platform == PostData.Platforms.youtube)
            {
                GameEvent youtubeEvent = new GameEvent(
                    "Video Evidence Used Against Activists",
                    "Your high-risk Aparat content has been used to identify and arrest several activists.",
                    GameEvent.EventType.Raid,
                    -UnityEngine.Random.Range(50, 150), // Significant follower loss
                    -UnityEngine.Random.Range(10f, 20f), // Influence loss
                    UnityEngine.Random.Range(0f, 30f) // Risk increase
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
                    -UnityEngine.Random.Range(30, 100), // Follower loss
                    -UnityEngine.Random.Range(5f, 15f), // Influence loss
                    UnityEngine.Random.Range(5f, 10f) // Risk increase
                );

                telegramEvent.governmentPowerImpact = UnityEngine.Random.Range(10f, 20f);
                telegramEvent.peoplePowerImpact = -UnityEngine.Random.Range(15f, 25f);
                telegramEvent.relatedPost = data;
                telegramEvent.postSummary = data.QuoteFromTheSource;

                return telegramEvent;
            }
        }

        // Look for specific keywords in content
        if (content.Contains("VPN") || content.Contains("proxy"))
        {
            GameEvent vpnEvent = new GameEvent(
                "Users Compromised",
                "The VPN or proxy information you shared was monitored. Several users who followed your advice have been identified.",
                GameEvent.EventType.Surveillance,
                -UnityEngine.Random.Range(20, 60), // Follower loss
                -UnityEngine.Random.Range(10f, 20f), // Influence loss
                UnityEngine.Random.Range(15f, 25f) // Risk increase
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
                UnityEngine.Random.Range(40, 100), // Follower gain
                UnityEngine.Random.Range(15f, 25f), // Influence gain
                UnityEngine.Random.Range(10f, 15f) // Risk increase
            );

            policeEvent.governmentPowerImpact = -UnityEngine.Random.Range(10f, 20f);
            policeEvent.peoplePowerImpact = UnityEngine.Random.Range(15f, 30f);
            policeEvent.relatedPost = data;
            policeEvent.postSummary = data.QuoteFromTheSource;

            return policeEvent;
        }


        // VPN related posts that could be compromised (Day 2 - Post 1 consequence)
        if (content.ToLower().Contains("vpn") && platform == PostData.Platforms.telegram)
        {
            GameEvent vpnCompromisedEvent = new GameEvent(
                "VPN Security Breach",
                "The VPN you shared was compromised and led to the government spying on conversations and hundreds of new missing protesters.",
                GameEvent.EventType.Surveillance,
                -UnityEngine.Random.Range(50, 120), // Major follower loss
                -UnityEngine.Random.Range(10f, 20f), // Influence loss
                UnityEngine.Random.Range(20f, 35f) // Significant risk increase
            );

            vpnCompromisedEvent.governmentPowerImpact = UnityEngine.Random.Range(15f, 30f);
            vpnCompromisedEvent.peoplePowerImpact = -UnityEngine.Random.Range(20f, 40f);
            vpnCompromisedEvent.relatedPost = data;
            vpnCompromisedEvent.postSummary = data.QuoteFromTheSource;

            return vpnCompromisedEvent;
        }

        // Posts about morality police (Day 2 - Post 2 consequence)
        if (content.ToLower().Contains("morality police") || content.ToLower().Contains("moralitypolice"))
        {
            GameEvent protestStrengthEvent = new GameEvent(
                "Protest Movement Grows",
                "The protests are now stronger than ever and your posts have contributed to new demonstrations popping up all over the country!",
                GameEvent.EventType.Protest,
                UnityEngine.Random.Range(70, 150), // Major follower gain
                UnityEngine.Random.Range(15f, 30f), // Significant influence gain
                UnityEngine.Random.Range(10f, 25f) // Risk increase
            );

            protestStrengthEvent.governmentPowerImpact = -UnityEngine.Random.Range(15f, 30f);
            protestStrengthEvent.peoplePowerImpact = UnityEngine.Random.Range(20f, 40f);
            protestStrengthEvent.relatedPost = data;
            protestStrengthEvent.postSummary = data.QuoteFromTheSource;

            return protestStrengthEvent;
        }

        // Posts about Niloufar (Day 3 - Post 1 consequence)
        if (content.ToLower().Contains("niloufar"))
        {
            if (content.ToLower().Contains("dancing") || content.ToLower().Contains("dance"))
            {
                // Positive consequence (Day 2 - Post 3)
                GameEvent trendingEvent = new GameEvent(
                    "Dancing Trend Takes Off",
                    "Niloufar thanks you for sharing her dancing and is ecstatic to have started a trend.",
                    GameEvent.EventType.CommunityResponse,
                    UnityEngine.Random.Range(40, 80), // Follower gain
                    UnityEngine.Random.Range(10f, 20f), // Influence gain
                    UnityEngine.Random.Range(5f, 10f) // Small risk increase
                );

                trendingEvent.governmentPowerImpact = -UnityEngine.Random.Range(5f, 10f);
                trendingEvent.peoplePowerImpact = UnityEngine.Random.Range(10f, 20f);
                trendingEvent.relatedPost = data;
                trendingEvent.postSummary = data.QuoteFromTheSource;

                return trendingEvent;
            }
            else if (content.ToLower().Contains("memory") || content.ToLower().Contains("gone"))
            {
                // Mixed consequence (Day 3 - Post 1)
                GameEvent martyrEvent = new GameEvent(
                    "Martyrdom Backlash",
                    "You receive many messages blaming you for Niloufar's death. Although, her mother seems to be grateful that you have still decided to share her story both in life and death.",
                    GameEvent.EventType.Martyrdom,
                    UnityEngine.Random.Range(-30, 60), // Mixed follower impact
                    UnityEngine.Random.Range(15f, 25f), // Influence gain
                    UnityEngine.Random.Range(10f, 20f) // Risk increase
                );

                martyrEvent.governmentPowerImpact = UnityEngine.Random.Range(5f, 10f);
                martyrEvent.peoplePowerImpact = UnityEngine.Random.Range(15f, 25f);
                martyrEvent.relatedPost = data;
                martyrEvent.postSummary = data.QuoteFromTheSource;

                return martyrEvent;
            }
        }

        // Posts about economy or "real problems" (Day 3 - Post 2 consequence)
        if (content.ToLower().Contains("economy") || content.ToLower().Contains("economic") ||
            (content.ToLower().Contains("real") && content.ToLower().Contains("problems")))
        {
            GameEvent economicRepression = new GameEvent(
                "Regime Exploits Economic Narrative",
                "The regime uses your post to justify further repression, framing it as a necessary evil to restore economic stability. Your message has been co-opted to support the government's agenda.",
                GameEvent.EventType.Censorship,
                -UnityEngine.Random.Range(60, 120), // Major follower loss
                -UnityEngine.Random.Range(20f, 35f), // Major influence loss
                UnityEngine.Random.Range(10f, 20f) // Risk increase
            );

            economicRepression.governmentPowerImpact = UnityEngine.Random.Range(20f, 40f);
            economicRepression.peoplePowerImpact = -UnityEngine.Random.Range(15f, 30f);
            economicRepression.relatedPost = data;
            economicRepression.postSummary = data.QuoteFromTheSource;

            return economicRepression;
        }

        // Posts about unity and standing together (Day 3 - Post 3 consequence)
        if (content.ToLower().Contains("unity") || content.ToLower().Contains("unite") ||
            content.ToLower().Contains("together"))
        {
            GameEvent protestFatigue = new GameEvent(
                "Protest Momentum Slowing",
                "Some protests are stronger than ever, although people seem to be getting tired of getting nowhere and seeing no change.",
                GameEvent.EventType.CommunityResponse,
                UnityEngine.Random.Range(10, 40), // Moderate follower gain
                UnityEngine.Random.Range(5f, 15f), // Moderate influence gain
                -UnityEngine.Random.Range(5f, 10f) // Small risk decrease
            );

            protestFatigue.governmentPowerImpact = UnityEngine.Random.Range(5f, 10f);
            protestFatigue.peoplePowerImpact = -UnityEngine.Random.Range(5f, 15f);
            protestFatigue.relatedPost = data;
            protestFatigue.postSummary = data.QuoteFromTheSource;

            return protestFatigue;
        }

        // Posts about international attention (Day 1 - Post 3 consequence)
        if (content.ToLower().Contains("international") || content.ToLower().Contains("global") ||
            content.ToLower().Contains("bbc") || content.ToLower().Contains("media coverage"))
        {
            GameEvent internationalAttention = new GameEvent(
                "Global Media Spotlight",
                "Your post created international media coverage - now some view you as a critical figure pushing the cause globally, while others feel it compromises the anonymity and safety of those involved.",
                GameEvent.EventType.InternationalAttention,
                UnityEngine.Random.Range(40, 100), // Significant follower gain
                UnityEngine.Random.Range(15f, 30f), // Major influence gain
                UnityEngine.Random.Range(15f, 25f) // Risk increase
            );

            internationalAttention.governmentPowerImpact = -UnityEngine.Random.Range(10f, 25f);
            internationalAttention.peoplePowerImpact = UnityEngine.Random.Range(15f, 30f);
            internationalAttention.relatedPost = data;
            internationalAttention.postSummary = data.QuoteFromTheSource;

            return internationalAttention;
        }

        // Misinformation/propaganda posts (Day 1 - Post 2 consequence)
        if (contentDirection == TagCaptionDictionary.ContentDirection.Disinformation &&
            (content.ToLower().Contains("peaceful protests") || content.ToLower().Contains("chaos")))
        {
            GameEvent propagandaBacklash = new GameEvent(
                "Propaganda Attempt Backfires",
                "You spread misinformation and propaganda, people aren't very happy with you and you have lost followers.",
                GameEvent.EventType.CommunityResponse,
                -UnityEngine.Random.Range(40, 80), // Follower loss
                -UnityEngine.Random.Range(10f, 20f), // Influence loss
                UnityEngine.Random.Range(5f, 10f) // Risk increase
            );

            propagandaBacklash.governmentPowerImpact = UnityEngine.Random.Range(5f, 10f);
            propagandaBacklash.peoplePowerImpact = -UnityEngine.Random.Range(10f, 20f);
            propagandaBacklash.relatedPost = data;
            propagandaBacklash.postSummary = data.QuoteFromTheSource;

            return propagandaBacklash;
        }

        // High traction posts that lead to government surveillance (Day 1 - Post 1 consequence)
        if (postStatsDictionary.TryGetValue(post, out PostStatistics stats))
        {
            if (stats.views > 5000 && stats.shares > 200 && risk > 65f)
            {
                GameEvent governmentSurveillance = new GameEvent(
                    "Government Surveillance Alert",
                    "Your post got a lot of traction, looks like the government is on your tail now. Better be careful.",
                    GameEvent.EventType.Surveillance,
                    UnityEngine.Random.Range(20, 60), // Follower gain despite risk
                    UnityEngine.Random.Range(10f, 15f), // Influence gain
                    UnityEngine.Random.Range(20f, 30f) // Major risk increase
                );

                governmentSurveillance.governmentPowerImpact = UnityEngine.Random.Range(10f, 20f);
                governmentSurveillance.peoplePowerImpact = UnityEngine.Random.Range(5f, 15f);
                governmentSurveillance.relatedPost = data;
                governmentSurveillance.postSummary = data.QuoteFromTheSource;

                return governmentSurveillance;
            }
        }


        // General high-risk consequences if nothing specific was triggered
        if (risk > 85f && UnityEngine.Random.value < 0.5f)
        {
            GameEvent trackingEvent = new GameEvent(
                "Authorities Tracking Your Posts",
                "Your high-risk content has attracted attention from authorities who are now actively tracking your online activity.",
                GameEvent.EventType.Surveillance,
                -UnityEngine.Random.Range(10, 30), // Follower loss
                -UnityEngine.Random.Range(2f, 8f), // Influence loss
                UnityEngine.Random.Range(0f, 15f) // Risk increase
            );

            trackingEvent.governmentPowerImpact = UnityEngine.Random.Range(5f, 15f);
            trackingEvent.peoplePowerImpact = -UnityEngine.Random.Range(5f, 10f);
            trackingEvent.relatedPost = data;
            trackingEvent.postSummary = data.QuoteFromTheSource;

            return trackingEvent;
        }

        // No specific consequence
        return null;
    }

    // New method to be called when a day starts
    // This generates events for the next day based on yesterday's posts
    public void PrepareEventsForMorningReport()
    {
        if (morningReportUI != null)
        {
            // First, have the MorningReportUI generate events directly from active posts
            if (morningReportUI.GetType().GetMethod("GenerateEventsFromActivePosts") != null)
            {
                // Call the method only if it exists
                morningReportUI.SendMessage("GenerateEventsFromActivePosts", null, SendMessageOptions.DontRequireReceiver);
            }

            // Then generate consequences from posts via our method
            GeneratePostConsequences();
        }
    }

    // Add this to OnDayPassed or similar day-change event
    public void OnNewDay()
    {
        // Clear post tracking for old posts
        Dictionary<PostInstance, bool> newTracking = new Dictionary<PostInstance, bool>();
        foreach (var pair in postEventTracking)
        {
            // Only keep track of recent, live posts
            if (pair.Key.state == PostInstance.PostState.Live &&
                timeManager.currentDay - pair.Key.postedDay <= 1)
            {
                newTracking[pair.Key] = pair.Value;
            }
        }
        postEventTracking = newTracking;
    }
}