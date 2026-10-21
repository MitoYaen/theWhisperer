using System.Collections.Generic;
using System;
using UnityEngine;

public class TimeManager : MonoBehaviour
{
    public int currentDay = 1;
    public int currentHour = 8;
    public int currentMinute = 00;

    public event Action OnDayPassed;
    public event Action OnDayStarted; // Fired at morning report time
    public event Action<int> OnHourPassed;
    public event Action<int> OnMinutesChanged;
    public event Action OnBeforeDayEnds;
    public event Action OnBeforeDayStarts;

    [Header("Day Start/End Settings")]
    [SerializeField] private int dailySummaryHour = 23;
    [SerializeField] private int morningReportHour = 8;

    [Header("UI Mapping")]
    [SerializeField] private MorningReportUI morningReportUI;

    public bool enableAutoTimeAdvance = true;
    public float realTimeSecondsPerGameMinute = 2.0f;
    private float timeAccumulator = 0f;
    private bool isInDailySummary = false;

    private bool morningReportTriggered = false;

    private bool triggerMorningReportNextDay = false;

    private List<ScheduledTask> tasks = new List<ScheduledTask>();

    private DateTime gameStartDate = new DateTime(2023, 1, 1, 0, 0, 0);

    void Start()
    {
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

        if (triggerMorningReportNextDay && !morningReportTriggered && currentHour >= morningReportHour)
        {
            OnDayStarted?.Invoke();
            morningReportTriggered = true;
            triggerMorningReportNextDay = false;
        }
    }

    public void AdvanceTime(int minutes, bool log = true)
    {
        int hoursToAdd = minutes / 60;
        int remainingMinutes = minutes % 60;

        currentMinute += remainingMinutes;

        if (currentMinute >= 60)
        {
            AdvanceOneHour();
            currentMinute -= 60;
        }

        for (int i = 0; i < hoursToAdd; i++)
        {
            AdvanceOneHour();
        }

        // Minute-only advances still need scheduled tasks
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

        if (currentHour >= 24)
        {
            currentHour = 0;
            currentDay++;
            OnDayPassed?.Invoke();
            GameUtils.LogWarning("Day Passed");


            triggerMorningReportNextDay = true;
            morningReportTriggered = false;
            
        }

        // Two-hour warning window
        if (currentHour >= dailySummaryHour - 2)
        {
            OnBeforeDayEnds?.Invoke();
            isInDailySummary = true; 
        }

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

    // Day 1 maps to Jan 1, 2023
    public DateTime ConvertToRealDateTime(int d, int h, int m = 0)
    {
        DateTime gameStartDate = new DateTime(2023, 1, 1, 0, 0, 0);
        return gameStartDate.AddDays(d - 1).AddHours(h).AddMinutes(m);
    }

    public bool IsDailySummaryTime()
    {
        return currentHour == dailySummaryHour;
    }

    public void SetDailySummaryHour(int hour)
    {
        if (hour >= 0 && hour < 24)
        {
            dailySummaryHour = hour;
        }
    }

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