using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using NeuroNest.Scoring;
using NeuroNest.Telemetry;
using UnityEngine;
using UnityEngine.UI;

namespace NeuroNest.Activities.UnexpectedChange
{
    /// <summary>
    /// Interactive cartoon story controller for Activity 2:
    /// "Unexpected Change Day — Help Ali Through His School Day!"
    /// Preserves UnexpectedChangeData, UnexpectedChangeScoring, and TelemetryService intact.
    /// </summary>
    public class UnexpectedChangeController : MonoBehaviour
    {
        [Header("5 Activity Screens")]
        [SerializeField] private GameObject welcomeScreen;
        [SerializeField] private GameObject instructionsScreen;
        [SerializeField] private GameObject levelSelectScreen;
        [SerializeField] private GameObject gameplayScreen;
        [SerializeField] private GameObject resultsScreen;

        [Header("Level Select UI")]
        [SerializeField] private Text selectedLevelPreviewText;

        [Header("Ali Cartoon Character & Expressions")]
        [SerializeField] private Image aliCharacterImage;
        [SerializeField] private RectTransform aliRect;
        [SerializeField] private GameObject aliSpeechBubbleObject;
        [SerializeField] private Text aliSpeechBubbleText;
        [SerializeField] private RectTransform calmRingTransform;
        [SerializeField] private Sprite aliHappySprite;
        [SerializeField] private Sprite aliWorriedSprite;
        [SerializeField] private Sprite aliCalmSprite;
        [SerializeField] private Sprite aliCelebratingSprite;

        [Header("Story Event & Animated FX")]
        [SerializeField] private GameObject optionsPanelObject;
        [SerializeField] private GameObject helpAliButtonObject;
        [SerializeField] private Button helpAliButton;
        [SerializeField] private GameObject rainFxGroup;
        [SerializeField] private RectTransform rainCloudTransform;
        [SerializeField] private RectTransform[] raindropTransforms = new RectTransform[6];
        [SerializeField] private GameObject celebrationFxGroup;
        [SerializeField] private RectTransform[] sparkleTransforms = new RectTransform[4];

        [Header("Gameplay Header & Visual Schedule")]
        [SerializeField] private Text levelBadgeText;
        [SerializeField] private Text progressBadgeText;
        [SerializeField] private Image[] scheduleSlotCards = new Image[4];
        [SerializeField] private Image[] scheduleSlotIcons = new Image[4];
        [SerializeField] private Text[] scheduleTimeTexts = new Text[4];
        [SerializeField] private Text[] scheduleTitleTexts = new Text[4];

        [Header("Unexpected Event & Illustrated Option Cards")]
        [SerializeField] private Text eventTitleText;
        [SerializeField] private Text eventDetailText;
        [SerializeField] private Text stepQuestionText;
        [SerializeField] private Button[] optionButtons = new Button[4];
        [SerializeField] private Image[] optionButtonIcons = new Image[4];
        [SerializeField] private Text[] optionButtonLabels = new Text[4];
        [SerializeField] private Button hintButton;
        [SerializeField] private Text hintButtonLabel;

        [Header("Card Icon Library")]
        [SerializeField] private Sprite iconBreathSprite;
        [SerializeField] private Sprite iconAskHelpSprite;
        [SerializeField] private Sprite iconQuietBreakSprite;
        [SerializeField] private Sprite iconIndoorGameSprite;
        [SerializeField] private Sprite iconArtDrawSprite;
        [SerializeField] private Sprite iconBookSprite;
        [SerializeField] private Sprite iconOopsSprite;
        [SerializeField] private Sprite iconScheduleSprite;
        [SerializeField] private Sprite iconRainSprite;

        [Header("Supportive Feedback Banner")]
        [SerializeField] private GameObject feedbackBannerObject;
        [SerializeField] private Image feedbackBannerBackground;
        [SerializeField] private Text feedbackBannerText;

        [Header("Results Screen UI")]
        [SerializeField] private Text resultsHeadlineText;
        [SerializeField] private Text resultsFinalScoreText;
        [SerializeField] private Text resultsSubScoresText;
        [SerializeField] private Text resultsRawMetricsText;
        [SerializeField] private Text resultsTelemetryStatusText;
        [SerializeField] private Text resultsDisclaimerText;
        [SerializeField] private Button retrySaveButton;

        [Header("Shared Telemetry Service")]
        [SerializeField] private TelemetryService telemetryService;

        private int _selectedLevel = 1;
        private UnexpectedChangeLevelSpec _levelSpec;
        private int _scenarioIndex;
        private AdaptationStepPhase _stepPhase;
        private bool _isRunning;
        private bool _inStoryReveal;
        private bool _stepLocked;
        private float _stepShownTime;

        // Session measurements (preserved identically for UnexpectedChangeScoring)
        private int _changesCompleted;
        private int _correctAdaptationChoices;
        private int _totalAdaptationAttempts;
        private int _appropriateCopingChoices;
        private int _totalCopingAttempts;
        private int _firstAttemptSuccessCount;
        private int _hintsUsed;
        private int _hintsRemaining;
        private bool _hadMistakeOrHintInScenario;
        private readonly List<double> _responseTimes = new List<double>();
        private Coroutine _transitionCoroutine;

