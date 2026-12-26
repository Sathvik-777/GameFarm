using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectGF.PrismRicochet.Editor
{
    /// <summary>
    /// Deterministic Code-First Scene & ProjectSettings Bootstrapper for Game-001 (Prism Ricochet).
    /// Constructs MainScene.unity, Portrait Safe-Area Canvas UI, Camera, Audio, and Android 2026
    /// PlayerSettings from C# so zero manual Inspector drag-and-drop is required.
    /// </summary>
    public static class PrismRicochetSceneBootstrapper
    {
        public const string MainScenePath = "Assets/Scenes/MainScene.unity";

        [MenuItem("Project GF/Bootstrap Game-001 (Scene + Settings)")]
        public static void BootstrapAll()
        {
            ConfigureProjectAndAndroidSettings();
            BuildMainScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Project GF] Game-001 (Prism Ricochet) bootstrap complete: Settings + MainScene.unity saved.");
        }

        public static void ConfigureProjectAndAndroidSettings()
        {
            // Mandatory Git serialization standards (AGENTS.md Section 4)
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";

            // Brand & Bundle Identity
            PlayerSettings.companyName = "Project GF";
            PlayerSettings.productName = "Prism Ricochet";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.projectgf.prismricochet");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.projectgf.prismricochet");

            // Portrait-only 9:16 - 20:9 mobile orientation & Safe Area support
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // 2026 Google Play Compliance: Min SDK 26 (Android 8.0), Target SDK 36 (Android 16), IL2CPP + ARM64
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.renderOutsideSafeArea = true;
        }

        public static void BuildMainScene()
        {
            string scenesDir = Path.Combine(Application.dataPath, "Scenes");
            if (!Directory.Exists(scenesDir))
            {
                Directory.CreateDirectory(scenesDir);
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Font font = PrismGameController.ResolveBuiltinFont();

            // 1. Main Portrait Arena Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.027f, 0.043f, 0.094f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 7.0f;
            cam.nearClipPlane = -20f;
            cam.farClipPlane = 20f;
            camGo.transform.position = new Vector3(0f, 4.45f, -10f);
            camGo.AddComponent<AudioListener>();

            // 2. EventSystem for Touch / Pointer UI
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // 3. Procedural Audio Engine
            GameObject audioGo = new GameObject("ProceduralAudioEngine");
            AudioSource audioSource = audioGo.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            ProceduralAudioController audioCtrl = audioGo.AddComponent<ProceduralAudioController>();

            // 4. Portrait Responsive Canvas (1080x1920 Reference + SafeAreaFitter)
            GameObject canvasGo = new GameObject("GameCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject safeRoot = CreateUiObject("SafeAreaRoot", canvasGo.transform);
            StretchFull(safeRoot.GetComponent<RectTransform>());
            safeRoot.AddComponent<SafeAreaFitter>();

            // 5. Top HUD Bar
            GameObject topHud = CreatePanel("TopHudBar", safeRoot.transform, new Color(0.04f, 0.07f, 0.16f, 0.94f));
            RectTransform topHudRt = topHud.GetComponent<RectTransform>();
            topHudRt.anchorMin = new Vector2(0f, 1f);
            topHudRt.anchorMax = new Vector2(1f, 1f);
            topHudRt.pivot = new Vector2(0.5f, 1f);
            topHudRt.anchoredPosition = Vector2.zero;
            topHudRt.sizeDelta = new Vector2(0f, 136f);

            Text waveVal = CreateStatBlock(topHud.transform, font, "WAVE", "1", new Vector2(36f, -18f), new Color(0.22f, 0.74f, 0.97f, 1f));
            Text scoreVal = CreateStatBlock(topHud.transform, font, "SCORE", "0", new Vector2(210f, -18f), Color.white);
            Text bestVal = CreateStatBlock(topHud.transform, font, "BEST", "0", new Vector2(430f, -18f), new Color(0.98f, 0.75f, 0.14f, 1f));

            Button telemetryBtn = CreateTopIconButton("BtnTelemetry", topHud.transform, font, "LOG", new Vector2(-248f, -68f), out _);
            Button soundBtn = CreateTopIconButton("BtnSound", topHud.transform, font, "SFX", new Vector2(-142f, -68f), out Text soundLabel);
            Button restartBtn = CreateTopIconButton("BtnRestart", topHud.transform, font, "NEW", new Vector2(-36f, -68f), out _);

            // 6. Active Synergies Strip
            GameObject perkStrip = CreatePanel("SynergyStrip", safeRoot.transform, new Color(0.03f, 0.05f, 0.11f, 0.90f));
            RectTransform perkStripRt = perkStrip.GetComponent<RectTransform>();
            perkStripRt.anchorMin = new Vector2(0f, 1f);
            perkStripRt.anchorMax = new Vector2(1f, 1f);
            perkStripRt.pivot = new Vector2(0.5f, 1f);
            perkStripRt.anchoredPosition = new Vector2(0f, -136f);
            perkStripRt.sizeDelta = new Vector2(0f, 64f);

            Text perksStripTxt = CreateText("PerksListText", perkStrip.transform, font, "No synergies yet - clear 4 waves", 24, FontStyle.Bold, new Color(0.73f, 0.90f, 0.99f, 1f), TextAnchor.MiddleLeft);
            RectTransform psTxtRt = perksStripTxt.GetComponent<RectTransform>();
            psTxtRt.anchorMin = new Vector2(0f, 0f);
            psTxtRt.anchorMax = new Vector2(0.75f, 1f);
            psTxtRt.offsetMin = new Vector2(32f, 0f);
            psTxtRt.offsetMax = Vector2.zero;

            Text nextDraftTxt = CreateText("NextDraftText", perkStrip.transform, font, "DRAFT IN 4", 24, FontStyle.Bold, new Color(0.75f, 0.52f, 0.99f, 1f), TextAnchor.MiddleRight);
            RectTransform ndRt = nextDraftTxt.GetComponent<RectTransform>();
            ndRt.anchorMin = new Vector2(0.75f, 0f);
            ndRt.anchorMax = new Vector2(1f, 1f);
            ndRt.offsetMin = Vector2.zero;
            ndRt.offsetMax = new Vector2(-32f, 0f);

            // 7. Bottom Safe-Area AdMob Adaptive Test Banner Zone
            GameObject bannerBar = CreatePanel("BottomSafeBannerSlot", safeRoot.transform, new Color(0.05f, 0.07f, 0.15f, 0.96f));
            RectTransform bannerRt = bannerBar.GetComponent<RectTransform>();
            bannerRt.anchorMin = new Vector2(0f, 0f);
            bannerRt.anchorMax = new Vector2(1f, 0f);
            bannerRt.pivot = new Vector2(0.5f, 0f);
            bannerRt.anchoredPosition = Vector2.zero;
            bannerRt.sizeDelta = new Vector2(0f, 100f);

            Text bannerTag = CreateText("BannerTag", bannerBar.transform, font, "[ADMOB TEST] Safe-Area Adaptive Banner Zone", 22, FontStyle.Bold, new Color(0.20f, 0.83f, 0.60f, 0.9f), TextAnchor.MiddleLeft);
            RectTransform btRt = bannerTag.GetComponent<RectTransform>();
            btRt.anchorMin = new Vector2(0f, 0f);
            btRt.anchorMax = new Vector2(0.72f, 1f);
            btRt.offsetMin = new Vector2(30f, 0f);
            btRt.offsetMax = Vector2.zero;

            Text orbBannerTxt = CreateText("OrbSwarmCount", bannerBar.transform, font, "1 ORB", 26, FontStyle.Bold, new Color(0.49f, 0.83f, 0.99f, 1f), TextAnchor.MiddleRight);
            RectTransform obRt = orbBannerTxt.GetComponent<RectTransform>();
            obRt.anchorMin = new Vector2(0.72f, 0f);
            obRt.anchorMax = new Vector2(1f, 1f);
            obRt.offsetMin = Vector2.zero;
            obRt.offsetMax = new Vector2(-30f, 0f);

            // 8. Floating In-Flight Controls (2x Speed + Recall)
            GameObject flightPanel = CreateUiObject("FlightControlsPanel", safeRoot.transform);
            RectTransform fpRt = flightPanel.GetComponent<RectTransform>();
            fpRt.anchorMin = new Vector2(0.5f, 0f);
            fpRt.anchorMax = new Vector2(0.5f, 0f);
            fpRt.pivot = new Vector2(0.5f, 0f);
            fpRt.anchoredPosition = new Vector2(0f, 126f);
            fpRt.sizeDelta = new Vector2(560f, 82f);

            Button speedBtn = CreateActionButton("BtnSpeed", flightPanel.transform, font, "2x SPEED", new Color(0.06f, 0.35f, 0.58f, 0.94f), new Vector2(-140f, 0f), new Vector2(250f, 76f), out Text speedBtnTxt);
            Button recallBtn = CreateActionButton("BtnRecall", flightPanel.transform, font, "RECALL", new Color(0.55f, 0.35f, 0.08f, 0.94f), new Vector2(140f, 0f), new Vector2(250f, 76f), out _);
            flightPanel.SetActive(false);

            // 9. Telemetry Drawer
            GameObject telemetryPanel = CreatePanel("TelemetryDrawer", safeRoot.transform, new Color(0.02f, 0.04f, 0.10f, 0.96f));
            RectTransform tdRt = telemetryPanel.GetComponent<RectTransform>();
            tdRt.anchorMin = new Vector2(0f, 1f);
            tdRt.anchorMax = new Vector2(1f, 1f);
            tdRt.pivot = new Vector2(0.5f, 1f);
            tdRt.anchoredPosition = new Vector2(0f, -208f);
            tdRt.sizeDelta = new Vector2(-48f, 420f);

            Text tdTitle = CreateText("DrawerHeader", telemetryPanel.transform, font, "FIREBASE / ADMOB MOCK STREAM", 24, FontStyle.Bold, new Color(0.22f, 0.74f, 0.97f, 1f), TextAnchor.UpperLeft);
            RectTransform tdtRt = tdTitle.GetComponent<RectTransform>();
            StretchFull(tdtRt);
            tdtRt.offsetMin = new Vector2(24f, 24f);
            tdtRt.offsetMax = new Vector2(-24f, -20f);

            Text tdCount = CreateText("DrawerCount", telemetryPanel.transform, font, "0 events", 24, FontStyle.Bold, new Color(0.20f, 0.83f, 0.60f, 1f), TextAnchor.UpperRight);
            RectTransform tdcRt = tdCount.GetComponent<RectTransform>();
            StretchFull(tdcRt);
            tdcRt.offsetMin = new Vector2(24f, 24f);
            tdcRt.offsetMax = new Vector2(-24f, -20f);

            Text tdLog = CreateText("DrawerLog", telemetryPanel.transform, font, "", 21, FontStyle.Normal, new Color(0.82f, 0.88f, 0.96f, 1f), TextAnchor.UpperLeft);
            RectTransform tdlRt = tdLog.GetComponent<RectTransform>();
            StretchFull(tdlRt);
            tdlRt.offsetMin = new Vector2(24f, 20f);
            tdlRt.offsetMax = new Vector2(-24f, -66f);
            telemetryPanel.SetActive(false);

            // 10. Start Overlay
            GameObject startOverlay = CreateModalBackdrop("OverlayStart", safeRoot.transform, out GameObject startCard, 660f);
            CreateCardLabel("Title", startCard.transform, font, "PRISM RICOCHET", 54, FontStyle.Bold, new Color(0.35f, 0.78f, 1f, 1f), new Vector2(0f, -68f), 74f);
            CreateCardLabel("Sub", startCard.transform, font, "One-thumb trajectory brick-breaker with stackable roguelite synergies.\n\n1. Drag anywhere to aim bounce laser\n2. Shatter Nova & Prism Splitter cores\n3. Draft 1 of 3 synergies every 4 waves", 26, FontStyle.Normal, new Color(0.75f, 0.82f, 0.92f, 1f), new Vector2(0f, -260f), 260f);
            Button startPlayBtn = CreateCardWideButton("BtnStartPlay", startCard.transform, font, "TAP TO LAUNCH", new Color(0.06f, 0.55f, 0.88f, 1f), new Vector2(0f, -530f), 96f, out _);

            // 11. Perk Synergy Draft Overlay (3 Cards + Test Rewarded Reroll)
            GameObject perkOverlay = CreateModalBackdrop("OverlayPerkDraft", safeRoot.transform, out GameObject perkCardRoot, 1020f);
            CreateCardLabel("DraftTag", perkCardRoot.transform, font, "PRISM SYNERGY DRAFT", 24, FontStyle.Bold, new Color(0.75f, 0.52f, 0.99f, 1f), new Vector2(0f, -44f), 36f);
            CreateCardLabel("DraftHead", perkCardRoot.transform, font, "Choose 1 Upgrade", 44, FontStyle.Bold, Color.white, new Vector2(0f, -96f), 58f);

            Button[] cardBtns = new Button[3];
            Text[] cardBadges = new Text[3];
            Text[] cardTitles = new Text[3];
            Text[] cardDescs = new Text[3];

            for (int i = 0; i < 3; i++)
            {
                float yOffset = -240f - i * 212f;
                cardBtns[i] = CreatePerkDraftCard($"PerkChoiceCard_{i}", perkCardRoot.transform, font, yOffset, out cardBadges[i], out cardTitles[i], out cardDescs[i]);
            }

            Button rerollBtn = CreateCardWideButton("BtnRerollPerks", perkCardRoot.transform, font, "Reroll 3 Cards (Test Rewarded Ad)", new Color(0.06f, 0.65f, 0.45f, 1f), new Vector2(0f, -905f), 88f, out Text rerollBtnLbl);
            perkOverlay.SetActive(false);

            // 12. Simulated AdMob Test Rewarded Ad Overlay
            GameObject adOverlay = CreateModalBackdrop("OverlayTestRewardedAd", safeRoot.transform, out GameObject adCard, 560f);
            CreateCardLabel("AdTag", adCard.transform, font, "ADMOB TEST REWARDED AD", 24, FontStyle.Bold, new Color(0.20f, 0.83f, 0.60f, 1f), new Vector2(0f, -56f), 40f);
            Text adTitleTxt = CreateCardLabel("AdTitle", adCard.transform, font, "Unlocking Reward...", 38, FontStyle.Bold, Color.white, new Vector2(0f, -135f), 64f);
            Text adTimerTxt = CreateCardLabel("AdTimer", adCard.transform, font, "3", 92, FontStyle.Bold, new Color(0.22f, 0.74f, 0.97f, 1f), new Vector2(0f, -275f), 120f);
            Text adUnitTxt = CreateCardLabel("AdUnitId", adCard.transform, font, $"Google Official Test Ad Unit\n{AdMobTestIds.AndroidRewarded}", 23, FontStyle.Normal, new Color(0.65f, 0.74f, 0.86f, 1f), new Vector2(0f, -450f), 88f);
            adOverlay.SetActive(false);

            // 13. Game Over / Emergency Revive Overlay
            GameObject goOverlay = CreateModalBackdrop("OverlayGameOver", safeRoot.transform, out GameObject goCard, 720f);
            Text goBadgeTxt = CreateCardLabel("GoBadge", goCard.transform, font, "DANGER BREACH", 24, FontStyle.Bold, new Color(0.96f, 0.25f, 0.37f, 1f), new Vector2(0f, -52f), 36f);
            CreateCardLabel("GoTitle", goCard.transform, font, "Run Complete", 50, FontStyle.Bold, Color.white, new Vector2(0f, -112f), 64f);

            Text goWaveTxt = CreateStatBlock(goCard.transform, font, "WAVE", "1", new Vector2(120f, -210f), new Color(0.22f, 0.74f, 0.97f, 1f));
            Text goScoreTxt = CreateStatBlock(goCard.transform, font, "SCORE", "0", new Vector2(360f, -210f), Color.white);
            Text goBestTxt = CreateStatBlock(goCard.transform, font, "BEST", "0", new Vector2(610f, -210f), new Color(0.98f, 0.75f, 0.14f, 1f));

            Button reviveBtn = CreateCardWideButton("BtnRevive", goCard.transform, font, "Emergency Push-Back Revive (Clear 3 Rows)", new Color(0.06f, 0.65f, 0.45f, 1f), new Vector2(0f, -470f), 92f, out _);
            Button retryBtn = CreateCardWideButton("BtnRetry", goCard.transform, font, "PLAY AGAIN", new Color(0.06f, 0.55f, 0.88f, 1f), new Vector2(0f, -595f), 92f, out _);
            goOverlay.SetActive(false);

            // 14. Game Controller Wiring via SerializedObject
            GameObject ctrlGo = new GameObject("PrismGameController");
            PrismGameController controller = ctrlGo.AddComponent<PrismGameController>();

            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("arenaCamera").objectReferenceValue = cam;
            so.FindProperty("audioController").objectReferenceValue = audioCtrl;

            so.FindProperty("waveValueText").objectReferenceValue = waveVal;
            so.FindProperty("scoreValueText").objectReferenceValue = scoreVal;
            so.FindProperty("bestValueText").objectReferenceValue = bestVal;
            so.FindProperty("perksStripText").objectReferenceValue = perksStripTxt;
            so.FindProperty("nextDraftText").objectReferenceValue = nextDraftTxt;
            so.FindProperty("orbBannerText").objectReferenceValue = orbBannerTxt;
            so.FindProperty("soundBtnLabel").objectReferenceValue = soundLabel;

            so.FindProperty("flightControlsPanel").objectReferenceValue = flightPanel;
            so.FindProperty("speedButton").objectReferenceValue = speedBtn;
            so.FindProperty("speedButtonLabel").objectReferenceValue = speedBtnTxt;
            so.FindProperty("recallButton").objectReferenceValue = recallBtn;

            so.FindProperty("startOverlay").objectReferenceValue = startOverlay;
            so.FindProperty("startPlayButton").objectReferenceValue = startPlayBtn;

            so.FindProperty("perkOverlay").objectReferenceValue = perkOverlay;
            AssignArray(so.FindProperty("perkCardButtons"), cardBtns);
            AssignArray(so.FindProperty("perkCardBadgeTexts"), cardBadges);
            AssignArray(so.FindProperty("perkCardTitleTexts"), cardTitles);
            AssignArray(so.FindProperty("perkCardDescTexts"), cardDescs);
            so.FindProperty("rerollPerksButton").objectReferenceValue = rerollBtn;
            so.FindProperty("rerollPerksButtonLabel").objectReferenceValue = rerollBtnLbl;

            so.FindProperty("adOverlay").objectReferenceValue = adOverlay;
            so.FindProperty("adTitleText").objectReferenceValue = adTitleTxt;
            so.FindProperty("adTimerText").objectReferenceValue = adTimerTxt;
            so.FindProperty("adUnitIdText").objectReferenceValue = adUnitTxt;

            so.FindProperty("gameOverOverlay").objectReferenceValue = goOverlay;
            so.FindProperty("gameOverBadgeText").objectReferenceValue = goBadgeTxt;
            so.FindProperty("gameOverWaveText").objectReferenceValue = goWaveTxt;
            so.FindProperty("gameOverScoreText").objectReferenceValue = goScoreTxt;
            so.FindProperty("gameOverBestText").objectReferenceValue = goBestTxt;
            so.FindProperty("reviveButton").objectReferenceValue = reviveBtn;
            so.FindProperty("retryButton").objectReferenceValue = retryBtn;

            so.FindProperty("telemetryToggleButton").objectReferenceValue = telemetryBtn;
            so.FindProperty("soundToggleButton").objectReferenceValue = soundBtn;
            so.FindProperty("restartButton").objectReferenceValue = restartBtn;
            so.FindProperty("telemetryDrawer").objectReferenceValue = telemetryPanel;
            so.FindProperty("telemetryCountText").objectReferenceValue = tdCount;
            so.FindProperty("telemetryLogText").objectReferenceValue = tdLog;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };
        }

        private static void AssignArray(SerializedProperty prop, Object[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = CreateUiObject(name, parent);
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static Text CreateText(string name, Transform parent, Font font, string content, int fontSize, FontStyle style, Color color, TextAnchor alignment)
        {
            GameObject go = CreateUiObject(name, parent);
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static Text CreateStatBlock(Transform parent, Font font, string label, string initialValue, Vector2 topLeftOffset, Color valueColor)
        {
            Text lbl = CreateText($"Lbl_{label}", parent, font, label, 20, FontStyle.Bold, new Color(0.49f, 0.58f, 0.72f, 1f), TextAnchor.UpperLeft);
            RectTransform lRt = lbl.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 1f);
            lRt.anchorMax = new Vector2(0f, 1f);
            lRt.pivot = new Vector2(0f, 1f);
            lRt.anchoredPosition = topLeftOffset;
            lRt.sizeDelta = new Vector2(180f, 28f);

            Text val = CreateText($"Val_{label}", parent, font, initialValue, 46, FontStyle.Bold, valueColor, TextAnchor.UpperLeft);
            RectTransform vRt = val.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0f, 1f);
            vRt.anchorMax = new Vector2(0f, 1f);
            vRt.pivot = new Vector2(0f, 1f);
            vRt.anchoredPosition = topLeftOffset + new Vector2(0f, -30f);
            vRt.sizeDelta = new Vector2(210f, 62f);
            return val;
        }

        private static Button CreateTopIconButton(string name, Transform parent, Font font, string caption, Vector2 rightCenterOffset, out Text labelOut)
        {
            GameObject go = CreatePanel(name, parent, new Color(0.10f, 0.16f, 0.30f, 0.95f));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = rightCenterOffset;
            rt.sizeDelta = new Vector2(94f, 76f);

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();

            labelOut = CreateText("Label", go.transform, font, caption, 23, FontStyle.Bold, new Color(0.86f, 0.92f, 1f, 1f), TextAnchor.MiddleCenter);
            StretchFull(labelOut.GetComponent<RectTransform>());
            return btn;
        }

        private static Button CreateActionButton(string name, Transform parent, Font font, string caption, Color bg, Vector2 centerOffset, Vector2 size, out Text labelOut)
        {
            GameObject go = CreatePanel(name, parent, bg);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = centerOffset;
            rt.sizeDelta = size;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();

            labelOut = CreateText("Label", go.transform, font, caption, 26, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            StretchFull(labelOut.GetComponent<RectTransform>());
            return btn;
        }

        private static GameObject CreateModalBackdrop(string name, Transform parent, out GameObject cardPanel, float cardHeight)
        {
            GameObject backdrop = CreatePanel(name, parent, new Color(0.02f, 0.03f, 0.08f, 0.86f));
            StretchFull(backdrop.GetComponent<RectTransform>());

            cardPanel = CreatePanel("CardPanel", backdrop.transform, new Color(0.06f, 0.10f, 0.21f, 0.98f));
            RectTransform cRt = cardPanel.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = new Vector2(900f, cardHeight);
            return backdrop;
        }

        private static Text CreateCardLabel(string name, Transform cardParent, Font font, string text, int fontSize, FontStyle style, Color color, Vector2 topCenterOffset, float height)
        {
            Text t = CreateText(name, cardParent, font, text, fontSize, style, color, TextAnchor.MiddleCenter);
            RectTransform rt = t.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = topCenterOffset;
            rt.sizeDelta = new Vector2(810f, height);
            return t;
        }

        private static Button CreateCardWideButton(string name, Transform cardParent, Font font, string caption, Color bgColor, Vector2 topCenterOffset, float height, out Text labelOut)
        {
            GameObject go = CreatePanel(name, cardParent, bgColor);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = topCenterOffset;
            rt.sizeDelta = new Vector2(800f, height);

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();

            labelOut = CreateText("Label", go.transform, font, caption, 30, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            StretchFull(labelOut.GetComponent<RectTransform>());
            return btn;
        }

        private static Button CreatePerkDraftCard(string name, Transform cardParent, Font font, float topCenterY, out Text badgeOut, out Text titleOut, out Text descOut)
        {
            GameObject go = CreatePanel(name, cardParent, new Color(0.09f, 0.14f, 0.28f, 0.96f));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, topCenterY);
            rt.sizeDelta = new Vector2(810f, 188f);

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();

            GameObject badgeBg = CreatePanel("BadgeBox", go.transform, new Color(0.04f, 0.08f, 0.18f, 1f));
            RectTransform bRt = badgeBg.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f);
            bRt.anchorMax = new Vector2(0f, 0.5f);
            bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = new Vector2(26f, 0f);
            bRt.sizeDelta = new Vector2(116f, 116f);

            badgeOut = CreateText("BadgeText", badgeBg.transform, font, "SYN", 32, FontStyle.Bold, new Color(0.22f, 0.74f, 0.97f, 1f), TextAnchor.MiddleCenter);
            StretchFull(badgeOut.GetComponent<RectTransform>());

            titleOut = CreateText("TitleText", go.transform, font, "Synergy Name", 32, FontStyle.Bold, Color.white, TextAnchor.LowerLeft);
            RectTransform tRt = titleOut.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.5f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = new Vector2(168f, 4f);
            tRt.offsetMax = new Vector2(-26f, -18f);

            descOut = CreateText("DescText", go.transform, font, "Synergy description.", 24, FontStyle.Normal, new Color(0.68f, 0.76f, 0.88f, 1f), TextAnchor.UpperLeft);
            RectTransform dRt = descOut.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 0f);
            dRt.anchorMax = new Vector2(1f, 0.5f);
            dRt.offsetMin = new Vector2(168f, 16f);
            dRt.offsetMax = new Vector2(-26f, -4f);

            return btn;
        }
    }
}
