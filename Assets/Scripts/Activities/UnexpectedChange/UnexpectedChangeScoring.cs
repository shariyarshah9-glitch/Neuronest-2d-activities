using System.Collections.Generic;
using NeuroNest.Scoring;

namespace NeuroNest.Activities.UnexpectedChange
{
    /// <summary>
    /// Provisional scoring model for Unexpected Change Day (Cognitive Flexibility):
    /// - Adaptation Accuracy: 45%
    /// - Calm Coping Strategy: 30%
    /// - Flexible First-Attempt Adaptation: 25%
    /// Marks unobserved sub-scores as N/A and re-normalizes weights cleanly via ScoringUtility.
    /// </summary>
    public static class UnexpectedChangeScoring
    {
        public const string ActivityId = "unexpected_change_day";
        public const string ActivityName = "Unexpected Change Day";

        public const double AdaptationWeight = 0.45;
        public const double CalmCopingWeight = 0.30;
        public const double FirstAttemptWeight = 0.25;

        public static ScoreResult CalculateResult(
            int changesCompleted,
            int totalTargetChanges,
            int correctAdaptationChoices,
            int totalAdaptationAttempts,
            int appropriateCopingChoices,
            int totalCopingAttempts,
            int firstAttemptSuccessCount,
            int hintsUsed,
            double averageResponseTimeSeconds)
        {
            var subScores = new List<SubScoreEntry>();

            // 1. Adaptation Accuracy (45%)
            if (totalAdaptationAttempts > 0)
            {
                double adaptPct = ((double)correctAdaptationChoices / totalAdaptationAttempts) * 100.0;
                subScores.Add(ScoringUtility.MakeApplicableSubScore(
                    "adaptation_accuracy",
                    "Adaptation Accuracy (45%)",
                    AdaptationWeight,
                    adaptPct,
                    $"{correctAdaptationChoices}/{totalAdaptationAttempts} Plan B choices accurate"));
            }
            else
            {
                subScores.Add(ScoringUtility.MakeNotApplicableSubScore(
                    "adaptation_accuracy",
                    "Adaptation Accuracy (45%)",
                    AdaptationWeight,
                    "No adaptation choices recorded during session"));
            }

            // 2. Calm Coping Strategy (30%)
            if (totalCopingAttempts > 0)
            {
                double copingPct = ((double)appropriateCopingChoices / totalCopingAttempts) * 100.0;
                subScores.Add(ScoringUtility.MakeApplicableSubScore(
                    "calm_coping_strategy",
                    "Calm Coping Strategy (30%)",
                    CalmCopingWeight,
                    copingPct,
                    $"{appropriateCopingChoices}/{totalCopingAttempts} coping choices calm & helpful"));
            }
            else
            {
                subScores.Add(ScoringUtility.MakeNotApplicableSubScore(
                    "calm_coping_strategy",
                    "Calm Coping Strategy (30%)",
                    CalmCopingWeight,
                    "No coping choices recorded during session"));
            }

            // 3. Flexible First-Attempt Adaptation (25%)
            if (changesCompleted > 0)
            {
                double firstTryPct = ((double)firstAttemptSuccessCount / changesCompleted) * 100.0;
                subScores.Add(ScoringUtility.MakeApplicableSubScore(
                    "flexible_first_attempt",
                    "Flexible First-Attempt Adaptation (25%)",
                    FirstAttemptWeight,
                    firstTryPct,
                    $"{firstAttemptSuccessCount}/{changesCompleted} changes solved calmly on 1st try"));
            }
            else
            {
                subScores.Add(ScoringUtility.MakeNotApplicableSubScore(
                    "flexible_first_attempt",
                    "Flexible First-Attempt Adaptation (25%)",
                    FirstAttemptWeight,
                    "No schedule changes completed"));
            }

            var rawMetrics = new List<RawMetricEntry>
            {
                ScoringUtility.MakeRaw("changes_completed", "Changes Completed", changesCompleted, "changes", $"{changesCompleted} / {totalTargetChanges}"),
                ScoringUtility.MakeRaw("correct_adaptation_choices", "Correct Plan B Choices", correctAdaptationChoices, "choices", $"{correctAdaptationChoices} ({totalAdaptationAttempts} tries)"),
                ScoringUtility.MakeRaw("appropriate_coping_choices", "Appropriate Coping Choices", appropriateCopingChoices, "choices", $"{appropriateCopingChoices} ({totalCopingAttempts} tries)"),
                ScoringUtility.MakeRaw("first_attempt_success", "First-Attempt Success", firstAttemptSuccessCount, "changes"),
                ScoringUtility.MakeRaw("hints_used", "Hints Used", hintsUsed, "hints"),
                ScoringUtility.MakeRaw(
                    "average_response_time",
                    "Average Response Time",
                    averageResponseTimeSeconds,
                    "s",
                    (totalCopingAttempts + totalAdaptationAttempts) > 0 ? $"{averageResponseTimeSeconds:F2} s" : "N/A")
            };

            return ScoringUtility.BuildWeightedResult(
                ActivityId,
                ActivityName,
                subScores,
                rawMetrics,
                "Provisional Weights: Adaptation Accuracy (45%) + Calm Coping Strategy (30%) + Flexible First-Attempt Adaptation (25%); unobserved dimensions marked N/A and re-normalized.",
                ScoringUtility.DefaultPrototypeDisclaimer);
        }
    }
}