        // Lightweight animation states
        private Vector2 _aliHomeAnchoredPos;
        private bool _aliHomeCached;
        private Vector2 _cloudHomeAnchoredPos;
        private bool _cloudHomeCached;
        private readonly Vector2[] _raindropHomePos = new Vector2[6];
        private bool _raindropsCached;
        private float _aliBounceTimer;
        private float _optionsPopTimer;
        private int _pulsedButtonIndex = -1;
        private float _buttonPulseTimer;
        private int _slotCelebrateIndex = -1;
        private float _slotCelebrateTimer;
        private bool _calmAuraVisible;

        public int SelectedLevel => _selectedLevel;
        public bool IsRunning => _isRunning;
        public bool IsInStoryReveal => _inStoryReveal;
        public int CurrentScenarioIndex => _scenarioIndex;
        public AdaptationStepPhase CurrentStepPhase => _stepPhase;
        public ScoreResult LastScoreResult { get; private set; }

        private static readonly Color SlotNormalColor = new Color(0.96f, 0.98f, 1f, 1f);
        private static readonly Color SlotChangedColor = new Color(1f, 0.90f, 0.68f, 1f);
        private static readonly Color SlotResolvedColor = new Color(0.80f, 0.96f, 0.86f, 1f);

        private void Awake()
        {
            if (telemetryService == null)
            {
                telemetryService = GetComponent<TelemetryService>();
            }

            CacheAnimationHomePositions();
        }

        private void Start()
        {
            ChooseLevel(1);
            ShowScreen(UnexpectedChangeScreen.Welcome);
        }

        private void CacheAnimationHomePositions()
        {
            if (!_aliHomeCached && aliRect != null)
            {
                _aliHomeAnchoredPos = aliRect.anchoredPosition;
                _aliHomeCached = true;
            }
            if (!_cloudHomeCached && rainCloudTransform != null)
            {
                _cloudHomeAnchoredPos = rainCloudTransform.anchoredPosition;
                _cloudHomeCached = true;
            }
            if (!_raindropsCached && raindropTransforms != null)
            {
                for (int i = 0; i < raindropTransforms.Length && i < _raindropHomePos.Length; i++)
                {
                    if (raindropTransforms[i] != null)
                    {
                        _raindropHomePos[i] = raindropTransforms[i].anchoredPosition;
                    }
                }
                _raindropsCached = true;
            }
        }

        public void ShowScreen(UnexpectedChangeScreen screen)
        {
            if (welcomeScreen != null) welcomeScreen.SetActive(screen == UnexpectedChangeScreen.Welcome);
            if (instructionsScreen != null) instructionsScreen.SetActive(screen == UnexpectedChangeScreen.Instructions);
            if (levelSelectScreen != null) levelSelectScreen.SetActive(screen == UnexpectedChangeScreen.LevelSelect);
            if (gameplayScreen != null) gameplayScreen.SetActive(screen == UnexpectedChangeScreen.Gameplay);
            if (resultsScreen != null) resultsScreen.SetActive(screen == UnexpectedChangeScreen.Results);
        }

        // --- Navigation Handlers ---

        public void GoToWelcome()
        {
            CancelSessionIfRunning();
            ShowScreen(UnexpectedChangeScreen.Welcome);
        }

        public void GoToInstructions()
        {
            CancelSessionIfRunning();
            ShowScreen(UnexpectedChangeScreen.Instructions);
        }

        public void GoToLevelSelect()
        {
            CancelSessionIfRunning();
            UpdateLevelPreview();
            ShowScreen(UnexpectedChangeScreen.LevelSelect);
        }

        public void ChooseLevel(int level)
        {
            _selectedLevel = Mathf.Clamp(level, 1, 3);
            UpdateLevelPreview();
        }

        public void StartSelectedActivity()
        {
            BeginActivity(_selectedLevel);
        }

        public void ReplayCurrentLevel()
        {
            BeginActivity(_selectedLevel);
        }

        public void BeginActivity(int level)
        {
            CancelSessionIfRunning();
            CacheAnimationHomePositions();

            _selectedLevel = Mathf.Clamp(level, 1, 3);
            _levelSpec = UnexpectedChangeCatalog.GetLevelSpec(_selectedLevel);
            _scenarioIndex = 0;
            _stepPhase = AdaptationStepPhase.ChooseCoping;
            _isRunning = true;
            _inStoryReveal = true;
            _stepLocked = false;

            _changesCompleted = 0;
            _correctAdaptationChoices = 0;
            _totalAdaptationAttempts = 0;
            _appropriateCopingChoices = 0;
            _totalCopingAttempts = 0;
            _firstAttemptSuccessCount = 0;
            _hintsUsed = 0;
            _hintsRemaining = _levelSpec.hintsAllowed;
            _hadMistakeOrHintInScenario = false;
            _responseTimes.Clear();
            LastScoreResult = null;
            _calmAuraVisible = false;
            _slotCelebrateIndex = -1;
            _slotCelebrateTimer = 0f;

            ClearFeedback();
            SetCelebrationVisible(false);
            ShowScreen(UnexpectedChangeScreen.Gameplay);
            UpdateHintUI();

            if (levelBadgeText != null) levelBadgeText.text = _levelSpec.levelLabel;

            if (telemetryService != null)
            {
                telemetryService.BeginSession(
                    UnexpectedChangeScoring.ActivityId,
                    UnexpectedChangeScoring.ActivityName,
                    _selectedLevel,
                    ScoringUtility.DefaultPrototypeDisclaimer);
            }

            PresentStoryRevealForCurrentScenario();
        }

