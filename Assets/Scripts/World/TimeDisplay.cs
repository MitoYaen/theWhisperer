using UnityEngine;
using TMPro;

/// <summary>
/// Handles the UI display of game time
/// </summary>
public class TimeDisplay : MonoBehaviour
{
    [Header("Day Display")]
    [SerializeField] private TextMeshProUGUI dayNumberText;

    [Header("Time Display")]
    [SerializeField] private TextMeshProUGUI hourText;
    [SerializeField] private TextMeshProUGUI minuteText;

    [Header("References")]
    [SerializeField] private TimeManager timeManager;

    // Format options
    [Header("Display Format")]
    [SerializeField] private bool use24HourFormat = true;
    [SerializeField] private bool showLeadingZeros = true;

    private void Start()
    {
        // Find TimeManager if not assigned
        if (timeManager == null)
        {
            timeManager = FindObjectOfType<TimeManager>();
            if (timeManager == null)
            {
                Debug.LogError("TimeDisplay: No TimeManager found in scene");
                return;
            }
        }

        // Subscribe to time events
        timeManager.OnDayPassed += UpdateDayDisplay;
        timeManager.OnHourPassed += UpdateTimeDisplay;
        timeManager.OnMinutesChanged += UpdateMinuteDisplay;

        // Initialize displays
        UpdateDayDisplay();
        UpdateTimeDisplay(timeManager.currentHour);
        UpdateMinuteDisplay(timeManager.currentMinute);
    }

    private void OnDestroy()
    {
        // Unsubscribe from events when this object is destroyed
        if (timeManager != null)
        {
            timeManager.OnDayPassed -= UpdateDayDisplay;
            timeManager.OnHourPassed -= UpdateTimeDisplay;
            timeManager.OnMinutesChanged -= UpdateMinuteDisplay;
        }
    }

    // Updates the day display text
    private void UpdateDayDisplay()
    {
        if (dayNumberText != null)
        {
            dayNumberText.text = timeManager.currentDay.ToString();
        }
    }

    // Updates the hour display text
    private void UpdateTimeDisplay(int hour)
    {
        if (hourText != null)
        {
            // Format hour based on settings
            string displayHour;

            if (use24HourFormat)
            {
                displayHour = showLeadingZeros ? hour.ToString("D2") : hour.ToString();
            }
            else
            {
                // 12-hour format (1-12)
                int hour12 = (hour % 12 == 0) ? 12 : hour % 12;
                displayHour = showLeadingZeros ? hour12.ToString("D2") : hour12.ToString();
            }

            hourText.text = displayHour;
        }

        // Make sure minute display is also updated
        UpdateMinuteDisplay(timeManager.currentMinute);
    }

    // Updates the minute display text
    private void UpdateMinuteDisplay(int minute)
    {
        if (minuteText != null)
        {
            // Minutes always use leading zeros in standard time format
            minuteText.text = minute.ToString("D2");
        }
    }
}