using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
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

        private static readonly Regex EmailPiiRegex = new Regex(
            @"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}",
            RegexOptions.Compiled);

        private static readonly Regex KeyValuePiiRegex = new Regex(
            @"\b(child[\s_-]?name|student[\s_-]?name|patient[\s_-]?name|parent[\s_-]?name|guardian[\s_-]?name|full[\s_-]?name|first[\s_-]?name|last[\s_-]?name|name|email|phone|mobile|dob|date[\s_-]?of[\s_-]?birth|address|cnic|ssn)\b\s*([:=])\s*([^,;|\r\n]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private SessionTelemetryEnvelope _envelope;
        private float _sessionStartTime;
        private bool _isSessionActive;
        private bool _isSessionCompleted;

        public SessionTelemetryEnvelope CurrentEnvelope => _envelope;
        public string LastSavedFilePath { get; private set; }
        public bool IsSessionActive => _isSessionActive;
        public bool IsSessionCompleted => _isSessionCompleted;
        public bool LastSaveSucceeded { get; private set; }
        public string LastSaveError { get; private set; }
        public bool HasUnsavedCompletedSession => _envelope != null && _isSessionCompleted && !LastSaveSucceeded;

        public void BeginSession(string activityId, string activityName, int level, string scoringNote = "")
        {
            if (_isSessionActive)
            {
                Debug.LogWarning(
                    $"[NeuroNest TelemetryService] BeginSession ignored because session '{_envelope?.session_id}' is already active. Complete or cancel it before starting a new session.");
                return;
            }

            _sessionStartTime = Time.realtimeSinceStartup;
            _isSessionActive = true;
            _isSessionCompleted = false;
            LastSavedFilePath = string.Empty;
            LastSaveSucceeded = false;
            LastSaveError = string.Empty;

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
            if (!_isSessionActive || _envelope == null || string.IsNullOrEmpty(key)) return;

            bool finite = ScoringUtility.IsFinite(value);
            if (!finite)
            {
                Debug.LogWarning($"[NeuroNest TelemetryService] Non-finite metric value encountered for '{key}'. Sanitized to 0.");
            }

            double rounded = finite ? Math.Round(value, 3) : 0.0;
            string safeUnit = unit ?? string.Empty;
            string display = !string.IsNullOrEmpty(displayValue)
                ? displayValue
                : (finite ? $"{Math.Round(rounded, 2)} {safeUnit}".Trim() : "Invalid");

            for (int i = 0; i < _envelope.summary_metrics.Count; i++)
            {
                if (_envelope.summary_metrics[i].key == key)
                {
                    _envelope.summary_metrics[i].label = label ?? string.Empty;
                    _envelope.summary_metrics[i].value = rounded;
                    _envelope.summary_metrics[i].unit = safeUnit;
                    _envelope.summary_metrics[i].display_value = display;
                    return;
                }
            }

            _envelope.summary_metrics.Add(new TelemetryMetricEntry
            {
                key = key,
                label = label ?? string.Empty,
                value = rounded,
                unit = safeUnit,
                display_value = display
            });
        }

        public void ImportRawMetrics(IReadOnlyList<RawMetricEntry> rawMetrics)
        {
            if (!_isSessionActive || _envelope == null || rawMetrics == null) return;

            for (int i = 0; i < rawMetrics.Count; i++)
            {
                RawMetricEntry m = rawMetrics[i];
                SetMetric(m.key, m.label, m.value, m.unit, m.displayValue);
            }
        }

        public void RecordEvent(string eventType, string detail)
        {
            if (!_isSessionActive || _envelope == null) return;

            double elapsed = Math.Max(0.0, Math.Round(Time.realtimeSinceStartup - _sessionStartTime, 2));
            _envelope.events.Add(new TelemetryEventEntry
            {
                event_type = string.IsNullOrWhiteSpace(eventType) ? "unspecified_event" : eventType,
                timestamp_utc = DateTime.UtcNow.ToString("o"),
                elapsed_seconds = elapsed,
                detail = SanitizeDetail(detail)
            });
        }

        public static string SanitizeDetail(string detail)
        {
            if (string.IsNullOrEmpty(detail)) return string.Empty;

            string sanitized = KeyValuePiiRegex.Replace(detail, "$1$2[REDACTED_PII]");
            sanitized = EmailPiiRegex.Replace(sanitized, "[REDACTED_EMAIL]");
            return sanitized;
        }

        public string CompleteAndSaveSession(ScoreResult scoreResult, bool cancelled = false)
        {
            if (_envelope == null)
            {
                Debug.LogWarning("[NeuroNest TelemetryService] CompleteAndSaveSession ignored because no session has been started.");
                return string.Empty;
            }

            if (_isSessionCompleted || !_isSessionActive)
            {
                Debug.LogWarning(
                    $"[NeuroNest TelemetryService] CompleteAndSaveSession ignored because session '{_envelope.session_id}' has already been completed.");
                return string.Empty;
            }

            _envelope.completed_at_utc = DateTime.UtcNow.ToString("o");
            _envelope.was_cancelled = cancelled;

            if (scoreResult != null)
            {
                bool hasValidScore = scoreResult.hasApplicableScore && ScoringUtility.IsFinite(scoreResult.finalScore);
                _envelope.has_applicable_score = hasValidScore;
                _envelope.final_score = hasValidScore ? Math.Round(scoreResult.finalScore, 1) : 0.0;
                _envelope.display_final_score = !string.IsNullOrEmpty(scoreResult.displayFinalScore)
                    ? scoreResult.displayFinalScore
                    : (hasValidScore ? $"{_envelope.final_score:F1} / 100" : "N/A");
                _envelope.scoring_note = string.IsNullOrEmpty(scoreResult.prototypeDisclaimer)
                    ? ScoringUtility.DefaultPrototypeDisclaimer
                    : scoreResult.prototypeDisclaimer;

                _envelope.sub_scores = scoreResult.subScores != null
                    ? new List<SubScoreEntry>(scoreResult.subScores)
                    : new List<SubScoreEntry>();
                ImportRawMetrics(scoreResult.rawMetrics);
            }
            else
            {
                _envelope.has_applicable_score = false;
                _envelope.final_score = 0.0;
                _envelope.display_final_score = "N/A";
                _envelope.sub_scores = new List<SubScoreEntry>();
            }

            RecordEvent(cancelled ? "activity_cancelled" : "activity_completed", $"score={_envelope.display_final_score}");

            _isSessionActive = false;
            _isSessionCompleted = true;

            return SaveJsonToDisk();
        }

        public string RetrySaveCompletedSession()
        {
            if (_envelope == null)
            {
                Debug.LogWarning("[NeuroNest TelemetryService] RetrySaveCompletedSession ignored because no session exists.");
                return string.Empty;
            }

            if (!_isSessionCompleted || _isSessionActive)
            {
                Debug.LogWarning("[NeuroNest TelemetryService] RetrySaveCompletedSession ignored because the current session has not been completed yet.");
                return string.Empty;
            }

            if (LastSaveSucceeded)
            {
                return LastSavedFilePath ?? string.Empty;
            }

            return SaveJsonToDisk();
        }

        private string SaveJsonToDisk()
        {
            LastSaveSucceeded = false;
            LastSaveError = string.Empty;

            try
            {
                string folder = string.IsNullOrWhiteSpace(outputFolderName) ? "NeuroNestTelemetry" : outputFolderName.Trim();
                string directory = Path.Combine(Application.persistentDataPath, folder);
                Directory.CreateDirectory(directory);

                string fullPath = Path.Combine(directory, $"session_{_envelope.session_id}.json");
                string json = JsonUtility.ToJson(_envelope, true);
                File.WriteAllText(fullPath, json);

                string latestPath = Path.Combine(directory, "latest_session_v2.json");
                File.WriteAllText(latestPath, json);

                LastSavedFilePath = fullPath;
                LastSaveSucceeded = true;
                Debug.Log($"[NeuroNest TelemetryService] Session JSON saved to: {fullPath}");
                return fullPath;
            }
            catch (Exception ex)
            {
                LastSaveSucceeded = false;
                LastSaveError = ex.Message;
                LastSavedFilePath = string.Empty;
                Debug.LogWarning($"[NeuroNest TelemetryService] Failed to write session JSON: {ex.Message}");
                return string.Empty;
            }
        }
    }
}