        // --- Story & Character Interactions ---

        public void OnAliCharacterClicked()
        {
            _aliBounceTimer = 0.4f;
            if (!_isRunning) return;

            if (_inStoryReveal)
            {
                SetAliSpeech("Tap 'Help Ali!' so we can figure out what to do together!");
                ShowFeedback("Ali is waiting for your friendly help!", false);
            }
            else if (celebrationFxGroup != null && celebrationFxGroup.activeSelf)
            {
                SetAliSpeech("Thank you! Plans can change and we can still have fun!");
            }
            else if (_stepPhase == AdaptationStepPhase.ChooseCoping)
            {
                SetAliSpeech("Let's pick a calm helper for my body first!");
            }
            else
            {
                SetAliSpeech("Now let's pick a fun Plan B for my schedule!");
            }
        }

        public void OnHelpAliClicked()
        {
            if (!_isRunning || !_inStoryReveal) return;

            _inStoryReveal = false;
            if (helpAliButtonObject != null) helpAliButtonObject.SetActive(false);
            if (optionsPanelObject != null) optionsPanelObject.SetActive(true);
            _optionsPopTimer = 0.35f;

            ClearFeedback();
            PresentCurrentScenarioStep();
        }

        // --- Gameplay Choice Handlers ---

        public void OnOptionClicked(int optionIndex)
        {
            if (!_isRunning || _inStoryReveal || _stepLocked || _levelSpec == null) return;
            if (_scenarioIndex < 0 || _scenarioIndex >= _levelSpec.scenarios.Count) return;

            UnexpectedChangeScenario scenario = _levelSpec.scenarios[_scenarioIndex];
            string[] options = _stepPhase == AdaptationStepPhase.ChooseCoping ? scenario.copingOptions : scenario.planBOptions;
            int correctIdx = _stepPhase == AdaptationStepPhase.ChooseCoping ? scenario.bestCopingIndex : scenario.bestPlanBIndex;

            if (options == null || optionIndex < 0 || optionIndex >= options.Length) return;

            _pulsedButtonIndex = optionIndex;
            _buttonPulseTimer = 0.30f;

            double responseSec = Math.Max(0.1, Math.Round(Time.realtimeSinceStartup - _stepShownTime, 2));
            _responseTimes.Add(responseSec);

            bool isCorrect = optionIndex == correctIdx;

            if (_stepPhase == AdaptationStepPhase.ChooseCoping)
            {
                _totalCopingAttempts++;
                if (isCorrect) _appropriateCopingChoices++;
                telemetryService?.RecordEvent(
                    "coping_choice_selected",
                    $"scenario={scenario.scenarioId}, option={optionIndex}, correct={isCorrect}, rt={responseSec:F2}s");
            }
            else
            {
                _totalAdaptationAttempts++;
                if (isCorrect) _correctAdaptationChoices++;
                telemetryService?.RecordEvent(
                    "plan_b_choice_selected",
                    $"scenario={scenario.scenarioId}, option={optionIndex}, correct={isCorrect}, rt={responseSec:F2}s");
            }

            if (!isCorrect)
            {
                _hadMistakeOrHintInScenario = true;
                SetAliExpression(aliWorriedSprite);
                _aliBounceTimer = 0.25f;

                if (_stepPhase == AdaptationStepPhase.ChooseCoping)
                {
                    SetAliSpeech("Hmm, that might make me feel more upset. Can we pick a calm helper?");
                    ShowFeedback("That might feel tricky right now. Take a slow breath — let's pick a calm, safe helper for Ali!", false);
                }
                else
                {
                    SetAliSpeech("Hmm, will that Plan B really work today? Let's check together!");
                    ShowFeedback("Good try! Let's help Ali find a Plan B that fits today's surprise!", false);
                }
                return;
            }

            _stepLocked = true;
            SetOptionsInteractable(false);
            _aliBounceTimer = 0.45f;

            if (_stepPhase == AdaptationStepPhase.ChooseCoping)
            {
                _calmAuraVisible = true;
                SetAliExpression(aliCalmSprite);
                SetAliSpeech("Phew! That helps my body feel calm and ready!");
                ShowFeedback("Nice helping! Ali feels calm now — next let's pick a Plan B!", true);
                ScheduleTransition(AdvanceToPlanBStep());
            }
            else
            {
                _changesCompleted++;
                if (!_hadMistakeOrHintInScenario)
                {
                    _firstAttemptSuccessCount++;
                }

                // Clear storm FX, show celebration sparkles, flip Ali happy, and replace the changed schedule slot!
                SetRainVisible(false);
                SetCelebrationVisible(true);
                _calmAuraVisible = false;
                SetAliExpression(aliCelebratingSprite);
                SetAliSpeech("Hooray! My new schedule looks awesome!");

                UpdateScheduleSlotResolved(scenario);
                _slotCelebrateIndex = scenario.changedSlotIndex;
                _slotCelebrateTimer = 1.25f;

                telemetryService?.RecordEvent(
                    "change_completed",
                    $"scenario={scenario.scenarioId}, completed={_changesCompleted}, first_try={!_hadMistakeOrHintInScenario}");

                ShowFeedback("Plans can change, and we can find another way to enjoy our day!", true);
                ScheduleTransition(AdvanceToNextScenarioOrFinish());
            }
        }

