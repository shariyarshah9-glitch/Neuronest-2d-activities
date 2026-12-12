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

        public static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static double Clamp0To100(double value)
        {
            if (!IsFinite(value)) return 0.0;
            if (value < 0.0) return 0.0;
            if (value > 100.0) return 100.0;
            return value;
        }

        public static RawMetricEntry MakeRaw(string key, string label, double value, string unit = "", string displayValue = null)
        {
            bool finite = IsFinite(value);
            if (!finite)
            {
                Debug.LogWarning($"[ScoringUtility] Non-finite raw metric value encountered for '{key}'. Sanitized to 0.");
            }

            double safeValue = finite ? Math.Round(value, 3) : 0.0;
            string safeUnit = unit ?? string.Empty;
            string resolvedDisplay = !string.IsNullOrEmpty(displayValue)
                ? displayValue
                : (finite ? $"{Math.Round(safeValue, 2)} {safeUnit}".Trim() : "Invalid");

            return new RawMetricEntry
            {
                key = key ?? string.Empty,
                label = label ?? string.Empty,
                value = safeValue,
                unit = safeUnit,
                displayValue = resolvedDisplay
            };
        }

        public static SubScoreEntry MakeApplicableSubScore(string key, string label, double weight, double score0To100, string note = "")
        {
            double safeWeight = IsFinite(weight) ? Math.Round(Math.Max(0.0, weight), 3) : 0.0;
            if (!IsFinite(weight))
            {
                Debug.LogWarning($"[ScoringUtility] Non-finite weight encountered for '{key}'. Sanitized to 0.");
            }

            if (!IsFinite(score0To100))
            {
                Debug.LogWarning($"[ScoringUtility] Non-finite sub-score encountered for '{key}'. Marked as N/A.");
                return MakeNotApplicableSubScore(key, label, safeWeight, "Invalid numeric input (NaN/Infinity)");
            }

            double clamped = Math.Round(Clamp0To100(score0To100), 1);
            return new SubScoreEntry
            {
                key = key ?? string.Empty,
                label = label ?? string.Empty,
                weight = safeWeight,
                isApplicable = true,
                score = clamped,
                displayValue = $"{clamped:F1} / 100",
                note = note ?? string.Empty
            };
        }

        public static SubScoreEntry MakeNotApplicableSubScore(string key, string label, double weight, string reason)
        {
            double safeWeight = IsFinite(weight) ? Math.Round(Math.Max(0.0, weight), 3) : 0.0;
            if (!IsFinite(weight))
            {
                Debug.LogWarning($"[ScoringUtility] Non-finite weight encountered for N/A sub-score '{key}'. Sanitized to 0.");
            }

            return new SubScoreEntry
            {
                key = key ?? string.Empty,
                label = label ?? string.Empty,
                weight = safeWeight,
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
            var sanitizedSubScores = new List<SubScoreEntry>();
            var sanitizedRawMetrics = new List<RawMetricEntry>();

            if (subScores != null)
            {
                for (int i = 0; i < subScores.Count; i++)
                {
                    SubScoreEntry entry = subScores[i];

                    bool weightValid = IsFinite(entry.weight) && entry.weight > 0.0;
                    bool scoreValid = IsFinite(entry.score);

                    if (entry.isApplicable && (!weightValid || !scoreValid))
                    {
                        if (!IsFinite(entry.weight) || !scoreValid)
                        {
                            Debug.LogWarning(
                                $"[ScoringUtility] Ignoring sub-score '{entry.key}' due to invalid numeric input (weight={entry.weight}, score={entry.score}).");
                        }

                        sanitizedSubScores.Add(new SubScoreEntry
                        {
                            key = entry.key ?? string.Empty,
                            label = entry.label ?? string.Empty,
                            weight = IsFinite(entry.weight) ? Math.Round(Math.Max(0.0, entry.weight), 3) : 0.0,
                            isApplicable = false,
                            score = 0.0,
                            displayValue = "N/A",
                            note = string.IsNullOrEmpty(entry.note) ? "Invalid or zero-weight sub-score excluded" : entry.note
                        });
                        continue;
                    }

                    sanitizedSubScores.Add(entry);
                    if (entry.isApplicable && weightValid && scoreValid)
                    {
                        applicableWeightSum += entry.weight;
                    }
                }

                if (IsFinite(applicableWeightSum) && applicableWeightSum > 0.0001)
                {
                    for (int i = 0; i < sanitizedSubScores.Count; i++)
                    {
                        SubScoreEntry entry = sanitizedSubScores[i];
                        if (entry.isApplicable && IsFinite(entry.weight) && entry.weight > 0.0 && IsFinite(entry.score))
                        {
                            double normalizedWeight = entry.weight / applicableWeightSum;
                            double clampedSub = Clamp0To100(entry.score);
                            weightedSum += clampedSub * normalizedWeight;
                        }
                    }
                }
            }

            if (rawMetrics != null)
            {
                for (int i = 0; i < rawMetrics.Count; i++)
                {
                    RawMetricEntry raw = rawMetrics[i];

                    if (!IsFinite(raw.value))
                    {
                        Debug.LogWarning($"[ScoringUtility] Sanitizing non-finite raw metric '{raw.key}' inside BuildWeightedResult.");
                        sanitizedRawMetrics.Add(new RawMetricEntry
                        {
                            key = raw.key ?? string.Empty,
                            label = raw.label ?? string.Empty,
                            value = 0.0,
                            unit = raw.unit ?? string.Empty,
                            displayValue = "Invalid"
                        });
                    }
                    else
                    {
                        sanitizedRawMetrics.Add(raw);
                    }
                }
            }

            bool hasApplicable = IsFinite(applicableWeightSum)
                                 && applicableWeightSum > 0.0001
                                 && IsFinite(weightedSum);
            double finalScore = hasApplicable ? Math.Round(Clamp0To100(weightedSum), 1) : 0.0;

            return new ScoreResult
            {
                activityId = activityId ?? string.Empty,
                activityName = activityName ?? string.Empty,
                hasApplicableScore = hasApplicable,
                finalScore = finalScore,
                displayFinalScore = hasApplicable ? $"{finalScore:F1} / 100" : "N/A",
                formulaSummary = formulaSummary ?? string.Empty,
                prototypeDisclaimer = string.IsNullOrEmpty(disclaimer) ? DefaultPrototypeDisclaimer : disclaimer,
                subScores = sanitizedSubScores,
                rawMetrics = sanitizedRawMetrics
            };
        }
    }
}
