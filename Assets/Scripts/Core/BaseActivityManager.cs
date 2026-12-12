using System;
using UnityEngine;

namespace NeuroNest.Core
{
    /// <summary>
    /// Non-generic shared base lifecycle controller for all NeuroNest 2D tablet activities.
    /// Kept non-generic intentionally so Unity's Inspector, AddComponent, and Prefab/Scene
    /// serialization work seamlessly with polymorphic BaseActivityConfig ScriptableObjects.
    /// </summary>
    public abstract class BaseActivityManager : MonoBehaviour
    {
        [Header("Difficulty Configurations (Level 1 Default)")]
        [SerializeField] protected BaseActivityConfig level1Config;
        [SerializeField] protected BaseActivityConfig level2Config;
        [SerializeField] protected BaseActivityConfig level3Config;

        private int _selectedLevel = 1;
        private bool _isActivityRunning;

        public event Action<int> OnDifficultySelected;
        public event Action<BaseActivityConfig> OnActivityStarted;
        public event Action OnActivityFinished;
        public event Action OnActivityCancelled;

        public int SelectedLevel => _selectedLevel;
        public bool IsActivityRunning => _isActivityRunning;
        public BaseActivityConfig ActiveConfig => GetConfigForLevel(_selectedLevel);

        public void SelectDifficultyLevel(int levelNumber)
        {
            _selectedLevel = Mathf.Clamp(levelNumber, 1, 3);
            OnDifficultySelected?.Invoke(_selectedLevel);
        }

        public BaseActivityConfig GetConfigForLevel(int levelNumber)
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

        public TConfig GetTypedConfig<TConfig>(int levelNumber) where TConfig : BaseActivityConfig
        {
            return GetConfigForLevel(levelNumber) as TConfig;
        }

        public void BeginActivity()
        {
            if (_isActivityRunning)
            {
                Debug.LogWarning("[BaseActivityManager] BeginActivity ignored because an activity is already running.", this);
                return;
            }

            BaseActivityConfig config = ActiveConfig;
            if (config == null)
            {
                Debug.LogError("[BaseActivityManager] BeginActivity aborted because no configuration is assigned for the selected level.", this);
                return;
            }

            if (!config.HasValidActivityId)
            {
                Debug.LogWarning($"[BaseActivityManager] Starting '{config.name}' with an invalid or placeholder activityId ('{config.ActivityId}'). Assign a unique activityId.", config);
            }

            _isActivityRunning = true;
            HandleActivityStarted(config);
            OnActivityStarted?.Invoke(config);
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
            if (!_isActivityRunning)
            {
                Debug.LogWarning("[BaseActivityManager] CancelActivity ignored because no activity is currently running.", this);
                return;
            }

            _isActivityRunning = false;
            HandleActivityCancelled();
            OnActivityCancelled?.Invoke();
        }

        protected abstract void HandleActivityStarted(BaseActivityConfig config);
        protected abstract void HandleActivityFinished();
        protected virtual void HandleActivityCancelled() { }
    }
}