        public void OnHintButtonClicked()
        {
            if (!_isRunning || _inStoryReveal || _stepLocked || _hintsRemaining <= 0 || _levelSpec == null) return;
            if (_scenarioIndex < 0 || _scenarioIndex >= _levelSpec.scenarios.Count) return;

            UnexpectedChangeScenario scenario = _levelSpec.scenarios[_scenarioIndex];
            _hintsRemaining--;
            _hintsUsed++;
            _hadMistakeOrHintInScenario = true;
            UpdateHintUI();

            string hintMsg = _stepPhase == AdaptationStepPhase.ChooseCoping ? scenario.copingHint : scenario.planBHint;
            SetAliSpeech($"Clue: {hintMsg}");
            ShowFeedback($"Helper Clue: {hintMsg}", false);

            telemetryService?.RecordEvent(
                "hint_used",
                $"scenario={scenario.scenarioId}, phase={_stepPhase}, remaining={_hintsRemaining}");
        }

        public void OnRetrySaveClicked()
        {
            if (telemetryService == null) return;
            string savedPath = telemetryService.RetrySaveCompletedSession();
            UpdateResultsSaveDisplay(savedPath);
        }

        // --- Story Reveal & Step Flow ---

        private void PresentStoryRevealForCurrentScenario()
        {
            if (_levelSpec == null || _scenarioIndex >= _levelSpec.scenarios.Count)
            {
                CompleteActivity();
                return;
            }

            UnexpectedChangeScenario scenario = _levelSpec.scenarios[_scenarioIndex];
            _inStoryReveal = true;
            _stepLocked = false;
            _stepPhase = AdaptationStepPhase.ChooseCoping;
            _calmAuraVisible = false;
            SetCelebrationVisible(false);

            if (progressBadgeText != null)
            {
                progressBadgeText.text = $"Story {_scenarioIndex + 1} of {_levelSpec.scenarios.Count}";
            }

            RenderScheduleForScenario(scenario);

            bool hasRain = IsWeatherScenario(scenario);
            SetRainVisible(hasRain);
            SetAliExpression(aliWorriedSprite);
            _aliBounceTimer = 0.45f;

            if (eventTitleText != null) eventTitleText.text = scenario.unexpectedEventTitle;
            if (eventDetailText != null) eventDetailText.text = scenario.unexpectedEventDetail;
            if (stepQuestionText != null) stepQuestionText.text = "Oops! Look at what changed on Ali's schedule above.";

            SetAliSpeech(BuildStorySpeech(scenario));

            if (optionsPanelObject != null) optionsPanelObject.SetActive(false);
            if (helpAliButtonObject != null) helpAliButtonObject.SetActive(true);
            if (hintButton != null) hintButton.interactable = false;

            telemetryService?.RecordEvent(
                "story_event_revealed",
                $"scenario={scenario.scenarioId}, index={_scenarioIndex + 1}, rain={hasRain}");
        }

        private void PresentCurrentScenarioStep()
        {
            if (_levelSpec == null || _scenarioIndex >= _levelSpec.scenarios.Count)
            {
                CompleteActivity();
                return;
            }

            UnexpectedChangeScenario scenario = _levelSpec.scenarios[_scenarioIndex];
            _stepLocked = false;
            _stepShownTime = Time.realtimeSinceStartup;
            UpdateHintUI();

            if (eventTitleText != null) eventTitleText.text = scenario.unexpectedEventTitle;
            if (eventDetailText != null) eventDetailText.text = scenario.unexpectedEventDetail;

            if (_stepPhase == AdaptationStepPhase.ChooseCoping)
            {
                SetAliExpression(aliWorriedSprite);
                SetAliSpeech("First, help me choose a calm coping helper!");
                if (stepQuestionText != null)
                {
                    stepQuestionText.text = "Step 1 — How can Ali calm down first?";
                }
                DisplayOptions(scenario.copingOptions, isCopingStep: true);
            }
            else
            {
                _calmAuraVisible = true;
                SetAliExpression(aliCalmSprite);
                SetAliSpeech("Now let's replace that yellow card with a great Plan B!");
                if (stepQuestionText != null)
                {
                    stepQuestionText.text = "Step 2 — Pick a new Plan B for Ali's schedule:";
                }
                DisplayOptions(scenario.planBOptions, isCopingStep: false);
            }

            telemetryService?.RecordEvent(
                "scenario_step_shown",
                $"scenario={scenario.scenarioId}, step={_stepPhase}, index={_scenarioIndex + 1}");
        }

