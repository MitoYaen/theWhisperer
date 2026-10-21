using UnityEngine;

public static class GameUtils
{
    public static void Log(string text, bool canPrint = true)
    {
        if (canPrint)
        {
            Debug.Log(text);
        }
    }

    public static void LogWarning(string text, bool canPrint = true)
    {
        if (canPrint)
        {
            Debug.LogWarning(text);
        }
    }

    public static void LogError(string text, bool canPrint = true)
    {
        if (canPrint)
        {
            Debug.LogError(text);
        }
    }
}
