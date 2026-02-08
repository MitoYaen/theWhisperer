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
    public Button sendNowButton;      // 「馬上發送」
    public Button scheduleButton;     // 「稍後發送」
    public GameObject timeScrollView; // ScrollView容器 (initially hidden)
    public RectTransform timeButtonContainer; // ScrollView 下的 content
    public GameObject timeButtonPrefab; // 用於顯示不同時間段的按鈕 (DayHourButton)

    [Header("Debug")]
    [SerializeField] private bool debugLog = false;

    // 內部參考：玩家正在編輯的 PostData（從外部傳入）
    private PostData postDataToSend;

    private void Start()
    {
        // 綁定 UI 按鈕事件
        if (sendNowButton != null)
            sendNowButton.onClick.AddListener(OnSendNowClicked);
        if (scheduleButton != null)
            scheduleButton.onClick.AddListener(OnScheduleClicked);

        // 先關閉 ScrollView
        if (timeScrollView != null)
            timeScrollView.SetActive(false);

        // 如果沒有指定flowManager，則在場景中查找
        if (flowManager == null)
        {
            flowManager = FindObjectOfType<PostingFlowManager>();
        }

        Log("UIM_Posting: Start() completed.");
    }

    /// <summary>
    /// 設定本次要發送的 PostData，供 UI 交互使用
    /// </summary>
    public void SetPostData(PostData postData)
    {
        postDataToSend = postData;
        Log($"UIM_Posting: SetPostData() => {postDataToSend.QuoteFromTheSource}");
    }

    /// <summary>
    /// 馬上發送按鈕事件
    /// </summary>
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

        // 發帖後推進時間
        if (timeManager != null)
        {
            timeManager.AdvanceTime(TimeAdvanceWhenPosting);
            Log("發帖花費了" + TimeAdvanceWhenPosting + "分鐘時間");
        }

        // 發帖完成返回滾動界面
        CompletePostingProcess();
    }

    /// <summary>
    /// 「稍後發送」按鈕事件
    /// </summary>
    private void OnScheduleClicked()
    {
        if (timeScrollView != null)
        {
            // 顯示 scrollView
            timeScrollView.SetActive(true);
            PopulateTimeScrollView();
        }
    }

    /// <summary>
    /// 在 ScrollView 中生成「Day/Hour」時間按鈕
    /// 這裡做個範例：只顯示當前 hour~(hour+6)
    /// 你可依需求顯示1~2天後的時間格
    /// </summary>
    private void PopulateTimeScrollView()
    {
        // 先把舊的按鈕清空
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

        // e.g. 接下來 6 小時
        int totalHoursToShow = 6;
        for (int i = 0; i < totalHoursToShow; i++)
        {
            int hourToShow = (startHour + i) % 24;
            int dayToShow = startDay + (startHour + i) / 24; // 若超過24點則進到下一天

            // Instantiate a button
            var btnGO = Instantiate(timeButtonPrefab, timeButtonContainer);
            btnGO.SetActive(true);

            // 顯示文字
            var tmpText = btnGO.GetComponentInChildren<TextMeshProUGUI>();
            if (tmpText != null)
            {
                tmpText.text = $"Day {dayToShow}, {hourToShow:00}:00";
            }

            // 綁定事件
            Button btn = btnGO.GetComponent<Button>();
            if (btn != null)
            {
                int capturedDay = dayToShow;
                int capturedHour = hourToShow;
                btn.onClick.AddListener(() => OnTimeButtonClicked(capturedDay, capturedHour));
            }
        }
    }

    /// <summary>
    /// 每個ScrollView生成的時間按鈕事件
    /// </summary>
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

        // 轉換成 DateTime
        DateTime scheduledDateTime = timeManager.ConvertToRealDateTime(day, hour);

        // 發送給 feedManager
        feedManager.SchedulePost(postDataToSend, scheduledDateTime);

        // 關閉 ScrollView
        if (timeScrollView != null)
            timeScrollView.SetActive(false);

        Log($"Post scheduled for Day{day} Hour{hour} => {scheduledDateTime}");

        // 安排發送後返回初始界面
        CompletePostingProcess();
    }

    /// <summary>
    /// 完成整個發帖流程，返回到初始界面
    /// </summary>
    private void CompletePostingProcess()
    {
        // 通知PostingFlowManager完成流程
        if (flowManager != null)
        {
            flowManager.CompleteFlow();
        }
    }

    //---------------------------------------------------------------------------------------------------
    // Utility
    //---------------------------------------------------------------------------------------------------
    private void Log(string msg)
    {
        if (debugLog) GameUtils.Log($"[UIM_Posting] {msg}");
    }
    private void LogWarning(string msg)
    {
        if (debugLog) GameUtils.LogWarning($"[UIM_Posting] {msg}");
    }
}