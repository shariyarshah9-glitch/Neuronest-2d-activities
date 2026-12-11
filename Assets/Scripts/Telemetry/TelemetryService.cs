using System;
using System.Collections.Generic;
using System.IO;
using NeuroNest.Scoring;
using UnityEngine;

namespace NeuroNest.Telemetry
{
    /// <summary>
    /// Reusable, activity-agnostic telemetry recorder that maintains a privacy-safe
    /// SessionTelemetryEnvelope, logs arbitrary events and metrics, and writes JSON locally.
    /// </summary>
    public class TelemetryService : MonoBehaviour
    {
        [SerializeField] private string outputFolderName = "NeuroNestTelemetry";

        private SessionTelemetryEnvelope _envelope;
        private float _sessionStartTime;

        public SessionTelemetryEnvelope CurrentEnvelope => _envelope;
        public string LastSavedFilePath { get; private set; }

        public void BeginSession(string activityId, string activityName, int level, string scoringNote = "")
        {
            _sessionStartTime = Time.realtimeSinceStartup;
            LastSavedFilePath = string.Empty;

            _envelope = new SessionTelemetryEnvelope
            {
                session_id = Guid.NewGuid().ToString("N"),
                activity_id = activityId ?? string.Empty,
                activity_name = activityName ?? string.Empty,
                level = level,
                started_at_utc = DateTime.UtcNow.ToString("o"),
                was_cancelled = false,
                scoring_note = string.IsNullOrEmpty(scoringNote)
                    ? ScoringUtility.DefaultPrototypeDisclaimer
                    : scoringNote
            };

            RecordEvent("activity_started", $"activity={activityId}, level={level}");
        }

        public void SetMetric(string key, string label, double value, string unit = "", string displayValue = null)
        {
            if (_envelope == null || string.IsNullOrEmpty(key)) return;

            double rounded = Math.Round(value, 3);
            string display = string.IsNullOrEmpty(displayValue)
                ? $"{Math.Round(value, 2)} {unit}".Trim()
                : displayValue;

            for (int i = 0; i < _envelope.summary_metrics.Count; i++)
            {
                if (_envelope.summary_metrics[i].key == key)
                {
                    _envelope.summary_metrics[i].label = label;
                    _envelope.summary_metrics[i].value = rounded;
                    _envelope.summary_metrics[i].unit = unit ?? string.Empty;
                    _envelope.summary_metrics[i].display_value = display;
                    return;
                }
            }

            _envelope.summary_metrics.Add(new TelemetryMetricEntry
            {
                key = key,
                label = label,
                value = rounded,
                unit = unit ?? string.Empty,
                display_value = display
            });
        }

        public void ImportRawMetrics(IReadOnlyList<RawMetricEntry> rawMetrics)
        {
            if (_envelope == null || rawMetrics == null) return;

            for (int i = 0; i < rawMetrics.Count; i++)
            {
                RawMetricEntry m = rawMetrics[i];
                SetMetric(m.key, m.label, m.value, m.unit, m.displayValue);
            }
        }

        public void RecordEvent(string eventType, string detail)
        {
            if (_envelope == null) return;

            double elapsed = Math.Max(0.0, Math.Round(Time.realtimeSinceStartup - _sessionStartTime, 2));
            _envelope.events.Add(new TelemetryEventEntry
            {
                event_type = eventType,
                timestamp_utc = DateTime.UtcNow.ToString("o"),
                elapsed_seconds = elapsed,
                detail = detail ?? string.Empty
            });
        }

        public string CompleteAndSaveSession(ScoreResult scoreResult, bool cancelled = false)
        {
            if (_envelope == null) return string.Empty;

            _envelope.completed_at_utc = DateTime.UtcNow.ToString("o");
            _envelope.was_cancelled = cancelled;

            if (scoreResult != null)
            {
                _envelope.has_applicable_score = scoreResult.hasApplicableScore;
                _envelope.final_score = scoreResult.finalScore;
                _envelope.display_final_score = scoreResult.displayFinalScore;
                _envelope.scoring_note = scoreResult.prototypeDisclaimer;
                _envelope.sub_scores = new List<SubScoreEntry>(scoreResult.subScores);
                ImportRawMetrics(scoreResult.rawMetrics);
            }
            else
            {
                _envelope.has_applicable_score = false;
                _envelope.final_score = 0.0;
                _envelope.display_final_score = "N/A";
            }

            RecordEvent(cancelled ? "activity_cancelled" : "activity_completed", $"score={_envelope.display_final_score}");
            return SaveJsonToDisk();
        }

        private string SaveJsonToDisk()
        {
            try
            {
                string directory = Path.Combine(Application.persistentDataPath, outputFolderName);
                Directory.CreateDirectory(directory);

                string fullPath = Path.Combine(directory, $"session_{_envelope.session_id}.json");
                string json = JsonUtility.ToJson(_envelope, true);
                File.WriteAllText(fullPath, json);

                string latestPath = Path.Combine(directory, "latest_session_v2.json");
                File.WriteAllText(latestPath, json);

                LastSavedFilePath = fullPath;
                Debug.Log($"[NeuroNest TelemetryService] Session JSON saved to: {fullPath}");
                return fullPath;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[NeuroNest TelemetryService] Failed to write session JSON: {ex.Message}");
                return string.Empty;
            }
        }
    }
}
