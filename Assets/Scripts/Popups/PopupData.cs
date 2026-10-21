using System;
using UnityEngine;

[System.Serializable]
public class PopupData
{
    public enum PopupType { Message, Warning }

    public PopupType type;
    public string message;
    public string posterName;          // Message popups only
    public string buttonText = "CONTINUE";
    public Action onButtonClick;

    public PopupData(string message, string posterName = "", string buttonText = "CONTINUE", Action onButtonClick = null)
    {
        this.type = PopupType.Message;
        this.message = message;
        this.posterName = posterName;
        this.buttonText = buttonText;
        this.onButtonClick = onButtonClick;
    }

    public static PopupData CreateWarning(string message, string buttonText = "CONTINUE", Action onButtonClick = null)
    {
        PopupData data = new PopupData(message, "", buttonText, onButtonClick);
        data.type = PopupType.Warning;
        return data;
    }
}