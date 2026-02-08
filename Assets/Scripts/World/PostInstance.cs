[System.Serializable]
public class PostInstance
{
    public PostData dataRef; // 連回原本的 postData
    public enum PostState { Draft, Live, Hidden, Banned }
    public PostState state;

    public int postedDay;
    public int postedHour;
    public int lastUpdateDay;
    public int lastUpdateHour;

    public PostInstance(PostData data, int day, int hour)
    {
        dataRef = data;
        state = PostState.Live;
        postedDay = day;
        postedHour = hour;
        lastUpdateDay = day;
        lastUpdateHour = hour;
    }

    public void EvaluateDaily()
    {
        if (state != PostState.Live) return;

        // 模擬: 每日再加固定 10% engagement
        dataRef.initialEngagement = (int)(dataRef.initialEngagement * 1.1f);

        // risk check
        if (dataRef.riskLevel > 100)
        {
            dataRef.riskLevel = 100;
            state = PostState.Banned;
            GameUtils.Log("This post is banned because risk is too high!");
        }
    }

    public void EvaluateHourly()
    {
        if (state != PostState.Live) return;
        // e.g. each hour +2 engagement
        dataRef.initialEngagement += 2;
        if (dataRef.riskLevel >= 80 && UnityEngine.Random.value < 0.1f)
        {
            // 10% chance to get banned
            state = PostState.Banned;
            GameUtils.Log("Post got banned from EvaluateHourly chance.");
        }
    }
}
