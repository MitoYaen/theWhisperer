using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using System;

public class UIM_Posting : MonoBehaviour
{
    [Header("Variables")]
    public int TimeAdvanceWhenPosting = 5;
    
    [Header("Managers")]
    public FeedManager feedManager;
    public TimeManager timeManager;
    public PostingFlowManager flowManager;


    [Header("UI References")]
    public Button sendNowButton;
    public Button scheduleButton;
    public GameObject timeScrollView;
    public RectTransform timeButtonContainer;
    public GameObject timeButtonPrefab;

    [Header("Debug")]
    [SerializeField] private bool debugLog = false;

    private PostData postDataToSend;

    private void Start()
    {
        if (sendNowButton != null)
            sendNowButton.onClick.AddListener(OnSendNowClicked);
        if (scheduleButton != null)
            scheduleButton.onClick.AddListener(OnScheduleClicked);

        if (timeScrollView != null)
            timeScrollView.SetActive(false);

        if (flowManager == null)
        {
            flowManager = FindObjectOfType<PostingFlowManager>();
        }

        Log("UIM_Posting: Start() completed.");
    }

    public void SetPostData(PostData postData)
    {
        postDataToSend = postData;
        Log($"UIM_Posting: SetPostData() => {postDataToSend.QuoteFromTheSource}");
    }

    private void OnSendNowClicked()
    {
        if (postDataToSend == null)
        {
            LogWarning("No postDataToSend assigned!");
            return;
        }
        if (feedManager == null)
        {
            LogWarning("No feedManager assigned!");
            return;
        }

        feedManager.PostNow(postDataToSend);
        Log("PostData sent NOW.");

        if (timeManager != null)
        {
            timeManager.AdvanceTime(TimeAdvanceWhenPosting);
            Log("°lÌû»¨ÙMÁË" + TimeAdvanceWhenPosting + "·ÖçŠ•rég");
        }

        CompletePostingProcess();
    }

    private void OnScheduleClicked()
    {
        if (timeScrollView != null)
        {
            timeScrollView.SetActive(true);
            PopulateTimeScrollView();
        }
    }

    private void PopulateTimeScrollView()
    {
        foreach (Transform child in timeButtonContainer)
        {
            Destroy(child.gameObject);
        }

        if (timeManager == null)
        {
            LogWarning("No TimeManager assigned!");
            return;
        }

        int startDay = timeManager.currentDay;
        int startHour = timeManager.currentHour;

        // Six-hour scheduling window
        int totalHoursToShow = 6;
        for (int i = 0; i < totalHoursToShow; i++)
        {
            int hourToShow = (startHour + i) % 24;
            int dayToShow = startDay + (startHour + i) / 24;

            var btnGO = Instantiate(timeButtonPrefab, timeButtonContainer);
            btnGO.SetActive(true);

            var tmpText = btnGO.GetComponentInChildren<TextMeshProUGUI>();
            if (tmpText != null)
            {
                tmpText.text = $"Day {dayToShow}, {hourToShow:00}:00";
            }

            Button btn = btnGO.GetComponent<Button>();
            if (btn != null)
            {
                int capturedDay = dayToShow;
                int capturedHour = hourToShow;
                btn.onClick.AddListener(() => OnTimeButtonClicked(capturedDay, capturedHour));
            }
        }
    }

    private void OnTimeButtonClicked(int day, int hour)
    {
        Log($"Player picks day {day} hour {hour} for scheduling post.");
        if (timeManager == null || feedManager == null)
        {
            LogWarning("TimeManager or FeedManager not assigned!");
            return;
        }
        if (postDataToSend == null)
        {
            LogWarning("No postDataToSend assigned!");
            return;
        }

        DateTime scheduledDateTime = timeManager.ConvertToRealDateTime(day, hour);

        feedManager.SchedulePost(postDataToSend, scheduledDateTime);

        if (timeScrollView != null)
            timeScrollView.SetActive(false);

        Log($"Post scheduled for Day{day} Hour{hour} => {scheduledDateTime}");

        CompletePostingProcess();
    }

    private void CompletePostingProcess()
    {
        if (flowManager != null)
        {
            flowManager.CompleteFlow();
        }
    }

    private void Log(string msg)
    {
        if (debugLog) GameUtils.Log($"[UIM_Posting] {msg}");
    }
    private void LogWarning(string msg)
    {
        if (debugLog) GameUtils.LogWarning($"[UIM_Posting] {msg}");
    }
}