        private void CompleteActivity()
        {
            _isRunning = false;
            _inStoryReveal = false;
            _stepLocked = true;
            _calmAuraVisible = false;
            SetRainVisible(false);
            SetCelebrationVisible(false);
            StopPendingTransition();

            double avgRt = 0.0;
            if (_responseTimes.Count > 0)
            {
                double sum = 0.0;
                for (int i = 0; i < _responseTimes.Count; i++) sum += _responseTimes[i];
                avgRt = sum / _responseTimes.Count;
            }

            int targetCount = _levelSpec != null ? _levelSpec.scenarios.Count : 1;
            ScoreResult result = UnexpectedChangeScoring.CalculateResult(
                _changesCompleted,
                targetCount,
                _correctAdaptationChoices,
                _totalAdaptationAttempts,
                _appropriateCopingChoices,
                _totalCopingAttempts,
                _firstAttemptSuccessCount,
                _hintsUsed,
                avgRt);

            LastScoreResult = result;

            string savedPath = telemetryService != null
                ? telemetryService.CompleteAndSaveSession(result, cancelled: false)
                : string.Empty;

            PopulateResultsScreen(result, savedPath);
            ShowScreen(UnexpectedChangeScreen.Results);
        }

        private void CancelSessionIfRunning()
        {
            StopPendingTransition();
            if (!_isRunning) return;

            _isRunning = false;
            _inStoryReveal = false;
            _stepLocked = true;
            _calmAuraVisible = false;
            SetRainVisible(false);
            SetCelebrationVisible(false);

            if (telemetryService != null && telemetryService.IsSessionActive)
            {
                double avgRt = 0.0;
                if (_responseTimes.Count > 0)
                {
                    double sum = 0.0;
                    for (int i = 0; i < _responseTimes.Count; i++) sum += _responseTimes[i];
                    avgRt = sum / _responseTimes.Count;
                }

                int targetCount = _levelSpec != null ? _levelSpec.scenarios.Count : 1;
                ScoreResult partialResult = UnexpectedChangeScoring.CalculateResult(
                    _changesCompleted,
                    targetCount,
                    _correctAdaptationChoices,
                    _totalAdaptationAttempts,
                    _appropriateCopingChoices,
                    _totalCopingAttempts,
                    _firstAttemptSuccessCount,
                    _hintsUsed,
                    avgRt);

                telemetryService.CompleteAndSaveSession(partialResult, cancelled: true);
            }
        }

        // --- Lightweight Animations ---

        private void Update()
        {
            float now = Time.realtimeSinceStartup;

            // 1. Ali gentle breathing & tap bounce
            if (aliRect != null && _aliHomeCached)
            {
                float bob = Mathf.Sin(now * 2.5f) * 5f;
                aliRect.anchoredPosition = new Vector2(_aliHomeAnchoredPos.x, _aliHomeAnchoredPos.y + bob);

                if (_aliBounceTimer > 0f)
                {
                    _aliBounceTimer = Mathf.Max(0f, _aliBounceTimer - Time.deltaTime);
                    float s = 1f + Mathf.Sin((_aliBounceTimer / 0.45f) * Mathf.PI) * 0.12f;
                    aliRect.localScale = new Vector3(s, s, 1f);
                }
                else
                {
                    aliRect.localScale = Vector3.one;
                }
            }

            // 2. Calm breathing halo ring
            if (calmRingTransform != null)
            {
                calmRingTransform.gameObject.SetActive(_calmAuraVisible && _isRunning);
                if (_calmAuraVisible && _isRunning)
                {
                    float breathe = 0.94f + 0.12f * (0.5f + 0.5f * Mathf.Sin(now * 2.2f));
                    calmRingTransform.localScale = new Vector3(breathe, breathe, 1f);
                }
            }

            // 3. Rain cloud drift & falling raindrops
            if (rainFxGroup != null && rainFxGroup.activeSelf)
            {
                if (rainCloudTransform != null && _cloudHomeCached)
                {
                    float drift = Mathf.Sin(now * 1.4f) * 18f;
                    rainCloudTransform.anchoredPosition = new Vector2(_cloudHomeAnchoredPos.x + drift, _cloudHomeAnchoredPos.y);
                }
                if (raindropTransforms != null && _raindropsCached)
                {
                    for (int i = 0; i < raindropTransforms.Length && i < _raindropHomePos.Length; i++)
                    {
                        if (raindropTransforms[i] == null) continue;
                        float phase = ((now * 140f) + i * 37f) % 150f;
                        raindropTransforms[i].anchoredPosition = new Vector2(_raindropHomePos[i].x, _raindropHomePos[i].y - phase);
                    }
                }
            }

            // 4. Celebration sparkles
            if (celebrationFxGroup != null && celebrationFxGroup.activeSelf && sparkleTransforms != null)
            {
                for (int i = 0; i < sparkleTransforms.Length; i++)
                {
                    if (sparkleTransforms[i] == null) continue;
                    float twinkle = 0.78f + 0.32f * Mathf.Sin(now * 5.2f + i * 1.3f);
                    sparkleTransforms[i].localScale = new Vector3(twinkle, twinkle, 1f);
                    sparkleTransforms[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 2.5f + i) * 18f);
                }
            }

