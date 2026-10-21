using UnityEngine;
using System;

[Serializable]
public class GameEvent
{
    public enum EventType
    {
        Surveillance,
        Censorship,
        AccountRestriction,
        Raid,
        Warning,
        Protest,
        InternationalAttention,
        Opportunity,
        TechnicalIssue,
        CommunityResponse,
        ExternalEvent,
        Martyrdom
    }

    public string title;
    public string description;
    public EventType eventType;

    public int followerImpact;
    public float influenceImpact;
    public float riskImpact;

    public float governmentPowerImpact = 0f;
    public float peoplePowerImpact = 0f;

    [NonSerialized] public PostData relatedPost;
    public string postId;  // Serialized post link
    public string postSummary;

    public GameEvent(string eventTitle, string eventDesc, EventType type, int followers, float influence, float risk)
    {
        title = eventTitle;
        description = eventDesc;
        eventType = type;
        followerImpact = followers;
        influenceImpact = influence;
        riskImpact = risk;
    }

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
            postSummary = post.QuoteFromTheSource;
        }
    }

    public static GameEvent CreateFullEvent(string eventTitle, string eventDesc, EventType type,
                                           int followers, float influence, float risk,
                                           float govPower, float peoplePower, PostData post)
    {
        GameEvent evt = new GameEvent(eventTitle, eventDesc, type, followers, influence, risk);

        evt.governmentPowerImpact = govPower;
        evt.peoplePowerImpact = peoplePower;
        evt.relatedPost = post;

        if (post != null)
        {
            evt.postSummary = post.QuoteFromTheSource;
        }

        return evt;
    }

    public string GetImpactDescription()
    {
        string impact = "";

        if (followerImpact != 0)
            impact += "Followers: " + (followerImpact >= 0 ? "+" : "") + followerImpact + "\n";

        if (influenceImpact != 0)
            impact += "Influence: " + (influenceImpact >= 0 ? "+" : "") + influenceImpact.ToString("F1") + "\n";

        if (riskImpact != 0)
            impact += "Risk: " + (riskImpact >= 0 ? "+" : "") + riskImpact.ToString("F1") + "%\n";

        if (governmentPowerImpact != 0)
            impact += "Government Power: " + (governmentPowerImpact >= 0 ? "+" : "") + governmentPowerImpact.ToString("F1") + "%\n";

        if (peoplePowerImpact != 0)
            impact += "People Power: " + (peoplePowerImpact >= 0 ? "+" : "") + peoplePowerImpact.ToString("F1") + "%";

        return impact;
    }
}