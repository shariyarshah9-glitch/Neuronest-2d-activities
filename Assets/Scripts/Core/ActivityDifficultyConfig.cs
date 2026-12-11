using System;
using UnityEngine;

namespace NeuroNest.Core
{
    /// <summary>
    /// Distraction categories simulated in NeuroNest 2D classroom activities.
    /// </summary>
    public enum DistractionType
    {
        Auditory,
        Visual,
        Social,
        Environmental
    }

    /// <summary>
    /// Reusable ScriptableObject configuration defining difficulty parameters
    /// for Level 1 (Easy), Level 2 (Medium), and Level 3 (Challenging).
    /// </summary>
    [CreateAssetMenu(
        fileName = "DifficultyConfig",
        menuName = "NeuroNest/Activity Difficulty Config",
        order = 1)]
    public class ActivityDifficultyConfig : ScriptableObject
    {
        [Header("Level Identity")]
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private string levelLabel = "Level 1: Easy";
        [SerializeField] [TextArea(2, 3)] private string levelDescription =
            "Calm classroom with gentle distractions and plenty of time.";

        [Header("Task Parameters")]
        [SerializeField] [Min(1)] private int totalTasks = 5;
        [SerializeField] [Min(1)] private int maxNumberRange = 10;
        [SerializeField] private bool includeSubtraction = false;
        [SerializeField] private bool includePatterns = false;
        [SerializeField] [Min(0)] private int availableHints = 3;

        [Header("Distraction Pacing (Seconds)")]
        [SerializeField] [Min(0)] private int targetDistractionCount = 3;
        [SerializeField] [Min(2f)] private float minDistractionInterval = 8f;
        [SerializeField] [Min(3f)] private float maxDistractionInterval = 13f;
        [SerializeField] [Min(2f)] private float distractionDuration = 6f;

        [Header("Enabled Distraction Modalities")]
        [SerializeField] private bool enableAuditory = true;
        [SerializeField] private bool enableVisual = true;
        [SerializeField] private bool enableSocial = true;
        [SerializeField] private bool enableEnvironmental = false;

        public int LevelNumber => levelNumber;
        public string LevelLabel => levelLabel;
        public string LevelDescription => levelDescription;
        public int TotalTasks => totalTasks;
        public int MaxNumberRange => maxNumberRange;
        public bool IncludeSubtraction => includeSubtraction;
        public bool IncludePatterns => includePatterns;
        public int AvailableHints => availableHints;
        public int TargetDistractionCount => targetDistractionCount;
        public float MinDistractionInterval => minDistractionInterval;
        public float MaxDistractionInterval => Mathf.Max(minDistractionInterval, maxDistractionInterval);
        public float DistractionDuration => distractionDuration;
        public bool EnableAuditory => enableAuditory;
        public bool EnableVisual => enableVisual;
        public bool EnableSocial => enableSocial;
        public bool EnableEnvironmental => enableEnvironmental;

        /// <summary>
        /// Programmatic initializer used by the NeuroNest Editor Builder or tests.
        /// </summary>
        public void Configure(
            int number,
            string label,
            string description,
            int tasks,
            int maxNum,
            bool subtraction,
            bool patterns,
            int hints,
            int distractionCount,
            float minInterval,
            float maxInterval,
            float duration,
            bool auditory,
            bool visual,
            bool social,
            bool environmental)
        {
            levelNumber = Mathf.Clamp(number, 1, 3);
            levelLabel = label;
            levelDescription = description;
            totalTasks = Mathf.Max(1, tasks);
            maxNumberRange = Mathf.Max(5, maxNum);
            includeSubtraction = subtraction;
            includePatterns = patterns;
            availableHints = Mathf.Max(0, hints);
            targetDistractionCount = Mathf.Max(0, distractionCount);
            minDistractionInterval = Mathf.Max(2f, minInterval);
            maxDistractionInterval = Mathf.Max(minDistractionInterval, maxInterval);
            distractionDuration = Mathf.Max(2f, duration);
            enableAuditory = auditory;
            enableVisual = visual;
            enableSocial = social;
            enableEnvironmental = environmental;
        }
    }
}
