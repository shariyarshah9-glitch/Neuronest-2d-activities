using System.Collections.Generic;
using System.IO;
using NeuroNest.Activities.UnexpectedChange;
using NeuroNest.Telemetry;
using NeuroNest.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeuroNest.Editor
{
    /// <summary>
    /// Generates expressive 2D cartoon artwork (Ali character expressions, school backdrop,
    /// rain weather FX, sparkle celebration stars, and illustrated schedule/action icons)
    /// and builds Assets/Scenes/UnexpectedChangeDay.unity as an interactive story adventure.
    /// </summary>
    public static class UnexpectedChangeSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/UnexpectedChangeDay.unity";
        private const string SpriteFolder = "Assets/Sprites/UnexpectedChange";

        [MenuItem("NeuroNest/Build Activity 2 - Unexpected Change Day")]
        public static void BuildScene()
        {
            EnsureFolders();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/RoundedCard.png");
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/RoundedPill.png");
            Dictionary<string, Sprite> art = GenerateCartoonArt();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.backgroundColor = new Color(0.84f, 0.93f, 0.99f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();

            // 2. EventSystem
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 3. Systems
            GameObject systemsGo = new GameObject("UnexpectedChangeSystems");
            UnexpectedChangeController controller = systemsGo.AddComponent<UnexpectedChangeController>();
            TelemetryService telemetryService = systemsGo.AddComponent<TelemetryService>();
            ActivityHubController hubController = systemsGo.AddComponent<ActivityHubController>();

            // 4. Canvas
            GameObject canvasGo = new GameObject("UnexpectedChangeCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Cartoon School Backdrop
            CreatePanel("SchoolBackdrop", canvasGo.transform, Color.white, art["SchoolBackdrop"], Vector2.zero, Vector2.one);

            // --- Screen 1: Welcome (Ali + School + Start) ---
            GameObject welcomeScreen = CreatePanel("WelcomeScreen", canvasGo.transform, new Color(0.10f, 0.22f, 0.36f, 0.48f), null, Vector2.zero, Vector2.one);
            GameObject welcomeCard = CreatePanel("WelcomeCard", welcomeScreen.transform, Color.white, cardSprite, new Vector2(0.14f, 0.12f), new Vector2(0.86f, 0.88f));
            CreatePanel("WelcomeAli", welcomeCard.transform, Color.white, art["Ali_Happy"], new Vector2(0.05f, 0.14f), new Vector2(0.35f, 0.88f));
            CreateChildText("Badge", welcomeCard.transform, uiFont, "NEURONEST • STORY ADVENTURE", 24,
                new Color(0.18f, 0.54f, 0.78f, 1f), FontStyle.Bold, new Vector2(0.37f, 0.76f), new Vector2(0.94f, 0.90f), TextAnchor.MiddleLeft);
            CreateChildText("Title", welcomeCard.transform, uiFont, "Unexpected Change Day", 54,
                new Color(0.12f, 0.20f, 0.32f, 1f), FontStyle.Bold, new Vector2(0.37f, 0.56f), new Vector2(0.94f, 0.76f), TextAnchor.MiddleLeft);
            CreateChildText("Subtitle", welcomeCard.transform, uiFont,
                "Help Ali through his school day!\nWhen plans suddenly change, help him stay calm and pick a fun Plan B.",
                27, new Color(0.26f, 0.34f, 0.44f, 1f), FontStyle.Normal, new Vector2(0.37f, 0.32f), new Vector2(0.94f, 0.55f), TextAnchor.MiddleLeft);
            Button welcomePlayBtn = CreateActionButton("PlayButton", welcomeCard.transform, uiFont, pillSprite,
                new Color(0.18f, 0.64f, 0.46f, 1f), "Meet Ali & Start!", 34, new Vector2(0.42f, 0.11f), new Vector2(0.88f, 0.27f));

            // --- Screen 2: Meet Ali & His Daily Schedule (Instructions) ---
            GameObject instructionsScreen = CreatePanel("InstructionsScreen", canvasGo.transform, new Color(0.10f, 0.22f, 0.36f, 0.52f), null, Vector2.zero, Vector2.one);
            GameObject instCard = CreatePanel("InstructionsCard", instructionsScreen.transform, Color.white, cardSprite, new Vector2(0.09f, 0.09f), new Vector2(0.91f, 0.91f));
            CreateChildText("Title", instCard.transform, uiFont, "Meet Ali & His School Schedule", 44,
                new Color(0.12f, 0.20f, 0.32f, 1f), FontStyle.Bold, new Vector2(0.06f, 0.83f), new Vector2(0.94f, 0.95f));
            CreatePanel("InstAli", instCard.transform, Color.white, art["Ali_Happy"], new Vector2(0.04f, 0.28f), new Vector2(0.24f, 0.80f));

            // 4 Visual Schedule Preview Cards
            string[] previewLabels = { "1. Arrive at School", "2. Study in Class", "3. Outdoor Recess", "4. Art Activity" };
            string[] previewIcons = { "Icon_Schedule", "Icon_Book", "Icon_IndoorGame", "Icon_ArtDraw" };
            for (int i = 0; i < 4; i++)
            {
                float xMin = 0.26f + i * 0.175f;
                GameObject pSlot = CreatePanel($"PreviewSlot_{i + 1}", instCard.transform, new Color(0.94f, 0.98f, 1f, 1f), cardSprite,
                    new Vector2(xMin, 0.54f), new Vector2(xMin + 0.16f, 0.80f));
                CreatePanel("Icon", pSlot.transform, Color.white, art[previewIcons[i]], new Vector2(0.24f, 0.38f), new Vector2(0.76f, 0.88f));
                CreateChildText("Label", pSlot.transform, uiFont, previewLabels[i], 20,
                    new Color(0.12f, 0.22f, 0.34f, 1f), FontStyle.Bold, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.36f));
            }

            CreateChildText("StoryStepsText", instCard.transform, uiFont,
                "• Sometimes rain or a surprise changes Ali's plan!\n" +
                "• First help Ali take a calm breath, then help him pick a fun Plan B to update his schedule!",
                26, new Color(0.22f, 0.30f, 0.40f, 1f), FontStyle.Normal, new Vector2(0.26f, 0.25f), new Vector2(0.94f, 0.50f), TextAnchor.MiddleLeft);

            Button instBackBtn = CreateActionButton("BackButton", instCard.transform, uiFont, pillSprite,
                new Color(0.55f, 0.62f, 0.70f, 1f), "Back", 28, new Vector2(0.12f, 0.07f), new Vector2(0.34f, 0.20f));
            Button instNextBtn = CreateActionButton("ChooseLevelButton", instCard.transform, uiFont, pillSprite,
                new Color(0.20f, 0.56f, 0.84f, 1f), "Choose Level", 32, new Vector2(0.46f, 0.07f), new Vector2(0.88f, 0.20f));

            // --- Screen 3: Level Select ---
            GameObject levelSelectScreen = CreatePanel("LevelSelectScreen", canvasGo.transform, new Color(0.10f, 0.22f, 0.36f, 0.52f), null, Vector2.zero, Vector2.one);
            GameObject lvlCard = CreatePanel("LevelSelectCard", levelSelectScreen.transform, Color.white, cardSprite, new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f));
            CreateChildText("Title", lvlCard.transform, uiFont, "Pick Ali's Day Level", 46,
                new Color(0.12f, 0.20f, 0.32f, 1f), FontStyle.Bold, new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.95f));
            Button lvl1Btn = CreateActionButton("Level1Button", lvlCard.transform, uiFont, cardSprite,
                new Color(0.22f, 0.70f, 0.48f, 1f), "Level 1: Easy\n(1 Change)", 29, new Vector2(0.07f, 0.49f), new Vector2(0.33f, 0.77f));
            Button lvl2Btn = CreateActionButton("Level2Button", lvlCard.transform, uiFont, cardSprite,
                new Color(0.92f, 0.62f, 0.18f, 1f), "Level 2: Medium\n(2 Changes)", 29, new Vector2(0.37f, 0.49f), new Vector2(0.63f, 0.77f));
            Button lvl3Btn = CreateActionButton("Level3Button", lvlCard.transform, uiFont, cardSprite,
                new Color(0.82f, 0.36f, 0.40f, 1f), "Level 3: Hard\n(3 Changes)", 29, new Vector2(0.67f, 0.49f), new Vector2(0.93f, 0.77f));
            Text selectedLevelPreview = CreateChildText("SelectedLevelPreview", lvlCard.transform, uiFont, "Selected: Level 1: Easy",
                26, new Color(0.20f, 0.30f, 0.42f, 1f), FontStyle.Bold, new Vector2(0.08f, 0.26f), new Vector2(0.92f, 0.45f));
            Button lvlBackBtn = CreateActionButton("BackButton", lvlCard.transform, uiFont, pillSprite,
                new Color(0.55f, 0.62f, 0.70f, 1f), "Back", 28, new Vector2(0.10f, 0.08f), new Vector2(0.32f, 0.21f));
            Button beginBtn = CreateActionButton("StartActivityButton", lvlCard.transform, uiFont, pillSprite,
                new Color(0.18f, 0.56f, 0.86f, 1f), "Start Ali's Day!", 34, new Vector2(0.46f, 0.08f), new Vector2(0.90f, 0.21f));

            // --- Screen 4: Interactive Cartoon Story Gameplay ---
            GameObject gameplayScreen = CreatePanel("GameplayScreen", canvasGo.transform, Color.clear, null, Vector2.zero, Vector2.one);

            // Top HUD Bar
            GameObject levelPill = CreatePanel("LevelPill", gameplayScreen.transform, new Color(0.18f, 0.34f, 0.54f, 0.95f), pillSprite,
                new Vector2(0.03f, 0.90f), new Vector2(0.27f, 0.97f));
            Text levelBadgeText = CreateChildText("LevelBadgeText", levelPill.transform, uiFont, "Level 1: Easy", 22, Color.white, FontStyle.Bold, Vector2.zero, Vector2.one);

            GameObject titleBanner = CreatePanel("ActivityTitlePill", gameplayScreen.transform, Color.white, pillSprite,
                new Vector2(0.30f, 0.90f), new Vector2(0.70f, 0.97f));
            CreateChildText("TitleText", titleBanner.transform, uiFont, "Ali's School Day Schedule", 26,
                new Color(0.12f, 0.22f, 0.34f, 1f), FontStyle.Bold, Vector2.zero, Vector2.one);

            GameObject progressPill = CreatePanel("ProgressPill", gameplayScreen.transform, new Color(0.18f, 0.62f, 0.46f, 0.95f), pillSprite,
                new Vector2(0.73f, 0.90f), new Vector2(0.97f, 0.97f));
            Text progressBadgeText = CreateChildText("ProgressBadgeText", progressPill.transform, uiFont, "Story 1 of 1", 22, Color.white, FontStyle.Bold, Vector2.zero, Vector2.one);

            // Visual 4-Card Daily Schedule Row (with icons!)
            Image[] slotCards = new Image[4];
            Image[] slotIcons = new Image[4];
            Text[] slotTimes = new Text[4];
            Text[] slotTitles = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                float xMin = 0.03f + i * 0.24f;
                float xMax = xMin + 0.22f;
                GameObject slotGo = CreatePanel($"ScheduleSlot_{i + 1}", gameplayScreen.transform, Color.white, cardSprite,
                    new Vector2(xMin, 0.72f), new Vector2(xMax, 0.88f));
                slotCards[i] = slotGo.GetComponent<Image>();

                GameObject iconGo = CreatePanel("SlotIcon", slotGo.transform, Color.white, art["Icon_Schedule"],
                    new Vector2(0.05f, 0.16f), new Vector2(0.29f, 0.84f));
                slotIcons[i] = iconGo.GetComponent<Image>();

                slotTimes[i] = CreateChildText("TimeText", slotGo.transform, uiFont, "9:00 AM", 18,
                    new Color(0.24f, 0.36f, 0.50f, 1f), FontStyle.Bold, new Vector2(0.31f, 0.60f), new Vector2(0.95f, 0.90f), TextAnchor.MiddleLeft);
                slotTitles[i] = CreateChildText("ActivityText", slotGo.transform, uiFont, "Activity", 21,
                    new Color(0.12f, 0.20f, 0.32f, 1f), FontStyle.Bold, new Vector2(0.31f, 0.08f), new Vector2(0.95f, 0.62f), TextAnchor.MiddleLeft);
            }

            // Left Story Stage: Animated Weather / Celebration + Interactive Ali Character + Speech Bubble
            GameObject storyStage = CreatePanel("AliStoryStage", gameplayScreen.transform, new Color(1f, 1f, 1f, 0.38f), cardSprite,
                new Vector2(0.03f, 0.13f), new Vector2(0.35f, 0.69f));

            // Rain FX Layer
            GameObject rainGroup = new GameObject("RainFxGroup");
            rainGroup.transform.SetParent(storyStage.transform, false);
            RectTransform rainRt = rainGroup.AddComponent<RectTransform>();
            rainRt.anchorMin = Vector2.zero;
            rainRt.anchorMax = Vector2.one;
            rainRt.offsetMin = Vector2.zero;
            rainRt.offsetMax = Vector2.zero;

            GameObject cloudGo = CreatePanel("RainCloud", rainGroup.transform, Color.white, art["RainCloud"],
                new Vector2(0.12f, 0.73f), new Vector2(0.88f, 0.96f));
            RectTransform[] raindropRts = new RectTransform[6];
            for (int i = 0; i < 6; i++)
            {
                float rx = 0.20f + i * 0.12f;
                float ry = 0.62f + (i % 2) * 0.08f;
                GameObject dropGo = CreatePanel($"Raindrop_{i + 1}", rainGroup.transform, Color.white, art["Raindrop"],
                    new Vector2(rx, ry), new Vector2(rx + 0.05f, ry + 0.09f));
                raindropRts[i] = dropGo.GetComponent<RectTransform>();
            }
            rainGroup.SetActive(false);

            // Calm Breathing Halo Ring behind Ali
            GameObject calmRingGo = CreatePanel("CalmBreathingRing", storyStage.transform, new Color(0.45f, 0.85f, 0.75f, 0.32f), pillSprite,
                new Vector2(0.18f, 0.06f), new Vector2(0.82f, 0.64f));
            calmRingGo.SetActive(false);

            // Ali Clickable Character
            GameObject aliGo = CreatePanel("AliCharacter", storyStage.transform, Color.white, art["Ali_Worried"],
                new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.60f));
            Button aliButton = aliGo.AddComponent<Button>();
            aliButton.transition = Selectable.Transition.None;
            Image aliImage = aliGo.GetComponent<Image>();

            // Sparkle Celebration FX Layer
            GameObject celebGroup = new GameObject("CelebrationFxGroup");
            celebGroup.transform.SetParent(storyStage.transform, false);
            RectTransform celebRt = celebGroup.AddComponent<RectTransform>();
            celebRt.anchorMin = Vector2.zero;
            celebRt.anchorMax = Vector2.one;
            celebRt.offsetMin = Vector2.zero;
            celebRt.offsetMax = Vector2.zero;
            RectTransform[] sparkleRts = new RectTransform[4];
            Vector2[] sparkleMins = { new Vector2(0.08f, 0.48f), new Vector2(0.80f, 0.48f), new Vector2(0.14f, 0.16f), new Vector2(0.76f, 0.16f) };
            for (int i = 0; i < 4; i++)
            {
                GameObject starGo = CreatePanel($"Sparkle_{i + 1}", celebGroup.transform, Color.white, art["SparkleStar"],
                    sparkleMins[i], sparkleMins[i] + new Vector2(0.12f, 0.12f));
                sparkleRts[i] = starGo.GetComponent<RectTransform>();
            }
            celebGroup.SetActive(false);

            // Ali Speech Bubble
            GameObject speechBubbleGo = CreatePanel("AliSpeechBubble", storyStage.transform, Color.white, cardSprite,
                new Vector2(0.06f, 0.60f), new Vector2(0.94f, 0.80f));
            Text aliSpeechText = CreateChildText("SpeechText", speechBubbleGo.transform, uiFont, "Uh oh! It started raining!", 21,
                new Color(0.14f, 0.22f, 0.34f, 1f), FontStyle.Bold, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));

            // Right Interaction Area: Event Card + Help Ali Story Button / Illustrated Choice Grid
            GameObject eventCard = CreatePanel("UnexpectedEventCard", gameplayScreen.transform, new Color(1f, 0.97f, 0.88f, 1f), cardSprite,
                new Vector2(0.37f, 0.53f), new Vector2(0.97f, 0.69f));
            Text eventTitleText = CreateChildText("EventTitle", eventCard.transform, uiFont, "Surprise Change!", 28,
                new Color(0.72f, 0.36f, 0.08f, 1f), FontStyle.Bold, new Vector2(0.04f, 0.54f), new Vector2(0.96f, 0.92f), TextAnchor.MiddleLeft);
            Text eventDetailText = CreateChildText("EventDetail", eventCard.transform, uiFont, "What happened?", 23,
                new Color(0.22f, 0.28f, 0.36f, 1f), FontStyle.Normal, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.54f), TextAnchor.MiddleLeft);

            Text stepQuestionText = CreateChildText("StepQuestionText", gameplayScreen.transform, uiFont, "Oops! Look at what changed!", 26,
                new Color(0.12f, 0.22f, 0.34f, 1f), FontStyle.Bold, new Vector2(0.37f, 0.45f), new Vector2(0.97f, 0.52f), TextAnchor.MiddleLeft);

            // Story Reveal "Help Ali!" CTA Button
            Button helpAliBtn = CreateActionButton("HelpAliButton", gameplayScreen.transform, uiFont, pillSprite,
                new Color(0.18f, 0.64f, 0.46f, 1f), "Help Ali!  ->", 36, new Vector2(0.46f, 0.22f), new Vector2(0.88f, 0.39f));

            // Illustrated Option Cards Container (2x2)
            GameObject optionsPanel = new GameObject("OptionsPanel");
            optionsPanel.transform.SetParent(gameplayScreen.transform, false);
            RectTransform optsRt = optionsPanel.AddComponent<RectTransform>();
            optsRt.anchorMin = new Vector2(0.37f, 0.14f);
            optsRt.anchorMax = new Vector2(0.97f, 0.44f);
            optsRt.offsetMin = Vector2.zero;
            optsRt.offsetMax = Vector2.zero;

            Button[] optButtons = new Button[4];
            Image[] optIcons = new Image[4];
            Text[] optLabels = new Text[4];
            Vector2[] optMins =
            {
                new Vector2(0.00f, 0.52f),
                new Vector2(0.515f, 0.52f),
                new Vector2(0.00f, 0.00f),
                new Vector2(0.515f, 0.00f)
            };
            Vector2[] optMaxs =
            {
                new Vector2(0.485f, 1.00f),
                new Vector2(1.00f, 1.00f),
                new Vector2(0.485f, 0.48f),
                new Vector2(1.00f, 0.48f)
            };

            for (int i = 0; i < 4; i++)
            {
                GameObject cardBtnGo = CreatePanel($"OptionButton_{i + 1}", optionsPanel.transform, new Color(0.22f, 0.52f, 0.82f, 1f), cardSprite, optMins[i], optMaxs[i]);
                Button cardBtn = cardBtnGo.AddComponent<Button>();
                ColorBlock cb = cardBtn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(0.95f, 0.98f, 1f, 1f);
                cb.pressedColor = new Color(0.84f, 0.90f, 0.96f, 1f);
                cb.disabledColor = new Color(0.88f, 0.88f, 0.90f, 0.85f);
                cardBtn.colors = cb;

                GameObject icoGo = CreatePanel("OptionIcon", cardBtnGo.transform, Color.white, art["Icon_Breath"],
                    new Vector2(0.05f, 0.18f), new Vector2(0.24f, 0.82f));
                Text lbl = CreateChildText("Label", cardBtnGo.transform, uiFont, $"Choice {i + 1}", 21,
                    Color.white, FontStyle.Bold, new Vector2(0.27f, 0.08f), new Vector2(0.96f, 0.92f), TextAnchor.MiddleLeft);

                optButtons[i] = cardBtn;
                optIcons[i] = icoGo.GetComponent<Image>();
                optLabels[i] = lbl;
            }
            optionsPanel.SetActive(false);

            // Supportive Feedback Banner (bottom center) + Hint Button
            GameObject feedbackGo = CreatePanel("SupportiveFeedbackBanner", gameplayScreen.transform, new Color(0.76f, 0.94f, 0.82f, 1f), pillSprite,
                new Vector2(0.15f, 0.03f), new Vector2(0.76f, 0.115f));
            Text feedbackText = CreateChildText("FeedbackText", feedbackGo.transform, uiFont, "Great helping!", 21,
                new Color(0.12f, 0.20f, 0.30f, 1f), FontStyle.Bold, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));
            feedbackGo.SetActive(false);

            Button hintBtn = CreateActionButton("HintButton", gameplayScreen.transform, uiFont, pillSprite,
                new Color(0.45f, 0.46f, 0.84f, 1f), "Hint (3)", 25, new Vector2(0.78f, 0.03f), new Vector2(0.97f, 0.115f));
            Text hintLabel = hintBtn.GetComponentInChildren<Text>();

            // --- Screen 5: Results ---
            GameObject resultsScreen = CreatePanel("ResultsScreen", canvasGo.transform, new Color(0.10f, 0.22f, 0.36f, 0.65f), null, Vector2.zero, Vector2.one);
            GameObject resCard = CreatePanel("ResultsCard", resultsScreen.transform, Color.white, cardSprite, new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.92f));
            CreatePanel("ResultsAli", resCard.transform, Color.white, art["Ali_Celebrating"], new Vector2(0.04f, 0.62f), new Vector2(0.20f, 0.90f));
            Text resHeadline = CreateChildText("Headline", resCard.transform, uiFont, "Great Helping! Level 1 Complete!", 38,
                new Color(0.12f, 0.22f, 0.34f, 1f), FontStyle.Bold, new Vector2(0.22f, 0.84f), new Vector2(0.95f, 0.95f), TextAnchor.MiddleLeft);

            GameObject scoreBox = CreatePanel("FinalScoreBox", resCard.transform, new Color(0.86f, 0.95f, 0.90f, 1f), cardSprite,
                new Vector2(0.22f, 0.62f), new Vector2(0.45f, 0.82f));
            CreateChildText("ScoreLabel", scoreBox.transform, uiFont, "Final Score", 20, new Color(0.24f, 0.36f, 0.46f, 1f), FontStyle.Bold, new Vector2(0.06f, 0.60f), new Vector2(0.94f, 0.92f));
            Text resFinalScore = CreateChildText("ScoreValue", scoreBox.transform, uiFont, "0.0 / 100", 34, new Color(0.12f, 0.22f, 0.34f, 1f), FontStyle.Bold, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.62f));

            GameObject subBox = CreatePanel("SubScoresBox", resCard.transform, new Color(0.92f, 0.96f, 1f, 1f), cardSprite,
                new Vector2(0.47f, 0.56f), new Vector2(0.95f, 0.82f));
            Text resSubScores = CreateChildText("SubScoresText", subBox.transform, uiFont, "Sub-scores...", 19,
                new Color(0.14f, 0.24f, 0.36f, 1f), FontStyle.Normal, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), TextAnchor.MiddleLeft);

            GameObject rawBox = CreatePanel("RawMetricsBox", resCard.transform, new Color(0.98f, 0.97f, 0.92f, 1f), cardSprite,
                new Vector2(0.05f, 0.27f), new Vector2(0.95f, 0.54f));
            Text resRawMetrics = CreateChildText("RawMetricsText", rawBox.transform, uiFont, "Raw metrics...", 20,
                new Color(0.18f, 0.26f, 0.36f, 1f), FontStyle.Normal, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), TextAnchor.MiddleLeft);

            Text resTelemetryStatus = CreateChildText("TelemetryStatusText", resCard.transform, uiFont, "Telemetry JSON path", 17,
                new Color(0.28f, 0.36f, 0.46f, 1f), FontStyle.Normal, new Vector2(0.05f, 0.20f), new Vector2(0.75f, 0.26f), TextAnchor.MiddleLeft);
            Button retrySaveBtn = CreateActionButton("RetrySaveButton", resCard.transform, uiFont, pillSprite,
                new Color(0.86f, 0.52f, 0.18f, 1f), "Retry Save", 19, new Vector2(0.77f, 0.20f), new Vector2(0.95f, 0.26f));
            retrySaveBtn.gameObject.SetActive(false);

            Text resDisclaimer = CreateChildText("DisclaimerText", resCard.transform, uiFont, "Disclaimer", 17,
                new Color(0.34f, 0.42f, 0.50f, 1f), FontStyle.Italic, new Vector2(0.05f, 0.13f), new Vector2(0.95f, 0.20f));

            Button replayBtn = CreateActionButton("ReplayButton", resCard.transform, uiFont, pillSprite,
                new Color(0.18f, 0.64f, 0.46f, 1f), "Play Again", 28, new Vector2(0.18f, 0.03f), new Vector2(0.46f, 0.12f));
            Button levelsBtn = CreateActionButton("ChooseLevelButton", resCard.transform, uiFont, pillSprite,
                new Color(0.20f, 0.56f, 0.84f, 1f), "Choose Level", 28, new Vector2(0.54f, 0.03f), new Vector2(0.82f, 0.12f));

            // Always-accessible Back to Hub button (bottom-left)
            Button backToHubBtn = CreateActionButton("BackToHubButton", canvasGo.transform, uiFont, pillSprite,
                new Color(0.24f, 0.34f, 0.46f, 0.94f), "< Hub", 24, new Vector2(0.015f, 0.025f), new Vector2(0.125f, 0.105f));

            // 5. Wire Serialized Fields
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("welcomeScreen").objectReferenceValue = welcomeScreen;
            so.FindProperty("instructionsScreen").objectReferenceValue = instructionsScreen;
            so.FindProperty("levelSelectScreen").objectReferenceValue = levelSelectScreen;
            so.FindProperty("gameplayScreen").objectReferenceValue = gameplayScreen;
            so.FindProperty("resultsScreen").objectReferenceValue = resultsScreen;
            so.FindProperty("selectedLevelPreviewText").objectReferenceValue = selectedLevelPreview;

            so.FindProperty("aliCharacterImage").objectReferenceValue = aliImage;
            so.FindProperty("aliRect").objectReferenceValue = aliGo.GetComponent<RectTransform>();
            so.FindProperty("aliSpeechBubbleObject").objectReferenceValue = speechBubbleGo;
            so.FindProperty("aliSpeechBubbleText").objectReferenceValue = aliSpeechText;
            so.FindProperty("calmRingTransform").objectReferenceValue = calmRingGo.GetComponent<RectTransform>();
            so.FindProperty("aliHappySprite").objectReferenceValue = art["Ali_Happy"];
            so.FindProperty("aliWorriedSprite").objectReferenceValue = art["Ali_Worried"];
            so.FindProperty("aliCalmSprite").objectReferenceValue = art["Ali_Calm"];
            so.FindProperty("aliCelebratingSprite").objectReferenceValue = art["Ali_Celebrating"];

            so.FindProperty("optionsPanelObject").objectReferenceValue = optionsPanel;
            so.FindProperty("helpAliButtonObject").objectReferenceValue = helpAliBtn.gameObject;
            so.FindProperty("helpAliButton").objectReferenceValue = helpAliBtn;
            so.FindProperty("rainFxGroup").objectReferenceValue = rainGroup;
            so.FindProperty("rainCloudTransform").objectReferenceValue = cloudGo.GetComponent<RectTransform>();
            SetObjectArray(so.FindProperty("raindropTransforms"), raindropRts);
            so.FindProperty("celebrationFxGroup").objectReferenceValue = celebGroup;
            SetObjectArray(so.FindProperty("sparkleTransforms"), sparkleRts);

            so.FindProperty("levelBadgeText").objectReferenceValue = levelBadgeText;
            so.FindProperty("progressBadgeText").objectReferenceValue = progressBadgeText;
            SetObjectArray(so.FindProperty("scheduleSlotCards"), slotCards);
            SetObjectArray(so.FindProperty("scheduleSlotIcons"), slotIcons);
            SetObjectArray(so.FindProperty("scheduleTimeTexts"), slotTimes);
            SetObjectArray(so.FindProperty("scheduleTitleTexts"), slotTitles);

            so.FindProperty("eventTitleText").objectReferenceValue = eventTitleText;
            so.FindProperty("eventDetailText").objectReferenceValue = eventDetailText;
            so.FindProperty("stepQuestionText").objectReferenceValue = stepQuestionText;
            SetObjectArray(so.FindProperty("optionButtons"), optButtons);
            SetObjectArray(so.FindProperty("optionButtonIcons"), optIcons);
            SetObjectArray(so.FindProperty("optionButtonLabels"), optLabels);
            so.FindProperty("hintButton").objectReferenceValue = hintBtn;
            so.FindProperty("hintButtonLabel").objectReferenceValue = hintLabel;

            so.FindProperty("iconBreathSprite").objectReferenceValue = art["Icon_Breath"];
            so.FindProperty("iconAskHelpSprite").objectReferenceValue = art["Icon_AskHelp"];
            so.FindProperty("iconQuietBreakSprite").objectReferenceValue = art["Icon_QuietBreak"];
            so.FindProperty("iconIndoorGameSprite").objectReferenceValue = art["Icon_IndoorGame"];
            so.FindProperty("iconArtDrawSprite").objectReferenceValue = art["Icon_ArtDraw"];
            so.FindProperty("iconBookSprite").objectReferenceValue = art["Icon_Book"];
            so.FindProperty("iconOopsSprite").objectReferenceValue = art["Icon_Oops"];
            so.FindProperty("iconScheduleSprite").objectReferenceValue = art["Icon_Schedule"];
            so.FindProperty("iconRainSprite").objectReferenceValue = art["Icon_Rain"];

            so.FindProperty("feedbackBannerObject").objectReferenceValue = feedbackGo;
            so.FindProperty("feedbackBannerBackground").objectReferenceValue = feedbackGo.GetComponent<Image>();
            so.FindProperty("feedbackBannerText").objectReferenceValue = feedbackText;

            so.FindProperty("resultsHeadlineText").objectReferenceValue = resHeadline;
            so.FindProperty("resultsFinalScoreText").objectReferenceValue = resFinalScore;
            so.FindProperty("resultsSubScoresText").objectReferenceValue = resSubScores;
            so.FindProperty("resultsRawMetricsText").objectReferenceValue = resRawMetrics;
            so.FindProperty("resultsTelemetryStatusText").objectReferenceValue = resTelemetryStatus;
            so.FindProperty("resultsDisclaimerText").objectReferenceValue = resDisclaimer;
            so.FindProperty("retrySaveButton").objectReferenceValue = retrySaveBtn;
            so.FindProperty("telemetryService").objectReferenceValue = telemetryService;
            so.ApplyModifiedPropertiesWithoutUndo();

            // 6. Persistent Button Listeners
            UnityEventTools.AddPersistentListener(welcomePlayBtn.onClick, controller.GoToInstructions);
            UnityEventTools.AddPersistentListener(instBackBtn.onClick, controller.GoToWelcome);
            UnityEventTools.AddPersistentListener(instNextBtn.onClick, controller.GoToLevelSelect);
            UnityEventTools.AddIntPersistentListener(lvl1Btn.onClick, controller.ChooseLevel, 1);
            UnityEventTools.AddIntPersistentListener(lvl2Btn.onClick, controller.ChooseLevel, 2);
            UnityEventTools.AddIntPersistentListener(lvl3Btn.onClick, controller.ChooseLevel, 3);
            UnityEventTools.AddPersistentListener(lvlBackBtn.onClick, controller.GoToInstructions);
            UnityEventTools.AddPersistentListener(beginBtn.onClick, controller.StartSelectedActivity);

            UnityEventTools.AddPersistentListener(aliButton.onClick, controller.OnAliCharacterClicked);
            UnityEventTools.AddPersistentListener(helpAliBtn.onClick, controller.OnHelpAliClicked);
            for (int i = 0; i < 4; i++)
            {
                UnityEventTools.AddIntPersistentListener(optButtons[i].onClick, controller.OnOptionClicked, i);
            }
            UnityEventTools.AddPersistentListener(hintBtn.onClick, controller.OnHintButtonClicked);
            UnityEventTools.AddPersistentListener(retrySaveBtn.onClick, controller.OnRetrySaveClicked);
            UnityEventTools.AddPersistentListener(replayBtn.onClick, controller.ReplayCurrentLevel);
            UnityEventTools.AddPersistentListener(levelsBtn.onClick, controller.GoToLevelSelect);
            UnityEventTools.AddPersistentListener(backToHubBtn.onClick, hubController.ReturnToHub);

            controller.ShowScreen(UnexpectedChangeScreen.Welcome);

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NeuroNest Builder] Interactive cartoon Unexpected Change Day scene built cleanly.");
        }

        // --- Procedural Cartoon Art Generator ---

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Sprites")) AssetDatabase.CreateFolder("Assets", "Sprites");
            if (!AssetDatabase.IsValidFolder(SpriteFolder)) AssetDatabase.CreateFolder("Assets/Sprites", "UnexpectedChange");
        }

        private static Dictionary<string, Sprite> GenerateCartoonArt()
        {
            var dict = new Dictionary<string, Sprite>();
            dict["SchoolBackdrop"] = SaveSprite("SchoolBackdrop", DrawSchoolBackdrop(512, 288));
            dict["Ali_Happy"] = SaveSprite("Ali_Happy", DrawAliCharacter(192, 224, 0));
            dict["Ali_Worried"] = SaveSprite("Ali_Worried", DrawAliCharacter(192, 224, 1));
            dict["Ali_Calm"] = SaveSprite("Ali_Calm", DrawAliCharacter(192, 224, 2));
            dict["Ali_Celebrating"] = SaveSprite("Ali_Celebrating", DrawAliCharacter(192, 224, 3));
            dict["RainCloud"] = SaveSprite("RainCloud", DrawRainCloud(192, 96));
            dict["Raindrop"] = SaveSprite("Raindrop", DrawRaindrop(32, 48));
            dict["SparkleStar"] = SaveSprite("SparkleStar", DrawSparkleStar(64, 64));

            dict["Icon_Breath"] = SaveSprite("Icon_Breath", DrawBadgeIcon(96, 96, new Color(0.28f, 0.72f, 0.78f, 1f), 0));
            dict["Icon_AskHelp"] = SaveSprite("Icon_AskHelp", DrawBadgeIcon(96, 96, new Color(0.28f, 0.62f, 0.90f, 1f), 1));
            dict["Icon_QuietBreak"] = SaveSprite("Icon_QuietBreak", DrawBadgeIcon(96, 96, new Color(0.56f, 0.52f, 0.86f, 1f), 2));
            dict["Icon_IndoorGame"] = SaveSprite("Icon_IndoorGame", DrawBadgeIcon(96, 96, new Color(0.22f, 0.72f, 0.48f, 1f), 3));
            dict["Icon_ArtDraw"] = SaveSprite("Icon_ArtDraw", DrawBadgeIcon(96, 96, new Color(0.92f, 0.56f, 0.24f, 1f), 4));
            dict["Icon_Book"] = SaveSprite("Icon_Book", DrawBadgeIcon(96, 96, new Color(0.32f, 0.56f, 0.84f, 1f), 5));
            dict["Icon_Oops"] = SaveSprite("Icon_Oops", DrawBadgeIcon(96, 96, new Color(0.92f, 0.72f, 0.24f, 1f), 6));
            dict["Icon_Schedule"] = SaveSprite("Icon_Schedule", DrawBadgeIcon(96, 96, new Color(0.24f, 0.58f, 0.78f, 1f), 7));
            dict["Icon_Rain"] = SaveSprite("Icon_Rain", DrawBadgeIcon(96, 96, new Color(0.45f, 0.62f, 0.84f, 1f), 8));

            AssetDatabase.Refresh();
            return dict;
        }

        private static Sprite SaveSprite(string assetName, Texture2D tex)
        {
            string path = $"{SpriteFolder}/{assetName}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D DrawSchoolBackdrop(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color skyTop = new Color(0.68f, 0.88f, 0.99f, 1f);
            Color skyBottom = new Color(0.88f, 0.96f, 1f, 1f);
            Color grass = new Color(0.62f, 0.86f, 0.52f, 1f);
            Color hill = new Color(0.54f, 0.80f, 0.46f, 1f);
            Color schoolWall = new Color(0.98f, 0.86f, 0.68f, 1f);
            Color roof = new Color(0.86f, 0.42f, 0.36f, 1f);
            Color win = new Color(0.72f, 0.90f, 0.99f, 1f);
            Color sun = new Color(1f, 0.88f, 0.34f, 1f);

            for (int y = 0; y < h; y++)
            {
                float t = (float)y / h;
                Color sky = Color.Lerp(skyBottom, skyTop, t);
                for (int x = 0; x < w; x++)
                {
                    Color c = sky;
                    if (y < 64) c = grass;
                    else if (y < 86 && Mathf.Sin(x * 0.025f) * 12f + 74f > y) c = hill;

                    // Cheerful sun top-right
                    if (Vector2.Distance(new Vector2(x, y), new Vector2(445, 240)) < 26f) c = sun;

                    // Cozy cartoon schoolhouse on left-center
                    if (x >= 46 && x <= 186 && y >= 64 && y <= 146)
                    {
                        c = schoolWall;
                        if (((x >= 66 && x <= 96) || (x >= 136 && x <= 166)) && y >= 96 && y <= 126) c = win;
                        if (x >= 102 && x <= 130 && y >= 64 && y <= 106) c = new Color(0.55f, 0.36f, 0.24f, 1f);
                    }
                    // Triangle school roof
                    if (y >= 146 && y <= 186)
                    {
                        float halfW = (186f - y) * 1.95f;
                        if (Mathf.Abs(x - 116f) <= halfW) c = roof;
                    }

                    // Soft white clouds
                    if (Vector2.Distance(new Vector2(x, y), new Vector2(280, 232)) < 20f ||
                        Vector2.Distance(new Vector2(x, y), new Vector2(302, 236)) < 24f ||
                        Vector2.Distance(new Vector2(x, y), new Vector2(326, 230)) < 18f)
                    {
                        c = new Color(1f, 1f, 1f, 0.92f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        // expressionMode: 0=Happy, 1=Worried, 2=Calm, 3=Celebrating
        private static Texture2D DrawAliCharacter(int w, int h, int expressionMode)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color clear = Color.clear;
            Color backpack = new Color(0.20f, 0.44f, 0.78f, 1f);
            Color shirt = new Color(0.18f, 0.66f, 0.56f, 1f);
            Color pants = new Color(0.24f, 0.32f, 0.46f, 1f);
            Color skin = new Color(0.95f, 0.78f, 0.64f, 1f);
            Color hair = new Color(0.18f, 0.14f, 0.14f, 1f);
            Color cheek = new Color(0.96f, 0.56f, 0.56f, 0.7f);
            Color dark = new Color(0.14f, 0.14f, 0.18f, 1f);

            int cx = w / 2;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = clear;

                    // Backpack silhouette peeking around shoulders
                    if (x >= cx - 44 && x <= cx + 44 && y >= 56 && y <= 116) c = backpack;

                    // Legs / shoes
                    if ((x >= cx - 26 && x <= cx - 6) || (x >= cx + 6 && x <= cx + 26))
                    {
                        if (y >= 16 && y <= 54) c = pants;
                        if (y >= 6 && y <= 16) c = dark;
                    }

                    // Torso (t-shirt)
                    if (x >= cx - 32 && x <= cx + 32 && y >= 52 && y <= 118) c = shirt;

                    // Backpack straps
                    if (((x >= cx - 24 && x <= cx - 16) || (x >= cx + 16 && x <= cx + 24)) && y >= 56 && y <= 118)
                        c = new Color(0.96f, 0.74f, 0.24f, 1f);

                    // Arms
                    if (expressionMode == 3)
                    {
                        // Raised cheering arms
                        if (((x >= cx - 50 && x <= cx - 32) || (x >= cx + 32 && x <= cx + 50)) && y >= 104 && y <= 148)
                            c = skin;
                    }
                    else
                    {
                        if (((x >= cx - 46 && x <= cx - 32) || (x >= cx + 32 && x <= cx + 46)) && y >= 62 && y <= 112)
                            c = skin;
                    }

                    // Head circle
                    float headDist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, 156));
                    if (headDist <= 42f) c = skin;

                    // Hair cap on top
                    if (headDist <= 44f && y >= 174 + Mathf.Sin((x - cx) * 0.09f) * 5f) c = hair;

                    // Rosy cheeks when happy/celebrating/calm
                    if (expressionMode != 1)
                    {
                        if (Vector2.Distance(new Vector2(x, y), new Vector2(cx - 24, 146)) < 7f ||
                            Vector2.Distance(new Vector2(x, y), new Vector2(cx + 24, 146)) < 7f)
                        {
                            c = Color.Lerp(skin, cheek, 0.55f);
                        }
                    }

                    // Eyes
                    bool leftEyeArea = Vector2.Distance(new Vector2(x, y), new Vector2(cx - 15, 160)) < 5.5f;
                    bool rightEyeArea = Vector2.Distance(new Vector2(x, y), new Vector2(cx + 15, 160)) < 5.5f;
                    if (expressionMode == 2)
                    {
                        // Calm peaceful closed-arc eyes
                        if ((Mathf.Abs(x - (cx - 15)) <= 7 && Mathf.Abs(y - (159 - Mathf.Abs(x - (cx - 15)) * 0.4f)) <= 1.6f) ||
                            (Mathf.Abs(x - (cx + 15)) <= 7 && Mathf.Abs(y - (159 - Mathf.Abs(x - (cx + 15)) * 0.4f)) <= 1.6f))
                            c = dark;
                    }
                    else if (leftEyeArea || rightEyeArea)
                    {
                        c = expressionMode == 1 ? Color.white : dark;
                        if (expressionMode == 1 && (Vector2.Distance(new Vector2(x, y), new Vector2(cx - 15, 159)) < 3f || Vector2.Distance(new Vector2(x, y), new Vector2(cx + 15, 159)) < 3f))
                            c = dark;
                    }

                    // Mouth per expression
                    if (expressionMode == 1)
                    {
                        // Worried "o" / wavy mouth
                        float md = Vector2.Distance(new Vector2(x, y), new Vector2(cx, 138));
                        if (md >= 3.5f && md <= 6.5f) c = dark;
                    }
                    else
                    {
                        // Big cheerful smile arc
                        float dx = x - cx;
                        float smileY = 135f + (dx * dx) * 0.035f;
                        if (Mathf.Abs(dx) <= 14f && Mathf.Abs(y - smileY) <= 2.2f) c = dark;
                    }

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawRainCloud(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color cloudCol = new Color(0.56f, 0.68f, 0.84f, 0.96f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool inside =
                        Vector2.Distance(new Vector2(x, y), new Vector2(56, 44)) < 28f ||
                        Vector2.Distance(new Vector2(x, y), new Vector2(96, 54)) < 34f ||
                        Vector2.Distance(new Vector2(x, y), new Vector2(136, 44)) < 28f ||
                        (x >= 52 && x <= 140 && y >= 18 && y <= 46);
                    tex.SetPixel(x, y, inside ? cloudCol : Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawRaindrop(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color dropCol = new Color(0.32f, 0.64f, 0.96f, 0.95f);
            for (int y = 0; y < h; y++)
            {
                float radius = y < 18 ? Mathf.Sqrt(Mathf.Max(0f, 100f - (y - 14f) * (y - 14f))) : Mathf.Max(0f, (h - y) * 0.34f);
                for (int x = 0; x < w; x++)
                {
                    tex.SetPixel(x, y, Mathf.Abs(x - w * 0.5f) <= radius ? dropCol : Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawSparkleStar(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color star = new Color(1f, 0.84f, 0.22f, 1f);
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - cx) / cx;
                    float dy = Mathf.Abs(y - cy) / cy;
                    bool inStar = (dx + dy * 0.35f < 0.72f && dy < 0.26f) ||
                                  (dy + dx * 0.35f < 0.72f && dx < 0.26f) ||
                                  (dx + dy < 0.45f);
                    tex.SetPixel(x, y, inStar ? star : Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        // Distinct crisp icons on rounded colorful badges
        private static Texture2D DrawBadgeIcon(int w, int h, Color bgColor, int glyphType)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (dist > 44f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    Color c = dist > 40f ? Color.white : bgColor;

                    // White crisp symbol in center
                    bool sym = false;
                    float dx = x - cx;
                    float dy = y - cy;
                    switch (glyphType)
                    {
                        case 0: // Breath: concentric gentle rings
                            sym = Mathf.Abs(dist - 18f) <= 3f || dist <= 7f;
                            break;
                        case 1: // Ask Help: speech bubble + dots
                            sym = (Mathf.Abs(dx) <= 20f && Mathf.Abs(dy - 4f) <= 13f) || (dx < -4f && dx > -16f && dy < -6f && dy > -18f);
                            break;
                        case 2: // Quiet Break: crescent moon
                            sym = dist <= 20f && Vector2.Distance(new Vector2(x, y), new Vector2(cx + 8f, cy + 5f)) > 16f;
                            break;
                        case 3: // Indoor Game / Ball
                            sym = dist <= 19f && !(Mathf.Abs(dx) < 2.2f || Mathf.Abs(dy) < 2.2f);
                            break;
                        case 4: // Art / Paintbrush diagonal
                            sym = Mathf.Abs(dx - dy) <= 4f && Mathf.Abs(dx) <= 20f;
                            break;
                        case 5: // Book open pages
                            sym = Mathf.Abs(dx) <= 20f && Mathf.Abs(dy) <= 15f && Mathf.Abs(dx) >= 2f;
                            break;
                        case 6: // Oops / Pause exclamation
                            sym = (Mathf.Abs(dx) <= 4f && dy >= -4f && dy <= 18f) || Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy - 14f)) <= 4.5f;
                            break;
                        case 7: // Schedule grid
                            sym = Mathf.Abs(dx) <= 18f && Mathf.Abs(dy) <= 18f && (Mathf.Abs(dx) > 3f && Mathf.Abs(dy) > 3f);
                            break;
                        default: // Rain cloud
                            sym = Vector2.Distance(new Vector2(dx, dy - 4f), Vector2.zero) < 12f ||
                                  Vector2.Distance(new Vector2(dx + 10f, dy), Vector2.zero) < 9f ||
                                  Vector2.Distance(new Vector2(dx - 10f, dy), Vector2.zero) < 9f;
                            break;
                    }
                    if (sym) c = Color.white;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static void SetObjectArray<T>(SerializedProperty arrayProp, T[] values) where T : Object
        {
            arrayProp.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static void RegisterSceneInBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool exists = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == path)
                {
                    scenes[i].enabled = true;
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                int insertIdx = scenes.FindIndex(s => s.path.EndsWith("SampleScene.unity"));
                if (insertIdx >= 0)
                    scenes.Insert(insertIdx, new EditorBuildSettingsScene(path, true));
                else
                    scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static GameObject CreatePanel(
            string name, Transform parent, Color color, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            if (color.a > 0.001f || sprite != null)
            {
                Image img = go.AddComponent<Image>();
                img.color = color;
                if (sprite != null)
                {
                    img.sprite = sprite;
                    img.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
                }
            }
            return go;
        }

        private static Text CreateChildText(
            string name, Transform parent, Font font, string textValue, int fontSize, Color color, FontStyle style,
            Vector2 anchorMin, Vector2 anchorMax, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = textValue;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            return txt;
        }

        private static Button CreateActionButton(
            string name, Transform parent, Font font, Sprite sprite, Color bgColor, string label, int fontSize,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject btnGo = CreatePanel(name, parent, bgColor, sprite, anchorMin, anchorMax);
            Button btn = btnGo.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.95f, 0.98f, 1f, 1f);
            colors.pressedColor = new Color(0.84f, 0.90f, 0.96f, 1f);
            colors.disabledColor = new Color(0.88f, 0.88f, 0.90f, 0.85f);
            btn.colors = colors;

            CreateChildText("Label", btnGo.transform, font, label, fontSize, Color.white, FontStyle.Bold,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            return btn;
        }
    }
}
