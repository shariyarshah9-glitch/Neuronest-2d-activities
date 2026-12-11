using System.Collections;
using NeuroNest.Gameplay;
using NeuroNest.Scoring;
using NeuroNest.Telemetry;
using NeuroNest.UI;
using UnityEngine;

namespace NeuroNest.Core
{
    /// <summary>
    /// Main orchestrator for the NeuroNest "Classroom Distraction Desk (ADHD)" 2D activity.
    /// Connects UIManager, ClassroomTaskManager, DistractionManager, BackToWorkController,
    /// ScoreManager, TelemetryManager, and ResultsManager.
    /// </summary>
    public class GameManager : ActivityManager
    {
        [Header("Core Subsystems")]
        [SerializeField] private UIManager uiManager;
        [SerializeField] private ClassroomTaskManager taskManager;
        [SerializeField] private DistractionManager distractionManager;
        [SerializeField] private BackToWorkController backToWorkController;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private TelemetryManager telemetryManager;
        [SerializeField] private ResultsManager resultsManager;

        [Header("Gameplay Timing")]
        [SerializeField] private float taskAdvanceDelaySeconds = 1.0f;

        private int _tasksCompleted;
        private int _correctAnswers;
        private int _firstAttemptCorrect;
        private Coroutine _advanceCoroutine;

        public ActivityScoreBreakdown LastScoreBreakdown { get; private set; }

        private void Awake()
        {
            SubscribeEvents();
        }

