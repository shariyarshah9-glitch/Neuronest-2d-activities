using System;
using System.Collections.Generic;
using System.IO;
using NeuroNest.Core;
using NeuroNest.Gameplay;
using NeuroNest.Scoring;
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
    /// Builds the colorful 2D Classroom Distraction Desk assets, sprites, gentle audio clips,
    /// difficulty ScriptableObjects, prefabs, and complete wired scene inside the Unity Editor.
    /// </summary>
    public static class ClassroomSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/ClassroomDistractionDesk.unity";
        private static Font _uiFont;

        [MenuItem("NeuroNest/Build Classroom Distraction Desk")]
        public static void BuildAll()
        {
            EnsureFolders();
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var sprites = GenerateCartoonSprites();
            var clips = GenerateGentleAudioClips();
            var configs = CreateDifficultyConfigs();
            CreatePrefabs(sprites);
            BuildScene(sprites, clips, configs);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NeuroNest Builder] Classroom Distraction Desk build completed successfully.");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/Scenes",
                "Assets/Sprites",
                "Assets/Audio",
                "Assets/Data",
                "Assets/Prefabs"
            };

            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    string parent = Path.GetDirectoryName(folder)?.Replace("\\", "/");
                    string name = Path.GetFileName(folder);
                    if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
                    {
                        AssetDatabase.CreateFolder(parent, name);
                    }
                }
            }
        }

        private static Dictionary<string, Sprite> GenerateCartoonSprites()
        {
            var dict = new Dictionary<string, Sprite>();

            // 1. Rounded white UI card/button base (9-sliced)
            dict["RoundedCard"] = SaveSprite("RoundedCard", DrawRoundedRectTexture(96, 96, 20, Color.white, new Color(0.85f, 0.90f, 0.96f, 1f), 4), true);
            dict["RoundedPill"] = SaveSprite("RoundedPill", DrawRoundedRectTexture(128, 72, 28, Color.white, new Color(1f, 1f, 1f, 0.65f), 4), true);

            // 2. Classroom wall, window, clock, desk, whiteboard
            dict["Whiteboard"] = SaveSprite("Whiteboard", DrawWhiteboardTexture(256, 160), true);
            dict["Window"] = SaveSprite("ClassroomWindow", DrawWindowTexture(192, 160), false);
            dict["Desk"] = SaveSprite("ClassroomDesk", DrawDeskTexture(256, 96), true);
            dict["Clock"] = SaveSprite("SchoolClock", DrawClockTexture(128, 128), false);
            dict["Bunting"] = SaveSprite("BuntingFlags", DrawBuntingTexture(512, 64), false);

            // 3. Distraction cartoon icons
            dict["Bird"] = SaveSprite("BirdSprite", DrawBirdTexture(96, 96), false);
            dict["Bell"] = SaveSprite("BellIcon", DrawBellTexture(96, 96), false);
            dict["Classmate"] = SaveSprite("ClassmateAvatar", DrawClassmateTexture(112, 112), false);
            dict["Pencil"] = SaveSprite("PencilSprite", DrawPencilTexture(128, 36), false);

            AssetDatabase.Refresh();
            return dict;
        }

        private static Sprite SaveSprite(string assetName, Texture2D tex, bool nineSlice)
        {
            string path = $"Assets/Sprites/{assetName}.png";
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(path, png);
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                if (nineSlice)
                {
                    importer.spriteBorder = new Vector4(22, 22, 22, 22);
                }
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D DrawRoundedRectTexture(int w, int h, int radius, Color fill, Color border, int borderThickness)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dist = SignedDistRoundedBox(x - w * 0.5f + 0.5f, y - h * 0.5f + 0.5f, w * 0.5f - 2f, h * 0.5f - 2f, radius);
                    if (dist <= -borderThickness) pixels[y * w + x] = fill;
                    else if (dist <= 0f) pixels[y * w + x] = border;
                    else pixels[y * w + x] = Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawWhiteboardTexture(int w, int h)
        {
            Texture2D tex = DrawRoundedRectTexture(w, h, 16, new Color(0.98f, 0.99f, 0.98f, 1f), new Color(0.24f, 0.52f, 0.42f, 1f), 9);
            Color tray = new Color(0.76f, 0.54f, 0.30f, 1f);
            for (int y = 0; y < 10; y++)
            {
                for (int x = 18; x < w - 18; x++) tex.SetPixel(x, y, tray);
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawWindowTexture(int w, int h)
        {
            Texture2D tex = DrawRoundedRectTexture(w, h, 14, new Color(0.70f, 0.91f, 1f, 1f), new Color(0.45f, 0.65f, 0.85f, 1f), 8);
            // Fluffy clouds + green hill
            for (int y = 8; y < h - 8; y++)
            {
                for (int x = 8; x < w - 8; x++)
                {
                    if (y < 42)
                    {
                        tex.SetPixel(x, y, new Color(0.55f, 0.84f, 0.48f, 1f));
                    }
                    else if (Vector2.Distance(new Vector2(x, y), new Vector2(w * 0.72f, h * 0.74f)) < 20f)
                    {
                        tex.SetPixel(x, y, new Color(1f, 0.88f, 0.35f, 1f));
                    }
                    // Window crossbars
                    if (Mathf.Abs(x - w / 2) <= 3 || Mathf.Abs(y - h / 2) <= 3)
                    {
                        tex.SetPixel(x, y, new Color(0.95f, 0.97f, 1f, 1f));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawDeskTexture(int w, int h)
        {
            Texture2D tex = DrawRoundedRectTexture(w, h, 14, new Color(0.87f, 0.65f, 0.38f, 1f), new Color(0.68f, 0.45f, 0.22f, 1f), 6);
            Color topHighlight = new Color(0.94f, 0.76f, 0.48f, 1f);
            for (int y = h - 22; y < h - 6; y++)
            {
                for (int x = 10; x < w - 10; x++) tex.SetPixel(x, y, topHighlight);
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawClockTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            float r = w * 0.46f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d <= r - 7f) tex.SetPixel(x, y, new Color(1f, 0.99f, 0.94f, 1f));
                    else if (d <= r) tex.SetPixel(x, y, new Color(0.95f, 0.45f, 0.32f, 1f));
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            // Tick marks at 12, 3, 6, 9
            DrawDisc(tex, c + new Vector2(0, r - 14f), 4f, new Color(0.2f, 0.25f, 0.35f, 1f));
            DrawDisc(tex, c + new Vector2(0, -(r - 14f)), 4f, new Color(0.2f, 0.25f, 0.35f, 1f));
            DrawDisc(tex, c + new Vector2(r - 14f, 0), 4f, new Color(0.2f, 0.25f, 0.35f, 1f));
            DrawDisc(tex, c + new Vector2(-(r - 14f), 0), 4f, new Color(0.2f, 0.25f, 0.35f, 1f));
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawBuntingTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] clear = new Color[w * h];
            tex.SetPixels(clear);
            Color[] flagColors =
            {
                new Color(0.98f, 0.42f, 0.38f, 1f),
                new Color(1.00f, 0.78f, 0.25f, 1f),
                new Color(0.32f, 0.78f, 0.55f, 1f),
                new Color(0.32f, 0.65f, 0.96f, 1f)
            };
            int flags = 8;
            float seg = (float)w / flags;
            for (int f = 0; f < flags; f++)
            {
                Color col = flagColors[f % flagColors.Length];
                float startX = f * seg + 4f;
                float endX = (f + 1) * seg - 4f;
                float midX = (startX + endX) * 0.5f;
                for (int y = 6; y < h - 6; y++)
                {
                    float t = 1f - ((float)(y - 6) / (h - 12));
                    float halfWidth = (seg * 0.45f) * (1f - t);
                    for (int x = Mathf.RoundToInt(midX - halfWidth); x <= Mathf.RoundToInt(midX + halfWidth); x++)
                    {
                        if (x >= 0 && x < w) tex.SetPixel(x, y, col);
                    }
                }
            }
            for (int y = h - 7; y < h - 3; y++)
            {
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, new Color(0.35f, 0.35f, 0.45f, 1f));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawBirdTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[w * h]);
            DrawDisc(tex, new Vector2(46, 44), 24f, new Color(0.26f, 0.70f, 0.98f, 1f));
            DrawDisc(tex, new Vector2(64, 56), 14f, new Color(0.26f, 0.70f, 0.98f, 1f));
            DrawDisc(tex, new Vector2(36, 56), 13f, new Color(0.99f, 0.80f, 0.25f, 1f)); // Wing
            DrawDisc(tex, new Vector2(80, 56), 6f, new Color(1f, 0.52f, 0.15f, 1f)); // Beak
            DrawDisc(tex, new Vector2(68, 60), 3.5f, Color.black);
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawBellTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[w * h]);
            DrawDisc(tex, new Vector2(48, 52), 26f, new Color(1.00f, 0.76f, 0.18f, 1f));
            for (int y = 26; y < 48; y++)
            {
                for (int x = 20; x < 76; x++) tex.SetPixel(x, y, new Color(1.00f, 0.76f, 0.18f, 1f));
            }
            DrawDisc(tex, new Vector2(48, 22), 8f, new Color(0.88f, 0.46f, 0.14f, 1f));
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawClassmateTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[w * h]);
            DrawDisc(tex, new Vector2(56, 26), 34f, new Color(0.32f, 0.76f, 0.56f, 1f)); // Shirt
            DrawDisc(tex, new Vector2(56, 68), 26f, new Color(0.96f, 0.78f, 0.62f, 1f)); // Face
            DrawDisc(tex, new Vector2(56, 86), 22f, new Color(0.28f, 0.20f, 0.15f, 1f)); // Hair
            DrawDisc(tex, new Vector2(47, 68), 3.5f, Color.black);
            DrawDisc(tex, new Vector2(65, 68), 3.5f, Color.black);
            tex.Apply();
            return tex;
        }

        private static Texture2D DrawPencilTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[w * h]);
            for (int y = 8; y < h - 8; y++)
            {
                for (int x = 14; x < w - 20; x++) tex.SetPixel(x, y, new Color(1f, 0.80f, 0.20f, 1f)); // Body
                for (int x = 4; x < 14; x++) tex.SetPixel(x, y, new Color(0.95f, 0.55f, 0.65f, 1f)); // Eraser
                for (int x = w - 20; x < w - 8; x++) tex.SetPixel(x, y, new Color(0.94f, 0.78f, 0.58f, 1f)); // Wood
                for (int x = w - 8; x < w - 2; x++) tex.SetPixel(x, y, new Color(0.2f, 0.2f, 0.25f, 1f)); // Tip
            }
            tex.Apply();
            return tex;
        }

        private static void DrawDisc(Texture2D tex, Vector2 center, float radius, Color col)
        {
            int w = tex.width;
            int h = tex.height;
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - radius));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(center.x + radius));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - radius));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(center.y + radius));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (Vector2.Distance(new Vector2(x, y), center) <= radius)
                    {
                        tex.SetPixel(x, y, col);
                    }
                }
            }
        }

        private static float SignedDistRoundedBox(float px, float py, float bx, float by, float r)
        {
            float dx = Mathf.Abs(px) - (bx - r);
            float dy = Mathf.Abs(py) - (by - r);
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                   + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        }

        private static Dictionary<string, AudioClip> GenerateGentleAudioClips()
        {
            var dict = new Dictionary<string, AudioClip>();
            dict["school_bell"] = SaveToneWav("school_bell", 880f, 1175f, 0.45f, 0.22f);
            dict["pencil_drop"] = SaveToneWav("pencil_drop", 320f, 180f, 0.22f, 0.25f);
            dict["classmate_chatter"] = SaveToneWav("classmate_chatter", 520f, 640f, 0.30f, 0.18f);
            dict["positive_chime"] = SaveToneWav("positive_chime", 523.25f, 783.99f, 0.35f, 0.22f);
            dict["gentle_nudge"] = SaveToneWav("gentle_nudge", 392f, 440f, 0.25f, 0.16f);
            AssetDatabase.Refresh();
            return dict;
        }

        private static AudioClip SaveToneWav(string clipName, float startFreq, float endFreq, float durationSec, float amplitude)
        {
            string path = $"Assets/Audio/{clipName}.wav";
            int sampleRate = 22050;
            int sampleCount = Mathf.RoundToInt(sampleRate * durationSec);
            short[] samples = new short[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float u = (float)i / sampleCount;
                float env = Mathf.Sin(Mathf.PI * u); // smooth fade-in and fade-out
                float freq = Mathf.Lerp(startFreq, endFreq, u > 0.5f ? 1f : 0f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * amplitude * env;
                samples[i] = (short)Mathf.Clamp(wave * short.MaxValue, short.MinValue, short.MaxValue);
            }

            WriteWavFile(path, samples, sampleRate);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static void WriteWavFile(string filePath, short[] samples, int sampleRate)
        {
            using (FileStream fs = new FileStream(filePath, FileMode.Create))
            using (BinaryWriter writer = new BinaryWriter(fs))
            {
                int byteRate = sampleRate * 2;
                int dataSize = samples.Length * 2;
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataSize);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(sampleRate);
                writer.Write(byteRate);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(dataSize);
                foreach (short s in samples) writer.Write(s);
            }
        }

        private static ActivityDifficultyConfig[] CreateDifficultyConfigs()
        {
            ActivityDifficultyConfig l1 = CreateOrUpdateConfig(
                "Assets/Data/Level1_Easy.asset", 1, "Level 1: Easy",
                "5 gentle tasks, 3 light distractions, 3 helpful hints.",
                5, 10, false, false, 3, 3, 7f, 11f, 6f, true, true, true, false);

            ActivityDifficultyConfig l2 = CreateOrUpdateConfig(
                "Assets/Data/Level2_Medium.asset", 2, "Level 2: Medium",
                "6 tasks (+/-), 4 classroom distractions, 2 helpful hints.",
                6, 15, true, false, 2, 4, 5f, 8.5f, 6f, true, true, true, true);

            ActivityDifficultyConfig l3 = CreateOrUpdateConfig(
                "Assets/Data/Level3_Challenging.asset", 3, "Level 3: Challenging",
                "7 mixed tasks, 5 lively distractions, 2 helpful hints.",
                7, 20, true, true, 2, 5, 3.8f, 6.5f, 6.5f, true, true, true, true);

            return new[] { l1, l2, l3 };
        }

        private static ActivityDifficultyConfig CreateOrUpdateConfig(
            string assetPath, int num, string label, string desc,
            int tasks, int maxNum, bool sub, bool pat, int hints,
            int dCount, float minInt, float maxInt, float dur,
            bool aud, bool vis, bool soc, bool env)
        {
            ActivityDifficultyConfig cfg = AssetDatabase.LoadAssetAtPath<ActivityDifficultyConfig>(assetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<ActivityDifficultyConfig>();
                AssetDatabase.CreateAsset(cfg, assetPath);
            }
            cfg.Configure(num, label, desc, tasks, maxNum, sub, pat, hints, dCount, minInt, maxInt, dur, aud, vis, soc, env);
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static void CreatePrefabs(Dictionary<string, Sprite> sprites)
        {
            GameObject btnTemplate = new GameObject("AnswerButtonPrefab");
            RectTransform btnRect = btnTemplate.AddComponent<RectTransform>();
            btnRect.sizeDelta = new Vector2(260f, 120f);
            Image btnImg = btnTemplate.AddComponent<Image>();
            btnImg.sprite = sprites["RoundedCard"];
            btnImg.type = Image.Type.Sliced;
            btnImg.color = new Color(0.24f, 0.56f, 0.88f, 1f);
            btnTemplate.AddComponent<Button>();
            CreateChildText("Label", btnTemplate.transform, "5", 48, Color.white, FontStyle.Bold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            PrefabUtility.SaveAsPrefabAsset(btnTemplate, "Assets/Prefabs/AnswerButtonPrefab.prefab");
            UnityEngine.Object.DestroyImmediate(btnTemplate);

            GameObject popupTemplate = new GameObject("DistractionPopupPrefab");
            RectTransform popRect = popupTemplate.AddComponent<RectTransform>();
            popRect.sizeDelta = new Vector2(460f, 90f);
            Image popImg = popupTemplate.AddComponent<Image>();
            popImg.sprite = sprites["RoundedPill"];
            popImg.type = Image.Type.Sliced;
            popImg.color = new Color(1f, 0.90f, 0.52f, 0.96f);
            CreateChildText("PopupText", popupTemplate.transform, "Distraction Notice", 26, new Color(0.18f, 0.22f, 0.30f, 1f), FontStyle.Bold, Vector2.zero, Vector2.one, new Vector2(18, 8), new Vector2(-18, -8));
            PrefabUtility.SaveAsPrefabAsset(popupTemplate, "Assets/Prefabs/DistractionPopupPrefab.prefab");
            UnityEngine.Object.DestroyImmediate(popupTemplate);
        }

        private static void BuildScene(
            Dictionary<string, Sprite> sprites,
            Dictionary<string, AudioClip> clips,
            ActivityDifficultyConfig[] configs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Orthographic 2D Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.91f, 0.96f, 0.99f, 1f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            // 2. EventSystem with InputSystemUIInputModule
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 3. Systems Root
            GameObject systemsRoot = new GameObject("Systems");
            AudioSource sfxSource = systemsRoot.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            GameManager gameManager = systemsRoot.AddComponent<GameManager>();
            ClassroomTaskManager taskManager = systemsRoot.AddComponent<ClassroomTaskManager>();
            DistractionManager distractionManager = systemsRoot.AddComponent<DistractionManager>();
            BackToWorkController backToWorkController = systemsRoot.AddComponent<BackToWorkController>();
            ScoreManager scoreManager = systemsRoot.AddComponent<ScoreManager>();
            TelemetryManager telemetryManager = systemsRoot.AddComponent<TelemetryManager>();
            UIManager uiManager = systemsRoot.AddComponent<UIManager>();
            ResultsManager resultsManager = systemsRoot.AddComponent<ResultsManager>();

            // 4. Tablet-Sized Landscape 16:9 Canvas
            GameObject canvasGo = new GameObject("ClassroomCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // 5. Classroom Background Environment (Visible behind screens & central during Gameplay)
            GameObject envRoot = CreatePanel("ClassroomEnvironment", canvasGo.transform, new Color(0.95f, 0.97f, 0.99f, 1f), null, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            CreatePanel("UpperWall", envRoot.transform, new Color(0.96f, 0.95f, 0.87f, 1f), null, new Vector2(0f, 0.25f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            CreatePanel("LowerWall", envRoot.transform, new Color(0.84f, 0.92f, 0.88f, 1f), null, new Vector2(0f, 0f), new Vector2(1f, 0.25f), Vector2.zero, Vector2.zero);
            CreatePanel("BuntingDecor", envRoot.transform, Color.white, sprites["Bunting"], new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.99f), Vector2.zero, Vector2.zero);

            // Left Window + Bird (Visual Distraction)
            GameObject windowGo = CreatePanel("ClassroomWindow", envRoot.transform, Color.white, sprites["Window"], new Vector2(0.04f, 0.44f), new Vector2(0.26f, 0.84f), Vector2.zero, Vector2.zero);
            GameObject birdGo = CreatePanel("WindowBird", windowGo.transform, Color.white, sprites["Bird"], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-45, -45), new Vector2(45, 45));
            birdGo.SetActive(false);

            // Top-Right School Clock + Animated Minute Hand
            GameObject clockGo = CreatePanel("SchoolClock", envRoot.transform, Color.white, sprites["Clock"], new Vector2(0.80f, 0.68f), new Vector2(0.91f, 0.88f), Vector2.zero, Vector2.zero);
            GameObject handGo = CreatePanel("ClockMinuteHand", clockGo.transform, new Color(0.18f, 0.24f, 0.34f, 1f), null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4, 0), new Vector2(4, 56));
            handGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.1f);

            // Top-Right Bell Badge (Auditory Distraction)
            GameObject bellGo = CreatePanel("SchoolBellBadge", envRoot.transform, Color.white, sprites["Bell"], new Vector2(0.89f, 0.72f), new Vector2(0.97f, 0.87f), Vector2.zero, Vector2.zero);
            bellGo.SetActive(false);

            // Bottom Desk Surface + Pencil (Environmental Distraction)
            GameObject deskGo = CreatePanel("ClassroomDesk", envRoot.transform, Color.white, sprites["Desk"], new Vector2(0.08f, 0.02f), new Vector2(0.92f, 0.24f), Vector2.zero, Vector2.zero);
            GameObject pencilGo = CreatePanel("DeskPencil", deskGo.transform, Color.white, sprites["Pencil"], new Vector2(0.76f, 0.52f), new Vector2(0.76f, 0.52f), new Vector2(-75, -18), new Vector2(75, 18));

            // Right Classmate Bubble (Social Distraction)
            GameObject classmateGo = CreatePanel("ClassmateBubble", envRoot.transform, new Color(1f, 0.96f, 0.86f, 0.98f), sprites["RoundedCard"], new Vector2(0.74f, 0.34f), new Vector2(0.97f, 0.59f), Vector2.zero, Vector2.zero);
            CreatePanel("ClassmateAvatar", classmateGo.transform, Color.white, sprites["Classmate"], new Vector2(0.05f, 0.16f), new Vector2(0.38f, 0.84f), Vector2.zero, Vector2.zero);
            CreateChildText("ClassmateSpeech", classmateGo.transform, "Hey! Look at my cool sticker!", 26, new Color(0.18f, 0.22f, 0.30f, 1f), FontStyle.Bold, new Vector2(0.40f, 0.12f), new Vector2(0.95f, 0.88f), Vector2.zero, Vector2.zero);
            classmateGo.SetActive(false);

            // Center Whiteboard Card
            CreatePanel("Whiteboard", envRoot.transform, Color.white, sprites["Whiteboard"], new Vector2(0.28f, 0.28f), new Vector2(0.72f, 0.86f), Vector2.zero, Vector2.zero);

            // 6. Five Screens Root
            // --- Screen 1: Welcome ---
            GameObject welcomeScreen = CreatePanel("WelcomeScreen", canvasGo.transform, new Color(0.14f, 0.24f, 0.38f, 0.72f), null, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GameObject welcomeCard = CreatePanel("WelcomeCard", welcomeScreen.transform, Color.white, sprites["RoundedCard"], new Vector2(0.18f, 0.16f), new Vector2(0.82f, 0.84f), Vector2.zero, Vector2.zero);
            CreateChildText("Badge", welcomeCard.transform, "NEURONEST 2D CLASSROOM", 24, new Color(0.18f, 0.54f, 0.74f, 1f), FontStyle.Bold, new Vector2(0.1f, 0.78f), new Vector2(0.9f, 0.92f), Vector2.zero, Vector2.zero);
            CreateChildText("Title", welcomeCard.transform, "Classroom Distraction Desk", 58, new Color(0.12f, 0.20f, 0.32f, 1f), FontStyle.Bold, new Vector2(0.08f, 0.55f), new Vector2(0.92f, 0.77f), Vector2.zero, Vector2.zero);
            CreateChildText("Subtitle", welcomeCard.transform, "Solve fun math puzzles at your desk and use BACK TO WORK whenever something tries to distract you!", 30, new Color(0.28f, 0.36f, 0.46f, 1f), FontStyle.Normal, new Vector2(0.10f, 0.34f), new Vector2(0.90f, 0.54f), Vector2.zero, Vector2.zero);
            Button welcomeStartBtn = CreateActionButton("StartButton", welcomeCard.transform, sprites["RoundedPill"], new Color(0.18f, 0.68f, 0.45f, 1f), "Let's Play!", 38, new Vector2(0.28f, 0.11f), new Vector2(0.72f, 0.28f));

            // --- Screen 2: Instructions ---
            GameObject instructionsScreen = CreatePanel("InstructionsScreen", canvasGo.transform, new Color(0.14f, 0.24f, 0.38f, 0.72f), null, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GameObject instCard = CreatePanel("InstructionsCard", instructionsScreen.transform, Color.white, sprites["RoundedCard"], new Vector2(0.14f, 0.12f), new Vector2(0.86f, 0.88f), Vector2.zero, Vector2.zero);
            CreateChildText("Title", instCard.transform, "How to Play", 52, new Color(0.12f, 0.20f, 0.32f, 1f), FontStyle.Bold, new Vector2(0.1f, 0.80f), new Vector2(0.9f, 0.94f), Vector2.zero, Vector2.zero);
            CreateChildText("Body", instCard.transform,
                "1. Look at the puzzle on the whiteboard and tap 1 of the 3 answer buttons.\n\n" +
                "2. Sometimes a school bell rings, a bird flies by, a friend talks, or a pencil drops.\n\n" +
                "3. When you feel distracted, tap the big BACK TO WORK button to get back on track!\n\n" +
                "4. Need help? Tap Hint anytime — take your time!",
                29, new Color(0.22f, 0.28f, 0.38f, 1f), FontStyle.Normal, new Vector2(0.08f, 0.26f), new Vector2(0.92f, 0.78f), Vector2.zero, Vector2.zero);
            Button instBackBtn = CreateActionButton("BackButton", instCard.transform, sprites["RoundedPill"], new Color(0.55f, 0.62f, 0.70f, 1f), "Back", 30, new Vector2(0.14f, 0.08f), new Vector2(0.36f, 0.22f));
            Button instNextBtn = CreateActionButton("ChooseLevelButton", instCard.transform, sprites["RoundedPill"], new Color(0.20f, 0.56f, 0.84f, 1f), "Choose Level", 34, new Vector2(0.46f, 0.08f), new Vector2(0.86f, 0.22f));

            // --- Screen 3: Level Select ---
            GameObject levelSelectScreen = CreatePanel("LevelSelectScreen", canvasGo.transform, new Color(0.14f, 0.24f, 0.38f, 0.72f), null, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GameObject lvlCard = CreatePanel("LevelSelectCard", levelSelectScreen.transform, Color.white, sprites["RoundedCard"], new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero);
            CreateChildText("Title", lvlCard.transform, "Pick Your Classroom Level", 50, new Color(0.12f, 0.20f, 0.32f, 1f), FontStyle.Bold, new Vector2(0.08f, 0.81f), new Vector2(0.92f, 0.95f), Vector2.zero, Vector2.zero);
            Button lvl1Btn = CreateActionButton("Level1Button", lvlCard.transform, sprites["RoundedCard"], new Color(0.24f, 0.72f, 0.48f, 1f), "Level 1\nEasy", 34, new Vector2(0.08f, 0.48f), new Vector2(0.33f, 0.76f));
            Button lvl2Btn = CreateActionButton("Level2Button", lvlCard.transform, sprites["RoundedCard"], new Color(0.94f, 0.64f, 0.18f, 1f), "Level 2\nMedium", 34, new Vector2(0.37f, 0.48f), new Vector2(0.63f, 0.76f));
            Button lvl3Btn = CreateActionButton("Level3Button", lvlCard.transform, sprites["RoundedCard"], new Color(0.86f, 0.36f, 0.36f, 1f), "Level 3\nChallenging", 34, new Vector2(0.67f, 0.48f), new Vector2(0.92f, 0.76f));
            Text selectedLevelPreview = CreateChildText("SelectedLevelPreview", lvlCard.transform, "Selected: Level 1: Easy", 28, new Color(0.20f, 0.30f, 0.42f, 1f), FontStyle.Bold, new Vector2(0.08f, 0.26f), new Vector2(0.92f, 0.44f), Vector2.zero, Vector2.zero);
            Button lvlBackBtn = CreateActionButton("BackButton", lvlCard.transform, sprites["RoundedPill"], new Color(0.55f, 0.62f, 0.70f, 1f), "Back", 30, new Vector2(0.10f, 0.08f), new Vector2(0.32f, 0.22f));
            Button beginActivityBtn = CreateActionButton("BeginActivityButton", lvlCard.transform, sprites["RoundedPill"], new Color(0.16f, 0.56f, 0.86f, 1f), "Start Activity!", 36, new Vector2(0.46f, 0.08f), new Vector2(0.90f, 0.22f));

            // --- Screen 4: Gameplay ---
            GameObject gameplayScreen = CreatePanel("GameplayScreen", canvasGo.transform, Color.clear, null, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Top HUD bar
            GameObject levelPill = CreatePanel("LevelPill", gameplayScreen.transform, new Color(0.18f, 0.34f, 0.54f, 0.94f), sprites["RoundedPill"], new Vector2(0.03f, 0.89f), new Vector2(0.26f, 0.97f), Vector2.zero, Vector2.zero);
            Text levelBadgeText = CreateChildText("LevelBadgeText", levelPill.transform, "Level 1: Easy", 26, Color.white, FontStyle.Bold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            GameObject progPill = CreatePanel("ProgressPill", gameplayScreen.transform, new Color(0.18f, 0.64f, 0.46f, 0.94f), sprites["RoundedPill"], new Vector2(0.74f, 0.89f), new Vector2(0.97f, 0.97f), Vector2.zero, Vector2.zero);
            Text taskProgressText = CreateChildText("TaskProgressText", progPill.transform, "Task 1 of 5", 28, Color.white, FontStyle.Bold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Whiteboard Focus Ring + Task Prompt + 3 Answer Options
            GameObject focusRing = CreatePanel("TaskFocusRing", gameplayScreen.transform, new Color(0.24f, 0.72f, 0.48f, 0.22f), sprites["RoundedCard"], new Vector2(0.295f, 0.305f), new Vector2(0.705f, 0.845f), Vector2.zero, Vector2.zero);
            Text taskPromptText = CreateChildText("TaskPromptText", gameplayScreen.transform, "Find the correct answer:\n2 + 3 = ?", 46, new Color(0.12f, 0.20f, 0.32f, 1f), FontStyle.Bold, new Vector2(0.31f, 0.56f), new Vector2(0.69f, 0.82f), Vector2.zero, Vector2.zero);

            Button[] ansButtons = new Button[3];
            Text[] ansLabels = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float xMin = 0.31f + i * 0.132f;
                float xMax = xMin + 0.118f;
                ansButtons[i] = CreateActionButton($"AnswerButton_{i + 1}", gameplayScreen.transform, sprites["RoundedCard"], new Color(0.22f, 0.54f, 0.86f, 1f), $"{i + 3}", 44, new Vector2(xMin, 0.34f), new Vector2(xMax, 0.51f));
                ansLabels[i] = ansButtons[i].GetComponentInChildren<Text>();
            }

            // Supportive Feedback Banner (above desk)
            GameObject feedbackGo = CreatePanel("SupportiveFeedbackBanner", gameplayScreen.transform, new Color(0.76f, 0.94f, 0.80f, 1f), sprites["RoundedPill"], new Vector2(0.26f, 0.20f), new Vector2(0.74f, 0.28f), Vector2.zero, Vector2.zero);
            Text feedbackText = CreateChildText("FeedbackText", feedbackGo.transform, "Great focus! Let's continue.", 28, new Color(0.12f, 0.20f, 0.30f, 1f), FontStyle.Bold, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), Vector2.zero, Vector2.zero);
            feedbackGo.SetActive(false);

            // Distraction Alert Banner (top center)
            GameObject distBannerGo = CreatePanel("DistractionBanner", gameplayScreen.transform, new Color(1f, 0.88f, 0.45f, 0.96f), sprites["RoundedPill"], new Vector2(0.29f, 0.89f), new Vector2(0.71f, 0.97f), Vector2.zero, Vector2.zero);
            Text distBannerText = CreateChildText("DistractionBannerText", distBannerGo.transform, "Distraction!", 26, new Color(0.22f, 0.18f, 0.10f, 1f), FontStyle.Bold, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), Vector2.zero, Vector2.zero);
            distBannerGo.SetActive(false);

            // Desk Controls: Hint Button + Innovative BACK TO WORK Button
            Button hintBtn = CreateActionButton("HintButton", gameplayScreen.transform, sprites["RoundedPill"], new Color(0.45f, 0.46f, 0.84f, 1f), "Hint (3)", 30, new Vector2(0.14f, 0.05f), new Vector2(0.32f, 0.16f));
            Text hintLabel = hintBtn.GetComponentInChildren<Text>();

            Button backToWorkBtn = CreateActionButton("BackToWorkButton", gameplayScreen.transform, sprites["RoundedPill"], new Color(0.18f, 0.56f, 0.72f, 1f), "BACK TO WORK", 38, new Vector2(0.36f, 0.04f), new Vector2(0.68f, 0.17f));
            Image btwImage = backToWorkBtn.GetComponent<Image>();
            Text btwLabel = backToWorkBtn.GetComponentInChildren<Text>();

            // --- Screen 5: Results ---
            GameObject resultsScreen = CreatePanel("ResultsScreen", canvasGo.transform, new Color(0.14f, 0.24f, 0.38f, 0.78f), null, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GameObject resCard = CreatePanel("ResultsCard", resultsScreen.transform, Color.white, sprites["RoundedCard"], new Vector2(0.11f, 0.08f), new Vector2(0.89f, 0.92f), Vector2.zero, Vector2.zero);
            Text resHeadline = CreateChildText("Headline", resCard.transform, "Great Effort! Level 1 Complete", 46, new Color(0.12f, 0.22f, 0.34f, 1f), FontStyle.Bold, new Vector2(0.06f, 0.83f), new Vector2(0.94f, 0.95f), Vector2.zero, Vector2.zero);

            Text resFinalScore = CreateMetricBox(resCard.transform, sprites["RoundedCard"], new Color(0.86f, 0.95f, 0.90f, 1f), "Final Score", "0 / 100", new Vector2(0.06f, 0.58f), new Vector2(0.34f, 0.80f));
            Text resCorrect = CreateMetricBox(resCard.transform, sprites["RoundedCard"], new Color(0.89f, 0.94f, 0.99f, 1f), "Correct Answers", "0 / 5", new Vector2(0.36f, 0.58f), new Vector2(0.64f, 0.80f));
            Text resDistractions = CreateMetricBox(resCard.transform, sprites["RoundedCard"], new Color(1.00f, 0.95f, 0.84f, 1f), "Distractions", "0", new Vector2(0.66f, 0.58f), new Vector2(0.94f, 0.80f));

            Text resRecovery = CreateMetricBox(resCard.transform, sprites["RoundedCard"], new Color(0.93f, 0.90f, 0.99f, 1f), "Avg Recovery Time", "0 s", new Vector2(0.06f, 0.33f), new Vector2(0.34f, 0.55f));
            Text resHints = CreateMetricBox(resCard.transform, sprites["RoundedCard"], new Color(0.98f, 0.91f, 0.92f, 1f), "Hints Used", "0", new Vector2(0.36f, 0.33f), new Vector2(0.64f, 0.55f));
            Text resIndependence = CreateMetricBox(resCard.transform, sprites["RoundedCard"], new Color(0.88f, 0.97f, 0.96f, 1f), "Independence Score", "0 / 100", new Vector2(0.66f, 0.33f), new Vector2(0.94f, 0.55f));

            Text resDisclaimer = CreateChildText("PrototypeDisclaimer", resCard.transform, "Prototype weights require psychologist review and pilot validation.", 21, new Color(0.36f, 0.42f, 0.50f, 1f), FontStyle.Italic, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.31f), Vector2.zero, Vector2.zero);
            Text resJsonPath = CreateChildText("TelemetryPath", resCard.transform, "Saved JSON path...", 20, new Color(0.24f, 0.40f, 0.56f, 1f), FontStyle.Normal, new Vector2(0.06f, 0.17f), new Vector2(0.94f, 0.24f), Vector2.zero, Vector2.zero);

            Button resReplayBtn = CreateActionButton("ReplayButton", resCard.transform, sprites["RoundedPill"], new Color(0.18f, 0.68f, 0.45f, 1f), "Play Again", 32, new Vector2(0.16f, 0.04f), new Vector2(0.46f, 0.15f));
            Button resLevelsBtn = CreateActionButton("ChangeLevelButton", resCard.transform, sprites["RoundedPill"], new Color(0.22f, 0.54f, 0.86f, 1f), "Change Level", 32, new Vector2(0.54f, 0.04f), new Vector2(0.84f, 0.15f));

            // 7. Wire Serialized Fields via SerializedObject
            WireGameManager(gameManager, configs, uiManager, taskManager, distractionManager, backToWorkController, scoreManager, telemetryManager, resultsManager);
            WireDistractionManager(distractionManager, bellGo.GetComponent<RectTransform>(), birdGo.GetComponent<RectTransform>(), classmateGo, pencilGo.GetComponent<RectTransform>(), distBannerGo, distBannerText, sfxSource, clips);
            WireBackToWork(backToWorkController, distractionManager, backToWorkBtn, btwImage, btwLabel, focusRing.GetComponent<RectTransform>());
            WireUIManager(uiManager, welcomeScreen, instructionsScreen, levelSelectScreen, gameplayScreen, resultsScreen, selectedLevelPreview, levelBadgeText, taskProgressText, taskPromptText, ansButtons, ansLabels, hintBtn, hintLabel, feedbackGo, feedbackGo.GetComponent<Image>(), feedbackText, handGo.GetComponent<RectTransform>(), sfxSource, clips);
            WireResultsManager(resultsManager, resHeadline, resFinalScore, resCorrect, resDistractions, resRecovery, resHints, resIndependence, resJsonPath, resDisclaimer);

            // 8. Wire Persistent Button Events (saved in scene!)
            UnityEventTools.AddPersistentListener(welcomeStartBtn.onClick, gameManager.GoToInstructions);
            UnityEventTools.AddPersistentListener(instBackBtn.onClick, gameManager.GoToWelcome);
            UnityEventTools.AddPersistentListener(instNextBtn.onClick, gameManager.GoToLevelSelect);
            UnityEventTools.AddIntPersistentListener(lvl1Btn.onClick, gameManager.ChooseLevel, 1);
            UnityEventTools.AddIntPersistentListener(lvl2Btn.onClick, gameManager.ChooseLevel, 2);
            UnityEventTools.AddIntPersistentListener(lvl3Btn.onClick, gameManager.ChooseLevel, 3);
            UnityEventTools.AddPersistentListener(lvlBackBtn.onClick, gameManager.GoToInstructions);
            UnityEventTools.AddPersistentListener(beginActivityBtn.onClick, gameManager.StartSelectedActivity);

            for (int i = 0; i < 3; i++)
            {
                UnityEventTools.AddIntPersistentListener(ansButtons[i].onClick, gameManager.OnAnswerOptionClicked, i);
            }
            UnityEventTools.AddPersistentListener(hintBtn.onClick, gameManager.OnHintButtonClicked);
            UnityEventTools.AddPersistentListener(backToWorkBtn.onClick, gameManager.OnBackToWorkButtonClicked);
            UnityEventTools.AddPersistentListener(resReplayBtn.onClick, gameManager.ReplayCurrentLevel);
            UnityEventTools.AddPersistentListener(resLevelsBtn.onClick, gameManager.GoToLevelSelect);

            // Show only Welcome screen cleanly in Edit mode initial state
            uiManager.ShowScreen(ActivityScreen.Welcome);

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Add scene as index 0 in Build Settings while preserving existing enabled scenes if any
            var buildScenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path != ScenePath) buildScenes.Add(existing);
            }
            EditorBuildSettings.scenes = buildScenes.ToArray();
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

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

        private static Text CreateChildText(string name, Transform parent, string textValue, int fontSize, Color color, FontStyle style, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Text txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = textValue;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static Button CreateActionButton(string name, Transform parent, Sprite sprite, Color bgColor, string label, int fontSize, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = CreatePanel(name, parent, bgColor, sprite, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = Color.Lerp(bgColor, Color.white, 0.15f);
            cb.pressedColor = Color.Lerp(bgColor, Color.black, 0.15f);
            btn.colors = cb;
            CreateChildText("Label", go.transform, label, fontSize, Color.white, FontStyle.Bold, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);
            return btn;
        }

        private static Text CreateMetricBox(Transform parent, Sprite cardSprite, Color bgColor, string title, string defaultValue, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject box = CreatePanel($"Metric_{title.Replace(" ", "")}", parent, bgColor, cardSprite, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            CreateChildText("Title", box.transform, title, 24, new Color(0.28f, 0.34f, 0.44f, 1f), FontStyle.Bold, new Vector2(0.06f, 0.58f), new Vector2(0.94f, 0.90f), Vector2.zero, Vector2.zero);
            return CreateChildText("Value", box.transform, defaultValue, 32, new Color(0.10f, 0.20f, 0.32f, 1f), FontStyle.Bold, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.56f), Vector2.zero, Vector2.zero);
        }

        private static void WireGameManager(
            GameManager gm, ActivityDifficultyConfig[] configs, UIManager ui,
            ClassroomTaskManager taskMgr, DistractionManager distMgr, BackToWorkController btw,
            ScoreManager scoreMgr, TelemetryManager telemetryMgr, ResultsManager resMgr)
        {
            SerializedObject so = new SerializedObject(gm);
            so.FindProperty("level1Config").objectReferenceValue = configs[0];
            so.FindProperty("level2Config").objectReferenceValue = configs[1];
            so.FindProperty("level3Config").objectReferenceValue = configs[2];
            so.FindProperty("uiManager").objectReferenceValue = ui;
            so.FindProperty("taskManager").objectReferenceValue = taskMgr;
            so.FindProperty("distractionManager").objectReferenceValue = distMgr;
            so.FindProperty("backToWorkController").objectReferenceValue = btw;
            so.FindProperty("scoreManager").objectReferenceValue = scoreMgr;
            so.FindProperty("telemetryManager").objectReferenceValue = telemetryMgr;
            so.FindProperty("resultsManager").objectReferenceValue = resMgr;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireDistractionManager(
            DistractionManager dm, RectTransform bell, RectTransform bird, GameObject classmate,
            RectTransform pencil, GameObject banner, Text bannerText, AudioSource sfx, Dictionary<string, AudioClip> clips)
        {
            SerializedObject so = new SerializedObject(dm);
            so.FindProperty("bellBadgeTransform").objectReferenceValue = bell;
            so.FindProperty("windowBirdTransform").objectReferenceValue = bird;
            so.FindProperty("classmateBubbleObject").objectReferenceValue = classmate;
            so.FindProperty("fallingPencilTransform").objectReferenceValue = pencil;
            so.FindProperty("distractionBannerObject").objectReferenceValue = banner;
            so.FindProperty("distractionBannerText").objectReferenceValue = bannerText;
            so.FindProperty("audioSource").objectReferenceValue = sfx;
            so.FindProperty("schoolBellClip").objectReferenceValue = clips["school_bell"];
            so.FindProperty("classmateChatterClip").objectReferenceValue = clips["classmate_chatter"];
            so.FindProperty("pencilDropClip").objectReferenceValue = clips["pencil_drop"];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireBackToWork(
            BackToWorkController btw, DistractionManager dm, Button btn, Image bg, Text label, RectTransform focusRing)
        {
            SerializedObject so = new SerializedObject(btw);
            so.FindProperty("distractionManager").objectReferenceValue = dm;
            so.FindProperty("backToWorkButton").objectReferenceValue = btn;
            so.FindProperty("buttonBackground").objectReferenceValue = bg;
            so.FindProperty("buttonLabel").objectReferenceValue = label;
            so.FindProperty("taskCardFocusRing").objectReferenceValue = focusRing;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireUIManager(
            UIManager ui, GameObject welcome, GameObject inst, GameObject lvlSel, GameObject gameplay, GameObject results,
            Text lvlPreview, Text lvlBadge, Text progText, Text promptText,
            Button[] ansBtns, Text[] ansLbls, Button hintBtn, Text hintLbl,
            GameObject fbObj, Image fbImg, Text fbTxt, RectTransform clockHand, AudioSource sfx, Dictionary<string, AudioClip> clips)
        {
            SerializedObject so = new SerializedObject(ui);
            so.FindProperty("welcomeScreen").objectReferenceValue = welcome;
            so.FindProperty("instructionsScreen").objectReferenceValue = inst;
            so.FindProperty("levelSelectScreen").objectReferenceValue = lvlSel;
            so.FindProperty("gameplayScreen").objectReferenceValue = gameplay;
            so.FindProperty("resultsScreen").objectReferenceValue = results;
            so.FindProperty("selectedLevelSummaryText").objectReferenceValue = lvlPreview;
            so.FindProperty("levelBadgeText").objectReferenceValue = lvlBadge;
            so.FindProperty("taskProgressText").objectReferenceValue = progText;
            so.FindProperty("taskPromptText").objectReferenceValue = promptText;

            SerializedProperty btnsProp = so.FindProperty("answerButtons");
            btnsProp.arraySize = 3;
            SerializedProperty lblsProp = so.FindProperty("answerButtonLabels");
            lblsProp.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                btnsProp.GetArrayElementAtIndex(i).objectReferenceValue = ansBtns[i];
                lblsProp.GetArrayElementAtIndex(i).objectReferenceValue = ansLbls[i];
            }

            so.FindProperty("hintButton").objectReferenceValue = hintBtn;
            so.FindProperty("hintButtonLabel").objectReferenceValue = hintLbl;
            so.FindProperty("feedbackBannerObject").objectReferenceValue = fbObj;
            so.FindProperty("feedbackBannerBackground").objectReferenceValue = fbImg;
            so.FindProperty("feedbackBannerText").objectReferenceValue = fbTxt;
            so.FindProperty("clockMinuteHand").objectReferenceValue = clockHand;
            so.FindProperty("audioSource").objectReferenceValue = sfx;
            so.FindProperty("positiveChimeClip").objectReferenceValue = clips["positive_chime"];
            so.FindProperty("gentleNudgeClip").objectReferenceValue = clips["gentle_nudge"];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireResultsManager(
            ResultsManager rm, Text headline, Text finalScore, Text correct, Text distractions,
            Text recovery, Text hints, Text independence, Text pathText, Text disclaimerText)
        {
            SerializedObject so = new SerializedObject(rm);
            so.FindProperty("headlineText").objectReferenceValue = headline;
            so.FindProperty("finalScoreText").objectReferenceValue = finalScore;
            so.FindProperty("correctAnswersText").objectReferenceValue = correct;
            so.FindProperty("distractionsText").objectReferenceValue = distractions;
            so.FindProperty("averageRecoveryTimeText").objectReferenceValue = recovery;
            so.FindProperty("hintsUsedText").objectReferenceValue = hints;
            so.FindProperty("independenceScoreText").objectReferenceValue = independence;
            so.FindProperty("telemetryPathText").objectReferenceValue = pathText;
            so.FindProperty("prototypeDisclaimerText").objectReferenceValue = disclaimerText;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
