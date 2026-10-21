using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PopupManager : MonoBehaviour
{
    public static PopupManager Instance { get; private set; }

    [Header("References")]
    public GameObject popupPanel;
    public TextMeshProUGUI messageText;
    public TextMeshProUGUI posterNameText;
    public TextMeshProUGUI buttonText;
    public Button continueButton;
    public GameObject messageIcon;
    public GameObject warningIcon;

    [Header("Poster Names")]
    public List<string> randomPosterNames = new List<string>
    {
        "Activist96", "FreeThinker", "TruthSeeker", "SilentWitness",
        "VoiceOfIran", "HopeForChange", "LibertyDreamer", "CitizenJournalist"
    };

    private Queue<PopupData> popupQueue = new Queue<PopupData>();
    private bool isShowingPopup = false;

    private TimeManager timeManager;
    private bool wasTimeEnabled = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        timeManager = FindObjectOfType<TimeManager>();

        if (popupPanel != null)
            popupPanel.SetActive(false);

        if (continueButton != null)
            continueButton.onClick.AddListener(OnContinueButtonClicked);
    }

    // Empty name uses a random poster
    public void ShowMessage(string message, string posterName = "", string buttonText = "CONTINUE", Action onButtonClick = null)
    {
        if (string.IsNullOrEmpty(posterName) && randomPosterNames.Count > 0)
        {
            posterName = randomPosterNames[UnityEngine.Random.Range(0, randomPosterNames.Count)];
        }

        PopupData popupData = new PopupData(message, posterName, buttonText, onButtonClick);
        QueuePopup(popupData);
    }

    public void ShowWarning(string message, string buttonText = "CONTINUE", Action onButtonClick = null)
    {
        PopupData popupData = PopupData.CreateWarning(message, buttonText, onButtonClick);
        QueuePopup(popupData);
    }

    private void QueuePopup(PopupData popupData)
    {
        popupQueue.Enqueue(popupData);

        if (!isShowingPopup)
        {
            ShowNextPopup();
        }
    }

    private void ShowNextPopup()
    {
        if (popupQueue.Count == 0)
        {
            isShowingPopup = false;
            popupPanel.SetActive(false);

            ResumeTime();
            return;
        }

        isShowingPopup = true;
        PopupData popup = popupQueue.Peek();

        PauseTime();

        if (popup.type == PopupData.PopupType.Message)
        {
            messageIcon.SetActive(true);
            warningIcon.SetActive(false);
            posterNameText.gameObject.SetActive(true);
            posterNameText.text = "[" + popup.posterName + "]";
        }
        else
        {
            messageIcon.SetActive(false);
            warningIcon.SetActive(true);
            posterNameText.gameObject.SetActive(true);
            posterNameText.text = "Warning";
        }

        messageText.text = "\"" + popup.message + "\"";
        buttonText.text = popup.buttonText;

        popupPanel.SetActive(true);
    }

    private void OnContinueButtonClicked()
    {
        if (popupQueue.Count > 0)
        {
            PopupData currentPopup = popupQueue.Dequeue();

            // Callback may queue the next tutorial
            currentPopup.onButtonClick?.Invoke();

            ShowNextPopup();
        }
    }

    private void PauseTime()
    {
        if (timeManager != null)
        {
            wasTimeEnabled = timeManager.enableAutoTimeAdvance;
            timeManager.enableAutoTimeAdvance = false;
        }
    }

    private void ResumeTime()
    {
        if (timeManager != null && wasTimeEnabled)
        {
            timeManager.enableAutoTimeAdvance = true;
        }
    }

    public bool HasActivePopups()
    {
        return isShowingPopup || popupQueue.Count > 0;
    }

    public void ClearAllPopups()
    {
        popupQueue.Clear();
        isShowingPopup = false;
        popupPanel.SetActive(false);
        ResumeTime();
    }
}