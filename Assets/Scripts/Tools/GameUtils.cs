using UnityEngine;

public static class GameUtils
{
    /// <summary>
    /// 自定義 Debug.Log，可以選擇是否要輸出。
    /// </summary>
    public static void Log(string text, bool canPrint = true)
    {
        if (canPrint)
        {
            Debug.Log(text);
        }
    }

    /// <summary>
    /// 顯示警告的自定義版本。
    /// </summary>
    public static void LogWarning(string text, bool canPrint = true)
    {
        if (canPrint)
        {
            Debug.LogWarning(text);
        }
    }

    /// <summary>
    /// 顯示錯誤的自定義版本。
    /// </summary>
    public static void LogError(string text, bool canPrint = true)
    {
        if (canPrint)
        {
            Debug.LogError(text);
        }
    }
}
