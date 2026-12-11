using NeuroNest.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace NeuroNest.UI
{
    public enum ActivityScreen
    {
        Welcome,
        Instructions,
        LevelSelect,
        Gameplay,
        Results
    }

    /// <summary>
    /// Controls transitions across the 5 child-friendly NeuroNest screens and updates
    /// whiteboard tasks, answer buttons, supportive feedback, and classroom props.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("5 Screens")]
        [SerializeField] private GameObject welcomeScreen;
        [SerializeField] private GameObject instructionsScreen;
        [SerializeField] private GameObject levelSelectScreen;
        [SerializeField] private GameObject gameplayScreen;
        [SerializeField] private GameObject resultsScreen;

        [Header("Level Selection Indicators")]
        [SerializeField] private Text selectedLevelSummaryText;

        [Header("Gameplay Whiteboard & Task Area")]
        [SerializeField] private Text levelBadgeText;
        [SerializeField] private Text taskProgressText;
        [SerializeField] private Text taskPromptText;
        [SerializeField] private Button[] answerButtons = new Button[3];
        [SerializeField] private Text[] answerButtonLabels = new Text[3];
        [SerializeField] private Button hintButton;
        [SerializeField] private Text hintButtonLabel;

        [Header("Supportive Feedback Banner")]
        [SerializeField] private GameObject feedbackBannerObject;
        [SerializeField] private Image feedbackBannerBackground;
        [SerializeField] private Text feedbackBannerText;

        [Header("Classroom Clock Hand")]
        [SerializeField] private RectTransform clockMinuteHand;

        [Header("Audio Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip positiveChimeClip;
        [SerializeField] private AudioClip gentleNudgeClip;

        private float _clockAngle;
        private bool _animateClock;

        public void ShowScreen(ActivityScreen screen)
        {
            if (welcomeScreen != null) welcomeScreen.SetActive(screen == ActivityScreen.Welcome);
            if (instructionsScreen != null) instructionsScreen.SetActive(screen == ActivityScreen.Instructions);
            if (levelSelectScreen != null) levelSelectScreen.SetActive(screen == ActivityScreen.LevelSelect);
            if (gameplayScreen != null) gameplayScreen.SetActive(screen == ActivityScreen.Gameplay);
            if (resultsScreen != null) resultsScreen.SetActive(screen == ActivityScreen.Results);

            _animateClock = screen == ActivityScreen.Gameplay;
        }

        public void UpdateSelectedLevelPreview(int level, string label, string description)
        {
            if (selectedLevelSummaryText != null)
            {
                selectedLevelSummaryText.text = $"Selected: {label}\n{description}";
            }
        }

        public void SetGameplayHeader(string levelLabel, int currentTaskIndex, int totalTasks)
        {
            if (levelBadgeText != null) levelBadgeText.text = levelLabel;
            if (taskProgressText != null) taskProgressText.text = $"Task {currentTaskIndex + 1} of {totalTasks}";
        }

        public void DisplayTask(ClassroomTask task, int index, int total)
        {
            if (task == null) return;

            if (taskProgressText != null) taskProgressText.text = $"Task {index + 1} of {total}";
            if (taskPromptText != null) taskPromptText.text = task.promptText;

            for (int i = 0; i < answerButtons.Length; i++)
            {
                bool hasOption = i < task.options.Length;
                if (answerButtons[i] != null)
                {
                    answerButtons[i].gameObject.SetActive(hasOption);
                    answerButtons[i].interactable = true;
                }
                if (hasOption && i < answerButtonLabels.Length && answerButtonLabels[i] != null)
                {
                    answerButtonLabels[i].text = task.options[i];
                }
            }
        }

        public void UpdateHintsDisplay(int remainingHints)
        {
            if (hintButtonLabel != null)
            {
                hintButtonLabel.text = remainingHints > 0
                    ? $"Hint ({remainingHints})"
                    : "Hint (0)";
            }
            if (hintButton != null)
            {
                hintButton.interactable = remainingHints > 0;
            }
        }

        public void ShowSupportiveFeedback(string message, bool isPositive)
        {
            if (feedbackBannerObject != null) feedbackBannerObject.SetActive(true);
            if (feedbackBannerText != null) feedbackBannerText.text = message;

            if (feedbackBannerBackground != null)
            {
                feedbackBannerBackground.color = isPositive
                    ? new Color(0.76f, 0.94f, 0.80f, 1f)   // Soft Mint Green
                    : new Color(1.00f, 0.93f, 0.72f, 1f);  // Warm Sunny Yellow (never harsh red)
            }

            if (audioSource != null)
            {
                AudioClip clip = isPositive ? positiveChimeClip : gentleNudgeClip;
                if (clip != null) audioSource.PlayOneShot(clip, 0.45f);
            }
        }

        public void ClearFeedback()
        {
            if (feedbackBannerObject != null) feedbackBannerObject.SetActive(false);
        }

        public void SetAnswerButtonsInteractable(bool interactable)
        {
            for (int i = 0; i < answerButtons.Length; i++)
            {
                if (answerButtons[i] != null) answerButtons[i].interactable = interactable;
            }
        }

        private void Update()
        {
            if (_animateClock && clockMinuteHand != null)
            {
                _clockAngle -= Time.deltaTime * 18f;
                clockMinuteHand.localRotation = Quaternion.Euler(0f, 0f, _clockAngle);
            }
        }
    }
}
