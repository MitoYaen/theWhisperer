using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PopupManager : MonoBehaviour
{
    // Singleton instance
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

    // Queue of popups to display
    private Queue<PopupData> popupQueue = new Queue<PopupData>();
    private bool isShowingPopup = false;

    // For pausing time while popup is shown
    private TimeManager timeManager;
    private bool wasTimeEnabled = false;

    private void Awake()
    {
        // Singleton pattern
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

        // Find time manager
        timeManager = FindObjectOfType<TimeManager>();

        // Hide popup panel initially
        if (popupPanel != null)
            popupPanel.SetActive(false);

        // Set up button listener
        if (continueButton != null)
            continueButton.onClick.AddListener(OnContinueButtonClicked);
    }

    // Show a message popup
    public void ShowMessage(string message, string posterName = "", string buttonText = "CONTINUE", Action onButtonClick = null)
    {
        // If no poster name is provided, select a random one
        if (string.IsNullOrEmpty(posterName) && randomPosterNames.Count > 0)
        {
            posterName = randomPosterNames[UnityEngine.Random.Range(0, randomPosterNames.Count)];
        }

        PopupData popupData = new PopupData(message, posterName, buttonText, onButtonClick);
        QueuePopup(popupData);
    }

    // Show a warning popup
    public void ShowWarning(string message, string buttonText = "CONTINUE", Action onButtonClick = null)
    {
        PopupData popupData = PopupData.CreateWarning(message, buttonText, onButtonClick);
        QueuePopup(popupData);
    }

    // Add a popup to the queue and show it if possible
    private void QueuePopup(PopupData popupData)
    {
        popupQueue.Enqueue(popupData);

        if (!isShowingPopup)
        {
            ShowNextPopup();
        }
    }

    // Show the next popup in the queue
    private void ShowNextPopup()
    {
        if (popupQueue.Count == 0)
        {
            isShowingPopup = false;
            popupPanel.SetActive(false);

            // Resume time if it was enabled before
            ResumeTime();
            return;
        }

        isShowingPopup = true;
        PopupData popup = popupQueue.Peek();

        // Pause time while showing popup
        PauseTime();

        // Configure the popup UI based on type
        if (popup.type == PopupData.PopupType.Message)
        {
            messageIcon.SetActive(true);
            warningIcon.SetActive(false);
            posterNameText.gameObject.SetActive(true);
            posterNameText.text = "[" + popup.posterName + "]";
        }
        else // Warning
        {
            messageIcon.SetActive(false);
            warningIcon.SetActive(true);
            posterNameText.gameObject.SetActive(true);
            posterNameText.text = "Warning";
        }

        // Set message and button text
        messageText.text = "\"" + popup.message + "\"";
        buttonText.text = popup.buttonText;

        // Show the popup panel
        popupPanel.SetActive(true);
    }

    // Handle continue button click
    private void OnContinueButtonClicked()
    {
        if (popupQueue.Count > 0)
        {
            // Get the current popup
            PopupData currentPopup = popupQueue.Dequeue();

            // Execute custom action if provided
            currentPopup.onButtonClick?.Invoke();

            // Show next popup if available
            ShowNextPopup();
        }
    }

    // Pause game time while showing popup
    private void PauseTime()
    {
        if (timeManager != null)
        {
            wasTimeEnabled = timeManager.enableAutoTimeAdvance;
            timeManager.enableAutoTimeAdvance = false;
        }
    }

    // Resume game time after popup is closed
    private void ResumeTime()
    {
        if (timeManager != null && wasTimeEnabled)
        {
            timeManager.enableAutoTimeAdvance = true;
        }
    }

    // Check if there are any active popups
    public bool HasActivePopups()
    {
        return isShowingPopup || popupQueue.Count > 0;
    }

    // Clear all popups
    public void ClearAllPopups()
    {
        popupQueue.Clear();
        isShowingPopup = false;
        popupPanel.SetActive(false);
        ResumeTime();
    }
}