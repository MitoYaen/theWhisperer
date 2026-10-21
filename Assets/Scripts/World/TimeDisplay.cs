using UnityEngine;
using TMPro;

public class TimeDisplay : MonoBehaviour
{
    [Header("Day Display")]
    [SerializeField] private TextMeshProUGUI dayNumberText;

    [Header("Time Display")]
    [SerializeField] private TextMeshProUGUI hourText;
    [SerializeField] private TextMeshProUGUI minuteText;

    [Header("References")]
    [SerializeField] private TimeManager timeManager;

    [Header("Display Format")]
    [SerializeField] private bool use24HourFormat = true;
    [SerializeField] private bool showLeadingZeros = true;

    private void Start()
    {
        if (timeManager == null)
        {
            timeManager = FindObjectOfType<TimeManager>();
            if (timeManager == null)
            {
                Debug.LogError("TimeDisplay: No TimeManager found in scene");
                return;
            }
        }

        timeManager.OnDayPassed += UpdateDayDisplay;
        timeManager.OnHourPassed += UpdateTimeDisplay;
        timeManager.OnMinutesChanged += UpdateMinuteDisplay;

        UpdateDayDisplay();
        UpdateTimeDisplay(timeManager.currentHour);
        UpdateMinuteDisplay(timeManager.currentMinute);
    }

    private void OnDestroy()
    {
        if (timeManager != null)
        {
            timeManager.OnDayPassed -= UpdateDayDisplay;
            timeManager.OnHourPassed -= UpdateTimeDisplay;
            timeManager.OnMinutesChanged -= UpdateMinuteDisplay;
        }
    }

    private void UpdateDayDisplay()
    {
        if (dayNumberText != null)
        {
            dayNumberText.text = timeManager.currentDay.ToString();
        }
    }

    private void UpdateTimeDisplay(int hour)
    {
        if (hourText != null)
        {
            string displayHour;

            if (use24HourFormat)
            {
                displayHour = showLeadingZeros ? hour.ToString("D2") : hour.ToString();
            }
            else
            {
                int hour12 = (hour % 12 == 0) ? 12 : hour % 12;
                displayHour = showLeadingZeros ? hour12.ToString("D2") : hour12.ToString();
            }

            hourText.text = displayHour;
        }

        UpdateMinuteDisplay(timeManager.currentMinute);
    }

    private void UpdateMinuteDisplay(int minute)
    {
        if (minuteText != null)
        {
            // Always pad minutes, regardless of hour format
            minuteText.text = minute.ToString("D2");
        }
    }
}