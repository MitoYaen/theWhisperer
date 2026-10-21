using UnityEngine;
using System;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "NewPost", menuName = "Game/PostData")]
public class PostData : ScriptableObject
{
    public enum Platforms { tiktok, news, youtube, telegram, instagram, twitter, none };
    public enum Genre { image, UserPosts, video, article, news };

    public enum Leaning { Neutral, Government, People};

    public Platforms SourcePlatform;
    public String PosterName = "ExamplePoster";
    public Sprite postImage;
    public Genre SourceGenre = Genre.image;
    public SerializableDateTime postTime;
    public SerializableDateTime EventHappenedTime;
    [TextArea(1, 4)]
    public string BriefDescriptionText;
    [TextArea(1, 4)]
    public string QuoteFromTheSource;
    public string Tag1;
    public string Tag2;
    public string Tag3;
    [HideInInspector] public bool IsTag1Changed = false;
    [HideInInspector] public bool IsTag2Changed = false;
    [HideInInspector] public bool IsTag3Changed = false;


    public int availableFromDay = 1; // Inclusive first feed day
    public bool isRealSource;
    public Leaning PostLeaning = Leaning.Neutral;
    public Platforms suitablePlatforms;
    public int initialEngagement;
    public float riskLevel;

    public TagCaptionDictionary.ContentDirection contentDirection;

    public TagCaptionDictionary tagCaptionDictionary;

    // Unity-serializable DateTime fields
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
