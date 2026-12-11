using System;
using UnityEngine;

namespace NeuroNest.Scoring
{
    /// <summary>
    /// Snapshot holding both raw behavioral measurements and weighted prototype scores.
    /// Prototype weights are configurable and require psychologist review and pilot validation.
    /// </summary>
    [Serializable]
    public struct ActivityScoreBreakdown
    {
        // Raw measurements (always preserved separately)
        public int totalTasks;
        public int tasksCompleted;
        public int correctAnswers;
        public int firstAttemptCorrect;
        public int wrongAttempts;
        public int distractionsEncountered;
        public int backToWorkUses;
        public float averageRecoveryTime;
        public int hintsUsed;

        // Weighted sub-scores (0 - 100 each)
        public float taskCompletionScore;
        public float attentionRecoveryScore;
        public float independenceScore;

        // Weighted Final Score (0 - 100)
        public float finalScore;
    }

    /// <summary>
    /// Configurable prototype scoring engine for NeuroNest 2D tablet activities.
    /// Initial prototype weights: 40% Task Completion, 35% Attention Recovery, 25% Independence.
    /// Not claimed to be clinically validated; intended for pilot calibration with psychologists.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        [Header("Configurable Prototype Weights (Must Sum to 1.0)")]
        [Range(0f, 1f)] [SerializeField] private float taskCompletionWeight = 0.40f;
        [Range(0f, 1f)] [SerializeField] private float attentionRecoveryWeight = 0.35f;
        [Range(0f, 1f)] [SerializeField] private float independenceWeight = 0.25f;

        [Header("Prototype Calibration Parameters")]
        [Tooltip("Target recovery latency (seconds) considered optimal for initial prototype scaling.")]
        [SerializeField] [Min(0.5f)] private float idealRecoverySeconds = 2.0f;
        [Tooltip("Latency (seconds) at which time-bonus reaches zero while still rewarding recovery action.")]
        [SerializeField] [Min(2f)] private float maxScoredRecoverySeconds = 12.0f;
        [Tooltip("Points deducted from Independence sub-score per hint used.")]
        [SerializeField] [Min(0f)] private float hintPenaltyPoints = 15f;
        [Tooltip("Points deducted from Independence sub-score per extra wrong attempt.")]
        [SerializeField] [Min(0f)] private float retryPenaltyPoints = 8f;

        public float TaskCompletionWeight => taskCompletionWeight;
        public float AttentionRecoveryWeight => attentionRecoveryWeight;
        public float IndependenceWeight => independenceWeight;

        /// <summary>
        /// Computes normalized 0-100 sub-scores and final weighted score while preserving all raw metrics.
        /// </summary>
        public ActivityScoreBreakdown CalculateScore(
            int totalTasks,
            int tasksCompleted,
            int correctAnswers,
            int firstAttemptCorrect,
            int wrongAttempts,
            int distractionsEncountered,
            int backToWorkUses,
            float averageRecoveryTime,
            int hintsUsed)
        {
            float safeTotal = Mathf.Max(1, totalTasks);

            // 1. Task completion & first-try accuracy (0 - 100)
            float completionRatio = Mathf.Clamp01(tasksCompleted / safeTotal);
            float firstTryRatio = Mathf.Clamp01(firstAttemptCorrect / safeTotal);
            float taskScore = Mathf.Clamp((completionRatio * 70f) + (firstTryRatio * 30f), 0f, 100f);

            // 2. Attention recovery (0 - 100)
            float recoveryScore;
            if (distractionsEncountered <= 0)
            {
                recoveryScore = 100f;
            }
            else
            {
                float backToWorkRate = Mathf.Clamp01((float)backToWorkUses / distractionsEncountered);
                float speedScore = 0f;
                if (backToWorkUses > 0)
                {
                    float t = Mathf.InverseLerp(maxScoredRecoverySeconds, idealRecoverySeconds, averageRecoveryTime);
                    speedScore = Mathf.Clamp01(t) * 100f;
                }
                recoveryScore = Mathf.Clamp((backToWorkRate * 60f) + (speedScore * 40f), 0f, 100f);
            }

            // 3. Independent performance (0 - 100)
            float penalty = (hintsUsed * hintPenaltyPoints) + (wrongAttempts * retryPenaltyPoints);
            float independenceScore = Mathf.Clamp(100f - penalty, 0f, 100f);

            // Normalize weights safely in case inspector values were adjusted
            float weightSum = taskCompletionWeight + attentionRecoveryWeight + independenceWeight;
            if (weightSum <= 0.001f) weightSum = 1f;

            float wTask = taskCompletionWeight / weightSum;
            float wRec = attentionRecoveryWeight / weightSum;
            float wInd = independenceWeight / weightSum;

            float finalScore = Mathf.Clamp(
                (taskScore * wTask) + (recoveryScore * wRec) + (independenceScore * wInd),
                0f,
                100f);

            return new ActivityScoreBreakdown
            {
                totalTasks = totalTasks,
                tasksCompleted = tasksCompleted,
                correctAnswers = correctAnswers,
                firstAttemptCorrect = firstAttemptCorrect,
                wrongAttempts = wrongAttempts,
                distractionsEncountered = distractionsEncountered,
                backToWorkUses = backToWorkUses,
                averageRecoveryTime = averageRecoveryTime,
                hintsUsed = hintsUsed,
                taskCompletionScore = (float)Math.Round(taskScore, 1),
                attentionRecoveryScore = (float)Math.Round(recoveryScore, 1),
                independenceScore = (float)Math.Round(independenceScore, 1),
                finalScore = (float)Math.Round(finalScore, 1)
            };
        }
    }
}
