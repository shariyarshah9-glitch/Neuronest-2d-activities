using System;
using UnityEngine;

namespace NeuroNest.Core
{
    /// <summary>
    /// Shared abstract base ScriptableObject for all NeuroNest 2D tablet activity difficulty configurations.
    /// Holds only common identity, step count, and hint fields; activity-specific subclasses add
    /// their own domain parameters without polluting other activities.
    /// </summary>
    public abstract class BaseActivityConfig : ScriptableObject
    {
        public const string DefaultPlaceholderActivityId = "activity_id";

        [Header("Activity Identity")]
        [SerializeField] private string activityId = DefaultPlaceholderActivityId;
        [SerializeField] private string activityDisplayName = "NeuroNest Activity";

        [Header("Level Identity")]
        [SerializeField] [Range(1, 3)] private int levelNumber = 1;
        [SerializeField] private string levelLabel = "Level 1: Easy";
        [SerializeField] [TextArea(2, 3)] private string levelDescription = string.Empty;

        [Header("Common Pacing & Support")]
        [SerializeField] [Min(1)] private int totalSteps = 5;
        [SerializeField] [Min(0)] private int availableHints = 3;

        public string ActivityId => activityId;
        public string ActivityDisplayName => activityDisplayName;
        public int LevelNumber => levelNumber;
        public string LevelLabel => levelLabel;
        public string LevelDescription => levelDescription;
        public int TotalSteps => totalSteps;
        public int AvailableHints => availableHints;

        /// <summary>
        /// Initializes common fields from Editor builders or activity setup scripts.
        /// </summary>
        public bool HasValidActivityId => IsValidActivityId(activityId);

        public static bool IsValidActivityId(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            return !string.Equals(id.Trim(), DefaultPlaceholderActivityId, StringComparison.OrdinalIgnoreCase);
        }

        protected virtual void OnValidate()
        {
            if (!IsValidActivityId(activityId))
            {
                Debug.LogWarning(
                    $"[BaseActivityConfig] Asset '{name}' has an empty or placeholder activityId ('{activityId}'). Set a unique non-placeholder activityId.",
                    this);
            }
        }

        protected void ConfigureBase(
            string id,
            string displayName,
            int number,
            string label,
            string description,
            int steps,
            int hints)
        {
            string trimmedId = id?.Trim() ?? string.Empty;
            if (!IsValidActivityId(trimmedId))
            {
                Debug.LogError(
                    $"[BaseActivityConfig] Invalid activityId '{id}' passed to ConfigureBase on '{name}'. Empty or default placeholder '{DefaultPlaceholderActivityId}' is not allowed.",
                    this);
                throw new ArgumentException(
                    $"activityId cannot be empty or '{DefaultPlaceholderActivityId}'.",
                    nameof(id));
            }

            activityId = trimmedId;
            activityDisplayName = string.IsNullOrWhiteSpace(displayName) ? "NeuroNest Activity" : displayName.Trim();
            levelNumber = Mathf.Clamp(number, 1, 3);
            levelLabel = label ?? string.Empty;
            levelDescription = description ?? string.Empty;
            totalSteps = Mathf.Max(1, steps);
            availableHints = Mathf.Max(0, hints);
        }
    }
}
