using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages tutorial popups and guides the player through the game basics
/// </summary>
public class TutorialPopupsManager : MonoBehaviour
{
    // Singleton instance
    public static TutorialPopupsManager Instance { get; private set; }

    // References
    public TimeManager timeManager;
    public ScrollingFeed scrollingFeed;
    public PlayerStatus playerStatus;

    // Tutorial states
    private bool introTutorialShown = false;
    private bool riskTutorialShown = false;
    private bool platformTutorialShown = false;
    private bool tagTutorialShown = false;
    private bool postingTutorialShown = false;

    // Tutorial settings
    [Header("Tutorial Settings")]
    public bool enableTutorials = true;
    public float delayBetweenTutorials = 0.5f;

    // Optional tutorial highlight objects
    [Header("Tutorial Highlights")]
    public GameObject scrollFeedHighlight;
    public GameObject riskMeterHighlight;
    public GameObject platformSelectHighlight;
    public GameObject tagSelectHighlight;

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

        // Find references if not assigned
        if (timeManager == null) timeManager = FindObjectOfType<TimeManager>();
        if (scrollingFeed == null) scrollingFeed = FindObjectOfType<ScrollingFeed>();
        if (playerStatus == null) playerStatus = FindObjectOfType<PlayerStatus>();

        // Hide highlight objects initially
        HideAllHighlights();
    }

    private void Start()
    {
        // Subscribe to events
        if (timeManager != null)
        {
            timeManager.OnDayStarted += CheckFirstDayTutorial;
        }

        // If we're in day 1, check if we should show intro tutorial
        if (timeManager != null && timeManager.currentDay == 1 && enableTutorials)
        {
            StartCoroutine(ShowIntroTutorialAfterDelay(2f)); // Slight delay to let the game initialize
        }
    }

    private void OnDestroy()
    {
        if (timeManager != null)
        {
            timeManager.OnDayStarted -= CheckFirstDayTutorial;
        }
    }

    // Check if we should show first day tutorial
    private void CheckFirstDayTutorial()
    {
        if (!enableTutorials) return;
        if (timeManager.currentDay == 1 && !introTutorialShown)
        {
            StartCoroutine(ShowIntroTutorialAfterDelay(0.5f));
        }
    }

    // Show introduction tutorial with delay
    private IEnumerator ShowIntroTutorialAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        ShowIntroTutorial();
    }

    // Show the introduction tutorial sequence
    public void ShowIntroTutorial()
    {
        if (introTutorialShown || !enableTutorials) return;
        introTutorialShown = true;

        if (PopupManager.Instance != null)
        {
            // Welcome popup
            PopupManager.Instance.ShowMessage(
                "Welcome to your role as a digital activist in Iran. Your mission is to spread awareness while managing your risk level.",
                "Tutorial",
                "NEXT",
                () => {
                    // Second popup - game overview
                    PopupManager.Instance.ShowMessage(
                        "In this game, you'll navigate the dangerous world of digital activism under an oppressive regime. Your choices have consequences.",
                        "Tutorial",
                        "NEXT",
                        () => ShowScrollingFeedTutorial()
                    );
                }
            );
        }
    }

    // Show tutorial about scrolling feed
    public void ShowScrollingFeedTutorial()
    {
        if (!enableTutorials) return;

        // Show scrolling feed highlight if available
        if (scrollFeedHighlight != null) scrollFeedHighlight.SetActive(true);

        PopupManager.Instance.ShowMessage(
            "Scroll through your feed to find interesting posts. You can interact with posts by swiping or tapping on them.",
            "Tutorial",
            "NEXT",
            () => {
                // Hide highlight after user continues
                if (scrollFeedHighlight != null) scrollFeedHighlight.SetActive(false);
                ShowRiskTutorial();
            }
        );
    }

    // Show tutorial about risk management
    public void ShowRiskTutorial()
    {
        if (riskTutorialShown || !enableTutorials) return;
        riskTutorialShown = true;

        // Show risk meter highlight if available
        if (riskMeterHighlight != null) riskMeterHighlight.SetActive(true);

        PopupManager.Instance.ShowWarning(
            "CAUTION: Each post carries risk. If your risk level reaches 100%, your account will be banned and the game ends. Monitor your risk level carefully!",
            "I UNDERSTAND",
            () => {
                // Hide highlight after user continues
                if (riskMeterHighlight != null) riskMeterHighlight.SetActive(false);
                ShowPlatformTutorial();
            }
        );
    }

    // Show tutorial about platforms
    public void ShowPlatformTutorial()
    {
        if (platformTutorialShown || !enableTutorials) return;
        platformTutorialShown = true;

        // Show platform select highlight if available
        if (platformSelectHighlight != null) platformSelectHighlight.SetActive(true);

        PopupManager.Instance.ShowMessage(
            "Different platforms have different reach and audience. Some are more monitored than others. Choose wisely based on your content.",
            "Tutorial",
            "NEXT",
            () => {
                // Hide highlight after user continues
                if (platformSelectHighlight != null) platformSelectHighlight.SetActive(false);
                ShowTagTutorial();
            }
        );
    }

    // Show tutorial about tags
    public void ShowTagTutorial()
    {
        if (tagTutorialShown || !enableTutorials) return;
        tagTutorialShown = true;

        // Show tag select highlight if available
        if (tagSelectHighlight != null) tagSelectHighlight.SetActive(true);

        PopupManager.Instance.ShowMessage(
            "When creating posts, choose your tags carefully. Different tags affect engagement and risk differently. More viral tags often carry higher risk.",
            "Tutorial",
            "NEXT",
            () => {
                // Hide highlight after user continues
                if (tagSelectHighlight != null) tagSelectHighlight.SetActive(false);
                ShowFinalTutorial();
            }
        );
    }

    // Show final tutorial message
    public void ShowFinalTutorial()
    {
        if (postingTutorialShown || !enableTutorials) return;
        postingTutorialShown = true;

        PopupManager.Instance.ShowMessage(
            "You're ready to make a difference! Start by scrolling through your feed and finding content to interact with. Good luck!",
            "Tutorial",
            "START NOW"
        );
    }

    // Show a contextual tutorial about risk when player reaches certain thresholds
    public void ShowRiskThresholdTutorial(float riskLevel)
    {
        if (!enableTutorials) return;

        if (riskLevel >= 50f && riskLevel < 55f)
        {
            PopupManager.Instance.ShowWarning(
                "Your risk level is reaching 50%. Authorities may start paying attention to your activities. Consider posting safer content for a while.",
                "I'LL BE CAREFUL"
            );
        }
        else if (riskLevel >= 75f && riskLevel < 80f)
        {
            PopupManager.Instance.ShowWarning(
                "Your risk level is critical at 75%! You're under close surveillance. Posts are more likely to be shadow banned or censored.",
                "UNDERSTOOD"
            );
        }
    }

    // Show tutorial about a specific feature when player first uses it
    public void ShowFeatureTutorial(string featureType)
    {
        if (!enableTutorials) return;

        switch (featureType)
        {
            case "scheduling":
                PopupManager.Instance.ShowMessage(
                    "Scheduling posts lets you time them for maximum impact. Different times of day have different engagement patterns.",
                    "Feature Tip",
                    "GOT IT"
                );
                break;

            case "viral_post":
                PopupManager.Instance.ShowMessage(
                    "Congratulations! Your post has gone viral! Viral posts gain followers quickly but may attract unwanted attention.",
                    "Achievement",
                    "AWESOME!"
                );
                break;

            case "first_shadow_ban":
                PopupManager.Instance.ShowWarning(
                    "Your post has been shadow banned. This means it looks normal to you, but its reach has been severely limited by authorities.",
                    "I SEE"
                );
                break;
        }
    }

    // Hide all tutorial highlight objects
    private void HideAllHighlights()
    {
        if (scrollFeedHighlight != null) scrollFeedHighlight.SetActive(false);
        if (riskMeterHighlight != null) riskMeterHighlight.SetActive(false);
        if (platformSelectHighlight != null) platformSelectHighlight.SetActive(false);
        if (tagSelectHighlight != null) tagSelectHighlight.SetActive(false);
    }
}