            // 5. Option card pop-in & click bounce
            if (_optionsPopTimer > 0f)
            {
                _optionsPopTimer = Mathf.Max(0f, _optionsPopTimer - Time.deltaTime);
            }
            if (_buttonPulseTimer > 0f)
            {
                _buttonPulseTimer = Mathf.Max(0f, _buttonPulseTimer - Time.deltaTime);
            }
            if (optionButtons != null)
            {
                for (int i = 0; i < optionButtons.Length; i++)
                {
                    if (optionButtons[i] == null || !optionButtons[i].gameObject.activeSelf) continue;
                    float scale = 1f;
                    if (_optionsPopTimer > 0f)
                    {
                        float t = 1f - (_optionsPopTimer / 0.35f);
                        scale = Mathf.Lerp(0.84f, 1f, t);
                    }
                    if (_buttonPulseTimer > 0f && i == _pulsedButtonIndex)
                    {
                        scale += Mathf.Sin((_buttonPulseTimer / 0.30f) * Mathf.PI) * 0.08f;
                    }
                    optionButtons[i].transform.localScale = new Vector3(scale, scale, 1f);
                }
            }

            // 6. Schedule card celebration pop when updated to Plan B
            if (_slotCelebrateTimer > 0f)
            {
                _slotCelebrateTimer = Mathf.Max(0f, _slotCelebrateTimer - Time.deltaTime);
            }
            if (scheduleSlotCards != null)
            {
                for (int i = 0; i < scheduleSlotCards.Length; i++)
                {
                    if (scheduleSlotCards[i] == null) continue;
                    float scale = 1f;
                    if (_slotCelebrateTimer > 0f && i == _slotCelebrateIndex)
                    {
                        scale = 1f + Mathf.Sin((_slotCelebrateTimer / 1.25f) * Mathf.PI * 2f) * 0.08f;
                    }
                    scheduleSlotCards[i].transform.localScale = new Vector3(scale, scale, 1f);
                }
            }
        }

        // --- UI & Art Helpers ---

        private void SetAliExpression(Sprite sprite)
        {
            if (aliCharacterImage != null && sprite != null)
            {
                aliCharacterImage.sprite = sprite;
            }
        }

        private void SetAliSpeech(string message)
        {
            if (aliSpeechBubbleObject != null) aliSpeechBubbleObject.SetActive(!string.IsNullOrEmpty(message));
            if (aliSpeechBubbleText != null) aliSpeechBubbleText.text = message ?? string.Empty;
        }

        private void SetRainVisible(bool visible)
        {
            if (rainFxGroup != null) rainFxGroup.SetActive(visible);
        }

        private void SetCelebrationVisible(bool visible)
        {
            if (celebrationFxGroup != null) celebrationFxGroup.SetActive(visible);
        }

        private static bool IsWeatherScenario(UnexpectedChangeScenario scenario)
        {
            if (scenario == null) return false;
            string combined = $"{scenario.unexpectedEventTitle} {scenario.unexpectedEventDetail}".ToLowerInvariant();
            return combined.Contains("rain") || combined.Contains("shower") || combined.Contains("cloud");
        }

        private static string BuildStorySpeech(UnexpectedChangeScenario scenario)
        {
            if (scenario == null) return "Can you help me today?";
            string lower = (scenario.scenarioId ?? string.Empty).ToLowerInvariant();
            if (lower.Contains("rain")) return "Uh oh! It started raining! What should I do?";
            if (lower.Contains("art")) return "Oh no! The paint jars ran out before Art time!";
            if (lower.Contains("bus")) return "Oh! Our bus was late and Show & Tell got shorter!";
            if (lower.Contains("library")) return "Look! Another class is using the library room right now!";
            return scenario.unexpectedEventDetail;
        }