        private void Start()
        {
            SelectDifficultyLevel(1); // Level 1 Easy is default
            if (uiManager != null)
            {
                ActivityDifficultyConfig cfg = ActiveConfig;
                if (cfg != null)
                {
                    uiManager.UpdateSelectedLevelPreview(cfg.LevelNumber, cfg.LevelLabel, cfg.LevelDescription);
                }
                uiManager.ShowScreen(ActivityScreen.Welcome);
            }
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        // --- Screen Navigation Button Handlers ---

        public void GoToWelcome()
        {
            StopGameplaySafely();
            uiManager?.ShowScreen(ActivityScreen.Welcome);
        }

        public void GoToInstructions()
        {
            StopGameplaySafely();
            uiManager?.ShowScreen(ActivityScreen.Instructions);
        }

        public void GoToLevelSelect()
        {
            StopGameplaySafely();
            ActivityDifficultyConfig cfg = ActiveConfig;
            if (cfg != null)
            {
                uiManager?.UpdateSelectedLevelPreview(cfg.LevelNumber, cfg.LevelLabel, cfg.LevelDescription);
            }
            uiManager?.ShowScreen(ActivityScreen.LevelSelect);
        }

        public void ChooseLevel(int level)
        {
            SelectDifficultyLevel(level);
            ActivityDifficultyConfig cfg = ActiveConfig;
            if (cfg != null)
            {
                uiManager?.UpdateSelectedLevelPreview(cfg.LevelNumber, cfg.LevelLabel, cfg.LevelDescription);
            }
        }

        public void StartSelectedActivity()
        {
            BeginActivity();
        }

        public void ReplayCurrentLevel()
        {
            BeginActivity();
        }

        // --- Gameplay Input Handlers ---

        public void OnAnswerOptionClicked(int optionIndex)
        {
            if (!IsActivityRunning || taskManager == null) return;

            bool isCorrect = taskManager.SubmitAnswer(optionIndex, out string selectedValue, out bool solvedFirstTry);
            telemetryManager?.RecordAnswerSelected(taskManager.CurrentTaskIndex, selectedValue, isCorrect);

            if (isCorrect)
            {
                _tasksCompleted++;
                _correctAnswers++;
                if (solvedFirstTry) _firstAttemptCorrect++;

                telemetryManager?.RecordTaskCompleted(solvedFirstTry);
                uiManager?.SetAnswerButtonsInteractable(false);

                if (_advanceCoroutine != null) StopCoroutine(_advanceCoroutine);
                _advanceCoroutine = StartCoroutine(AdvanceAfterDelay());
            }
        }

        public void OnHintButtonClicked()
        {
            if (!IsActivityRunning || taskManager == null) return;

            if (taskManager.TryUseHint(out _))
            {
                telemetryManager?.RecordHintUsed(taskManager.CurrentTaskIndex);
            }
        }

        public void OnBackToWorkButtonClicked()
        {
            if (!IsActivityRunning || backToWorkController == null) return;
            backToWorkController.PressBackToWork();
        }

        // --- ActivityManager Lifecycle ---

        protected override void HandleActivityStarted(ActivityDifficultyConfig config)
        {
            _tasksCompleted = 0;
            _correctAnswers = 0;
            _firstAttemptCorrect = 0;

            if (_advanceCoroutine != null)
            {
                StopCoroutine(_advanceCoroutine);
                _advanceCoroutine = null;
            }

            int totalTasks = config != null ? config.TotalTasks : 5;
            int level = config != null ? config.LevelNumber : 1;
            string label = config != null ? config.LevelLabel : "Level 1: Easy";

            uiManager?.ClearFeedback();
            uiManager?.ShowScreen(ActivityScreen.Gameplay);
            uiManager?.SetGameplayHeader(label, 0, totalTasks);

            telemetryManager?.BeginSession(level, totalTasks);
            backToWorkController?.ResetSession();
            distractionManager?.StartSession(config);
            taskManager?.InitializeTasks(config);
            taskManager?.PresentCurrentTask();
        }

        protected override void HandleActivityFinished()
        {
            distractionManager?.StopSession();

            ActivityDifficultyConfig cfg = ActiveConfig;
            int level = cfg != null ? cfg.LevelNumber : 1;
            int totalTasks = taskManager != null ? taskManager.TotalTasks : 5;
            int wrongAttempts = taskManager != null ? taskManager.WrongAttempts : 0;
            int hintsUsed = taskManager != null ? taskManager.HintsUsed : 0;
            int distractionsCount = distractionManager != null ? distractionManager.DistractionsTriggered : 0;
            int backToWorkCount = backToWorkController != null ? backToWorkController.UsesCount : 0;
            float avgRecovery = telemetryManager != null && telemetryManager.CurrentSession != null
                ? telemetryManager.CurrentSession.average_recovery_time
                : 0f;

            ActivityScoreBreakdown breakdown = scoreManager != null
                ? scoreManager.CalculateScore(
                    totalTasks,
                    _tasksCompleted,
                    _correctAnswers,
                    _firstAttemptCorrect,
                    wrongAttempts,
                    distractionsCount,
                    backToWorkCount,
                    avgRecovery,
                    hintsUsed)
                : default;

            LastScoreBreakdown = breakdown;

            string savedPath = telemetryManager != null
                ? telemetryManager.CompleteAndSaveSession(
                    breakdown.taskCompletionScore,
                    breakdown.attentionRecoveryScore,
                    breakdown.independenceScore,
                    breakdown.finalScore)
                : string.Empty;

            resultsManager?.ShowResults(
                level,
                breakdown,
                telemetryManager != null ? telemetryManager.CurrentSession : null,
                savedPath);

            uiManager?.ShowScreen(ActivityScreen.Results);
        }

        // --- Event Wiring ---

        private IEnumerator AdvanceAfterDelay()
        {
            if (taskAdvanceDelaySeconds > 0f)
            {
                yield return new WaitForSeconds(taskAdvanceDelaySeconds);
            }
            _advanceCoroutine = null;
            if (IsActivityRunning && taskManager != null)
            {
                taskManager.AdvanceToNextTask();
            }
        }

        private void StopGameplaySafely()
        {
            CancelActivity();
            if (_advanceCoroutine != null)
            {
                StopCoroutine(_advanceCoroutine);
                _advanceCoroutine = null;
            }
            distractionManager?.StopSession();
        }

        private void SubscribeEvents()
        {
            if (taskManager != null)
            {
                taskManager.OnTaskPresented += HandleTaskPresented;
                taskManager.OnSupportiveFeedback += HandleSupportiveFeedback;
                taskManager.OnHintsUpdated += HandleHintsUpdated;
                taskManager.OnAllTasksCompleted += FinishActivity;
            }
            if (distractionManager != null)
            {
                distractionManager.OnDistractionStarted += HandleDistractionStarted;
            }
            if (backToWorkController != null)
            {
                backToWorkController.OnBackToWorkRefocused += HandleBackToWorkRefocused;
                backToWorkController.OnCalmRefocusNote += HandleCalmRefocusNote;
            }
        }

        private void UnsubscribeEvents()
        {
            if (taskManager != null)
            {
                taskManager.OnTaskPresented -= HandleTaskPresented;
                taskManager.OnSupportiveFeedback -= HandleSupportiveFeedback;
                taskManager.OnHintsUpdated -= HandleHintsUpdated;
                taskManager.OnAllTasksCompleted -= FinishActivity;
            }
            if (distractionManager != null)
            {
                distractionManager.OnDistractionStarted -= HandleDistractionStarted;
            }
            if (backToWorkController != null)
            {
                backToWorkController.OnBackToWorkRefocused -= HandleBackToWorkRefocused;
                backToWorkController.OnCalmRefocusNote -= HandleCalmRefocusNote;
            }
        }

        private void HandleTaskPresented(ClassroomTask task, int index, int total)
        {
            uiManager?.DisplayTask(task, index, total);
            telemetryManager?.RecordTaskDisplayed(index, task != null ? task.promptText.Replace('\n', ' ') : string.Empty);
        }

        private void HandleSupportiveFeedback(string message, bool isPositive)
        {
            uiManager?.ShowSupportiveFeedback(message, isPositive);
        }

        private void HandleHintsUpdated(int remaining)
        {
            uiManager?.UpdateHintsDisplay(remaining);
        }

        private void HandleDistractionStarted(DistractionType type, string description)
        {
            telemetryManager?.RecordDistractionStarted(type, description);
        }

        private void HandleBackToWorkRefocused(DistractionType type, float recoverySeconds, string encouragement)
        {
            telemetryManager?.RecordBackToWorkPressed(type, recoverySeconds);
            uiManager?.ShowSupportiveFeedback($"{encouragement} (Back in {recoverySeconds:F1}s)", true);
        }

        private void HandleCalmRefocusNote(string note)
        {
            uiManager?.ShowSupportiveFeedback(note, true);
        }
    }
}
