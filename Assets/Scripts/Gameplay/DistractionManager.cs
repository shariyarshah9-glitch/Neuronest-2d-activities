using System;
using System.Collections.Generic;
using NeuroNest.Core;
using UnityEngine;

namespace NeuroNest.Gameplay
{
    /// <summary>
    /// Controls realistic classroom distractions (Auditory bell, Visual bird outside window,
    /// Social classmate talking bubble, Environmental falling pencil) at level-controlled intervals.
    /// </summary>
    public class DistractionManager : MonoBehaviour
    {
        [Header("Scene Visual Distraction Targets")]
        [SerializeField] private RectTransform bellBadgeTransform;
        [SerializeField] private RectTransform windowBirdTransform;
        [SerializeField] private GameObject classmateBubbleObject;
        [SerializeField] private RectTransform fallingPencilTransform;
        [SerializeField] private GameObject distractionBannerObject;
        [SerializeField] private UnityEngine.UI.Text distractionBannerText;

        [Header("Gentle Child-Safe Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip schoolBellClip;
        [SerializeField] private AudioClip classmateChatterClip;
        [SerializeField] private AudioClip pencilDropClip;

        private ActivityDifficultyConfig _config;
        private readonly List<DistractionType> _enabledTypes = new List<DistractionType>();
        private readonly Queue<DistractionType> _plannedQueue = new Queue<DistractionType>();

        private bool _isRunning;
        private bool _isDistractionActive;
        private DistractionType _activeType;
        private float _activeStartTime;
        private float _activeTimer;
        private float _nextTriggerTimer;
        private int _distractionsTriggered;
        private Vector2 _pencilHomePos;
        private Vector2 _birdHomePos;
        private Vector2 _bellHomePos;

        public event Action<DistractionType, string> OnDistractionStarted;
        public event Action<DistractionType> OnDistractionExpired;

        public bool IsDistractionActive => _isDistractionActive;
        public DistractionType ActiveDistractionType => _activeType;
        public float ActiveElapsedSeconds => _isDistractionActive ? (Time.realtimeSinceStartup - _activeStartTime) : 0f;
        public int DistractionsTriggered => _distractionsTriggered;

        private void Awake()
        {
            CacheRestPositions();
            HideAllVisualDistractions();
        }

        public void CacheRestPositions()
        {
            if (fallingPencilTransform != null) _pencilHomePos = fallingPencilTransform.anchoredPosition;
            if (windowBirdTransform != null) _birdHomePos = windowBirdTransform.anchoredPosition;
            if (bellBadgeTransform != null) _bellHomePos = bellBadgeTransform.anchoredPosition;
        }

        public void StartSession(ActivityDifficultyConfig config)
        {
            _config = config;
            _isRunning = true;
            _isDistractionActive = false;
            _distractionsTriggered = 0;

            BuildDistractionPlan();
            HideAllVisualDistractions();

            // Trigger first distraction sooner than max interval so child experiences it early
            _nextTriggerTimer = config != null
                ? Mathf.Max(3.5f, config.MinDistractionInterval * 0.65f)
                : 5.5f;
        }

        public void StopSession()
        {
            _isRunning = false;
            _isDistractionActive = false;
            HideAllVisualDistractions();
        }

        /// <summary>
        /// Immediately dismisses any active distraction when the child presses BACK TO WORK.
        /// </summary>
        public void ResolveActiveDistraction()
        {
            if (!_isDistractionActive) return;

            _isDistractionActive = false;
            HideAllVisualDistractions();
            ScheduleNextDistraction();
        }

        /// <summary>
        /// Triggers a distraction immediately (also usable in automated tests).
        /// </summary>
        public void TriggerDistraction(DistractionType type)
        {
            if (_isDistractionActive) return;

            _activeType = type;
            _isDistractionActive = true;
            _activeStartTime = Time.realtimeSinceStartup;
            _activeTimer = _config != null ? _config.DistractionDuration : 6f;
            _distractionsTriggered++;

            string description = ShowVisualAndAudio(type);
            OnDistractionStarted?.Invoke(type, description);
        }

        private void Update()
        {
            if (!_isRunning) return;

            if (_isDistractionActive)
            {
                AnimateActiveDistraction();
                _activeTimer -= Time.deltaTime;
                if (_activeTimer <= 0f)
                {
                    DistractionType expiredType = _activeType;
                    _isDistractionActive = false;
                    HideAllVisualDistractions();
                    ScheduleNextDistraction();
                    OnDistractionExpired?.Invoke(expiredType);
                }
            }
            else if (_plannedQueue.Count > 0)
            {
                _nextTriggerTimer -= Time.deltaTime;
                if (_nextTriggerTimer <= 0f)
                {
                    DistractionType next = _plannedQueue.Dequeue();
                    TriggerDistraction(next);
                }
            }
        }

        private void BuildDistractionPlan()
        {
            _enabledTypes.Clear();
            _plannedQueue.Clear();

            if (_config == null || _config.EnableAuditory) _enabledTypes.Add(DistractionType.Auditory);
            if (_config == null || _config.EnableVisual) _enabledTypes.Add(DistractionType.Visual);
            if (_config == null || _config.EnableSocial) _enabledTypes.Add(DistractionType.Social);
            if (_config != null && _config.EnableEnvironmental) _enabledTypes.Add(DistractionType.Environmental);

            if (_enabledTypes.Count == 0) _enabledTypes.Add(DistractionType.Visual);

            int targetCount = _config != null ? _config.TargetDistractionCount : 3;
            for (int i = 0; i < targetCount; i++)
            {
                _plannedQueue.Enqueue(_enabledTypes[i % _enabledTypes.Count]);
            }
        }

        private void ScheduleNextDistraction()
        {
            if (_config == null)
            {
                _nextTriggerTimer = 7f;
                return;
            }
            _nextTriggerTimer = UnityEngine.Random.Range(_config.MinDistractionInterval, _config.MaxDistractionInterval);
        }

        private string ShowVisualAndAudio(DistractionType type)
        {
            HideAllVisualDistractions();
            if (distractionBannerObject != null) distractionBannerObject.SetActive(true);

            switch (type)
            {
                case DistractionType.Auditory:
                    if (bellBadgeTransform != null) bellBadgeTransform.gameObject.SetActive(true);
                    if (distractionBannerText != null) distractionBannerText.text = "RING! School bell rang!";
                    PlayGentleClip(schoolBellClip, 0.45f);
                    return "School bell rang";

                case DistractionType.Visual:
                    if (windowBirdTransform != null)
                    {
                        windowBirdTransform.gameObject.SetActive(true);
                        windowBirdTransform.anchoredPosition = _birdHomePos + new Vector2(-120f, 0f);
                    }
                    if (distractionBannerText != null) distractionBannerText.text = "Look! A bright bird flew past the window!";
                    return "Bird flew past classroom window";

                case DistractionType.Social:
                    if (classmateBubbleObject != null) classmateBubbleObject.SetActive(true);
                    if (distractionBannerText != null) distractionBannerText.text = "Classmate: \"Hey, look at my cool sticker!\"";
                    PlayGentleClip(classmateChatterClip, 0.40f);
                    return "Classmate started talking";

                case DistractionType.Environmental:
                    if (fallingPencilTransform != null)
                    {
                        fallingPencilTransform.gameObject.SetActive(true);
                        fallingPencilTransform.anchoredPosition = _pencilHomePos;
                    }
                    if (distractionBannerText != null) distractionBannerText.text = "Clatter! A pencil rolled off the desk!";
                    PlayGentleClip(pencilDropClip, 0.45f);
                    return "Pencil fell off the desk";
            }
            return string.Empty;
        }

        private void AnimateActiveDistraction()
        {
            float t = Time.realtimeSinceStartup - _activeStartTime;

            if (_activeType == DistractionType.Auditory && bellBadgeTransform != null)
            {
                float shake = Mathf.Sin(t * 22f) * 14f;
                bellBadgeTransform.anchoredPosition = _bellHomePos + new Vector2(shake, Mathf.Abs(shake) * 0.25f);
            }
            else if (_activeType == DistractionType.Visual && windowBirdTransform != null)
            {
                float x = Mathf.Lerp(-120f, 120f, Mathf.PingPong(t * 0.45f, 1f));
                float y = Mathf.Sin(t * 5f) * 18f;
                windowBirdTransform.anchoredPosition = _birdHomePos + new Vector2(x, y);
            }
            else if (_activeType == DistractionType.Environmental && fallingPencilTransform != null)
            {
                float progress = Mathf.Clamp01(t / 1.4f);
                float dropY = Mathf.Lerp(0f, -135f, progress * progress);
                float driftX = Mathf.Lerp(0f, 55f, progress);
                fallingPencilTransform.anchoredPosition = _pencilHomePos + new Vector2(driftX, dropY);
                fallingPencilTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -65f, progress));
            }
        }

        private void HideAllVisualDistractions()
        {
            if (bellBadgeTransform != null)
            {
                bellBadgeTransform.anchoredPosition = _bellHomePos;
                bellBadgeTransform.gameObject.SetActive(false);
            }
            if (windowBirdTransform != null)
            {
                windowBirdTransform.anchoredPosition = _birdHomePos;
                windowBirdTransform.gameObject.SetActive(false);
            }
            if (classmateBubbleObject != null) classmateBubbleObject.SetActive(false);
            if (fallingPencilTransform != null)
            {
                fallingPencilTransform.anchoredPosition = _pencilHomePos;
                fallingPencilTransform.localRotation = Quaternion.identity;
                fallingPencilTransform.gameObject.SetActive(true);
            }
            if (distractionBannerObject != null) distractionBannerObject.SetActive(false);
        }

        private void PlayGentleClip(AudioClip clip, float volume)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip, volume);
            }
        }
    }
}