        private Sprite PickIconForText(string text, bool isCopingStep, bool isCorrectOption)
        {
            string lower = (text ?? string.Empty).ToLowerInvariant();
            if (lower.Contains("breath") || lower.Contains("shoulder") || lower.Contains("count to 5"))
                return iconBreathSprite != null ? iconBreathSprite : iconScheduleSprite;
            if (lower.Contains("ask") || lower.Contains("share") || lower.Contains("fact"))
                return iconAskHelpSprite != null ? iconAskHelpSprite : iconScheduleSprite;
            if (lower.Contains("quiet") || lower.Contains("calm") || lower.Contains("flex"))
                return iconQuietBreakSprite != null ? iconQuietBreakSprite : iconBreathSprite;
            if (lower.Contains("paint") || lower.Contains("collage") || lower.Contains("art") || lower.Contains("draw"))
                return iconArtDrawSprite != null ? iconArtDrawSprite : iconScheduleSprite;
            if (lower.Contains("read") || lower.Contains("book") || lower.Contains("library") || lower.Contains("story"))
                return iconBookSprite != null ? iconBookSprite : iconScheduleSprite;
            if (lower.Contains("gym") || lower.Contains("relay") || lower.Contains("course") || lower.Contains("playground") || lower.Contains("garden"))
                return iconIndoorGameSprite != null ? iconIndoorGameSprite : iconScheduleSprite;
            if (lower.Contains("rain") || lower.Contains("puddle"))
                return iconRainSprite != null ? iconRainSprite : iconOopsSprite;
            if (!isCorrectOption && isCopingStep)
                return iconOopsSprite != null ? iconOopsSprite : iconScheduleSprite;
            return isCorrectOption && iconIndoorGameSprite != null ? iconIndoorGameSprite : iconScheduleSprite;
        }

        private void UpdateLevelPreview()
        {
            UnexpectedChangeLevelSpec spec = UnexpectedChangeCatalog.GetLevelSpec(_selectedLevel);
            if (selectedLevelPreviewText != null)
            {
                selectedLevelPreviewText.text = $"Selected: {spec.levelLabel}\n{spec.levelDescription}";
            }
        }

        private void RenderScheduleForScenario(UnexpectedChangeScenario scenario)
        {
            for (int i = 0; i < scheduleSlotCards.Length; i++)
            {
                bool hasSlot = i < scenario.scheduleItems.Length;
                bool isChanged = i == scenario.changedSlotIndex;

                if (scheduleSlotCards[i] != null)
                {
                    scheduleSlotCards[i].gameObject.SetActive(hasSlot);
                    scheduleSlotCards[i].color = isChanged ? SlotChangedColor : SlotNormalColor;
                }
                if (hasSlot && scheduleSlotIcons != null && i < scheduleSlotIcons.Length && scheduleSlotIcons[i] != null)
                {
                    Sprite icon = isChanged && IsWeatherScenario(scenario) && iconRainSprite != null
                        ? iconRainSprite
                        : PickIconForText(scenario.scheduleItems[i], false, true);
                    scheduleSlotIcons[i].sprite = icon != null ? icon : iconScheduleSprite;
                }
                if (hasSlot && i < scheduleTimeTexts.Length && scheduleTimeTexts[i] != null)
                {
                    scheduleTimeTexts[i].text = isChanged ? $"{scenario.scheduleTimes[i]} • CHANGE!" : scenario.scheduleTimes[i];
                }
                if (hasSlot && i < scheduleTitleTexts.Length && scheduleTitleTexts[i] != null)
                {
                    scheduleTitleTexts[i].text = scenario.scheduleItems[i];
                }
            }
        }

        private void UpdateScheduleSlotResolved(UnexpectedChangeScenario scenario)
        {
            int idx = scenario.changedSlotIndex;
            if (idx >= 0 && idx < scheduleSlotCards.Length && scheduleSlotCards[idx] != null)
            {
                scheduleSlotCards[idx].color = SlotResolvedColor;
            }
            if (idx >= 0 && scheduleSlotIcons != null && idx < scheduleSlotIcons.Length && scheduleSlotIcons[idx] != null)
            {
                Sprite icon = PickIconForText(scenario.resolvedSlotLabel, false, true);
                if (icon != null) scheduleSlotIcons[idx].sprite = icon;
            }
            if (idx >= 0 && idx < scheduleTimeTexts.Length && scheduleTimeTexts[idx] != null)
            {
                scheduleTimeTexts[idx].text = $"{scenario.scheduleTimes[idx]} • NEW PLAN!";
            }
            if (idx >= 0 && idx < scheduleTitleTexts.Length && scheduleTitleTexts[idx] != null)
            {
                scheduleTitleTexts[idx].text = scenario.resolvedSlotLabel;
            }
        }

