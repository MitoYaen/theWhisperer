using UnityEngine;
using System;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "NewPost", menuName = "Game/PostData")]
public class PostData : ScriptableObject
{
    // Enums
    public enum Platforms { tiktok, news, youtube, telegram, instagram, twitter, none };
    public enum Genre { image, UserPosts, video, article, news };

    public enum Leaning { Neutral, Government, People};

    // Post's Visible Content
    public Platforms SourcePlatform;
    public String PosterName = "ExamplePoster";
    public Sprite postImage;
    public Genre SourceGenre = Genre.image;
    public SerializableDateTime postTime;
    public SerializableDateTime EventHappenedTime;
    [TextArea(1, 4)]
    public string BriefDescriptionText; // Indicate genre of source
    [TextArea(1, 4)]
    public string QuoteFromTheSource; // Caption
    public string Tag1;
    public string Tag2;
    public string Tag3;
    [HideInInspector] public bool IsTag1Changed = false;
    [HideInInspector] public bool IsTag2Changed = false;
    [HideInInspector] public bool IsTag3Changed = false;


    // Post's Hidden Attributes
    public int availableFromDay = 1; // The day when this post becomes available in the feed
    public bool isRealSource;
    public Leaning PostLeaning = Leaning.Neutral;
    public Platforms suitablePlatforms;
    public int initialEngagement; // 初始热度
    public float riskLevel; // 监控风险值

    // **Content Direction**
    public TagCaptionDictionary.ContentDirection contentDirection;

    // **Reference to Dictionary**
    public TagCaptionDictionary tagCaptionDictionary;

    // **Serializable structure for DateTime**
    [Serializable]
    public struct SerializableDateTime
    {
        public int year, month, day, hour, minute, second;

        public SerializableDateTime(int y, int m, int d, int h, int min, int s)
        {
            year = y; month = m; day = d;
            hour = h; minute = min; second = s;
        }

        public DateTime ToDateTime()
        {
            return new DateTime(year, month, day, hour, minute, second);
        }

        public void FromDateTime(DateTime dateTime)
        {
            year = dateTime.Year;
            month = dateTime.Month;
            day = dateTime.Day;
            hour = dateTime.Hour;
            minute = dateTime.Minute;
            second = dateTime.Second;
        }

        public override string ToString()
        {
            return $"{year}-{month:D2}-{day:D2} {hour:D2}:{minute:D2}:{second:D2}";
        }
    }
}
