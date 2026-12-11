using NeuroNest.Scoring;
using NeuroNest.Telemetry;
using UnityEngine;
using UnityEngine.UI;

namespace NeuroNest.UI
{
    /// <summary>
    /// Populates the Results Screen with clear, supportive child-friendly metrics
    /// and psychologist-ready prototype sub-scores and JSON export location.
    /// </summary>
    public class ResultsManager : MonoBehaviour
    {
        [Header("Primary Results Display")]
        [SerializeField] private Text headlineText;
        [SerializeField] private Text finalScoreText;
        [SerializeField] private Text correctAnswersText;
        [SerializeField] private Text distractionsText;
        [SerializeField] private Text averageRecoveryTimeText;
        [SerializeField] private Text hintsUsedText;
        [SerializeField] private Text independenceScoreText;

        [Header("Prototype Transparency & Export Info")]
        [SerializeField] private Text telemetryPathText;
        [SerializeField] private Text prototypeDisclaimerText;

        public void ShowResults(
            int level,
            ActivityScoreBreakdown breakdown,
            SessionTelemetryData telemetry,
            string savedJsonPath)
        {
            if (headlineText != null)
            {
                headlineText.text = $"Great Effort! Level {level} Complete";
            }

            if (finalScoreText != null)
            {
                finalScoreText.text = $"{breakdown.finalScore:F1} / 100";
            }

            if (correctAnswersText != null)
            {
                correctAnswersText.text = $"{breakdown.correctAnswers} / {breakdown.totalTasks}";
            }

            if (distractionsText != null)
            {
                if (telemetry != null)
                {
                    distractionsText.text =
                        $"{breakdown.distractionsEncountered}  (A:{telemetry.auditory_distractions} V:{telemetry.visual_distractions} S:{telemetry.social_distractions} E:{telemetry.environmental_distractions})";
                }
                else
                {
                    distractionsText.text = $"{breakdown.distractionsEncountered}";
                }
            }

            if (averageRecoveryTimeText != null)
            {
                averageRecoveryTimeText.text = breakdown.backToWorkUses > 0
                    ? $"{breakdown.averageRecoveryTime:F2} s ({breakdown.backToWorkUses} uses)"
                    : "No recovery needed (0 s)";
            }

            if (hintsUsedText != null)
            {
                hintsUsedText.text = $"{breakdown.hintsUsed}";
            }

            if (independenceScoreText != null)
            {
                independenceScoreText.text = $"{breakdown.independenceScore:F1} / 100";
            }

            if (telemetryPathText != null)
            {
                telemetryPathText.text = string.IsNullOrEmpty(savedJsonPath)
                    ? "Session JSON saved in Application.persistentDataPath/NeuroNestTelemetry"
                    : $"Saved JSON: {savedJsonPath}";
            }

            if (prototypeDisclaimerText != null)
            {
                prototypeDisclaimerText.text =
                    $"Prototype Weights: Task {breakdown.taskCompletionScore:F0}% (x40%) | Recovery {breakdown.attentionRecoveryScore:F0}% (x35%) | Independence {breakdown.independenceScore:F0}% (x25%). Initial prototype weights require psychologist review and pilot validation.";
            }
        }
    }
}
