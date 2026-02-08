using System;
using UnityEngine;

// A data structure to hold popup information
[System.Serializable]
public class PopupData
{
    public enum PopupType { Message, Warning }

    public PopupType type;             // Type of popup (Message or Warning)
    public string message;             // The main message text
    public string posterName;          // For Message type, the name of the poster
    public string buttonText = "CONTINUE"; // Text on the continue button
    public Action onButtonClick;       // Custom action to execute when button is clicked

    // Constructor for Message type
    public PopupData(string message, string posterName = "", string buttonText = "CONTINUE", Action onButtonClick = null)
    {
        this.type = PopupType.Message;
        this.message = message;
        this.posterName = posterName;
        this.buttonText = buttonText;
        this.onButtonClick = onButtonClick;
    }

    // Constructor for Warning type
    public static PopupData CreateWarning(string message, string buttonText = "CONTINUE", Action onButtonClick = null)
    {
        PopupData data = new PopupData(message, "", buttonText, onButtonClick);
        data.type = PopupType.Warning;
        return data;
    }
}