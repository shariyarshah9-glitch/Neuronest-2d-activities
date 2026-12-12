using System.Collections.Generic;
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
    /// Builds Assets/Scenes/ActivityHub.unity with 5 child-friendly NeuroNest activity cards,
    /// adds a non-intrusive "Back to Hub" button to ClassroomDistractionDesk.unity without altering
    /// any existing Classroom scripts or references, and registers Build Settings (Hub=0, Classroom=1).
    /// </summary>
    public static class NeuroNestHubBuilder
    {
        public const string HubScenePath = "Assets/Scenes/ActivityHub.unity";
        public const string ClassroomScenePath = "Assets/Scenes/ClassroomDistractionDesk.unity";

        private struct ActivityCardSpec
        {
            public string id;
            public string title;
            public string tag;
            public string summary;
            public string sceneName;
            public bool isPlayable;
            public Color accentColor;
        }

        [MenuItem("NeuroNest/Build Activity Hub & Connect Classroom")]
        public static void BuildHubAndConnectClassroom()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/RoundedCard.png");
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/RoundedPill.png");

            BuildActivityHubScene(uiFont, cardSprite, pillSprite);
            ConnectBackToHubOnClassroomScene(uiFont, pillSprite);
            RegisterBuildSettings();

            EditorSceneManager.OpenScene(HubScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NeuroNest HubBuilder] ActivityHub created and connected to ClassroomDistractionDesk (Index 0 & 1).");
        }

        [MenuItem("NeuroNest/Rebuild Activity Hub Only")]
        public static void RebuildHubOnly()
        {
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/RoundedCard.png");
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/RoundedPill.png");

            BuildActivityHubScene(uiFont, cardSprite, pillSprite);
            RegisterBuildSettings();

            EditorSceneManager.OpenScene(HubScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NeuroNest HubBuilder] ActivityHub rebuilt with updated activity cards.");
        }

        private static void BuildActivityHubScene(Font uiFont, Sprite cardSprite, Sprite pillSprite)
        {
            Scene hubScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.backgroundColor = new Color(0.94f, 0.97f, 0.99f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();

            // EventSystem (InputSystemUIInputModule to match project packages)
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Hub Controller
            GameObject systemsGo = new GameObject("HubSystems");
            ActivityHubController hubController = systemsGo.AddComponent<ActivityHubController>();

            // Root Canvas
            GameObject canvasGo = new GameObject("HubCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Soft Background Backdrop
            CreatePanel("Backdrop", canvasGo.transform, new Color(0.92f, 0.96f, 0.99f, 1f), null, Vector2.zero, Vector2.one);

            // Top Header Card
            GameObject headerGo = CreatePanel("HeaderBanner", canvasGo.transform, Color.white, cardSprite,
                new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.95f));
            CreateChildText("HubBadge", headerGo.transform, uiFont, "NEURONEST • 2D TABLET SUPPORT ACTIVITIES",
                22, new Color(0.16f, 0.52f, 0.72f, 1f), FontStyle.Bold,
                new Vector2(0.04f, 0.68f), new Vector2(0.96f, 0.94f));
            CreateChildText("HubTitle", headerGo.transform, uiFont, "Choose Your Activity",
                48, new Color(0.12f, 0.20f, 0.32f, 1f), FontStyle.Bold,
                new Vector2(0.04f, 0.22f), new Vector2(0.65f, 0.72f), TextAnchor.MiddleLeft);
            Text statusText = CreateChildText("StatusText", headerGo.transform, uiFont,
                "Choose Classroom Distraction Desk or Unexpected Change Day! Three more coming soon.",
                24, new Color(0.32f, 0.42f, 0.52f, 1f), FontStyle.Normal,
                new Vector2(0.50f, 0.16f), new Vector2(0.96f, 0.72f), TextAnchor.MiddleRight);

            SerializedObject hubSo = new SerializedObject(hubController);
            hubSo.FindProperty("statusText").objectReferenceValue = statusText;
            hubSo.ApplyModifiedPropertiesWithoutUndo();

            // 5 Activity Card Specifications
            ActivityCardSpec[] specs =
            {
                new ActivityCardSpec
                {
                    id = "classroom_distraction_desk",
                    title = "Classroom Distraction Desk",
                    tag = "ADHD • Attention Recovery",
                    summary = "Solve fun desk puzzles and use BACK TO WORK whenever distractions pop up!",
                    sceneName = "ClassroomDistractionDesk",
                    isPlayable = true,
                    accentColor = new Color(0.16f, 0.64f, 0.46f, 1f)
                },
                new ActivityCardSpec
                {
                    id = "unexpected_change_day",
                    title = "Unexpected Change Day",
                    tag = "ASD / ADHD • Cognitive Flexibility",
                    summary = "Practice staying calm and picking a helpful backup plan when schedules change.",
                    sceneName = "UnexpectedChangeDay",
                    isPlayable = true,
                    accentColor = new Color(0.32f, 0.52f, 0.80f, 1f)
                },
                new ActivityCardSpec
                {
                    id = "voice_tone_detective",
                    title = "Voice & Tone Detective",
                    tag = "ASD • Social Cues & Tone",
                    summary = "Listen to friendly voice clues and spot feelings and kind responses.",
                    sceneName = "VoiceToneDetective",
                    isPlayable = false,
                    accentColor = new Color(0.56f, 0.44f, 0.78f, 1f)
                },
                new ActivityCardSpec
                {
                    id = "my_morning_mission",
                    title = "My Morning Mission",
                    tag = "ASD / ADHD • Routine Sequencing",
                    summary = "Build a step-by-step morning mission board with calm daily choices.",
                    sceneName = "MyMorningMission",
                    isPlayable = false,
                    accentColor = new Color(0.86f, 0.54f, 0.22f, 1f)
                },
                new ActivityCardSpec
                {
                    id = "sensory_smart_canteen",
                    title = "Sensory-Smart Canteen",
                    tag = "ADHD / ASD • Memory & Coping",
                    summary = "Remember lunch orders, avoid tricky snacks, and use sensory calming tools.",
                    sceneName = "SensorySmartCanteen",
                    isPlayable = false,
                    accentColor = new Color(0.20f, 0.58f, 0.72f, 1f)
                }
            };

            // Balanced 2-row tablet layout (Row 1: 3 cards, Row 2: 2 centered cards)
            Vector2[] minAnchors =
            {
                new Vector2(0.05f, 0.42f),
                new Vector2(0.36f, 0.42f),
                new Vector2(0.67f, 0.42f),
                new Vector2(0.19f, 0.06f),
                new Vector2(0.52f, 0.06f)
            };
            Vector2[] maxAnchors =
            {
                new Vector2(0.33f, 0.74f),
                new Vector2(0.64f, 0.74f),
                new Vector2(0.95f, 0.74f),
                new Vector2(0.48f, 0.38f),
                new Vector2(0.81f, 0.38f)
            };

            for (int i = 0; i < specs.Length; i++)
            {
                CreateActivityCard(
                    specs[i],
                    i + 1,
                    canvasGo.transform,
                    hubController,
                    uiFont,
                    cardSprite,
                    pillSprite,
                    minAnchors[i],
                    maxAnchors[i]);
            }

            EditorSceneManager.SaveScene(hubScene, HubScenePath);
        }

        private static void CreateActivityCard(
            ActivityCardSpec spec,
            int number,
            Transform parent,
            ActivityHubController controller,
            Font uiFont,
            Sprite cardSprite,
            Sprite pillSprite,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            Color cardTint = spec.isPlayable ? Color.white : new Color(0.95f, 0.96f, 0.98f, 0.92f);
            GameObject cardGo = CreatePanel($"Card_{number}_{spec.sceneName}", parent, cardTint, cardSprite, anchorMin, anchorMax);

            // Top accent header bar inside card
            Color barColor = spec.isPlayable ? spec.accentColor : new Color(0.68f, 0.73f, 0.79f, 1f);
            GameObject barGo = CreatePanel("TagPill", cardGo.transform, barColor, pillSprite,
                new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.93f));
            CreateChildText("TagText", barGo.transform, uiFont, spec.tag,
                19, Color.white, FontStyle.Bold, Vector2.zero, Vector2.one);

            // Title & Description
            CreateChildText("TitleText", cardGo.transform, uiFont, spec.title,
                29, spec.isPlayable ? new Color(0.12f, 0.20f, 0.32f, 1f) : new Color(0.36f, 0.42f, 0.50f, 1f),
                FontStyle.Bold, new Vector2(0.06f, 0.52f), new Vector2(0.94f, 0.75f));

            CreateChildText("SummaryText", cardGo.transform, uiFont, spec.summary,
                20, spec.isPlayable ? new Color(0.28f, 0.36f, 0.46f, 1f) : new Color(0.46f, 0.52f, 0.58f, 1f),
                FontStyle.Normal, new Vector2(0.07f, 0.27f), new Vector2(0.93f, 0.52f));

            // Launch / Coming Soon Action Button
            Color btnColor = spec.isPlayable ? spec.accentColor : new Color(0.74f, 0.78f, 0.83f, 1f);
            string btnText = spec.isPlayable ? "Play Activity" : "Coming Soon";
            Button actionBtn = CreateActionButton(
                spec.isPlayable ? "PlayButton" : "ComingSoonButton",
                cardGo.transform,
                uiFont,
                pillSprite,
                btnColor,
                btnText,
                24,
                new Vector2(0.14f, 0.06f),
                new Vector2(0.86f, 0.24f));

            actionBtn.interactable = spec.isPlayable;

            if (spec.isPlayable)
            {
                UnityEventTools.AddStringPersistentListener(actionBtn.onClick, controller.LoadActivityScene, spec.sceneName);
            }
        }

        private static void ConnectBackToHubOnClassroomScene(Font uiFont, Sprite pillSprite)
        {
            Scene classroomScene = EditorSceneManager.OpenScene(ClassroomScenePath, OpenSceneMode.Single);

            GameObject systemsGo = GameObject.Find("Systems");
            if (systemsGo == null)
            {
                Debug.LogWarning("[NeuroNest HubBuilder] Could not find 'Systems' in ClassroomDistractionDesk.unity; creating HubNavigation.");
                systemsGo = new GameObject("HubNavigation");
            }

            ActivityHubController hubController = systemsGo.GetComponent<ActivityHubController>();
            if (hubController == null)
            {
                hubController = systemsGo.AddComponent<ActivityHubController>();
            }

            GameObject canvasGo = GameObject.Find("ClassroomCanvas");
            if (canvasGo == null)
            {
                Debug.LogError("[NeuroNest HubBuilder] Could not find 'ClassroomCanvas' in ClassroomDistractionDesk.unity.");
                EditorSceneManager.SaveScene(classroomScene, ClassroomScenePath);
                return;
            }

            Transform existingBtnTransform = canvasGo.transform.Find("BackToHubButton");
            Button backToHubBtn;
            if (existingBtnTransform != null)
            {
                backToHubBtn = existingBtnTransform.GetComponent<Button>();
                if (backToHubBtn == null)
                {
                    backToHubBtn = existingBtnTransform.gameObject.AddComponent<Button>();
                }
            }
            else
            {
                // Placed in bottom-left corner after all 5 screens so it never overlaps LevelPill, HintButton, or cards.
                backToHubBtn = CreateActionButton(
                    "BackToHubButton",
                    canvasGo.transform,
                    uiFont,
                    pillSprite,
                    new Color(0.24f, 0.34f, 0.46f, 0.94f),
                    "< Hub",
                    24,
                    new Vector2(0.015f, 0.025f),
                    new Vector2(0.125f, 0.105f));
            }

            backToHubBtn.transform.SetAsLastSibling();

            // Clear only BackToHubButton's own persistent listeners if re-run cleanly
            int count = backToHubBtn.onClick.GetPersistentEventCount();
            for (int i = count - 1; i >= 0; i--)
            {
                UnityEventTools.RemovePersistentListener(backToHubBtn.onClick, i);
            }

            UnityEventTools.AddPersistentListener(backToHubBtn.onClick, hubController.ReturnToHub);
            EditorSceneManager.MarkSceneDirty(classroomScene);
            EditorSceneManager.SaveScene(classroomScene, ClassroomScenePath);
        }

        private static void RegisterBuildSettings()
        {
            var buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(HubScenePath, true),
                new EditorBuildSettingsScene(ClassroomScenePath, true)
            };

            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (existing.path != HubScenePath && existing.path != ClassroomScenePath)
                {
                    buildScenes.Add(existing);
                }
            }

            EditorBuildSettings.scenes = buildScenes.ToArray();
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

            Image img = go.AddComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            }
            return go;
        }

        private static Text CreateChildText(
            string name,
            Transform parent,
            Font font,
            string textValue,
            int fontSize,
            Color color,
            FontStyle style,
            Vector2 anchorMin,
            Vector2 anchorMax,
            TextAnchor alignment = TextAnchor.MiddleCenter)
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
            string name,
            Transform parent,
            Font font,
            Sprite sprite,
            Color bgColor,
            string label,
            int fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax)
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