        private void DisplayOptions(string[] options, bool isCopingStep)
        {
            UnexpectedChangeScenario scenario = _levelSpec.scenarios[_scenarioIndex];
            int correctIdx = isCopingStep ? scenario.bestCopingIndex : scenario.bestPlanBIndex;

            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool hasOption = options != null && i < options.Length;
                if (optionButtons[i] != null)
                {
                    optionButtons[i].gameObject.SetActive(hasOption);
                    optionButtons[i].interactable = hasOption;
                }
                if (hasOption && optionButtonLabels != null && i < optionButtonLabels.Length && optionButtonLabels[i] != null)
                {
                    optionButtonLabels[i].text = options[i];
                }
                if (hasOption && optionButtonIcons != null && i < optionButtonIcons.Length && optionButtonIcons[i] != null)
                {
                    Sprite icon = PickIconForText(options[i], isCopingStep, i == correctIdx);
                    optionButtonIcons[i].sprite = icon;
                    optionButtonIcons[i].gameObject.SetActive(icon != null);
                }
            }
        }

        private void SetOptionsInteractable(bool interactable)
        {
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] != null) optionButtons[i].interactable = interactable;
            }
        }

        private void UpdateHintUI()
        {
            if (hintButtonLabel != null)
            {
                hintButtonLabel.text = $"Hint ({_hintsRemaining})";
            }
            if (hintButton != null)
            {
                hintButton.interactable = !_inStoryReveal && _hintsRemaining > 0;
            }
        }

        private void ShowFeedback(string message, bool isPositive)
        {
            if (feedbackBannerObject != null) feedbackBannerObject.SetActive(true);
            if (feedbackBannerText != null) feedbackBannerText.text = message;
            if (feedbackBannerBackground != null)
            {
                feedbackBannerBackground.color = isPositive
                    ? new Color(0.76f, 0.94f, 0.82f, 1f)
                    : new Color(1.00f, 0.93f, 0.72f, 1f);
            }
        }

        private void ClearFeedback()
        {
            if (feedbackBannerObject != null) feedbackBannerObject.SetActive(false);
        }

        private void PopulateResultsScreen(ScoreResult result, string savedPath)
        {
            if (resultsHeadlineText != null)
            {
                resultsHeadlineText.text = $"Great Helping! Level {_selectedLevel} Complete!";
            }

            if (resultsFinalScoreText != null)
            {
                resultsFinalScoreText.text = result != null ? result.displayFinalScore : "N/A";
            }

            if (resultsSubScoresText != null)
            {
                var sb = new StringBuilder();
                if (result != null && result.subScores != null)
                {
                    for (int i = 0; i < result.subScores.Count; i++)
                    {
                        SubScoreEntry s = result.subScores[i];
                        sb.AppendLine($"• {s.label}: {s.displayValue}  ({s.note})");
                    }
                }
                resultsSubScoresText.text = sb.ToString().TrimEnd();
            }

            if (resultsRawMetricsText != null)
            {
                var sb = new StringBuilder();
                if (result != null && result.rawMetrics != null)
                {
                    for (int i = 0; i < result.rawMetrics.Count; i++)
                    {
                        RawMetricEntry m = result.rawMetrics[i];
                        sb.AppendLine($"• {m.label}: {m.displayValue}");
                    }
                }
                resultsRawMetricsText.text = sb.ToString().TrimEnd();
            }

            if (resultsDisclaimerText != null)
            {
                resultsDisclaimerText.text = result != null && !string.IsNullOrEmpty(result.prototypeDisclaimer)
                    ? result.prototypeDisclaimer
                    : ScoringUtility.DefaultPrototypeDisclaimer;
            }

            UpdateResultsSaveDisplay(savedPath);
        }

        private void UpdateResultsSaveDisplay(string savedPath)
        {
            bool hasUnsaved = telemetryService != null && telemetryService.HasUnsavedCompletedSession;
            if (retrySaveButton != null)
            {
                retrySaveButton.gameObject.SetActive(hasUnsaved);
            }

            if (resultsTelemetryStatusText != null)
            {
                if (telemetryService != null && telemetryService.LastSaveSucceeded)
                {
                    resultsTelemetryStatusText.text = $"Saved Telemetry JSON: {telemetryService.LastSavedFilePath}";
                }
                else if (hasUnsaved)
                {
                    resultsTelemetryStatusText.text = $"Could not save telemetry yet ({telemetryService.LastSaveError}). Tap Retry Save.";
                }
                else
                {
                    resultsTelemetryStatusText.text = string.IsNullOrEmpty(savedPath)
                        ? "Telemetry recorded in memory."
                        : $"Saved Telemetry JSON: {savedPath}";
                }
            }
        }

        private void ScheduleTransition(IEnumerator routine)
        {
            StopPendingTransition();
            _transitionCoroutine = StartCoroutine(routine);
        }

        private void StopPendingTransition()
        {
            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = null;
            }
        }

        private IEnumerator AdvanceToPlanBStep()
        {
            yield return new WaitForSeconds(0.95f);
            _transitionCoroutine = null;
            if (!_isRunning) yield break;

            _stepPhase = AdaptationStepPhase.ChoosePlanB;
            _optionsPopTimer = 0.35f;
            ClearFeedback();
            PresentCurrentScenarioStep();
        }

        private IEnumerator AdvanceToNextScenarioOrFinish()
        {
            yield return new WaitForSeconds(1.35f);
            _transitionCoroutine = null;
            if (!_isRunning) yield break;

            _scenarioIndex++;
            _hadMistakeOrHintInScenario = false;
            SetCelebrationVisible(false);
            ClearFeedback();

            if (_levelSpec != null && _scenarioIndex < _levelSpec.scenarios.Count)
            {
                PresentStoryRevealForCurrentScenario();
            }
            else
            {
                CompleteActivity();
            }
        }
    }
}
