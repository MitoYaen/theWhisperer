using System.Collections.Generic;
using System;
using UnityEngine;

public class TimeManager : MonoBehaviour
{
    public int currentDay = 1;
    public int currentHour = 8;
    public int currentMinute = 00;

    public event Action OnDayPassed;
    public event Action OnDayStarted; // New event for day start
    public event Action<int> OnHourPassed;
    public event Action<int> OnMinutesChanged;
    public event Action OnBeforeDayEnds;
    public event Action OnBeforeDayStarts;

    [Header("Day Start/End Settings")]
    [SerializeField] private int dailySummaryHour = 23; // Default to 23:00 (11 PM)
    [SerializeField] private int morningReportHour = 8; // Default to 8:00 AM

    [Header("UI Mapping")]
    [SerializeField] private MorningReportUI morningReportUI;

    public bool enableAutoTimeAdvance = true;
    public float realTimeSecondsPerGameMinute = 2.0f;
    private float timeAccumulator = 0f;
    private bool isInDailySummary = false;

    // Flag to track if we've already triggered morning report for the day
    private bool morningReportTriggered = false;

    // Flag to track if we need to trigger morning report next day
    private bool triggerMorningReportNextDay = false;

    // For storing scheduled tasks
    private List<ScheduledTask> tasks = new List<ScheduledTask>();

    // Base date for game start (Day 1 = Jan 1, 2023 at 00:00)
    private DateTime gameStartDate = new DateTime(2023, 1, 1, 0, 0, 0);

    void Start()
    {
        // Set morningReportTriggered to true on day 1 if we don't want to show it immediately
        morningReportTriggered = !morningReportUI.showReportOnFirstDay;
    }

    void Update()
    {
        if (enableAutoTimeAdvance)
        {
            timeAccumulator += Time.deltaTime;
            if (timeAccumulator >= realTimeSecondsPerGameMinute)
            {
                int minutesToAdvance = Mathf.FloorToInt(timeAccumulator / realTimeSecondsPerGameMinute);
                AdvanceTime(minutesToAdvance,false);
                timeAccumulator -= minutesToAdvance * realTimeSecondsPerGameMinute;
            }
        }

        // Check if it's morning report time
        if (triggerMorningReportNextDay && !morningReportTriggered && currentHour >= morningReportHour)
        {
            OnDayStarted?.Invoke();
            morningReportTriggered = true;
            triggerMorningReportNextDay = false;
        }
    }

    /// <summary>
    /// Advances time by the specified number of minutes
    /// </summary>
    /// <param name="minutes">Minutes to advance</param>
    public void AdvanceTime(int minutes, bool log = true)
    {
        // Convert minutes to hours with remainder
        int hoursToAdd = minutes / 60;
        int remainingMinutes = minutes % 60;

        // Track current minute
        currentMinute += remainingMinutes;

        // Handle minute overflow
        if (currentMinute >= 60)
        {
            AdvanceOneHour();
            currentMinute -= 60;
        }

        // Add full hours
        for (int i = 0; i < hoursToAdd; i++)
        {
            AdvanceOneHour();
        }

        // If we updated minutes but not a full hour, still check for tasks
        if (hoursToAdd == 0 && remainingMinutes > 0)
        {
            OnMinutesChanged?.Invoke(currentMinute);
            CheckTasks();
        }

        GameUtils.Log($"時間推進" + hoursToAdd + "小時" + remainingMinutes + "分鐘，現在是第" + this.currentDay + "天，" + this.currentHour + ":" + this.currentMinute + ".",log);
    }

    public int GetTimeBetweenStartEnd()
    {
        int result = 60*((24 - dailySummaryHour) + morningReportHour);
        return result;
    }

    public void AdvanceOneHour()
    {
        currentHour++;

        // Check for day rollover
        if (currentHour >= 24)
        {
            currentHour = 0;
            currentDay++;
            OnDayPassed?.Invoke();
            GameUtils.LogWarning("Day Passed");


            // Set flag to trigger morning report when we reach morning hour
            triggerMorningReportNextDay = true;
            morningReportTriggered = false;
            
        }

        //Check for before day ends
        if (currentHour >= dailySummaryHour - 2)
        {
            OnBeforeDayEnds?.Invoke();
            isInDailySummary = true; 
        }

        //Check for before day starts
        if (currentHour == morningReportHour +1 &&
            
            isInDailySummary
            )
        {
            isInDailySummary = false; 
            OnBeforeDayStarts?.Invoke();
        }

        OnHourPassed?.Invoke(currentHour);
        CheckTasks();
    }

    public void ScheduleTask(DateTime targetTime, Action callback)
    {
        tasks.Add(new ScheduledTask(targetTime, callback));
    }

    void CheckTasks()
    {
        DateTime gameTime = ConvertToRealDateTime(currentDay, currentHour);
        var completed = new List<ScheduledTask>();
        foreach (var t in tasks)
        {
            if (gameTime >= t.targetTime)
            {
                t.callback?.Invoke();
                completed.Add(t);
            }
        }
        foreach (var c in completed) tasks.Remove(c);
    }

    /// <summary>
    /// Convert in-game day/hour to DateTime format (for scheduling comparison).
    /// Example: Day 1 Hour 0 = Jan 1, 2023 00:00
    /// </summary>
    public DateTime ConvertToRealDateTime(int d, int h, int m = 0)
    {
        DateTime gameStartDate = new DateTime(2023, 1, 1, 0, 0, 0);
        return gameStartDate.AddDays(d - 1).AddHours(h).AddMinutes(m);
    }

    /// <summary>
    /// Gets whether it's time for the daily summary
    /// </summary>
    public bool IsDailySummaryTime()
    {
        return currentHour == dailySummaryHour;
    }

    /// <summary>
    /// Sets the hour when daily summary should be shown
    /// </summary>
    public void SetDailySummaryHour(int hour)
    {
        if (hour >= 0 && hour < 24)
        {
            dailySummaryHour = hour;
        }
    }

    /// <summary>
    /// Sets the hour when morning report should be shown
    /// </summary>
    public void SetMorningReportHour(int hour)
    {
        if (hour >= 0 && hour < 24)
        {
            morningReportHour = hour;
        }
    }

    class ScheduledTask
    {
        public DateTime targetTime;
        public Action callback;
        public ScheduledTask(DateTime t, Action cb) { targetTime = t; callback = cb; }
    }
}