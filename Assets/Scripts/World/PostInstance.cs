[System.Serializable]
public class PostInstance
{
    public PostData dataRef; // Shared source data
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

        // 10% daily growth
        dataRef.initialEngagement = (int)(dataRef.initialEngagement * 1.1f);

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
        dataRef.initialEngagement += 2;
        if (dataRef.riskLevel >= 80 && UnityEngine.Random.value < 0.1f)
        {
            state = PostState.Banned;
            GameUtils.Log("Post got banned from EvaluateHourly chance.");
        }
    }
}
