using UnityEngine;
using System;

[Serializable]
public class GameEvent
{
    public enum EventType
    {
        Surveillance,          // Government surveillance increased
        Censorship,            // Content was censored
        AccountRestriction,    // Account limited or restricted
        Raid,                  // Physical raid
        Warning,               // Platform warning
        Protest,               // Protest event
        InternationalAttention, // International media coverage
        Opportunity,           // Positive opportunity
        TechnicalIssue,        // Internet/technical issue
        CommunityResponse,     // Community engagement
        ExternalEvent,  // External world event
        Martyrdom              // New: Events related to martyrs
    }

    public string title;
    public string description;
    public EventType eventType;

    // Impact values
    public int followerImpact;      // Change in followers (positive or negative)
    public float influenceImpact;   // Change in influence
    public float riskImpact;        // Change in risk level

    // Narrative power balance (new)
    public float governmentPowerImpact = 0f;  // Change in government power (positive or negative)
    public float peoplePowerImpact = 0f;      // Change in people power (positive or negative)

    // Associated PostData (new)
    [NonSerialized] public PostData relatedPost;
    public string postId;  // Store reference to post ID for serialization
    public string postSummary;  // Brief summary of related post content

    // Original constructor (keep this one unchanged)
    public GameEvent(string eventTitle, string eventDesc, EventType type, int followers, float influence, float risk)
    {
        title = eventTitle;
        description = eventDesc;
        eventType = type;
        followerImpact = followers;
        influenceImpact = influence;
        riskImpact = risk;
    }

    // Additional constructor for narrative power (overload)
    public GameEvent(string eventTitle, string eventDesc, EventType type, int followers, float influence,
                     float risk, float govPower, float peoplePower)
    {
        title = eventTitle;
        description = eventDesc;
        eventType = type;
        followerImpact = followers;
        influenceImpact = influence;
        riskImpact = risk;
        governmentPowerImpact = govPower;
        peoplePowerImpact = peoplePower;
    }

    // Additional constructor for related post (overload)
    public GameEvent(string eventTitle, string eventDesc, EventType type, int followers, float influence,
                     float risk, PostData post)
    {
        title = eventTitle;
        description = eventDesc;
        eventType = type;
        followerImpact = followers;
        influenceImpact = influence;
        riskImpact = risk;
        relatedPost = post;

        if (post != null)
        {
            // Store a summary of the post content
            postSummary = post.QuoteFromTheSource;
            // You might need to implement a unique ID system for posts
            // postId = post.uniqueId;
        }
    }

    // Helper method for creating event with narrative power and related post
    public static GameEvent CreateFullEvent(string eventTitle, string eventDesc, EventType type,
                                           int followers, float influence, float risk,
                                           float govPower, float peoplePower, PostData post)
    {
        // Create event with base parameters
        GameEvent evt = new GameEvent(eventTitle, eventDesc, type, followers, influence, risk);

        // Set additional parameters
        evt.governmentPowerImpact = govPower;
        evt.peoplePowerImpact = peoplePower;
        evt.relatedPost = post;

        if (post != null)
        {
            evt.postSummary = post.QuoteFromTheSource;
            // You might need to implement a unique ID system for posts
            // evt.postId = post.uniqueId;
        }

        return evt;
    }

    // Get a brief description of this event's impact
    public string GetImpactDescription()
    {
        string impact = "";

        if (followerImpact != 0)
            impact += "Followers: " + (followerImpact >= 0 ? "+" : "") + followerImpact + "\n";

        if (influenceImpact != 0)
            impact += "Influence: " + (influenceImpact >= 0 ? "+" : "") + influenceImpact.ToString("F1") + "\n";

        if (riskImpact != 0)
            impact += "Risk: " + (riskImpact >= 0 ? "+" : "") + riskImpact.ToString("F1") + "%\n";

        // Add narrative power balance
        if (governmentPowerImpact != 0)
            impact += "Government Power: " + (governmentPowerImpact >= 0 ? "+" : "") + governmentPowerImpact.ToString("F1") + "%\n";

        if (peoplePowerImpact != 0)
            impact += "People Power: " + (peoplePowerImpact >= 0 ? "+" : "") + peoplePowerImpact.ToString("F1") + "%";

        return impact;
    }
}