using UnityEngine;

public class PostStatistics
{
    public int likes;
    public int shares;
    public int comments;
    public int views;

    public float viralityScore;  // 0-100 after clamping
    public float reachPercentage;

    public bool isShadowBanned = false;
    public bool isRestricted = false;

    public bool hasNotifiedHidden = false;
    public bool hasNotifiedShadowBanned = false;

    private PostData originalPost;

    public PostStatistics(PostData post)
    {
        originalPost = post;
        CalculateInitialStats();
    }

    public void CalculateInitialStats()
    {
        float engagementFactor = originalPost.initialEngagement / 100f;
        float riskPenalty = Mathf.Min(1f, originalPost.riskLevel / 80f); // Risk 80 caps the initial reach cut at 50%

        float platformMultiplier = GetPlatformMultiplier(originalPost.SourcePlatform);

        views = Mathf.FloorToInt(Random.Range(80, 150) * engagementFactor * platformMultiplier * (1f - riskPenalty * 0.5f));
        likes = Mathf.FloorToInt(views * Random.Range(0.05f, 0.15f) * engagementFactor);
        shares = Mathf.FloorToInt(likes * Random.Range(0.1f, 0.3f) * engagementFactor);
        comments = Mathf.FloorToInt(likes * Random.Range(0.05f, 0.2f));

        viralityScore = (shares * 0.6f + likes * 0.3f + comments * 0.1f) / (views * 0.01f);
        viralityScore = Mathf.Clamp(viralityScore, 0f, 100f);

        reachPercentage = Mathf.Min(100f, views * 0.01f * engagementFactor);

        if (originalPost.riskLevel > 70f)
        {
            float shadowBanChance = (originalPost.riskLevel - 70f) / 30f; // Risk 70-100 maps to a 0-1 chance
            isShadowBanned = Random.value < shadowBanChance;

            if (isShadowBanned)
            {
                views = Mathf.FloorToInt(views * 0.2f);
                likes = Mathf.FloorToInt(likes * 0.2f);
                shares = Mathf.FloorToInt(shares * 0.1f);
                reachPercentage *= 0.2f;
            }
        }

        if (originalPost.riskLevel > 50f)
        {
            float restrictionChance = (originalPost.riskLevel - 50f) / 50f;
            isRestricted = Random.value < restrictionChance;

            if (isRestricted)
            {
                views = Mathf.FloorToInt(views * 0.5f);
                shares = Mathf.FloorToInt(shares * 0.4f);
            }
        }
    }

    public void UpdateStats(float timeMultiplier)
    {
        int newViews = Mathf.FloorToInt(views * (0.1f + viralityScore * 0.002f) * timeMultiplier);
        int newLikes = Mathf.FloorToInt(newViews * Random.Range(0.04f, 0.12f));
        int newShares = Mathf.FloorToInt(newLikes * Random.Range(0.08f, 0.25f));
        int newComments = Mathf.FloorToInt(newLikes * Random.Range(0.04f, 0.15f));

        views += newViews;
        likes += newLikes;
        shares += newShares;
        comments += newComments;

        viralityScore = (shares * 0.6f + likes * 0.3f + comments * 0.1f) / (views * 0.01f);
        viralityScore = Mathf.Clamp(viralityScore, 0f, 100f);
        reachPercentage = Mathf.Min(100f, views * 0.01f);
    }

    private float GetPlatformMultiplier(PostData.Platforms platform)
    {
        switch (platform)
        {
            case PostData.Platforms.tiktok:
                return 1.5f;
            case PostData.Platforms.instagram:
                return 1.2f;
            case PostData.Platforms.twitter:
                return 1.3f;
            case PostData.Platforms.telegram:
                return 0.9f;
            case PostData.Platforms.youtube:
                return 1.0f;
            case PostData.Platforms.news:
                return 0.8f;
            default:
                return 1.0f;
        }
    }
}
