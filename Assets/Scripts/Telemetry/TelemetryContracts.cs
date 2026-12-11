using System;
using System.Collections.Generic;
using NeuroNest.Scoring;

namespace NeuroNest.Telemetry
{
    /// <summary>
    /// Activity-agnostic key/value metric entry serializable by Unity's JsonUtility.
    /// </summary>
    [Serializable]
    public class TelemetryMetricEntry
    {
        public string key;
        public string label;
        public double value;
        public string unit;
        public string display_value;
    }

    /// <summary>
    /// Timestamped behavioral event record shared across all NeuroNest 2D activities.
    /// </summary>
    [Serializable]
    public class TelemetryEventEntry
    {
        public string event_type;
        public string timestamp_utc;
        public double elapsed_seconds;
        public string detail;
    }

    /// <summary>
    /// Privacy-safe common telemetry envelope separating universal session metadata
    /// from activity-specific summary metrics, sub-scores, and raw event logs.
    /// Stores zero personal identifying information about children.
    /// </summary>
    [Serializable]
    public class SessionTelemetryEnvelope
    {
        public string schema_version = "neuronest/telemetry@2";
        public string session_id;
        public string activity_id;
        public string activity_name;
        public int level;
        public string started_at_utc;
        public string completed_at_utc;
        public bool was_cancelled;
        public bool has_applicable_score;
        public double final_score;
        public string display_final_score;
        public string scoring_note;
        public List<TelemetryMetricEntry> summary_metrics = new List<TelemetryMetricEntry>();
        public List<SubScoreEntry> sub_scores = new List<SubScoreEntry>();
        public List<TelemetryEventEntry> events = new List<TelemetryEventEntry>();
    }
}
