using System;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectGF.PrismRicochet
{
    /// <summary>
    /// Main MonoBehaviour presentation & input controller for Prism Ricochet (Game-001).
    /// Bridges the zero-allocation ArenaSimulation to pooled SpriteRenderers, LineRenderers,
    /// ProceduralAudioController, and Portrait SafeArea uGUI overlays.
    /// </summary>
    public sealed class PrismGameController : MonoBehaviour
    {
        private const string PrefBestScore = "gf_prism_best_score";
        private const string PrefBestWave = "gf_prism_best_wave";
        private const int PrebakedIntCount = 1024;
        private const int MaxBoltRenderers = 10;

        private static readonly string[] IntStrings = BuildIntTable();

        [Header("Core Scene References")]
        [SerializeField] private Camera arenaCamera;
        [SerializeField] private ProceduralAudioController audioController;

        [Header("HUD Text References")]
        [SerializeField] private Text waveValueText;
        [SerializeField] private Text scoreValueText;
        [SerializeField] private Text bestValueText;
        [SerializeField] private Text perksStripText;
        [SerializeField] private Text nextDraftText;
        [SerializeField] private Text orbBannerText;
        [SerializeField] private Text soundBtnLabel;

        [Header("In-Flight Controls")]
        [SerializeField] private GameObject flightControlsPanel;
        [SerializeField] private Button speedButton;
        [SerializeField] private Text speedButtonLabel;
        [SerializeField] private Button recallButton;

        [Header("Overlays")]
        [SerializeField] private GameObject startOverlay;
        [SerializeField] private Button startPlayButton;

        [SerializeField] private GameObject perkOverlay;
        [SerializeField] private Button[] perkCardButtons = new Button[3];
        [SerializeField] private Text[] perkCardBadgeTexts = new Text[3];
        [SerializeField] private Text[] perkCardTitleTexts = new Text[3];
        [SerializeField] private Text[] perkCardDescTexts = new Text[3];
        [SerializeField] private Button rerollPerksButton;
        [SerializeField] private Text rerollPerksButtonLabel;

        [SerializeField] private GameObject adOverlay;
        [SerializeField] private Text adTitleText;
        [SerializeField] private Text adTimerText;
        [SerializeField] private Text adUnitIdText;

        [SerializeField] private GameObject gameOverOverlay;
        [SerializeField] private Text gameOverBadgeText;
        [SerializeField] private Text gameOverWaveText;
        [SerializeField] private Text gameOverScoreText;
        [SerializeField] private Text gameOverBestText;
        [SerializeField] private Button reviveButton;
        [SerializeField] private Button retryButton;

        [Header("Top Action Buttons & Telemetry Drawer")]
        [SerializeField] private Button telemetryToggleButton;
        [SerializeField] private Button soundToggleButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private GameObject telemetryDrawer;
        [SerializeField] private Text telemetryCountText;
        [SerializeField] private Text telemetryLogText;

        private struct BlockView
        {
            public GameObject Root;
            public Transform Transform;
            public SpriteRenderer Renderer;
            public TextMesh HpText;
            public int CachedHp;
            public BlockKind CachedKind;
        }

        private struct OrbView
        {
            public GameObject Root;
            public Transform Transform;
            public SpriteRenderer Renderer;
        }

        private struct RingView
        {
            public GameObject Root;
            public Transform Transform;
            public SpriteRenderer Renderer;
        }

        private MockAnalyticsService _analytics;
        private MockTestAdService _adService;
        private ArenaSimulation _sim;

        private Transform _poolRoot;
        private BlockView[] _blockViews;
        private OrbView[] _orbViews;
        private RingView[] _ringViews;
        private LineRenderer[] _boltRenderers;
        private LineRenderer _aimLineRenderer;
        private LineRenderer _borderLineRenderer;
        private LineRenderer _dangerLineRenderer;
        private SpriteRenderer _launcherRenderer;
        private SpriteRenderer _nextLandingRenderer;
        private TextMesh _launcherCountText;

        private readonly Vector2[] _aimPoints2D = new Vector2[48];
        private readonly Vector3[] _aimPoints3D = new Vector3[48];
        private readonly AnalyticsEntry[] _telemetryScratch = new AnalyticsEntry[14];
        private readonly StringBuilder _sb = new StringBuilder(512);

        private Vector3 _cameraBasePos = new Vector3(0f, 4.45f, -10f);
        private bool _isDraggingAim;
        private Vector2 _dragOriginWorld;
        private float _runStartRealtime;

        // Cached HUD values to eliminate redundant UI string updates
        private int _lastHudWave = -1;
        private int _lastHudScore = -1;
        private int _lastHudBest = -1;
        private int _lastHudOrbs = -1;
        private int _lastLauncherCount = -1;
        private int _lastTelemetryTotal = -1;
        private GamePhase _lastPhase = (GamePhase)(-1);

        // Simulated Rewarded Ad countdown state
        private bool _adCountdownActive;
        private float _adRemainingSec;
        private int _lastAdDisplayedSec = -1;
        private bool _adIsRevive;

        private static string[] BuildIntTable()
        {
            string[] table = new string[PrebakedIntCount];
            for (int i = 0; i < PrebakedIntCount; i++)
            {
                table[i] = i.ToString();
            }
            return table;
        }

        private static string FastInt(int value)
        {
            return (uint)value < PrebakedIntCount ? IntStrings[value] : value.ToString();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;

            if (arenaCamera == null) arenaCamera = Camera.main;
            if (audioController == null) audioController = FindFirstObjectByType<ProceduralAudioController>();

            _analytics = new MockAnalyticsService();
            _adService = new MockTestAdService();
            _sim = new ArenaSimulation(_analytics);

            int savedScore = PlayerPrefs.GetInt(PrefBestScore, 0);
            int savedWave = PlayerPrefs.GetInt(PrefBestWave, 1);
            _sim.LoadPersistentBests(savedScore, savedWave);

            FitCameraToPortraitArena();
            BuildArenaPools();
            BindUiButtons();

            _analytics.LogSessionStart(Application.version);
            if (adUnitIdText != null)
            {
                adUnitIdText.text = $"Google Official Test Ad Unit\n{ _adService.RewardedAdUnitId }";
            }

            RefreshOverlayVisibility(true);
            RefreshHudIfDirty(true);
        }

        private void Update()
        {
            FitCameraToPortraitArena();

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            if (_adCountdownActive)
            {
                TickSimulatedAdCountdown(dt);
                return;
            }

            HandlePointerAimInput();
            _sim.Step(dt);

            if (audioController != null)
            {
                audioController.ConsumeSignals(in _sim.Signals);
            }

            if (_sim.Signals.DangerBreached)
            {
                PersistHighScores();
                int durationSec = Mathf.Max(1, Mathf.RoundToInt(Time.realtimeSinceStartup - _runStartRealtime));
                _analytics.LogRunEnd(_sim.Wave, _sim.Score, durationSec, _sim.ReviveUsed);
                PopulateGameOverOverlay();
            }
            else if (_sim.Signals.DraftOpened)
            {
                PopulatePerkDraftCards();
            }
            else if (_sim.Signals.WaveAdvanced)
            {
                PersistHighScores();
                RefreshPerksStrip();
            }

            SyncArenaVisuals();
            RefreshOverlayVisibility(false);
            RefreshHudIfDirty(false);
        }

        private void FitCameraToPortraitArena()
        {
            if (arenaCamera == null) return;
            arenaCamera.orthographic = true;

            // Ensure all 7 columns [-3.5..+3.5] plus padding fit cleanly on narrow 20:9 AND standard 9:16 screens
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : (9f / 16f);
            const float desiredHalfWidth = 3.82f;
            float sizeForWidth = desiredHalfWidth / Mathf.Max(0.35f, aspect);
            arenaCamera.orthographicSize = Mathf.Max(6.4f, sizeForWidth);
            _cameraBasePos = new Vector3(0f, 4.45f, -10f);
        }

        private void HandlePointerAimInput()
        {
            if (_sim.Phase != GamePhase.Aim)
            {
                _isDraggingAim = false;
                return;
            }

            bool down = false;
            bool held = false;
            bool up = false;
            Vector2 screenPos = Vector2.zero;

            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                screenPos = t.position;
                down = t.phase == TouchPhase.Began;
                held = t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary;
                up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            }
            else
            {
                screenPos = Input.mousePosition;
                down = Input.GetMouseButtonDown(0);
                held = Input.GetMouseButton(0);
                up = Input.GetMouseButtonUp(0);
            }

            if (down)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;

                Vector2 world = ScreenToArenaWorld(screenPos);
                // Ignore taps high in the top HUD bar or far below bottom banner
                if (world.y > PrismConfig.ArenaTop + 0.6f || world.y < PrismConfig.ArenaBottom - 1.3f)
                    return;

                _isDraggingAim = true;
                _dragOriginWorld = world;
                _sim.SetAimTowardsWorldPoint(world, _dragOriginWorld);
            }
            else if (_isDraggingAim && held)
            {
                Vector2 world = ScreenToArenaWorld(screenPos);
                _sim.SetAimTowardsWorldPoint(world, _dragOriginWorld);
            }
            else if (_isDraggingAim && up)
            {
                _isDraggingAim = false;
                if (_sim.FireVolley())
                {
                    UpdateSpeedButtonText();
                }
            }
        }

        private Vector2 ScreenToArenaWorld(Vector2 screenPos)
        {
            if (arenaCamera == null) return Vector2.zero;
            Vector3 w = arenaCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 10f));
            return new Vector2(w.x, w.y);
        }

        private void BuildArenaPools()
        {
            GameObject rootGo = new GameObject("ArenaRuntimePool");
            _poolRoot = rootGo.transform;
            _poolRoot.SetParent(transform, false);

            Material spriteMat = new Material(Shader.Find("Sprites/Default"));
            Sprite crystalSprite = ProceduralSpriteFactory.GetCrystalSprite();
            Sprite orbSprite = ProceduralSpriteFactory.GetOrbSprite();
            Sprite ringSprite = ProceduralSpriteFactory.GetRingSprite();
            Font labelFont = ResolveBuiltinFont();

            // Arena Outer Rails
            _borderLineRenderer = CreateLine("ArenaBorder", 4, 0.045f, new Color(0.22f, 0.74f, 0.97f, 0.28f), spriteMat);
            _borderLineRenderer.SetPosition(0, new Vector3(PrismConfig.ArenaLeft, PrismConfig.ArenaBottom, 0f));
            _borderLineRenderer.SetPosition(1, new Vector3(PrismConfig.ArenaLeft, PrismConfig.ArenaTop, 0f));
            _borderLineRenderer.SetPosition(2, new Vector3(PrismConfig.ArenaRight, PrismConfig.ArenaTop, 0f));
            _borderLineRenderer.SetPosition(3, new Vector3(PrismConfig.ArenaRight, PrismConfig.ArenaBottom, 0f));

            // Danger Line
            _dangerLineRenderer = CreateLine("DangerLine", 2, 0.04f, new Color(0.96f, 0.25f, 0.37f, 0.25f), spriteMat);
            _dangerLineRenderer.SetPosition(0, new Vector3(PrismConfig.ArenaLeft, PrismConfig.ArenaBottom, 0f));
            _dangerLineRenderer.SetPosition(1, new Vector3(PrismConfig.ArenaRight, PrismConfig.ArenaBottom, 0f));

            // Predictive Multi-Bounce Aim Laser
            _aimLineRenderer = CreateLine("PredictiveAimLaser", 2, 0.06f, new Color(0.49f, 0.83f, 0.99f, 0.9f), spriteMat);
            _aimLineRenderer.enabled = false;

            // Launcher Anchor & Orb Count Label
            GameObject launcherGo = new GameObject("LauncherAnchor");
            launcherGo.transform.SetParent(_poolRoot, false);
            _launcherRenderer = launcherGo.AddComponent<SpriteRenderer>();
            _launcherRenderer.sprite = orbSprite;
            _launcherRenderer.color = new Color(0.85f, 0.95f, 1f, 1f);
            _launcherRenderer.sortingOrder = 10;
            launcherGo.transform.localScale = Vector3.one * 0.42f;

            GameObject countGo = new GameObject("LauncherCount");
            countGo.transform.SetParent(launcherGo.transform, false);
            countGo.transform.localPosition = new Vector3(0f, -0.85f, -0.1f);
            _launcherCountText = countGo.AddComponent<TextMesh>();
            _launcherCountText.font = labelFont;
            _launcherCountText.fontSize = 36;
            _launcherCountText.characterSize = 0.16f;
            _launcherCountText.anchor = TextAnchor.MiddleCenter;
            _launcherCountText.alignment = TextAlignment.Center;
            _launcherCountText.color = new Color(0.49f, 0.83f, 0.99f, 1f);
            MeshRenderer countMr = countGo.GetComponent<MeshRenderer>();
            if (countMr != null && labelFont != null) countMr.sharedMaterial = labelFont.material;

            // Next landing indicator
            GameObject nextGo = new GameObject("NextLaunchMarker");
            nextGo.transform.SetParent(_poolRoot, false);
            _nextLandingRenderer = nextGo.AddComponent<SpriteRenderer>();
            _nextLandingRenderer.sprite = orbSprite;
            _nextLandingRenderer.color = new Color(0.20f, 0.83f, 0.60f, 0.8f);
            _nextLandingRenderer.sortingOrder = 9;
            nextGo.transform.localScale = Vector3.one * 0.25f;
            nextGo.SetActive(false);

            // Pooled Crystal Blocks (80)
            _blockViews = new BlockView[PrismConfig.MaxBlocks];
            for (int i = 0; i < _blockViews.Length; i++)
            {
                GameObject bGo = new GameObject($"CrystalPool_{i}");
                bGo.transform.SetParent(_poolRoot, false);
                SpriteRenderer sr = bGo.AddComponent<SpriteRenderer>();
                sr.sprite = crystalSprite;
                sr.sortingOrder = 4;

                GameObject txtGo = new GameObject("HpLabel");
                txtGo.transform.SetParent(bGo.transform, false);
                txtGo.transform.localPosition = new Vector3(0f, 0f, -0.1f);
                TextMesh tm = txtGo.AddComponent<TextMesh>();
                tm.font = labelFont;
                tm.fontSize = 44;
                tm.fontStyle = FontStyle.Bold;
                tm.characterSize = 0.082f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = Color.white;
                MeshRenderer mr = txtGo.GetComponent<MeshRenderer>();
                if (mr != null && labelFont != null)
                {
                    mr.sharedMaterial = labelFont.material;
                    mr.sortingOrder = 6;
                }

                bGo.SetActive(false);
                _blockViews[i] = new BlockView
                {
                    Root = bGo,
                    Transform = bGo.transform,
                    Renderer = sr,
                    HpText = tm,
                    CachedHp = -1,
                    CachedKind = BlockKind.None
                };
            }

            // Pooled Plasma Orbs (80)
            _orbViews = new OrbView[PrismConfig.MaxOrbs];
            for (int i = 0; i < _orbViews.Length; i++)
            {
                GameObject oGo = new GameObject($"OrbPool_{i}");
                oGo.transform.SetParent(_poolRoot, false);
                SpriteRenderer sr = oGo.AddComponent<SpriteRenderer>();
                sr.sprite = orbSprite;
                sr.sortingOrder = 12;
                oGo.transform.localScale = Vector3.one * (PrismConfig.OrbRadius * 2.2f);
                oGo.SetActive(false);

                _orbViews[i] = new OrbView
                {
                    Root = oGo,
                    Transform = oGo.transform,
                    Renderer = sr
                };
            }

            // Pooled Shockwave Rings (48)
            _ringViews = new RingView[PrismConfig.MaxFx];
            for (int i = 0; i < _ringViews.Length; i++)
            {
                GameObject rGo = new GameObject($"RingPool_{i}");
                rGo.transform.SetParent(_poolRoot, false);
                SpriteRenderer sr = rGo.AddComponent<SpriteRenderer>();
                sr.sprite = ringSprite;
                sr.sortingOrder = 8;
                rGo.SetActive(false);

                _ringViews[i] = new RingView
                {
                    Root = rGo,
                    Transform = rGo.transform,
                    Renderer = sr
                };
            }

            // Pooled Chain Lightning Bolts (10)
            _boltRenderers = new LineRenderer[MaxBoltRenderers];
            for (int i = 0; i < MaxBoltRenderers; i++)
            {
                LineRenderer lr = CreateLine($"LightningBolt_{i}", 3, 0.07f, new Color(0.49f, 0.83f, 0.99f, 0.95f), spriteMat);
                lr.sortingOrder = 14;
                lr.enabled = false;
                _boltRenderers[i] = lr;
            }
        }

        private LineRenderer CreateLine(string name, int positionCount, float width, Color color, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_poolRoot, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = positionCount;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.startColor = color;
            lr.endColor = color;
            lr.sharedMaterial = mat;
            lr.numCapVertices = 3;
            lr.sortingOrder = 3;
            return lr;
        }

        private void SyncArenaVisuals()
        {
            // Screen Shake on Camera
            if (arenaCamera != null)
            {
                if (_sim.ScreenShake > 0.005f)
                {
                    Vector2 jitter = UnityEngine.Random.insideUnitCircle * _sim.ScreenShake;
                    arenaCamera.transform.position = _cameraBasePos + new Vector3(jitter.x, jitter.y, 0f);
                }
                else
                {
                    arenaCamera.transform.position = _cameraBasePos;
                }
            }

            // Danger Line Pulse
            if (_dangerLineRenderer != null)
            {
                bool danger = _sim.IsDangerImminent();
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
                Color c = danger
                    ? new Color(0.96f, 0.25f, 0.37f, 0.45f + 0.45f * pulse)
                    : new Color(0.58f, 0.64f, 0.72f, 0.20f);
                _dangerLineRenderer.startColor = c;
                _dangerLineRenderer.endColor = c;
            }

            // Sync Crystal Blocks & Pickups
            Sprite crystalSprite = ProceduralSpriteFactory.GetCrystalSprite();
            Sprite ringSprite = ProceduralSpriteFactory.GetRingSprite();

            for (int i = 0; i < PrismConfig.MaxBlocks; i++)
            {
                ref BlockSlot slot = ref _sim.Blocks[i];
                ref BlockView view = ref _blockViews[i];

                if (!slot.Active || slot.Hp <= 0)
                {
                    if (view.Root.activeSelf) view.Root.SetActive(false);
                    continue;
                }

                if (!view.Root.activeSelf) view.Root.SetActive(true);

                Vector2 pos = PrismConfig.GridToWorldCenter(slot.Col, slot.VisualRow);
                view.Transform.position = new Vector3(pos.x, pos.y, 0f);

                if (slot.Kind == BlockKind.Pickup)
                {
                    if (view.CachedKind != BlockKind.Pickup)
                    {
                        view.CachedKind = BlockKind.Pickup;
                        view.Renderer.sprite = ringSprite;
                        view.HpText.text = "+1";
                        view.HpText.color = new Color(0.65f, 0.95f, 0.82f, 1f);
                    }
                    float pulse = 0.56f + 0.06f * Mathf.Sin(Time.unscaledTime * 7f + slot.Col);
                    view.Transform.localScale = new Vector3(pulse, pulse, 1f);
                    view.Renderer.color = new Color(0.20f, 0.83f, 0.60f, 1f);
                    continue;
                }

                if (view.CachedKind != slot.Kind)
                {
                    view.CachedKind = slot.Kind;
                    view.Renderer.sprite = crystalSprite;
                    view.HpText.color = Color.white;
                    view.CachedHp = -1;
                }

                float scale = (PrismConfig.CellWidth - PrismConfig.CellInset * 2f) * (1f + slot.ScalePop * 0.22f);
                view.Transform.localScale = new Vector3(scale, scale, 1f);

                Color baseCol = ProceduralSpriteFactory.ResolveCrystalColor(slot.Hp, slot.Kind);
                view.Renderer.color = slot.HitFlash > 0.3f ? Color.white : baseCol;

                if (view.CachedHp != slot.Hp)
                {
                    view.CachedHp = slot.Hp;
                    if (slot.Kind == BlockKind.Nova)
                        view.HpText.text = $"*{FastInt(slot.Hp)}*";
                    else if (slot.Kind == BlockKind.Splitter)
                        view.HpText.text = $"<{FastInt(slot.Hp)}>";
                    else
                        view.HpText.text = FastInt(slot.Hp);
                }
            }

            // Sync Orbs
            bool hasPlasma = _sim.PerkStacks[(int)PerkId.PlasmaCore] > 0;
            Color primaryOrbColor = hasPlasma ? new Color(1f, 0.92f, 0.65f, 1f) : Color.white;
            Color ghostOrbColor = new Color(0.85f, 0.68f, 1f, 0.92f);

            for (int i = 0; i < PrismConfig.MaxOrbs; i++)
            {
                ref OrbSlot slot = ref _sim.Orbs[i];
                ref OrbView view = ref _orbViews[i];

                if (!slot.Active)
                {
                    if (view.Root.activeSelf) view.Root.SetActive(false);
                    continue;
                }

                if (!view.Root.activeSelf) view.Root.SetActive(true);
                view.Transform.position = new Vector3(slot.Position.x, slot.Position.y, -0.05f);
                view.Renderer.color = slot.IsGhost ? ghostOrbColor : primaryOrbColor;
            }

            // Sync Shockwave Rings
            for (int i = 0; i < PrismConfig.MaxFx; i++)
            {
                ref RingFx slot = ref _sim.Rings[i];
                ref RingView view = ref _ringViews[i];

                if (!slot.Active)
                {
                    if (view.Root.activeSelf) view.Root.SetActive(false);
                    continue;
                }

                if (!view.Root.activeSelf) view.Root.SetActive(true);
                view.Transform.position = new Vector3(slot.Center.x, slot.Center.y, -0.08f);
                float d = slot.Radius * 2f;
                view.Transform.localScale = new Vector3(d, d, 1f);
                Color rc = slot.Color;
                rc.a = Mathf.Clamp01(slot.Life * 3.5f);
                view.Renderer.color = rc;
            }

            // Sync Chain Lightning Bolts
            int activeBoltRenderer = 0;
            for (int i = 0; i < PrismConfig.MaxFx && activeBoltRenderer < MaxBoltRenderers; i++)
            {
                if (!_sim.Bolts[i].Active) continue;

                LineRenderer lr = _boltRenderers[activeBoltRenderer++];
                lr.enabled = true;
                Vector2 a = _sim.Bolts[i].Start;
                Vector2 b = _sim.Bolts[i].End;
                Vector2 mid = (a + b) * 0.5f + UnityEngine.Random.insideUnitCircle * 0.22f;
                lr.SetPosition(0, new Vector3(a.x, a.y, -0.12f));
                lr.SetPosition(1, new Vector3(mid.x, mid.y, -0.12f));
                lr.SetPosition(2, new Vector3(b.x, b.y, -0.12f));
            }
            for (int i = activeBoltRenderer; i < MaxBoltRenderers; i++)
            {
                if (_boltRenderers[i].enabled) _boltRenderers[i].enabled = false;
            }

            // Sync Launcher & Predictive Multi-Bounce Laser
            bool showLauncher = _sim.Phase == GamePhase.Aim || _sim.LaunchQueue > 0;
            if (_launcherRenderer != null)
            {
                _launcherRenderer.gameObject.SetActive(showLauncher);
                if (showLauncher)
                {
                    _launcherRenderer.transform.position = new Vector3(_sim.LaunchX, PrismConfig.ArenaBottom, -0.04f);
                    int displayCount = _sim.Phase == GamePhase.Firing ? _sim.LaunchQueue : _sim.OrbCount;
                    if (displayCount != _lastLauncherCount && _launcherCountText != null)
                    {
                        _lastLauncherCount = displayCount;
                        _launcherCountText.text = $"x{FastInt(displayCount)}";
                    }
                }
            }

            if (_nextLandingRenderer != null)
            {
                bool showNext = _sim.Phase == GamePhase.Firing && _sim.HasNextLaunchX;
                if (_nextLandingRenderer.gameObject.activeSelf != showNext)
                    _nextLandingRenderer.gameObject.SetActive(showNext);
                if (showNext)
                    _nextLandingRenderer.transform.position = new Vector3(_sim.NextLaunchX, PrismConfig.ArenaBottom, -0.03f);
            }

            if (_aimLineRenderer != null)
            {
                bool showAim = _sim.Phase == GamePhase.Aim && _isDraggingAim;
                if (_aimLineRenderer.enabled != showAim) _aimLineRenderer.enabled = showAim;

                if (showAim)
                {
                    int pts = _sim.TraceAimPreview(_aimPoints2D, 2);
                    _aimLineRenderer.positionCount = pts;
                    for (int i = 0; i < pts; i++)
                    {
                        _aimPoints3D[i] = new Vector3(_aimPoints2D[i].x, _aimPoints2D[i].y, -0.06f);
                    }
                    _aimLineRenderer.SetPositions(_aimPoints3D);
                }
            }
        }

        private void BindUiButtons()
        {
            if (startPlayButton != null) startPlayButton.onClick.AddListener(OnStartRunClicked);
            if (retryButton != null) retryButton.onClick.AddListener(OnRetryClicked);
            if (restartButton != null) restartButton.onClick.AddListener(OnStartRunClicked);

            if (speedButton != null) speedButton.onClick.AddListener(OnToggleSpeedClicked);
            if (recallButton != null) recallButton.onClick.AddListener(() => _sim.RecallOrbs());

            if (soundToggleButton != null) soundToggleButton.onClick.AddListener(OnToggleSoundClicked);
            if (telemetryToggleButton != null) telemetryToggleButton.onClick.AddListener(OnToggleTelemetryClicked);

            if (rerollPerksButton != null) rerollPerksButton.onClick.AddListener(OnRerollPerksClicked);
            if (reviveButton != null) reviveButton.onClick.AddListener(OnReviveClicked);

            for (int i = 0; i < 3; i++)
            {
                int capturedIndex = i;
                if (perkCardButtons != null && i < perkCardButtons.Length && perkCardButtons[i] != null)
                {
                    perkCardButtons[i].onClick.AddListener(() => OnSelectPerkCard(capturedIndex));
                }
            }
        }

        private void OnStartRunClicked()
        {
            _adService.ResetRunSuppression();
            _runStartRealtime = Time.realtimeSinceStartup;
            _sim.StartNewRun();
            RefreshPerksStrip();
            RefreshOverlayVisibility(true);
            RefreshHudIfDirty(true);
        }

        private void OnRetryClicked()
        {
            // Check retention-safe Interstitial cooldown rule on Game Over -> Play Again
            if (_adService.CanShowInterstitial(_sim.Wave, Time.realtimeSinceStartup))
            {
                _adService.RecordInterstitialShown(Time.realtimeSinceStartup);
                _analytics.LogAdOfferShown("gameover_interstitial_test", _sim.Wave);
            }
            OnStartRunClicked();
        }

        private void OnToggleSpeedClicked()
        {
            _sim.ToggleFastForward();
            UpdateSpeedButtonText();
        }

        private void UpdateSpeedButtonText()
        {
            if (speedButtonLabel != null)
            {
                speedButtonLabel.text = _sim.SpeedMultiplier >= 2f ? "2.2x ON" : "2x SPEED";
            }
        }

        private void OnToggleSoundClicked()
        {
            if (audioController == null) return;
            bool enabled = audioController.ToggleMute();
            if (soundBtnLabel != null) soundBtnLabel.text = enabled ? "SFX" : "MUTE";
        }

        private void OnToggleTelemetryClicked()
        {
            if (telemetryDrawer == null) return;
            bool next = !telemetryDrawer.activeSelf;
            telemetryDrawer.SetActive(next);
            if (next) RefreshTelemetryDrawer();
        }

        private void OnSelectPerkCard(int choiceIndex)
        {
            if (_sim.SelectDraftChoice(choiceIndex))
            {
                RefreshPerksStrip();
                RefreshOverlayVisibility(true);
                RefreshHudIfDirty(true);
            }
        }

        private void OnRerollPerksClicked()
        {
            if (_sim.RerolledThisDraft) return;
            StartSimulatedRewardedAd(false, "Rerolling 3 Synergy Cards...");
        }

        private void OnReviveClicked()
        {
            if (_sim.ReviveUsed) return;
            StartSimulatedRewardedAd(true, "Activating Push-Back Revive...");
        }

        private void StartSimulatedRewardedAd(bool isRevive, string headline)
        {
            _adIsRevive = isRevive;
            _adCountdownActive = true;
            _adRemainingSec = 2.1f;
            _lastAdDisplayedSec = -1;
            _sim.BeginSimulatedRewardedAd();

            if (adTitleText != null) adTitleText.text = headline;
            RefreshOverlayVisibility(true);
        }

        private void TickSimulatedAdCountdown(float dt)
        {
            _adRemainingSec -= dt;
            int sec = Mathf.Max(1, Mathf.CeilToInt(_adRemainingSec));
            if (sec != _lastAdDisplayedSec && adTimerText != null)
            {
                _lastAdDisplayedSec = sec;
                adTimerText.text = FastInt(sec);
            }

            if (_adRemainingSec <= 0f)
            {
                _adCountdownActive = false;
                _adService.RecordRewardedShown(Time.realtimeSinceStartup);

                if (_adIsRevive)
                {
                    _sim.ExecuteEmergencyPushBackRevive();
                }
                else
                {
                    _sim.CompleteRewardedPerkReroll();
                    PopulatePerkDraftCards();
                }

                RefreshOverlayVisibility(true);
                RefreshHudIfDirty(true);
            }
        }

        private void PopulatePerkDraftCards()
        {
            for (int i = 0; i < 3; i++)
            {
                PerkId id = _sim.CurrentDraftChoices[i];
                PerkDefinition def = PerkCatalog.Get(id);
                int currentStack = _sim.PerkStacks[(int)id];

                if (perkCardBadgeTexts != null && i < perkCardBadgeTexts.Length && perkCardBadgeTexts[i] != null)
                {
                    perkCardBadgeTexts[i].text = def.Badge;
                    perkCardBadgeTexts[i].color = def.AccentColor;
                }

                if (perkCardTitleTexts != null && i < perkCardTitleTexts.Length && perkCardTitleTexts[i] != null)
                {
                    perkCardTitleTexts[i].text = currentStack > 0
                        ? $"{def.Title} (LV.{FastInt(currentStack + 1)})"
                        : def.Title;
                }

                if (perkCardDescTexts != null && i < perkCardDescTexts.Length && perkCardDescTexts[i] != null)
                {
                    perkCardDescTexts[i].text = def.Description;
                }
            }

            if (rerollPerksButton != null)
            {
                rerollPerksButton.interactable = !_sim.RerolledThisDraft;
            }
            if (rerollPerksButtonLabel != null)
            {
                rerollPerksButtonLabel.text = _sim.RerolledThisDraft
                    ? "Reroll Used This Draft"
                    : "Reroll 3 Cards (Test Rewarded Ad)";
            }
        }

        private void PopulateGameOverOverlay()
        {
            if (gameOverWaveText != null) gameOverWaveText.text = FastInt(_sim.Wave);
            if (gameOverScoreText != null) gameOverScoreText.text = FastInt(_sim.Score);
            if (gameOverBestText != null) gameOverBestText.text = FastInt(_sim.BestScore);

            if (reviveButton != null)
            {
                reviveButton.gameObject.SetActive(!_sim.ReviveUsed);
            }
            if (gameOverBadgeText != null)
            {
                gameOverBadgeText.text = _sim.ReviveUsed
                    ? "FINAL RUN RESULT"
                    : "DANGER BREACH - 1 REVIVE READY";
            }
        }

        private void RefreshPerksStrip()
        {
            if (perksStripText == null) return;

            _sb.Length = 0;
            bool any = false;
            for (int i = 0; i < PerkCatalog.Count; i++)
            {
                int stack = _sim.PerkStacks[i];
                if (stack <= 0) continue;
                if (any) _sb.Append("  |  ");
                PerkDefinition def = PerkCatalog.Get((PerkId)i);
                _sb.Append('[').Append(def.Badge).Append("] ").Append(def.Title).Append(" x").Append(stack);
                any = true;
            }

            perksStripText.text = any ? _sb.ToString() : "No synergies yet - clear 4 waves";
        }

        private void RefreshOverlayVisibility(bool force)
        {
            if (!force && _sim.Phase == _lastPhase) return;
            _lastPhase = _sim.Phase;

            if (startOverlay != null) startOverlay.SetActive(_sim.Phase == GamePhase.Start);
            if (perkOverlay != null) perkOverlay.SetActive(_sim.Phase == GamePhase.PerkDraft);
            if (adOverlay != null) adOverlay.SetActive(_sim.Phase == GamePhase.RewardedAd);
            if (gameOverOverlay != null) gameOverOverlay.SetActive(_sim.Phase == GamePhase.GameOver);
            if (flightControlsPanel != null) flightControlsPanel.SetActive(_sim.Phase == GamePhase.Firing);
        }

        private void RefreshHudIfDirty(bool force)
        {
            if (force || _sim.Wave != _lastHudWave)
            {
                _lastHudWave = _sim.Wave;
                if (waveValueText != null) waveValueText.text = FastInt(_sim.Wave);

                int rem = PrismConfig.DraftInterval - ((_sim.Wave - 1) % PrismConfig.DraftInterval);
                if (nextDraftText != null) nextDraftText.text = $"DRAFT IN {FastInt(rem)}";
            }

            if (force || _sim.Score != _lastHudScore)
            {
                _lastHudScore = _sim.Score;
                if (scoreValueText != null) scoreValueText.text = FastInt(_sim.Score);
            }

            if (force || _sim.BestScore != _lastHudBest)
            {
                _lastHudBest = _sim.BestScore;
                if (bestValueText != null) bestValueText.text = FastInt(_sim.BestScore);
            }

            if (force || _sim.OrbCount != _lastHudOrbs)
            {
                _lastHudOrbs = _sim.OrbCount;
                if (orbBannerText != null)
                {
                    orbBannerText.text = _sim.OrbCount == 1 ? "1 ORB" : $"{FastInt(_sim.OrbCount)} ORBS";
                }
            }

            if (_sim.Phase == GamePhase.Firing && _sim.SpeedMultiplier >= 2f && speedButtonLabel != null)
            {
                if (speedButtonLabel.text != "2.2x ON") speedButtonLabel.text = "2.2x ON";
            }

            if (telemetryDrawer != null && telemetryDrawer.activeSelf && _analytics.TotalEventsLogged != _lastTelemetryTotal)
            {
                RefreshTelemetryDrawer();
            }
        }

        private void RefreshTelemetryDrawer()
        {
            _lastTelemetryTotal = _analytics.TotalEventsLogged;
            if (telemetryCountText != null)
            {
                telemetryCountText.text = $"{FastInt(_lastTelemetryTotal)} events";
            }

            if (telemetryLogText != null)
            {
                int n = _analytics.CopyRecentEntries(_telemetryScratch);
                _sb.Length = 0;
                for (int i = 0; i < n; i++)
                {
                    if (i > 0) _sb.Append('\n');
                    _sb.Append("> ").Append(_telemetryScratch[i].EventName)
                       .Append(" (").Append(_telemetryScratch[i].PayloadSummary).Append(')');
                }
                telemetryLogText.text = _sb.ToString();
            }
        }

        private void PersistHighScores()
        {
            PlayerPrefs.SetInt(PrefBestScore, _sim.BestScore);
            PlayerPrefs.SetInt(PrefBestWave, _sim.BestWave);
            PlayerPrefs.Save();
        }

        public static Font ResolveBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return font;
        }
    }
}
