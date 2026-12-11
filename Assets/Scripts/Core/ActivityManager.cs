using System;
using UnityEngine;

namespace NeuroNest.Core
{
    /// <summary>
    /// Reusable base controller for all NeuroNest 2D tablet activities.
    /// Provides shared lifecycle state, active difficulty tracking, and completion events.
    /// </summary>
    public abstract class ActivityManager : MonoBehaviour
    {
        [Header("Difficulty Configurations (Level 1 Default)")]
        [SerializeField] protected ActivityDifficultyConfig level1Config;
        [SerializeField] protected ActivityDifficultyConfig level2Config;
        [SerializeField] protected ActivityDifficultyConfig level3Config;

        private int _selectedLevel = 1;
        private bool _isActivityRunning;

        public event Action<int> OnDifficultySelected;
        public event Action<ActivityDifficultyConfig> OnActivityStarted;
        public event Action OnActivityFinished;

        public int SelectedLevel => _selectedLevel;
        public bool IsActivityRunning => _isActivityRunning;
        public ActivityDifficultyConfig ActiveConfig => GetConfigForLevel(_selectedLevel);

        public void SelectDifficultyLevel(int levelNumber)
        {
            _selectedLevel = Mathf.Clamp(levelNumber, 1, 3);
            OnDifficultySelected?.Invoke(_selectedLevel);
        }

        public ActivityDifficultyConfig GetConfigForLevel(int levelNumber)
        {
            switch (Mathf.Clamp(levelNumber, 1, 3))
            {
                case 2:
                    return level2Config != null ? level2Config : level1Config;
                case 3:
                    return level3Config != null ? level3Config : (level2Config != null ? level2Config : level1Config);
                default:
                    return level1Config;
            }
        }

        public void BeginActivity()
        {
            _isActivityRunning = true;
            ActivityDifficultyConfig config = ActiveConfig;
            OnActivityStarted?.Invoke(config);
            HandleActivityStarted(config);
        }

        public void FinishActivity()
        {
            if (!_isActivityRunning) return;
            _isActivityRunning = false;
            HandleActivityFinished();
            OnActivityFinished?.Invoke();
        }

        public void CancelActivity()
        {
            _isActivityRunning = false;
        }

        protected abstract void HandleActivityStarted(ActivityDifficultyConfig config);
        protected abstract void HandleActivityFinished();
    }
}
