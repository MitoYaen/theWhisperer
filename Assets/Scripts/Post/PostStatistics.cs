using UnityEngine;

public class PostStatistics
{
    // Base stats
    public int likes;
    public int shares;
    public int comments;
    public int views;

    // Calculated stats
    public float viralityScore;  // Measures how viral the post is
    public float reachPercentage; // % of potential audience reached

    // Status flags
    public bool isShadowBanned = false;
    public bool isRestricted = false;

    // Notification flags -
    public bool hasNotifiedHidden = false;
    public bool hasNotifiedShadowBanned = false;

    // Reference to the original post
    private PostData originalPost;

    // Constructor
    public PostStatistics(PostData post)
    {
        originalPost = post;
        CalculateInitialStats();
    }

    // Calculate initial statistics based on post properties
    public void CalculateInitialStats()
    {
        // Base calculations using engagement and risk as factors
        float engagementFactor = originalPost.initialEngagement / 100f;
        float riskPenalty = Mathf.Min(1f, originalPost.riskLevel / 80f); // Risk affects reach

        // Platform specific multipliers
        float platformMultiplier = GetPlatformMultiplier(originalPost.SourcePlatform);

        // Calculate base stats
        views = Mathf.FloorToInt(Random.Range(80, 150) * engagementFactor * platformMultiplier * (1f - riskPenalty * 0.5f));
        likes = Mathf.FloorToInt(views * Random.Range(0.05f, 0.15f) * engagementFactor);
        shares = Mathf.FloorToInt(likes * Random.Range(0.1f, 0.3f) * engagementFactor);
        comments = Mathf.FloorToInt(likes * Random.Range(0.05f, 0.2f));

        // Calculate virality score (0-100)
        viralityScore = (shares * 0.6f + likes * 0.3f + comments * 0.1f) / (views * 0.01f);
        viralityScore = Mathf.Clamp(viralityScore, 0f, 100f);

        // Calculate reach percentage
        reachPercentage = Mathf.Min(100f, views * 0.01f * engagementFactor);

        // Check for shadow banning based on risk
        if (originalPost.riskLevel > 70f)
        {
            float shadowBanChance = (originalPost.riskLevel - 70f) / 30f; // 0-100% chance
            isShadowBanned = Random.value < shadowBanChance;

            // Apply shadow ban penalties
            if (isShadowBanned)
            {
                views = Mathf.FloorToInt(views * 0.2f);
                likes = Mathf.FloorToInt(likes * 0.2f);
                shares = Mathf.FloorToInt(shares * 0.1f);
                reachPercentage *= 0.2f;
            }
        }

        // Check for content restriction
        if (originalPost.riskLevel > 50f)
        {
            float restrictionChance = (originalPost.riskLevel - 50f) / 50f;
            isRestricted = Random.value < restrictionChance;

            // Apply restriction penalties
            if (isRestricted)
            {
                views = Mathf.FloorToInt(views * 0.5f);
                shares = Mathf.FloorToInt(shares * 0.4f);
            }
        }
    }

    // Update stats over time
    public void UpdateStats(float timeMultiplier)
    {
        // Growth over time depends on virality
        int newViews = Mathf.FloorToInt(views * (0.1f + viralityScore * 0.002f) * timeMultiplier);
        int newLikes = Mathf.FloorToInt(newViews * Random.Range(0.04f, 0.12f));
        int newShares = Mathf.FloorToInt(newLikes * Random.Range(0.08f, 0.25f));
        int newComments = Mathf.FloorToInt(newLikes * Random.Range(0.04f, 0.15f));

        // Apply updates
        views += newViews;
        likes += newLikes;
        shares += newShares;
        comments += newComments;

        // Recalculate virality score and reach
        viralityScore = (shares * 0.6f + likes * 0.3f + comments * 0.1f) / (views * 0.01f);
        viralityScore = Mathf.Clamp(viralityScore, 0f, 100f);
        reachPercentage = Mathf.Min(100f, views * 0.01f);
    }

    // Get platform-specific engagement multiplier
    private float GetPlatformMultiplier(PostData.Platforms platform)
    {
        switch (platform)
        {
            case PostData.Platforms.tiktok:
                return 1.5f; // TikTok has high virality potential
            case PostData.Platforms.instagram:
                return 1.2f; // Instagram has good engagement
            case PostData.Platforms.twitter:
                return 1.3f; // Twitter has good sharing
            case PostData.Platforms.telegram:
                return 0.9f; // Telegram has more limited reach but strong communities
            case PostData.Platforms.youtube:
                return 1.0f; // YouTube has steady engagement
            case PostData.Platforms.news:
                return 0.8f; // News has wider but slower reach
            default:
                return 1.0f;
        }
    }
}
