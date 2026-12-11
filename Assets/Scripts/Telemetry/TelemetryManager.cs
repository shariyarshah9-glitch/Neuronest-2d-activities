using System;
using System.Collections.Generic;
using System.IO;
using NeuroNest.Core;
using UnityEngine;

namespace NeuroNest.Telemetry
{
    /// <summary>
    /// Individual gameplay event entry captured in structured JSON telemetry.
    /// Contains zero personal child identifiers.
    /// </summary>
    [Serializable]
    public class TelemetryEventRecord
    {
        public string event_type;
        public string timestamp_utc;
        public float elapsed_seconds;
        public string detail;
    }

    /// <summary>
    /// Privacy-safe session telemetry payload exported for NeuroNest clinical integration.
    /// </summary>
    [Serializable]
    public class SessionTelemetryData
    {
        public string session_id;
        public string activity;
        public int level;
        public string started_at_utc;
        public string completed_at_utc;
        public int tasks_completed;
        public int total_tasks;
        public int correct_answers;
        public int first_attempt_correct;
        public int distractions;
        public int auditory_distractions;
        public int visual_distractions;
        public int social_distractions;
        public int environmental_distractions;
        public int back_to_work_uses;
        public float average_recovery_time;
        public int hints_used;
        public float task_completion_score;
        public float attention_recovery_score;
        public float independence_score;
        public float final_score;
        public string scoring_note;
        public List<TelemetryEventRecord> events = new List<TelemetryEventRecord>();
    }

    /// <summary>
    /// Reusable NeuroNest telemetry recorder that tracks clinical gameplay events,
    /// computes recovery durations, and persists privacy-safe JSON locally.
    /// </summary>
    public class TelemetryManager : MonoBehaviour
    {
        [SerializeField] private string activityName = "Classroom Distraction Desk";
        [SerializeField] private string outputFolderName = "NeuroNestTelemetry";

        private SessionTelemetryData _currentSession;
        private float _sessionStartTime;
        private readonly List<float> _recoveryTimes = new List<float>();

        public string LastSavedFilePath { get; private set; }
        public SessionTelemetryData CurrentSession => _currentSession;
        public IReadOnlyList<float> RecoveryTimes => _recoveryTimes;

        public void BeginSession(int level, int totalTasks)
        {
            _sessionStartTime = Time.realtimeSinceStartup;
            _recoveryTimes.Clear();
            LastSavedFilePath = string.Empty;

            _currentSession = new SessionTelemetryData
            {
                session_id = Guid.NewGuid().ToString("N"),
                activity = activityName,
                level = level,
                started_at_utc = DateTime.UtcNow.ToString("o"),
                total_tasks = totalTasks,
                scoring_note = "Initial unvalidated prototype weights (40% task, 35% recovery, 25% independence); requires psychologist review and pilot validation."
            };

            RecordEvent("activity_started", $"level={level}, total_tasks={totalTasks}");
        }

        public void RecordTaskDisplayed(int taskIndex, string promptText)
        {
            RecordEvent("task_displayed", $"task={taskIndex + 1}, prompt={promptText}");
        }

        public void RecordAnswerSelected(int taskIndex, string chosenOption, bool isCorrect)
        {
            if (_currentSession == null) return;
            RecordEvent("answer_selected", $"task={taskIndex + 1}, choice={chosenOption}, correct={isCorrect}");
        }

        public void RecordTaskCompleted(bool solvedOnFirstTry)
        {
            if (_currentSession == null) return;
            _currentSession.tasks_completed++;
            _currentSession.correct_answers++;
            if (solvedOnFirstTry)
            {
                _currentSession.first_attempt_correct++;
            }
        }

        public void RecordDistractionStarted(DistractionType type, string description)
        {
            if (_currentSession == null) return;

            _currentSession.distractions++;
            switch (type)
            {
                case DistractionType.Auditory:
                    _currentSession.auditory_distractions++;
                    break;
                case DistractionType.Visual:
                    _currentSession.visual_distractions++;
                    break;
                case DistractionType.Social:
                    _currentSession.social_distractions++;
                    break;
                case DistractionType.Environmental:
                    _currentSession.environmental_distractions++;
                    break;
            }

            RecordEvent("distraction_started", $"type={type}, description={description}");
        }

        public void RecordBackToWorkPressed(DistractionType activeType, float recoveryTimeSeconds)
        {
            if (_currentSession == null) return;

            float clampedRecovery = Mathf.Max(0.1f, (float)Math.Round(recoveryTimeSeconds, 2));
            _currentSession.back_to_work_uses++;
            _recoveryTimes.Add(clampedRecovery);

            float sum = 0f;
            for (int i = 0; i < _recoveryTimes.Count; i++) sum += _recoveryTimes[i];
            _currentSession.average_recovery_time = (float)Math.Round(sum / _recoveryTimes.Count, 2);

            RecordEvent("back_to_work_pressed", $"distraction_type={activeType}, recovery_seconds={clampedRecovery:F2}");
        }

        public void RecordHintUsed(int taskIndex)
        {
            if (_currentSession == null) return;
            _currentSession.hints_used++;
            RecordEvent("hint_used", $"task={taskIndex + 1}, total_hints={_currentSession.hints_used}");
        }

        public string CompleteAndSaveSession(
            float taskCompletionScore,
            float attentionRecoveryScore,
            float independenceScore,
            float finalScore)
        {
            if (_currentSession == null) return string.Empty;

            _currentSession.completed_at_utc = DateTime.UtcNow.ToString("o");
            _currentSession.task_completion_score = (float)Math.Round(taskCompletionScore, 1);
            _currentSession.attention_recovery_score = (float)Math.Round(attentionRecoveryScore, 1);
            _currentSession.independence_score = (float)Math.Round(independenceScore, 1);
            _currentSession.final_score = (float)Math.Round(finalScore, 1);

            RecordEvent("activity_completed", $"final_score={_currentSession.final_score:F1}");

            return SaveJsonToDisk();
        }

        public void RecordEvent(string eventType, string detail)
        {
            if (_currentSession == null) return;

            float elapsed = Mathf.Max(0f, (float)Math.Round(Time.realtimeSinceStartup - _sessionStartTime, 2));
            _currentSession.events.Add(new TelemetryEventRecord
            {
                event_type = eventType,
                timestamp_utc = DateTime.UtcNow.ToString("o"),
                elapsed_seconds = elapsed,
                detail = detail
            });
        }

        private string SaveJsonToDisk()
        {
            try
            {
                string directory = Path.Combine(Application.persistentDataPath, outputFolderName);
                Directory.CreateDirectory(directory);

                string fileName = $"session_{_currentSession.session_id}.json";
                string fullPath = Path.Combine(directory, fileName);
                string json = JsonUtility.ToJson(_currentSession, true);
                File.WriteAllText(fullPath, json);

                // Also write a latest_session.json convenience pointer for easy inspection
                string latestPath = Path.Combine(directory, "latest_session.json");
                File.WriteAllText(latestPath, json);

                LastSavedFilePath = fullPath;
                Debug.Log($"[NeuroNest Telemetry] Session JSON saved to: {fullPath}");
                return fullPath;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[NeuroNest Telemetry] Failed to write telemetry JSON: {ex.Message}");
                return string.Empty;
            }
        }
    }
}
