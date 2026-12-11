using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeuroNest.Scoring
{
    /// <summary>
    /// Preserves a raw behavioral measurement separately from derived prototype sub-scores.
    /// </summary>
    [Serializable]
    public struct RawMetricEntry
    {
        public string key;
        public string label;
        public double value;
        public string unit;
        public string displayValue;
    }

    /// <summary>
    /// Individual weighted sub-score component. Supports explicit N/A status (isApplicable = false)
    /// when a condition could not be evaluated (e.g., 0 distractions occurred during a session).
    /// </summary>
    [Serializable]
    public struct SubScoreEntry
    {
        public string key;
        public string label;
        public double weight;
        public bool isApplicable;
        public double score;
        public string displayValue;
        public string note;
    }

    /// <summary>
    /// Flexible output produced by any activity-specific scoring strategy.
    /// All prototype scores are initial settings and require psychologist review and pilot validation.
    /// </summary>
    [Serializable]
    public class ScoreResult
    {
        public string activityId;
        public string activityName;
        public bool hasApplicableScore;
        public double finalScore;
        public string displayFinalScore;
        public string formulaSummary;
        public string prototypeDisclaimer =
            "Prototype scores use initial configurable weights and require psychologist review and pilot validation before clinical interpretation.";

        public List<SubScoreEntry> subScores = new List<SubScoreEntry>();
        public List<RawMetricEntry> rawMetrics = new List<RawMetricEntry>();
    }

    /// <summary>
    /// Strategy contract allowing each NeuroNest 2D activity to define its own domain-appropriate
    /// evaluation rules, weights, N/A handling, and raw metric preservation.
    /// </summary>
    public interface IScoringStrategy
    {
        string StrategyId { get; }
        ScoreResult Evaluate(IReadOnlyList<RawMetricEntry> rawMetrics);
    }

    /// <summary>
    /// Shared helper utilities for building normalized prototype ScoreResults cleanly
    /// while skipping N/A sub-scores rather than inflating or penalizing unobserved events.
    /// </summary>
    public static class ScoringUtility
    {
        public const string DefaultPrototypeDisclaimer =
            "Initial prototype weights are not clinically validated and require psychologist review and pilot validation.";

        public static RawMetricEntry MakeRaw(string key, string label, double value, string unit = "", string displayValue = null)
        {
            return new RawMetricEntry
            {
                key = key,
                label = label,
                value = Math.Round(value, 3),
                unit = unit ?? string.Empty,
                displayValue = string.IsNullOrEmpty(displayValue) ? $"{Math.Round(value, 2)} {unit}".Trim() : displayValue
            };
        }

        public static SubScoreEntry MakeApplicableSubScore(string key, string label, double weight, double score0To100, string note = "")
        {
            double clamped = Math.Round(Mathf.Clamp((float)score0To100, 0f, 100f), 1);
            return new SubScoreEntry
            {
                key = key,
                label = label,
                weight = Math.Round(Math.Max(0.0, weight), 3),
                isApplicable = true,
                score = clamped,
                displayValue = $"{clamped:F1} / 100",
                note = note ?? string.Empty
            };
        }

        public static SubScoreEntry MakeNotApplicableSubScore(string key, string label, double weight, string reason)
        {
            return new SubScoreEntry
            {
                key = key,
                label = label,
                weight = Math.Round(Math.Max(0.0, weight), 3),
                isApplicable = false,
                score = 0.0,
                displayValue = "N/A",
                note = reason ?? "Not observed during session"
            };
        }

        /// <summary>
        /// Computes a 0-100 weighted composite across only applicable sub-scores (re-normalizing
        /// weights when one or more sub-scores are marked N/A). Returns N/A if none apply.
        /// </summary>
        public static ScoreResult BuildWeightedResult(
            string activityId,
            string activityName,
            List<SubScoreEntry> subScores,
            List<RawMetricEntry> rawMetrics,
            string formulaSummary,
            string disclaimer = null)
        {
            double applicableWeightSum = 0.0;
            double weightedSum = 0.0;

            if (subScores != null)
            {
                for (int i = 0; i < subScores.Count; i++)
                {
                    if (subScores[i].isApplicable && subScores[i].weight > 0.0)
                    {
                        applicableWeightSum += subScores[i].weight;
                    }
                }

                if (applicableWeightSum > 0.0001)
                {
                    for (int i = 0; i < subScores.Count; i++)
                    {
                        if (subScores[i].isApplicable && subScores[i].weight > 0.0)
                        {
                            double normalizedWeight = subScores[i].weight / applicableWeightSum;
                            weightedSum += subScores[i].score * normalizedWeight;
                        }
                    }
                }
            }

            bool hasApplicable = applicableWeightSum > 0.0001;
            double finalScore = hasApplicable ? Math.Round(Mathf.Clamp((float)weightedSum, 0f, 100f), 1) : 0.0;

            return new ScoreResult
            {
                activityId = activityId ?? string.Empty,
                activityName = activityName ?? string.Empty,
                hasApplicableScore = hasApplicable,
                finalScore = finalScore,
                displayFinalScore = hasApplicable ? $"{finalScore:F1} / 100" : "N/A",
                formulaSummary = formulaSummary ?? string.Empty,
                prototypeDisclaimer = string.IsNullOrEmpty(disclaimer) ? DefaultPrototypeDisclaimer : disclaimer,
                subScores = subScores ?? new List<SubScoreEntry>(),
                rawMetrics = rawMetrics ?? new List<RawMetricEntry>()
            };
        }
    }
}
