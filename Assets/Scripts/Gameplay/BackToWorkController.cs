using System;
using NeuroNest.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NeuroNest.Gameplay
{
    /// <summary>
    /// Controls the innovative "BACK TO WORK" self-regulation button.
    /// Helps the child refocus during distractions, displays warm encouragement,
    /// clears the active distraction, and records exact attention recovery latency.
    /// </summary>
    public class BackToWorkController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private DistractionManager distractionManager;
        [SerializeField] private Button backToWorkButton;
        [SerializeField] private Image buttonBackground;
        [SerializeField] private Text buttonLabel;
        [SerializeField] private RectTransform taskCardFocusRing;

        [Header("Visual Feedback Colors")]
        [SerializeField] private Color restingColor = new Color(0.18f, 0.56f, 0.72f, 1f);
        [SerializeField] private Color alertHighlightColor = new Color(0.95f, 0.56f, 0.16f, 1f);

        private static readonly string[] EncouragementMessages =
        {
            "Good job! Let's continue.",
            "Take your time.",
            "You can do it!",
            "Let's focus on our task again."
        };

        private int _usesCount;
        private int _encouragementIndex;

        public event Action<DistractionType, float, string> OnBackToWorkRefocused;
        public event Action<string> OnCalmRefocusNote;

        public int UsesCount => _usesCount;

        public void ResetSession()
        {
            _usesCount = 0;
            _encouragementIndex = 0;
            UpdateVisualRestingState();
        }

        public void PressBackToWork()
        {
            string message = EncouragementMessages[_encouragementIndex % EncouragementMessages.Length];
            _encouragementIndex++;

            if (distractionManager != null && distractionManager.IsDistractionActive)
            {
                DistractionType activeType = distractionManager.ActiveDistractionType;
                float recoverySeconds = Mathf.Max(0.1f, distractionManager.ActiveElapsedSeconds);

                _usesCount++;
                distractionManager.ResolveActiveDistraction();
                UpdateVisualRestingState();

                OnBackToWorkRefocused?.Invoke(activeType, recoverySeconds, message);
            }
            else
            {
                // Even if pressed proactively between distractions, encourage calmly without penalty
                OnCalmRefocusNote?.Invoke($"{message} Ready for your task!");
            }
        }

        private void Update()
        {
            if (distractionManager == null || buttonBackground == null) return;

            if (distractionManager.IsDistractionActive)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 6f);
                buttonBackground.color = Color.Lerp(alertHighlightColor, new Color(1f, 0.72f, 0.28f, 1f), pulse);

                if (backToWorkButton != null)
                {
                    float scale = 1f + (pulse * 0.06f);
                    backToWorkButton.transform.localScale = new Vector3(scale, scale, 1f);
                }

                if (taskCardFocusRing != null)
                {
                    taskCardFocusRing.gameObject.SetActive(false);
                }
            }
            else
            {
                UpdateVisualRestingState();
            }
        }

        private void UpdateVisualRestingState()
        {
            if (buttonBackground != null) buttonBackground.color = restingColor;
            if (backToWorkButton != null) backToWorkButton.transform.localScale = Vector3.one;
            if (buttonLabel != null) buttonLabel.text = "BACK TO WORK";
            if (taskCardFocusRing != null) taskCardFocusRing.gameObject.SetActive(true);
        }
    }
}
