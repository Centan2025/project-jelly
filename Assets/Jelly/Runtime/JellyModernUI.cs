using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Jelly
{
    /// <summary>
    /// Modern, Safe-Area-aware uGUI interface for Project Jelly v2.
    /// Connects Gameplay HUD (with explicit Pause button, Fever meter, Ghost delta &amp; Squish Morph indicator),
    /// Main Menu (with Daily Splash Streak, Jelly Kitchen Shop &amp; Daily Quests),
    /// 0.4s Instant-Restart End Overlay, and full Settings (Sound, Music, Haptics, Colorblind, Quality &amp; Control Mode).
    /// Zero broken tofu Unicode emojis — uses procedural vector-drawn UI icons and font-safe Turkish typography.
    /// </summary>
    [ExecuteAlways]
    public class JellyModernUI : MonoBehaviour
    {
        private EndlessTrackManager _mgr;
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private Font _uiFont;
        private Sprite _roundedSprite;
        private Sprite _circleSprite;
        private Sprite _dropletSprite;
        private Sprite _jellyIconSprite;
        private Sprite _starIconSprite;

        // Gameplay HUD
        private GameObject _hudGroup;
        private Slider _progressSlider;
        private Slider _feverSlider;
        private Image _feverFillImg;
        private Text _feverLabelText;
        private Text _massValueText;
        private Text _heartsHudText;
        private GameObject _levelIntroToastGroup;
        private Text _levelIntroWorldText;
        private Text _levelIntroUnlockText;
        private GameObject _levelMapGroup;
        private int _levelMapPage;
        private Text _levelMapTitle;
        private Button _levelMapPrev, _levelMapNext;
        private bool _mapWasOpen;
        private int _lastMapPage = -1, _lastMapUnlocked = -1;
        private readonly List<Button> _levelMapBtns = new List<Button>();
        private readonly List<Text> _levelMapBtnTexts = new List<Text>();
        private Text _scoreValueText;
        private Text _ghostStatusText;
        private Text _bannerHudText;
        private Button _splitMergeBtn;
        private Text _splitMergeText;
        private Image _splitMergeBg;

        // Active Morph minimal gauge & Pooled Floating Feedback Popups
        private GameObject _morphGaugeGroup;
        private GameObject _onboardingCoachGroup;
        private RectTransform _onboardingThumbDot;
        private RectTransform _morphFillRect;
        private Image _morphFillImg;
        private Text _morphLabelText;

        // Main Menu
        private GameObject _menuGroup;
        private Text _menuLevelText;
        private Text _menuHighScoreText;
        private Text _menuDropletsText;
        private Text _dailySplashBtnText;
        private Text _dailyStreakBadgeText;
        private RectTransform _playPrimaryPulseRect;

        // Jelly Kitchen (Shop: 6 Skins, 6 Trails, 6 Effects)
        private GameObject _shopGroup;
        private Text _shopDropletsText;
        private Image[] _shopTabBgs = new Image[4];
        private Button[] _shopItemButtons = new Button[6];
        private Image[] _shopItemBgs = new Image[6];
        private Text[] _shopItemTitles = new Text[6];
        private Text[] _shopItemSubtitles = new Text[6];

        // Daily Quests
        private GameObject _questsGroup;
        private GameObject _parkGroup;
        private Text _parkBalance;
        private readonly Text[] _parkLabels = new Text[5];
        private readonly Button[] _parkButtons = new Button[5];
        private float _nextStaticRefresh;
        private EndlessTrackManager.JellyScreenMode _lastRefreshScreen;
        private bool _lastRefreshEnd;
        private GameObject _leagueGroup;
        private Text _leagueTierTitleText;
        private Text _leagueStandingsBodyText;
        private GameObject _speedLinesGroup;
        private CanvasGroup _speedLinesAlpha;
        private Text _questsDropletsText;
        private Text[] _questTitleTexts = new Text[3];
        private Slider[] _questSliders = new Slider[3];
        private Text[] _questBtnTexts = new Text[3];
        private Image[] _questBtnBgs = new Image[3];

        // End-of-Run Overlay (0.4s Instant Next/Retry!)
        private GameObject _endGroup;
        private Text _endTitleText;
        private Text _endScoreText;
        private Text _endBestText;
        private Text _endDropletsEarnedText;
        private Text _endNextBtnText;

        // Settings / Pause Overlay
        private GameObject _settingsGroup;
        private Text _soundStateText;
        private Text _musicStateText;
        private Text _hapticStateText;
        private Text _colorblindStateText;
        private Text _qualityStateText;
        private Text _controlModeStateText;

        private struct FloatingPopupSlot
        {
            public RectTransform Rect;
            public Text Label;
            public float Timer;
            public float Duration;
            public Color BaseColor;
            public Vector2 StartPos;
        }
        private FloatingPopupSlot[] _popupPool;
        private int _popupCursor;
        private bool _built;

        private void OnEnable()
        {
            if (_mgr != null) { _mgr.OnFloatingFeedback -= HandleFloatingFeedback; _mgr.OnFloatingFeedback += HandleFloatingFeedback; }
        }

        private void OnDisable()
        {
            if (_mgr != null)
                _mgr.OnFloatingFeedback -= HandleFloatingFeedback;
        }

        public void Bind(EndlessTrackManager manager)
        {
            if (_mgr != null)
                _mgr.OnFloatingFeedback -= HandleFloatingFeedback;
            _mgr = manager;
            if (_mgr != null)
                _mgr.OnFloatingFeedback += HandleFloatingFeedback;

            var existingCanvas = transform.Find("JellyModernCanvas");
            if (existingCanvas != null)
            {
                if (Application.isPlaying) { existingCanvas.gameObject.SetActive(false); existingCanvas.SetParent(null, true); Destroy(existingCanvas.gameObject); }
                else DestroyImmediate(existingCanvas.gameObject);
            }
            _built = false;
            BuildUI();
            RefreshUIState();
        }

        private void BuildUI()
        {
            _built = true;
            EnsureEventSystem();
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _roundedSprite = CreateRoundedRectSprite(64, 64, 26);
            _circleSprite = CreateCircleSprite(96);
            _jellyIconSprite = CreateJellyMascotIconSprite(128);
            _starIconSprite = CreateGoldStarIconSprite(128);
            _dropletSprite = CreateWaterDropletIconSprite(96);

            var canvasGo = new GameObject("JellyModernCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safeGo = new GameObject("SafeAreaRoot");
            safeGo.transform.SetParent(canvasGo.transform, false);
            _safeRoot = safeGo.AddComponent<RectTransform>();
            _safeRoot.anchorMin = Vector2.zero;
            _safeRoot.anchorMax = Vector2.one;
            _safeRoot.offsetMin = Vector2.zero;
            _safeRoot.offsetMax = Vector2.zero;
            var fitter = safeGo.AddComponent<JellySafeAreaFitter>();
            fitter.targetRect = _safeRoot;

            BuildGameplayHUD();
            BuildMainMenuOverlay();
            BuildJellyKitchenOverlay();
            BuildDailyQuestsOverlay();
            BuildWeeklyLeagueOverlay();
            BuildParkOverlay();
            BuildLevelMapOverlay();
            BuildEndOverlay();
            BuildSettingsOverlay();
        }

        private static void EnsureEventSystem()
        {
            var es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
                return;
            }

            var oldModule = es.GetComponent<StandaloneInputModule>();
            if (oldModule != null)
            {
                if (Application.isPlaying) Destroy(oldModule);
                else DestroyImmediate(oldModule);
            }

            if (es.GetComponent<InputSystemUIInputModule>() == null)
                es.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildGameplayHUD()
        {
            _hudGroup = CreateContainer(_safeRoot, "HUDGroup");

            Color outerStrokeCol = new Color(0.10f, 0.22f, 0.42f, 0.96f);
            Color outerRimCol = new Color(0.09f, 0.19f, 0.27f, 0.30f);
            Color massPillBg = new Color(0.07f, 0.25f, 0.34f, 0.91f);
            Color goldPillBg = new Color(0.07f, 0.25f, 0.34f, 0.91f);
            Color darkOutline = new Color(0.08f, 0.16f, 0.32f, 0.98f);

            // 0. Anime-Style Perimeter Speed Lines (activates during Slingshot Pop & Rainbow Fever Mode!)
            _speedLinesGroup = CreateContainer(_hudGroup.transform, "SpeedLinesGroup");
            _speedLinesAlpha = _speedLinesGroup.AddComponent<CanvasGroup>();
            _speedLinesAlpha.alpha = 0f;
            _speedLinesAlpha.blocksRaycasts = false;
            _speedLinesAlpha.interactable = false;
            for (int s = 0; s < 12; s++)
            {
                float angDeg = s * 30f + 15f;
                float rad = angDeg * Mathf.Deg2Rad;
                var lineGo = CreateRoundedPanel(_speedLinesGroup.transform, $"SpeedLine_{s}",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(Mathf.Cos(rad) * 490f, Mathf.Sin(rad) * 860f),
                    new Vector2(18f, 260f), new Color(1f, 0.98f, 0.85f, 0.55f));
                lineGo.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, angDeg - 90f);
                lineGo.GetComponent<Image>().raycastTarget = false;
            }

            // 1. Top-Left: Explicit Pause Button ("||") + Mass Pill next to it!
            var pauseOuter = CreateRoundedPanel(_hudGroup.transform, "PauseBtnOuter",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(76f, -130f), new Vector2(92f, 92f), outerRimCol);
            var pauseBtn = CreateRoundedButton(pauseOuter.transform, "PauseBtn",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78f, 78f),
                new Color(0.07f, 0.25f, 0.34f, 0.91f), "||", 34, () =>
                {
                    if (_mgr != null) _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.Settings;
                });
            AddOutline(pauseBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 1.2f);

            var massOuter = CreateRoundedPanel(_hudGroup.transform, "MassBadgeOuter",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(226f, -130f), new Vector2(184f, 82f), outerRimCol);
            var massInner = CreateRoundedPanel(massOuter.transform, "MassBadgeInner",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 68f), massPillBg);

            var jellyDot = new GameObject("JellyIcon");
            jellyDot.transform.SetParent(massInner.transform, false);
            var jdRt = jellyDot.AddComponent<RectTransform>();
            jdRt.anchorMin = new Vector2(0f, 0.5f);
            jdRt.anchorMax = new Vector2(0f, 0.5f);
            jdRt.anchoredPosition = new Vector2(36f, 0f);
            jdRt.sizeDelta = new Vector2(54f, 54f);
            var jdImg = jellyDot.AddComponent<Image>();
            jdImg.sprite = _jellyIconSprite;
            jdImg.raycastTarget = false;

            _massValueText = CreateText(massInner.transform, "MassValue", "90", 36, FontStyle.Bold, Color.white,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-58f, 0f), new Vector2(110f, 52f));
            AddOutline(_massValueText.gameObject, darkOutline, 1.2f);

            // 1b. Hearts Indicator right under Mass Badge (3-Heart Arcade Survival!)
            var heartsOuter = CreateRoundedPanel(_hudGroup.transform, "HeartsBadgeOuter",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(180f, -206f), new Vector2(210f, 48f), outerRimCol);
            var heartsInner = CreateRoundedPanel(heartsOuter.transform, "HeartsBadgeInner",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(198f, 38f), new Color(0.07f, 0.25f, 0.34f, 0.87f));
            _heartsHudText = CreateText(heartsInner.transform, "HeartsText", "♥ ♥ ♥", 28, FontStyle.Bold, new Color(1.00f, 0.28f, 0.42f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190f, 38f));
            AddOutline(_heartsHudText.gameObject, darkOutline, 2.0f);

            // 1c. Level Start World & Feature Unlock Toast
            _levelIntroToastGroup = CreateRoundedPanel(_hudGroup.transform, "LevelIntroToast",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -254f), new Vector2(640f, 78f), new Color(0.08f, 0.16f, 0.34f, 0.80f));
            _levelIntroWorldText = CreateText(_levelIntroToastGroup.transform, "IntroWorld", "DÜNYA 1 • SU PARKI", 20, FontStyle.Bold, new Color(0.42f, 0.96f, 1.00f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(600f, 26f));
            AddOutline(_levelIntroWorldText.gameObject, darkOutline, 1.8f);
            _levelIntroUnlockText = CreateText(_levelIntroToastGroup.transform, "IntroUnlock", "YENİ: DİKEY & ALÇAK GEÇİTLER", 23, FontStyle.Bold, new Color(1.00f, 0.88f, 0.28f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(600f, 32f));
            AddOutline(_levelIntroUnlockText.gameObject, darkOutline, 2.2f);
            _levelIntroToastGroup.SetActive(false);

            // 2. Top-Center: Track Progress Bar + Fever Streak Bar right underneath!
            var centerOuter = CreateRoundedPanel(_hudGroup.transform, "CenterProgressOuter",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(34f, -112f), new Vector2(262f, 42f), outerRimCol);
            _progressSlider = CreateCleanBarSlider(centerOuter.transform, "ProgressSlider", new Vector2(248f, 30f),
                new Color(0.18f, 0.34f, 0.54f, 0.98f), new Color(0.22f, 0.92f, 0.98f, 1f), out _);

            var feverOuter = CreateRoundedPanel(_hudGroup.transform, "FeverBarOuter",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(34f, -162f), new Vector2(262f, 34f), outerRimCol);
            _feverSlider = CreateCleanBarSlider(feverOuter.transform, "FeverSlider", new Vector2(250f, 24f),
                new Color(0.22f, 0.16f, 0.38f, 0.98f), new Color(1.00f, 0.78f, 0.18f, 1f), out _feverFillImg);
            _feverLabelText = CreateText(feverOuter.transform, "FeverLabel", "FEVER 0/5", 18, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 26f));
            AddOutline(_feverLabelText.gameObject, darkOutline, 1.8f);

            // Ghost Runner live delta badge under Fever bar
            _ghostStatusText = CreateText(_hudGroup.transform, "GhostDeltaText", "", 24, FontStyle.Bold, new Color(0.52f, 1f, 0.96f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(32f, -208f), new Vector2(460f, 34f));
            AddOutline(_ghostStatusText.gameObject, outerStrokeCol, 2.2f);

            // Transient coaching banner
            _bannerHudText = CreateText(_hudGroup.transform, "BannerHudText", "", 26, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -254f), new Vector2(920f, 42f));
            AddOutline(_bannerHudText.gameObject, outerStrokeCol, 1.4f);

            // 3. Top-Right: Score Pill
            var scoreOuter = CreateRoundedPanel(_hudGroup.transform, "ScoreOuter",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-132f, -130f), new Vector2(226f, 84f), outerRimCol);
            var scoreInner = CreateRoundedPanel(scoreOuter.transform, "ScoreInner",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(212f, 70f), goldPillBg);

            var starGo = new GameObject("StarIcon");
            starGo.transform.SetParent(scoreInner.transform, false);
            var stRt = starGo.AddComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0f, 0.5f);
            stRt.anchorMax = new Vector2(0f, 0.5f);
            stRt.anchoredPosition = new Vector2(36f, 0f);
            stRt.sizeDelta = new Vector2(52f, 52f);
            var stImg = starGo.AddComponent<Image>();
            stImg.sprite = _starIconSprite;
            stImg.raycastTarget = false;

            _scoreValueText = CreateText(scoreInner.transform, "ScoreValue", "0", 36, FontStyle.Bold, Color.white,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-62f, 0f), new Vector2(126f, 52f));
            AddOutline(_scoreValueText.gameObject, darkOutline, 1.2f);

            // 4. Bottom-Right: Optional Classic Split/Merge Button (hidden automatically in pure 1-thumb Squish & Snap mode!)
            var splitOuter = new GameObject("SplitOuterRing");
            splitOuter.transform.SetParent(_hudGroup.transform, false);
            var soRt = splitOuter.AddComponent<RectTransform>();
            soRt.anchorMin = new Vector2(1f, 0f);
            soRt.anchorMax = new Vector2(1f, 0f);
            soRt.anchoredPosition = new Vector2(-128f, 152f);
            soRt.sizeDelta = new Vector2(176f, 176f);
            var soImg = splitOuter.AddComponent<Image>();
            soImg.sprite = _circleSprite;
            soImg.color = outerRimCol;

            var splitInnerGo = new GameObject("SplitMergeBtn");
            splitInnerGo.transform.SetParent(splitOuter.transform, false);
            var siRt = splitInnerGo.AddComponent<RectTransform>();
            siRt.anchorMin = new Vector2(0.5f, 0.5f);
            siRt.anchorMax = new Vector2(0.5f, 0.5f);
            siRt.anchoredPosition = Vector2.zero;
            siRt.sizeDelta = new Vector2(156f, 156f);
            _splitMergeBg = splitInnerGo.AddComponent<Image>();
            _splitMergeBg.sprite = _circleSprite;
            _splitMergeBg.color = new Color(0.68f, 0.26f, 0.98f, 0.98f);
            _splitMergeBtn = splitInnerGo.AddComponent<Button>();
            _splitMergeBtn.onClick.AddListener(() => _mgr?.ToggleManualSplitMerge());

            _splitMergeText = CreateText(splitInnerGo.transform, "Label", "x2", 48, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 84f));
            AddOutline(_splitMergeText.gameObject, new Color(0.32f, 0.08f, 0.56f, 0.95f), 2.8f);

            // 5. Bottom-Left: Squish & Snap Live Morph Gauge
            _morphGaugeGroup = CreateRoundedPanel(_hudGroup.transform, "MorphGauge",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(88f, 220f), new Vector2(68f, 216f), outerRimCol);
            var morphInner = CreateRoundedPanel(_morphGaugeGroup.transform, "MorphInner",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 200f),
                new Color(0.16f, 0.30f, 0.48f, 0.88f));
            var morphFillGo = CreateRoundedPanel(morphInner.transform, "MorphFill",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42f, 42f),
                new Color(1.00f, 0.79f, 0.16f, 1f));
            _morphFillRect = morphFillGo.GetComponent<RectTransform>();
            _morphFillImg = morphFillGo.GetComponent<Image>();
            _morphLabelText = CreateText(_morphGaugeGroup.transform, "MorphLabel", "İNCE", 24, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(16f, 26f), new Vector2(160f, 36f));
            AddOutline(_morphLabelText.gameObject, darkOutline, 2.2f);
            _morphGaugeGroup.SetActive(false);

            // 5B. First-Run Interactive Onboarding Swipe Coach (guides player in first 1.5s on Level 1!)
            _onboardingCoachGroup = CreateRoundedPanel(_hudGroup.transform, "OnboardingSwipeCoach",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(560f, 118f),
                new Color(0.08f, 0.20f, 0.38f, 0.86f));
            _onboardingCoachGroup.GetComponent<Image>().raycastTarget = false;
            var coachTxt = CreateText(_onboardingCoachGroup.transform, "CoachLabel",
                "YUKARI SÜRÜKLE: İNCEL  |  AŞAĞI SÜRÜKLE: YASSILA", 22, FontStyle.Bold, new Color(0.75f, 0.98f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(28f, 0f), new Vector2(460f, 88f));
            coachTxt.raycastTarget = false;
            AddOutline(coachTxt.gameObject, darkOutline, 2f);
            var thumbTrack = CreateRoundedPanel(_onboardingCoachGroup.transform, "CoachTrack",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(18f, 82f), outerRimCol);
            thumbTrack.GetComponent<Image>().raycastTarget = false;
            var thumbDot = CreateRoundedPanel(thumbTrack.transform, "CoachThumbDot",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f), new Color(1f, 0.82f, 0.18f, 1f));
            thumbDot.GetComponent<Image>().raycastTarget = false;
            _onboardingThumbDot = thumbDot.GetComponent<RectTransform>();

            // 6. Pooled Floating Feedback Popups (8 reusable slots, zero runtime GC)
            _popupPool = new FloatingPopupSlot[8];
            for (int i = 0; i < _popupPool.Length; i++)
            {
                var txt = CreateText(_hudGroup.transform, $"FloatingPopup_{i}", "", 44, FontStyle.Bold, Color.white,
                    new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(620f, 80f));
                AddOutline(txt.gameObject, darkOutline, 3.2f);
                txt.raycastTarget = false;
                txt.gameObject.SetActive(false);
                _popupPool[i] = new FloatingPopupSlot
                {
                    Rect = txt.GetComponent<RectTransform>(),
                    Label = txt,
                    Timer = 0f,
                    Duration = 0.88f
                };
            }
        }

        private Slider CreateCleanBarSlider(Transform parent, string name, Vector2 size, Color trackCol, Color fillCol, out Image fillImage)
        {
            var sliderGo = new GameObject(name);
            sliderGo.transform.SetParent(parent, false);
            var sRect = sliderGo.AddComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.5f, 0.5f);
            sRect.anchorMax = new Vector2(0.5f, 0.5f);
            sRect.anchoredPosition = Vector2.zero;
            sRect.sizeDelta = size;

            CreateRoundedPanel(sliderGo.transform, "Track",
                new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, trackCol);
            var fillArea = CreateContainer(sliderGo.transform, "FillArea").GetComponent<RectTransform>();
            fillArea.anchorMin = Vector2.zero;
            fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = Vector2.zero;
            fillArea.offsetMax = Vector2.zero;

            var fillGo = CreateRoundedPanel(fillArea, "Fill",
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero, fillCol);
            fillImage = fillGo.GetComponent<Image>();

            var slider = sliderGo.AddComponent<Slider>();
            slider.interactable = false;
            slider.fillRect = fillGo.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            return slider;
        }

        private void BuildMainMenuOverlay()
        {
            _menuGroup = CreateContainer(_safeRoot, "MainMenuGroup");

            Color outerRimCol = new Color(0.98f, 0.99f, 1.00f, 0.98f);
            Color cardBg = new Color(0.12f, 0.24f, 0.44f, 0.92f);
            Color darkOutline = new Color(0.08f, 0.16f, 0.32f, 0.96f);

            // Top-Left: Droplet Currency Pill
            var dropOuter = CreateRoundedPanel(_menuGroup.transform, "MenuDropletsOuter",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(158f, -128f), new Vector2(246f, 84f), outerRimCol);
            var dropInner = CreateRoundedPanel(dropOuter.transform, "MenuDropletsInner",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(232f, 70f), new Color(0.10f, 0.58f, 0.78f, 0.98f));
            var dropImgGo = new GameObject("DropletIcon");
            dropImgGo.transform.SetParent(dropInner.transform, false);
            var dRt = dropImgGo.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 0.5f);
            dRt.anchorMax = new Vector2(0f, 0.5f);
            dRt.anchoredPosition = new Vector2(36f, 0f);
            dRt.sizeDelta = new Vector2(46f, 46f);
            dropImgGo.AddComponent<Image>().sprite = _dropletSprite;
            _menuDropletsText = CreateText(dropInner.transform, "DropletVal", "80", 34, FontStyle.Bold, Color.white,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-74f, 0f), new Vector2(140f, 50f));
            AddOutline(_menuDropletsText.gameObject, darkOutline, 2.4f);

            // Top-Right: Settings Gear Pill
            var setOuter = CreateRoundedPanel(_menuGroup.transform, "MenuSettingsOuter",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-92f, -128f), new Vector2(96f, 96f), outerRimCol);
            var setBtn = CreateRoundedButton(setOuter.transform, "MenuSettingsBtn",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(82f, 82f),
                cardBg, "AYAR", 22, () =>
                {
                    if (_mgr != null) _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.Settings;
                });
            AddOutline(setBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2.2f);

            // Hero Title + Progression Badge
            var title = CreateText(_menuGroup.transform, "LogoTitle", "JELLY RUSH", 84, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -246f), new Vector2(920f, 112f));
            AddOutline(title.gameObject, new Color(0.96f, 0.30f, 0.36f, 0.98f), 5f);

            var subOuter = CreateRoundedPanel(_menuGroup.transform, "MenuInfoOuter",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -366f), new Vector2(620f, 104f), outerRimCol);
            var subCard = CreateRoundedPanel(subOuter.transform, "MenuInfoCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(604f, 88f), cardBg);
            _menuLevelText = CreateText(subCard.transform, "MenuLevel", "BÖLÜM 1 — SQUISH & SNAP", 30, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(570f, 40f));
            _menuHighScoreText = CreateText(subCard.transform, "MenuBest", "REKOR: 0", 24, FontStyle.Bold, new Color(1.00f, 0.84f, 0.28f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(570f, 34f));

            // Daily Splash Featured Challenge Button (7-Day Streak Hook!)
            var dailyOuter = CreateRoundedPanel(_menuGroup.transform, "DailySplashOuter",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 445f), new Vector2(684f, 126f), outerRimCol);
            var dailyBtn = CreateRoundedButton(dailyOuter.transform, "DailySplashBtn",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(668f, 110f),
                new Color(0.98f, 0.56f, 0.14f, 1f), "GÜNLÜK PARKUR (DAILY SPLASH)", 32, () =>
                {
                    if (_mgr != null) _mgr.StartDailySplashRun();
                });
            _dailySplashBtnText = dailyBtn.GetComponentInChildren<Text>();
            _dailySplashBtnText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 14f);
            AddOutline(_dailySplashBtnText.gameObject, new Color(0.52f, 0.22f, 0.02f, 0.96f), 2.4f);

            _dailyStreakBadgeText = CreateText(dailyBtn.transform, "DailyStreakSub", "SERİ: 0/7 GÜN — HAYALET YARIŞI AKTİF", 21, FontStyle.Bold, new Color(1f, 0.96f, 0.80f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(620f, 32f));

            var endlessBtn = CreateRoundedButton(_menuGroup.transform, "EndlessBtn",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-154f, 562f), new Vector2(294f, 76f),
                new Color(0.18f, 0.53f, 0.78f), "SONSUZ", 29, () => { if (_mgr != null) _mgr.StartNewEndlessRun(); });
            AddOutline(endlessBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2f);
            var parkBtn = CreateRoundedButton(_menuGroup.transform, "ParkBtn",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(154f, 562f), new Vector2(294f, 76f),
                new Color(0.24f, 0.68f, 0.52f), "JELLY PARK", 29, () => { if (_mgr != null) _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.Park; });
            AddOutline(parkBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2f);

            // Primary Play Button
            var playOuter = CreateRoundedPanel(_menuGroup.transform, "PlayPrimaryOuter",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 290f), new Vector2(684f, 134f), outerRimCol);
            var playBtn = CreateRoundedButton(playOuter.transform, "PlayPrimaryBtn",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(668f, 118f),
                new Color(0.12f, 0.82f, 0.46f, 1f), "HEMEN OYNA", 42, () =>
                {
                    if (_mgr == null) return;
                    if (_mgr.IsDailySplashRun || _mgr.IsEndlessRun) _mgr.StartLevel(_mgr.CurrentLevelNumber);
                    _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.Playing;
                });
            AddOutline(playBtn.GetComponentInChildren<Text>().gameObject, new Color(0.04f, 0.38f, 0.18f, 0.96f), 2.8f);
            _playPrimaryPulseRect = playOuter.GetComponent<RectTransform>();

            // Bottom Meta Row: BÖLÜMLER (15-Level Map), MUTFAK, GÖREVLER & LİG!
            var mapOuter = CreateRoundedPanel(_menuGroup.transform, "MenuMapOuter",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-336f, 144f), new Vector2(210f, 102f), outerRimCol);
            var mapBtn = CreateRoundedButton(mapOuter.transform, "MenuMapBtn",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(196f, 88f),
                new Color(0.14f, 0.72f, 0.88f, 1f), "BÖLÜMLER", 22, () =>
                {
                    if (_mgr != null) _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.LevelMap;
                });
            AddOutline(mapBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2.2f);

            var shopOuter = CreateRoundedPanel(_menuGroup.transform, "MenuShopOuter",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-112f, 144f), new Vector2(210f, 102f), outerRimCol);
            var shopBtn = CreateRoundedButton(shopOuter.transform, "MenuShopBtn",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(196f, 88f),
                new Color(0.62f, 0.28f, 0.94f, 1f), "MUTFAK", 23, () =>
                {
                    if (_mgr != null) _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.Shop;
                });
            AddOutline(shopBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2.2f);

            var questOuter = CreateRoundedPanel(_menuGroup.transform, "MenuQuestOuter",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(112f, 144f), new Vector2(210f, 102f), outerRimCol);
            var questBtn = CreateRoundedButton(questOuter.transform, "MenuQuestBtn",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(196f, 88f),
                new Color(0.16f, 0.62f, 0.94f, 1f), "GÖREVLER", 22, () =>
                {
                    if (_mgr != null) { _mgr.MetaSystem.LoadState(); _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.Quests; }
                });
            AddOutline(questBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2.2f);

            var leagueOuter = CreateRoundedPanel(_menuGroup.transform, "MenuLeagueOuter",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(336f, 144f), new Vector2(210f, 102f), outerRimCol);
            var leagueBtn = CreateRoundedButton(leagueOuter.transform, "MenuLeagueBtn",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(196f, 88f),
                new Color(0.96f, 0.68f, 0.14f, 1f), "LİG", 26, () =>
                {
                    if (_mgr != null) { _mgr.LeagueSystem.LoadState(); _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.League; }
                });
            AddOutline(leagueBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2.2f);
        }

        private void BuildJellyKitchenOverlay()
        {
            _shopGroup = CreateContainer(_safeRoot, "JellyKitchenGroup");
            _shopGroup.AddComponent<Image>().color = new Color(0.06f, 0.14f, 0.28f, 0.72f);

            Color outerRimCol = new Color(0.98f, 0.99f, 1.00f, 0.98f);
            Color cardBg = new Color(0.12f, 0.22f, 0.40f, 0.98f);
            Color darkOutline = new Color(0.06f, 0.12f, 0.26f, 0.98f);

            var cardOuter = CreateRoundedPanel(_shopGroup.transform, "ShopCardOuter",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 1340f), outerRimCol);
            var card = CreateRoundedPanel(cardOuter.transform, "ShopCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 1320f), cardBg);

            var title = CreateText(card.transform, "ShopTitle", "JÖLE MUTFAĞI", 46, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-120f, -68f), new Vector2(540f, 64f));
            AddOutline(title.gameObject, darkOutline, 3f);

            _shopDropletsText = CreateText(card.transform, "ShopDrops", "DAMLA: 80", 30, FontStyle.Bold, new Color(0.45f, 0.94f, 1.00f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-170f, -68f), new Vector2(280f, 54f));
            AddOutline(_shopDropletsText.gameObject, darkOutline, 2.2f);

            string[] tabLabels = { "DOKU", "İZLER", "EFEKT", "AKSESUAR" };
            for (int t = 0; t < 4; t++)
            {
                int capturedTab = t;
                float xPos = (t - 1.5f) * 208f;
                var tabBtn = CreateRoundedButton(card.transform, $"ShopTab_{t}",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(xPos, -158f), new Vector2(194f, 74f),
                    new Color(0.24f, 0.42f, 0.68f, 1f), tabLabels[t], 23, () =>
                    {
                        if (_mgr != null) _mgr.ShopActiveTab = capturedTab;
                    });
                _shopTabBgs[t] = tabBtn.GetComponent<Image>();
                AddOutline(tabBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2f);
            }

            // 2x3 Grid of Cosmetics
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                int col = i % 2;
                int row = i / 2;
                Vector2 pos = new Vector2(col == 0 ? -206f : 206f, 250f - row * 280f);

                var itemBtn = CreateRoundedButton(card.transform, $"ShopItem_{i}",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(384f, 244f),
                    new Color(0.18f, 0.32f, 0.56f, 1f), "", 26, () => OnShopItemClicked(idx));
                _shopItemButtons[i] = itemBtn;
                _shopItemBgs[i] = itemBtn.GetComponent<Image>();

                _shopItemTitles[i] = CreateText(itemBtn.transform, "ItemTitle", "Mercan Jöle", 30, FontStyle.Bold, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 34f), new Vector2(348f, 76f));
                AddOutline(_shopItemTitles[i].gameObject, darkOutline, 2.2f);

                _shopItemSubtitles[i] = CreateText(itemBtn.transform, "ItemState", "SEÇİLİ", 25, FontStyle.Bold, new Color(0.45f, 1f, 0.68f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -54f), new Vector2(348f, 48f));
                AddOutline(_shopItemSubtitles[i].gameObject, darkOutline, 2f);
            }

            var closeBtn = CreateRoundedButton(card.transform, "ShopCloseBtn",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 84f), new Vector2(460f, 96f),
                new Color(0.14f, 0.82f, 0.46f, 1f), "TAMAM", 34, () =>
                {
                    if (_mgr != null) _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.MainMenu;
                });
            AddOutline(closeBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2.4f);
        }

        private void OnShopItemClicked(int index)
        {
            if (_mgr == null) return;
            int tab = Mathf.Clamp(_mgr.ShopActiveTab, 0, 3);
            if (tab == 3)
            {
                if (!_mgr.LeagueSystem.TryUnlockAndEquipAccessory(index, _mgr.MetaSystem)) return;
            }
            else
            {
                if (!_mgr.MetaSystem.IsCosmeticUnlocked(tab, index))
                {
                    if (!_mgr.MetaSystem.TryUnlockCosmetic(tab, index)) return;
                }
                if (tab == 0) _mgr.SelectedSkinIndex = index;
                else if (tab == 1) _mgr.SelectedTrailIndex = index;
                else _mgr.SelectedEffectIndex = index;
            }

            _mgr.SaveUserPreferences();
            _mgr.StartLevel(_mgr.CurrentLevelNumber);
            _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.Shop;
        }

        private void BuildDailyQuestsOverlay()
        {
            _questsGroup = CreateContainer(_safeRoot, "DailyQuestsGroup");
            _questsGroup.AddComponent<Image>().color = new Color(0.06f, 0.14f, 0.28f, 0.72f);

            Color outerRimCol = new Color(0.98f, 0.99f, 1.00f, 0.98f);
            Color cardBg = new Color(0.12f, 0.22f, 0.40f, 0.98f);
            Color darkOutline = new Color(0.06f, 0.12f, 0.26f, 0.98f);

            var cardOuter = CreateRoundedPanel(_questsGroup.transform, "QuestsCardOuter",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1080f), outerRimCol);
            var card = CreateRoundedPanel(cardOuter.transform, "QuestsCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 1060f), cardBg);

            var title = CreateText(card.transform, "QuestsTitle", "GÜNLÜK GÖREVLER", 44, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-110f, -72f), new Vector2(540f, 64f));
            AddOutline(title.gameObject, darkOutline, 3f);

            _questsDropletsText = CreateText(card.transform, "QuestsDrops", "DAMLA: 80", 28, FontStyle.Bold, new Color(0.45f, 0.94f, 1.00f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-160f, -72f), new Vector2(260f, 52f));
            AddOutline(_questsDropletsText.gameObject, darkOutline, 2f);

            for (int q = 0; q < 3; q++)
            {
                int capturedQ = q;
                float yPos = 220f - q * 220f;
                var row = CreateRoundedPanel(card.transform, $"QuestRow_{q}",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, yPos), new Vector2(780f, 188f),
                    new Color(0.18f, 0.32f, 0.56f, 1f));

                _questTitleTexts[q] = CreateText(row.transform, "QTitle", "", 27, FontStyle.Bold, Color.white,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(276f, -52f), new Vector2(500f, 64f));
                _questTitleTexts[q].alignment = TextAnchor.MiddleLeft;
                AddOutline(_questTitleTexts[q].gameObject, darkOutline, 2f);

                var sWrap = CreateRoundedPanel(row.transform, "QBarOuter",
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(264f, 52f), new Vector2(468f, 38f), outerRimCol);
                _questSliders[q] = CreateCleanBarSlider(sWrap.transform, "QBar", new Vector2(456f, 28f),
                    new Color(0.10f, 0.20f, 0.36f, 1f), new Color(0.24f, 0.92f, 0.58f, 1f), out _);

                var claimBtn = CreateRoundedButton(row.transform, "ClaimBtn",
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-124f, 0f), new Vector2(204f, 112f),
                    new Color(0.98f, 0.68f, 0.16f, 1f), "+85 AL", 26, () =>
                    {
                        if (_mgr != null && _mgr.MetaSystem.TryClaimQuestReward(capturedQ, out _))
                            RefreshUIState();
                    });
                _questBtnBgs[q] = claimBtn.GetComponent<Image>();
                _questBtnTexts[q] = claimBtn.GetComponentInChildren<Text>();
                AddOutline(_questBtnTexts[q].gameObject, darkOutline, 2f);
            }

            var closeBtn = CreateRoundedButton(card.transform, "QuestsCloseBtn",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 82f), new Vector2(440f, 94f),
                new Color(0.14f, 0.82f, 0.46f, 1f), "GERİ DÖN", 34, () =>
                {
                    if (_mgr != null) _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.MainMenu;
                });
            AddOutline(closeBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2.4f);
        }


        private void BuildWeeklyLeagueOverlay()
        {
            _leagueGroup = CreateContainer(_safeRoot, "WeeklyLeagueGroup");
            _leagueGroup.AddComponent<Image>().color = new Color(0.06f, 0.14f, 0.28f, 0.74f);

            Color outerRimCol = new Color(0.98f, 0.99f, 1.00f, 0.98f);
            Color cardBg = new Color(0.12f, 0.22f, 0.40f, 0.98f);
            Color darkOutline = new Color(0.06f, 0.12f, 0.26f, 0.98f);

            var cardOuter = CreateRoundedPanel(_leagueGroup.transform, "LeagueCardOuter",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1140f), outerRimCol);
            var card = CreateRoundedPanel(cardOuter.transform, "LeagueCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 1120f), cardBg);

            _leagueTierTitleText = CreateText(card.transform, "LeagueTitle", "BRONZ JÖLE LİGİ", 42, FontStyle.Bold, new Color(1f, 0.86f, 0.28f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(780f, 68f));
            AddOutline(_leagueTierTitleText.gameObject, darkOutline, 3f);

            var listBox = CreateRoundedPanel(card.transform, "LeagueListBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(770f, 730f),
                new Color(0.16f, 0.30f, 0.52f, 0.96f));

            _leagueStandingsBodyText = CreateText(listBox.transform, "LeagueRows", "", 30, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(710f, 680f));
            _leagueStandingsBodyText.alignment = TextAnchor.MiddleLeft;
            AddOutline(_leagueStandingsBodyText.gameObject, darkOutline, 2f);

            var closeBtn = CreateRoundedButton(card.transform, "LeagueCloseBtn",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(440f, 94f),
                new Color(0.14f, 0.82f, 0.46f, 1f), "GERİ DÖN", 34, () =>
                {
                    if (_mgr != null) _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.MainMenu;
                });
            AddOutline(closeBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2.4f);
        }


        private void BuildParkOverlay()
        {
            _parkGroup = CreateContainer(_safeRoot, "ParkGroup");
            _parkGroup.AddComponent<Image>().color = new Color(0.04f, 0.12f, 0.22f, 0.88f);
            var card = CreateRoundedPanel(_parkGroup.transform, "ParkCard", Vector2.one * 0.5f, Vector2.one * 0.5f,
                Vector2.zero, new Vector2(900f, 1250f), new Color(0.12f, 0.24f, 0.37f, 1f));
            CreateText(card.transform, "Title", "JELLY PARK", 52, FontStyle.Bold, Color.white,
                Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(0f, 535f), new Vector2(800f, 76f));
            _parkBalance = CreateText(card.transform, "Balance", "", 27, FontStyle.Bold, new Color(1f, 0.87f, 0.42f),
                Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(0f, 455f), new Vector2(800f, 76f));
            Color[] colors = { new Color(0.15f, 0.64f, 0.73f), new Color(0.78f, 0.34f, 0.56f), new Color(0.31f, 0.51f, 0.85f), new Color(0.83f, 0.40f, 0.19f), new Color(0.48f, 0.32f, 0.75f) };
            for (int i = 0; i < JellyParkSystem.AttractionNames.Length; i++)
            {
                int index = i;
                var btn = CreateRoundedButton(card.transform, $"Attraction_{i}", Vector2.one * 0.5f, Vector2.one * 0.5f,
                    new Vector2(0f, 330f - i * 150f), new Vector2(780f, 126f), colors[i], "", 29,
                    () => { if (_mgr != null && _mgr.ParkSystem.TryUpgrade(index, _mgr.HighestUnlockedLevel, _mgr.MetaSystem)) RefreshParkOverlay(); });
                _parkButtons[i] = btn;
                _parkLabels[i] = btn.GetComponentInChildren<Text>();
            }
            CreateText(card.transform, "Note", "Kalıcı koleksiyon • Oyun gücünü değiştirmez", 25, FontStyle.Normal, Color.white,
                Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(0f, -395f), new Vector2(800f, 76f));
            CreateRoundedButton(card.transform, "Close", Vector2.one * 0.5f, Vector2.one * 0.5f,
                new Vector2(0f, -520f), new Vector2(380f, 90f), new Color(0.16f, 0.66f, 0.49f), "GERİ DÖN", 32,
                () => { if (_mgr != null) _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.MainMenu; });
        }

        private void RefreshParkOverlay()
        {
            int total = 0;
            for (int i = 0; i < JellyParkSystem.AttractionNames.Length; i++)
            {
                int tier = JellyParkSystem.GetTier(i);
                total += tier;
                int cost = JellyParkSystem.GetCost(i, tier);
                int required = JellyParkSystem.RequiredLevel(i);
                bool unlocked = _mgr.HighestUnlockedLevel >= required;
                string detail = !unlocked ? $"Bölüm {required} ile açılır" : tier >= JellyParkSystem.MaxTier ? "TAMAMLANDI" : $"Geliştir • {cost} damla";
                _parkLabels[i].text = $"{JellyParkSystem.AttractionNames[i]}  {new string('★', tier)}{new string('☆', JellyParkSystem.MaxTier-tier)}\n{detail}";
                _parkButtons[i].interactable = unlocked && tier < JellyParkSystem.MaxTier && _mgr.MetaSystem.Droplets >= cost;
            }
            _parkBalance.text = $"{_mgr.MetaSystem.Droplets:N0} DAMLA  •  {total}/15 GELİŞİM";
        }

        private void BuildLevelMapOverlay()
        {
            _levelMapGroup = CreateContainer(_safeRoot, "LevelMapGroup");
            _levelMapGroup.AddComponent<Image>().color = new Color(0.05f, 0.12f, 0.26f, 0.82f);

            Color outerRimCol = new Color(0.98f, 0.99f, 1.00f, 0.98f);
            Color cardBg = new Color(0.10f, 0.18f, 0.34f, 0.98f);
            Color darkOutline = new Color(0.05f, 0.10f, 0.22f, 0.98f);

            var cardOuter = CreateRoundedPanel(_levelMapGroup.transform, "MapCardOuter",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 1480f), outerRimCol);
            var card = CreateRoundedPanel(cardOuter.transform, "MapCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 1460f), cardBg);

            var title = CreateText(card.transform, "MapTitle", "5 DÜNYA • 15 BÖLÜM HARİTASI", 38, FontStyle.Bold, new Color(0.45f, 0.95f, 1.00f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(860f, 56f));
            AddOutline(title.gameObject, darkOutline, 2.6f);
            _levelMapTitle = title;

            Color[] worldCols =
            {
                new Color(0.12f, 0.66f, 0.78f, 1f), // Dünya 1: Su Parkı
                new Color(0.86f, 0.36f, 0.64f, 1f), // Dünya 2: Şeker Ülkesi
                new Color(0.22f, 0.54f, 0.88f, 1f), // Dünya 3: Buz Kristal
                new Color(0.84f, 0.34f, 0.16f, 1f), // Dünya 4: Volkanik Jel
                new Color(0.42f, 0.24f, 0.78f, 1f)  // Dünya 5: Uzay Jel
            };

            _levelMapBtns.Clear();
            _levelMapBtnTexts.Clear();

            for (int w = 0; w < 5; w++)
            {
                float rowY = 500f - w * 224f;
                var planFirst = JellyProgressiveMapGenerator.CampaignPlan[w * 3];
                var worldLbl = CreateText(card.transform, $"WorldLbl_{w}", planFirst.WorldName, 24, FontStyle.Bold, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, rowY + 68f), new Vector2(880f, 34f));
                AddOutline(worldLbl.gameObject, darkOutline, 1.8f);

                for (int c = 0; c < 3; c++)
                {
                    int lvlNum = w * 3 + c + 1;
                    var entry = JellyProgressiveMapGenerator.CampaignPlan[lvlNum - 1];
                    float xPos = (c - 1) * 292f;
                    int capturedSlot = lvlNum;

                    var btn = CreateRoundedButton(card.transform, $"LvlBtn_{lvlNum}",
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xPos, rowY - 12f), new Vector2(276f, 122f),
                        worldCols[w], $"LVL {lvlNum}\n{entry.UnlockTag}", 19, () =>
                        {
                            if (_mgr == null) return;
                            int capturedLvl = _levelMapPage * JellyProgressiveMapGenerator.TotalShowcaseLevels + capturedSlot;
                            if (capturedLvl <= _mgr.HighestUnlockedLevel)
                            {
                                _mgr.StartLevel(capturedLvl);
                                _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.Playing;
                            }
                        });
                    var txt = btn.GetComponentInChildren<Text>();
                    txt.lineSpacing = 1.15f;
                    AddOutline(txt.gameObject, darkOutline, 1.8f);
                    _levelMapBtns.Add(btn);
                    _levelMapBtnTexts.Add(txt);
                }
            }

            _levelMapPrev = CreateRoundedButton(card.transform, "MapPrevious",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-300f, 74f), new Vector2(150f, 84f),
                new Color(0.22f, 0.52f, 0.78f), "‹", 38, () => { _levelMapPage = Mathf.Max(0, _levelMapPage - 1); });
            _levelMapNext = CreateRoundedButton(card.transform, "MapNext",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(300f, 74f), new Vector2(150f, 84f),
                new Color(0.22f, 0.52f, 0.78f), "›", 38, () => { if (_mgr != null) _levelMapPage = Mathf.Min(_levelMapPage + 1, (_mgr.HighestUnlockedLevel - 1) / JellyProgressiveMapGenerator.TotalShowcaseLevels); });
            var closeBtn = CreateRoundedButton(card.transform, "MapCloseBtn",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(360f, 84f),
                new Color(0.18f, 0.78f, 0.46f, 1f), "GERİ DÖN", 28, () =>
                {
                    if (_mgr != null) _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.MainMenu;
                });
            AddOutline(closeBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2.2f);
        }

        private void BuildEndOverlay()
        {
            _endGroup = CreateContainer(_safeRoot, "EndOverlayGroup");
            _endGroup.AddComponent<Image>().color = new Color(0.06f, 0.16f, 0.30f, 0.58f);

            Color outerRimCol = new Color(0.98f, 0.99f, 1.00f, 0.98f);
            Color cardBg = new Color(0.12f, 0.24f, 0.44f, 0.98f);
            Color darkOutline = new Color(0.06f, 0.14f, 0.28f, 0.98f);

            var cardOuter = CreateRoundedPanel(_endGroup.transform, "EndCardOuter",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 760f), outerRimCol);
            var card = CreateRoundedPanel(cardOuter.transform, "EndCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 740f), cardBg);

            _endTitleText = CreateText(card.transform, "EndTitle", "BÖLÜM TAMAM!", 48, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(740f, 74f));
            AddOutline(_endTitleText.gameObject, darkOutline, 3f);

            var scoreBox = CreateRoundedPanel(card.transform, "ScoreBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 58f), new Vector2(680f, 240f),
                new Color(0.18f, 0.34f, 0.58f, 0.98f));

            _endScoreText = CreateText(scoreBox.transform, "EndScore", "PUAN: 0", 46, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 58f), new Vector2(620f, 58f));
            AddOutline(_endScoreText.gameObject, darkOutline, 2.5f);

            _endBestText = CreateText(scoreBox.transform, "EndBest", "REKOR: 0", 28, FontStyle.Bold, new Color(1.00f, 0.84f, 0.28f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(620f, 44f));

            _endDropletsEarnedText = CreateText(scoreBox.transform, "EndDrops", "+25 DAMLA KAZANILDI", 28, FontStyle.Bold, new Color(0.42f, 0.96f, 1.00f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -62f), new Vector2(620f, 44f));
            AddOutline(_endDropletsEarnedText.gameObject, darkOutline, 2f);

            // Instant 1-Tap Action Button (Zero delay back into flow!)
            var nextBtn = CreateRoundedButton(card.transform, "EndPrimaryBtn",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 166f), new Vector2(600f, 118f),
                new Color(0.14f, 0.84f, 0.46f, 1f), "HEMEN DEVAM ET", 38, () =>
                {
                    if (_mgr == null) return;
                    if (_mgr.IsDailySplashRun || _mgr.IsEndlessRun)
                    {
                        _mgr.RestartCurrentRun();
                    }
                    else if (_mgr.IsLevelCompleted)
                    {
                        _mgr.LoadNextProgressiveLevel();
                        _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.Playing;
                    }
                    else
                    {
                        _mgr.StartLevel(_mgr.CurrentLevelNumber);
                        _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.Playing;
                    }
                });
            _endNextBtnText = nextBtn.GetComponentInChildren<Text>();
            AddOutline(_endNextBtnText.gameObject, new Color(0.04f, 0.38f, 0.18f, 0.96f), 2.6f);

            var retryBtn = CreateRoundedButton(card.transform, "EndRetryBtn",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-190f, 58f), new Vector2(340f, 68f),
                new Color(0.45f, 0.36f, 0.73f), "TEKRAR", 26, () => { if (_mgr != null) _mgr.RestartCurrentRun(); });
            AddOutline(retryBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2f);
            var menuBtn = CreateRoundedButton(card.transform, "EndMenuBtn",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(190f, 58f), new Vector2(340f, 68f),
                new Color(0.32f, 0.48f, 0.72f, 1f), "ANA MENÜ", 26, () =>
                {
                    if (_mgr == null) return;
                    _mgr.IsGameOver = false;
                    _mgr.IsLevelCompleted = false;
                    _mgr.StartLevel(_mgr.HighestUnlockedLevel);
                    _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.MainMenu;
                });
            AddOutline(menuBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2f);
        }

        private void BuildSettingsOverlay()
        {
            _settingsGroup = CreateContainer(_safeRoot, "SettingsGroup");
            _settingsGroup.AddComponent<Image>().color = new Color(0.06f, 0.14f, 0.28f, 0.72f);

            Color outerRimCol = new Color(0.98f, 0.99f, 1.00f, 0.98f);
            Color cardBg = new Color(0.12f, 0.22f, 0.40f, 0.98f);
            Color rowBg = new Color(0.22f, 0.44f, 0.72f, 1f);
            Color darkOutline = new Color(0.06f, 0.12f, 0.26f, 0.98f);

            var cardOuter = CreateRoundedPanel(_settingsGroup.transform, "SettingsCardOuter",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 1080f), outerRimCol);
            var card = CreateRoundedPanel(cardOuter.transform, "SettingsCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 1060f), cardBg);

            var setTitle = CreateText(card.transform, "SettingsTitle", "OYUN AYARLARI", 44, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(640f, 64f));
            AddOutline(setTitle.gameObject, darkOutline, 3f);

            _soundStateText = CreateSettingsRow(card.transform, "SoundRow", 310f, rowBg, darkOutline, () =>
            {
                if (_mgr == null) return;
                _mgr.SoundEnabled = !_mgr.SoundEnabled;
                _mgr.SaveUserPreferences();
            });

            _musicStateText = CreateSettingsRow(card.transform, "MusicRow", 200f, rowBg, darkOutline, () =>
            {
                if (_mgr == null) return;
                _mgr.MusicEnabled = !_mgr.MusicEnabled;
                _mgr.SaveUserPreferences();
            });

            _hapticStateText = CreateSettingsRow(card.transform, "HapticRow", 90f, rowBg, darkOutline, () =>
            {
                if (_mgr == null) return;
                _mgr.VibrationEnabled = !_mgr.VibrationEnabled;
                _mgr.SaveUserPreferences();
            });

            _controlModeStateText = CreateSettingsRow(card.transform, "ControlModeRow", -20f, new Color(0.58f, 0.30f, 0.88f, 1f), darkOutline, () =>
            {
                if (_mgr == null) return;
                _mgr.SquishAndSnapMode = !_mgr.SquishAndSnapMode;
                _mgr.SaveUserPreferences();
            });

            _colorblindStateText = CreateSettingsRow(card.transform, "ColorblindRow", -130f, rowBg, darkOutline, () =>
            {
                if (_mgr == null) return;
                _mgr.ColorblindMode = !_mgr.ColorblindMode;
                _mgr.SaveUserPreferences();
                // Apply on the next run instead of silently discarding an active run.
                if (_mgr.CurrentDistance <= 0.01f) { _mgr.RestartCurrentRun(); _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.Settings; }
            });

            _qualityStateText = CreateSettingsRow(card.transform, "QualityRow", -240f, new Color(0.94f, 0.58f, 0.16f, 1f), darkOutline, () =>
            {
                if (_mgr == null) return;
                _mgr.QualityLevelIndex = (_mgr.QualityLevelIndex + 1) % 3;
                _mgr.SaveUserPreferences();
            });

            var resBtn = CreateRoundedButton(card.transform, "ResumeBtn",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-160f, 84f), new Vector2(360f, 94f),
                new Color(0.14f, 0.84f, 0.46f, 1f), "DEVAM ET", 32, () =>
                {
                    if (_mgr != null) _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.Playing;
                });
            AddOutline(resBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2.4f);

            var homeBtn = CreateRoundedButton(card.transform, "SettingsHomeBtn",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 84f), new Vector2(280f, 94f),
                new Color(0.92f, 0.36f, 0.36f, 1f), "ANA MENÜ", 28, () =>
                {
                    if (_mgr != null) _mgr.CurrentScreen = EndlessTrackManager.JellyScreenMode.MainMenu;
                });
            AddOutline(homeBtn.GetComponentInChildren<Text>().gameObject, darkOutline, 2.2f);
        }

        private Text CreateSettingsRow(Transform parent, string name, float yOffset, Color bg, Color outline, Action onClick)
        {
            var btn = CreateRoundedButton(parent, name,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, yOffset), new Vector2(680f, 88f),
                bg, "", 28, onClick);
            var txt = btn.GetComponentInChildren<Text>();
            AddOutline(txt.gameObject, outline, 2f);
            return txt;
        }

        private void HandleFloatingFeedback(string text, Color color)
        {
            if (_popupPool == null || _popupPool.Length == 0 || string.IsNullOrEmpty(text))
                return;

            int idx = _popupCursor % _popupPool.Length;
            _popupCursor++;
            var slot = _popupPool[idx];
            if (slot.Label == null) return;

            slot.Label.text = text;
            slot.BaseColor = color;
            slot.Label.color = color;
            slot.Duration = 0.88f;
            slot.Timer = slot.Duration;
            slot.StartPos = new Vector2(UnityEngine.Random.Range(-48f, 48f), UnityEngine.Random.Range(-16f, 28f));
            slot.Rect.anchoredPosition = slot.StartPos;
            slot.Rect.localScale = Vector3.one * 1.20f;
            slot.Label.gameObject.SetActive(true);
            _popupPool[idx] = slot;
        }

        private float _nextHudTextRefresh;
        private static readonly Unity.Profiling.ProfilerMarker HudMarker = new Unity.Profiling.ProfilerMarker("Jelly.UI.Refresh");

        private void Update()
        {
            if (_mgr == null) _mgr = GetComponent<EndlessTrackManager>();
            if (!_built && _mgr != null && transform.Find("JellyModernCanvas") == null)
            {
                BuildUI();
            }
            if (_mgr == null) return;
            bool ended = _mgr.IsGameOver || _mgr.IsLevelCompleted;
            bool needsFrame = _mgr.CurrentScreen == EndlessTrackManager.JellyScreenMode.Playing && !ended;
            if (!needsFrame && _lastRefreshScreen == _mgr.CurrentScreen && _lastRefreshEnd == ended && Time.unscaledTime < _nextStaticRefresh) return;
            if (_lastRefreshScreen != _mgr.CurrentScreen || _lastRefreshEnd != ended) _nextHudTextRefresh = 0f;
            _lastRefreshScreen = _mgr.CurrentScreen;
            _lastRefreshEnd = ended;
            _nextStaticRefresh = Time.unscaledTime + 0.10f;
            using (HudMarker.Auto()) RefreshUIState();
        }

        public void RefreshUIState()
        {
            if (!_built || _mgr == null || _hudGroup == null) return;

            bool isEnd = _mgr.IsLevelCompleted || _mgr.IsGameOver;
            var sc = _mgr.CurrentScreen;
            bool isMenu = !isEnd && sc == EndlessTrackManager.JellyScreenMode.MainMenu;
            bool isShop = !isEnd && sc == EndlessTrackManager.JellyScreenMode.Shop;
            bool isQuests = !isEnd && sc == EndlessTrackManager.JellyScreenMode.Quests;
            bool isLeague = !isEnd && sc == EndlessTrackManager.JellyScreenMode.League;
            bool isPark = !isEnd && sc == EndlessTrackManager.JellyScreenMode.Park;
            bool isLevelMap = !isEnd && sc == EndlessTrackManager.JellyScreenMode.LevelMap;
            bool isSettings = !isEnd && (sc == EndlessTrackManager.JellyScreenMode.Settings || sc == EndlessTrackManager.JellyScreenMode.Paused);
            bool isPlaying = !isEnd && sc == EndlessTrackManager.JellyScreenMode.Playing;

            if (_hudGroup.activeSelf != isPlaying) _hudGroup.SetActive(isPlaying);
            if (_menuGroup.activeSelf != isMenu) _menuGroup.SetActive(isMenu);
            if (_shopGroup.activeSelf != isShop) _shopGroup.SetActive(isShop);
            if (_questsGroup.activeSelf != isQuests) _questsGroup.SetActive(isQuests);
            if (_leagueGroup != null && _leagueGroup.activeSelf != isLeague) _leagueGroup.SetActive(isLeague);
            if (_parkGroup != null && _parkGroup.activeSelf != isPark) _parkGroup.SetActive(isPark);
            if (_levelMapGroup != null && _levelMapGroup.activeSelf != isLevelMap) _levelMapGroup.SetActive(isLevelMap);
            if (isLevelMap)
            {
                int pageSize = JellyProgressiveMapGenerator.TotalShowcaseLevels;
                int maxPage = (_mgr.HighestUnlockedLevel - 1) / pageSize;
                if (!_mapWasOpen) _levelMapPage = maxPage;
                _levelMapPage = Mathf.Clamp(_levelMapPage, 0, maxPage);
                if (!_mapWasOpen || _lastMapPage != _levelMapPage || _lastMapUnlocked != _mgr.HighestUnlockedLevel)
                {
                    int first = _levelMapPage * pageSize + 1;
                    _levelMapTitle.text = $"BÖLÜMLER {first}–{first + pageSize - 1}";
                    _levelMapPrev.interactable = _levelMapPage > 0;
                    _levelMapNext.interactable = _levelMapPage < maxPage;
                    for (int i = 0; i < _levelMapBtns.Count; i++)
                    {
                        int lvl = first + i;
                        bool unlocked = lvl <= _mgr.HighestUnlockedLevel;
                        bool completed = lvl < _mgr.HighestUnlockedLevel;
                        var entry = JellyProgressiveMapGenerator.GetPlanEntry(lvl);
                        _levelMapBtns[i].interactable = unlocked;
                        int stars = EndlessTrackManager.GetLevelStars(lvl);
                        string prefix = stars > 0 ? new string('★', stars) + " " : (completed ? "✓ " : (unlocked ? "▶ " : "🔒 "));
                        _levelMapBtnTexts[i].text = $"{prefix}LVL {lvl}\n{entry.UnlockTag}";
                        _levelMapBtnTexts[i].color = unlocked ? Color.white : new Color(0.68f, 0.72f, 0.80f, 0.75f);
                    }
                    _lastMapPage = _levelMapPage;
                    _lastMapUnlocked = _mgr.HighestUnlockedLevel;
                }
            }
            _mapWasOpen = isLevelMap;
            if (_endGroup.activeSelf != isEnd) _endGroup.SetActive(isEnd);
            if (_settingsGroup.activeSelf != isSettings) _settingsGroup.SetActive(isSettings);

            if (isPlaying)
            {
                bool refreshText = Time.unscaledTime >= _nextHudTextRefresh;
                if (refreshText) _nextHudTextRefresh = Time.unscaledTime + 0.05f;
                float totalLen = _mgr.CurrentLevelTotalLength;
                _progressSlider.value = _mgr.IsEndlessRun ? Mathf.Repeat(_mgr.CurrentDistance, 100f) / 100f
                    : (totalLen > 1f ? Mathf.Clamp01(_mgr.CurrentDistance / totalLen) : 0f);

                if (_speedLinesAlpha != null)
                {
                    float targetSpeedAlpha = _mgr.IsFeverActive ? 0.78f : (_mgr.SlingshotTimer > 0f ? 0.55f : 0f);
                    _speedLinesAlpha.alpha = Mathf.Lerp(_speedLinesAlpha.alpha, targetSpeedAlpha, Time.unscaledDeltaTime * 10f);
                }

                if (_mgr.IsFeverActive)
                {
                    _feverSlider.value = Mathf.Clamp01(_mgr.FeverTimer / 6.0f);
                    _feverFillImg.color = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 1.8f, 1f), 0.78f, 1f);
                    if (refreshText) _feverLabelText.text = $"FEVER MODU! {_mgr.FeverTimer:F1}s";
                }
                else
                {
                    int towardsFever = _mgr.ComboCount % 5;
                    _feverSlider.value = towardsFever / 5f;
                    _feverFillImg.color = new Color(1.00f, 0.78f, 0.18f, 1f);
                    if (refreshText) _feverLabelText.text = $"FEVER SERİSİ {towardsFever}/5";
                }

                float effective = _mgr.IsSplit ? _mgr.CurrentMass * 0.5f : _mgr.CurrentMass;
                if (refreshText) _massValueText.text = _mgr.IsSplit ? $"{effective:F0}x2" : $"{_mgr.CurrentMass:F0}";
                if (_heartsHudText != null)
                {
                    int h = Mathf.Clamp(_mgr.CurrentHearts, 0, EndlessTrackManager.MaxHearts);
                    if (refreshText) _heartsHudText.text = (h >= 1 ? "♥" : "♡") + " " + (h >= 2 ? "♥" : "♡") + " " + (h >= 3 ? "♥" : "♡");
                    _heartsHudText.color = _mgr.HeartDamageFlashTimer > 0f
                        ? Color.Lerp(Color.white, new Color(1f, 0.14f, 0.24f), Mathf.PingPong(Time.unscaledTime * 14f, 1f))
                        : (h <= 1 ? new Color(1f, 0.18f, 0.22f) : new Color(1f, 0.34f, 0.48f));
                }
                if (_levelIntroToastGroup != null)
                {
                    bool showIntro = _mgr.LevelIntroToastTimer > 0f && !string.IsNullOrEmpty(_mgr.LevelIntroUnlockTitle);
                    if (_levelIntroToastGroup.activeSelf != showIntro) _levelIntroToastGroup.SetActive(showIntro);
                    if (showIntro)
                    {
                        _levelIntroWorldText.text = _mgr.LevelIntroWorldTitle;
                        if (refreshText) _levelIntroUnlockText.text = $"YENİ: {_mgr.LevelIntroUnlockTitle}";
                    }
                }
                if (refreshText) _scoreValueText.text = $"{_mgr.Score:N0}";

                if (_mgr.IsEndlessRun)
                {
                    if (refreshText) _ghostStatusText.text = $"MESAFE: {_mgr.CurrentDistance:F0} m • REKOR: {_mgr.EndlessBestDistance:F0} m";
                    _ghostStatusText.color = Color.white;
                }
                else if (_mgr.IsDailySplashRun && _mgr.MetaSystem.HasActiveGhost)
                {
                    float d = _mgr.GhostDeltaMeters;
                    if (refreshText) _ghostStatusText.text = d >= 0f ? $"HAYALET: +{d:F1}m ÖNDESİN" : $"HAYALET: {d:F1}m GERİDESİN";
                    _ghostStatusText.color = d >= 0f ? new Color(0.45f, 1f, 0.72f) : new Color(1f, 0.72f, 0.45f);
                }
                else
                {
                    _ghostStatusText.text = "";
                }

                _bannerHudText.text = (_mgr.StatusBannerTimer > 0f && _mgr.LevelIntroToastTimer <= 0f) ? _mgr.StatusBanner : "";

                // Hide manual Split button in pure 1-thumb Squish & Snap mode so screen stays 100% clean!
                bool showManualSplitBtn = !_mgr.SquishAndSnapMode;
                if (_splitMergeBtn != null && _splitMergeBtn.transform.parent.gameObject.activeSelf != showManualSplitBtn)
                    _splitMergeBtn.transform.parent.gameObject.SetActive(showManualSplitBtn);

                if (showManualSplitBtn)
                {
                    _splitMergeText.text = _mgr.IsSplit ? "1x" : "x2";
                    _splitMergeBg.color = _mgr.IsSplit
                        ? new Color(0.98f, 0.68f, 0.14f, 0.98f)
                        : new Color(0.68f, 0.26f, 0.98f, 0.98f);
                }

                if (_onboardingCoachGroup != null)
                {
                    bool showCoach = !_mgr.IsDailySplashRun && !_mgr.IsEndlessRun && _mgr.CurrentLevelNumber == 1 && _mgr.CurrentDistance < 68f;
                    if (_onboardingCoachGroup.activeSelf != showCoach)
                        _onboardingCoachGroup.SetActive(showCoach);
                    if (showCoach && _onboardingThumbDot != null)
                    {
                        _onboardingThumbDot.anchoredPosition = new Vector2(0f, Mathf.Sin(Time.unscaledTime * 4.4f) * 26f);
                    }
                }

                if (_morphGaugeGroup != null)
                {
                    float m = _mgr.ActiveMorphAxis;
                    bool showMorph = Mathf.Abs(m) > 0.10f;
                    if (_morphGaugeGroup.activeSelf != showMorph)
                        _morphGaugeGroup.SetActive(showMorph);
                    if (showMorph && _morphFillRect != null)
                    {
                        _morphFillRect.anchoredPosition = new Vector2(0f, m * 68f);
                        _morphFillImg.color = m > 0f
                            ? new Color(0.18f, 0.90f, 0.98f, 1f)
                            : new Color(1.00f, 0.68f, 0.16f, 1f);
                        if (_morphLabelText != null)
                            _morphLabelText.text = m > 0f ? "İNCE" : "YASSI";
                    }
                }

                if (_popupPool != null && Application.isPlaying)
                {
                    float dt = Time.unscaledDeltaTime;
                    for (int i = 0; i < _popupPool.Length; i++)
                    {
                        if (_popupPool[i].Timer <= 0f || _popupPool[i].Label == null) continue;
                        _popupPool[i].Timer -= dt;
                        float p = 1f - Mathf.Clamp01(_popupPool[i].Timer / _popupPool[i].Duration);
                        _popupPool[i].Rect.anchoredPosition = _popupPool[i].StartPos + new Vector2(0f, p * 124f);
                        float scale = Mathf.Lerp(1.20f, 0.92f, p);
                        _popupPool[i].Rect.localScale = new Vector3(scale, scale, 1f);
                        Color c = _popupPool[i].BaseColor;
                        c.a = p < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (p - 0.65f) / 0.35f);
                        _popupPool[i].Label.color = c;
                        if (_popupPool[i].Timer <= 0f)
                            _popupPool[i].Label.gameObject.SetActive(false);
                    }
                }
            }
            else if (isMenu)
            {
                _menuDropletsText.text = $"{_mgr.MetaSystem.Droplets:N0}";
                _menuLevelText.text = $"BÖLÜM {_mgr.CurrentLevelNumber} • {JellyProgressiveMapGenerator.GetPlanEntry(_mgr.CurrentLevelNumber).ShortTitle}";
                _menuHighScoreText.text = $"EN İYİ REKOR: {_mgr.HighScore:N0}";
                _dailySplashBtnText.text = _mgr.MetaSystem.CompletedDailyToday
                    ? "GÜNLÜK PARKUR (TAMAMLANDI — REKOR KIR!)"
                    : "GÜNLÜK PARKUR (GÜNÜN YARIŞI)";
                _dailyStreakBadgeText.text = $"SERİ: {_mgr.MetaSystem.DailyStreakCount}/7 GÜN  |  BUGÜN EN İYİ: {_mgr.MetaSystem.DailyBestScoreToday:N0}";

                if (_playPrimaryPulseRect != null)
                {
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4.2f) * 0.032f;
                    _playPrimaryPulseRect.localScale = new Vector3(pulse, pulse, 1f);
                }
            }
            else if (isShop)
            {
                RefreshShopOverlay();
            }
            else if (isQuests)
            {
                RefreshQuestsOverlay();
            }
            else if (isLeague)
            {
                RefreshLeagueOverlay();
            }
            else if (isPark)
            {
                RefreshParkOverlay();
            }
            else if (isEnd)
            {
                _endTitleText.text = _mgr.IsEndlessRun ? $"PARKUR: {_mgr.CurrentDistance:F0} m" : _mgr.IsLevelCompleted
                    ? (_mgr.IsDailySplashRun ? "GÜNLÜK PARKUR TAMAM!" : $"BÖLÜM {_mgr.CurrentLevelNumber} TAMAM!")
                    : "JÖLE TÜKENDİ!";
                _endTitleText.color = _mgr.IsLevelCompleted ? new Color(0.40f, 1f, 0.68f) : new Color(1f, 0.45f, 0.56f);
                _endScoreText.text = _mgr.IsLevelCompleted && !_mgr.IsDailySplashRun
                    ? $"{new string('★', _mgr.LastRunStars)}{new string('☆', 3 - _mgr.LastRunStars)}  •  PUAN: {_mgr.Score:N0}"
                    : $"PUAN: {_mgr.Score:N0} (x{_mgr.LastMultiplierReached})";
                _endBestText.text = _mgr.IsEndlessRun ? $"REKOR: {_mgr.EndlessBestDistance:F0} m • {_mgr.EndlessHighScore:N0} P" : _mgr.LastRunBeatGhost
                    ? $"YENİ HAYALET REKORU! ({_mgr.MetaSystem.ActiveGhostBestScore:N0})"
                    : $"EN İYİ REKOR: {_mgr.HighScore:N0}";
                _endDropletsEarnedText.text = $"+{_mgr.LastRunDropletsEarned} JÖLE DAMLASI (TOPLAM: {_mgr.MetaSystem.Droplets:N0})";
                _endNextBtnText.text = _mgr.IsEndlessRun ? "YENİ SONSUZ PARKUR" : _mgr.IsDailySplashRun
                    ? "HAYALETİ YEN (TEKRAR)"
                    : (_mgr.IsLevelCompleted ? $"SONRAKİ BÖLÜM ({_mgr.CurrentLevelNumber + 1})" : "ANINDA TEKRAR DENE");
            }
            else if (isSettings)
            {
                _soundStateText.text = $"SES EFEKTLERİ: {(_mgr.SoundEnabled ? "AÇIK" : "KAPALI")}";
                _musicStateText.text = $"ARKA PLAN MÜZİĞİ: {(_mgr.MusicEnabled ? "AÇIK" : "KAPALI")}";
                _hapticStateText.text = $"TİTREŞİM (HAPTIC): {(_mgr.VibrationEnabled ? "AÇIK" : "KAPALI")}";
                _controlModeStateText.text = $"KONTROL: {(_mgr.SquishAndSnapMode ? "TEK PARMAK SQUISH" : "KLASIK + x2 BUTON")}";
                _colorblindStateText.text = $"RENK MODU: {(_mgr.ColorblindMode ? "AÇIK" : "KAPALI")} (YENİ PARKUR)";
                string[] qNames = { "DÜŞÜK (PİL DOSTU)", "ORTA", "YÜKSEK (KIRILMALI JÖLE)" };
                _qualityStateText.text = $"GRAFİK KALİTESİ: {qNames[Mathf.Clamp(_mgr.QualityLevelIndex, 0, 2)]}";
            }
        }

        private void RefreshLeagueOverlay()
        {
            var standings = _mgr.LeagueSystem.BuildSortedStandings(out int rank);
            _leagueTierTitleText.text = $"ANTRENMAN LİGİ • #{rank}";
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(_mgr.LeagueSystem.CurrentTierName);
            sb.AppendLine("Çevrimdışı bot rakipler");
            for (int i = 0; i < standings.Count; i++)
            {
                var e = standings[i];
                string marker = e.IsLocalPlayer ? ">>> " : "    ";
                sb.AppendLine($"{marker}{i + 1}. {e.PlayerName,-20}  {e.WeeklyPoints:N0} Puan");
            }
            _leagueStandingsBodyText.text = sb.ToString();
        }

        private void RefreshShopOverlay()
        {
            _shopDropletsText.text = $"DAMLA: {_mgr.MetaSystem.Droplets:N0}";
            int tab = Mathf.Clamp(_mgr.ShopActiveTab, 0, 3);
            for (int t = 0; t < 4; t++)
            {
                _shopTabBgs[t].color = (t == tab)
                    ? new Color(0.98f, 0.62f, 0.16f, 1f)
                    : new Color(0.22f, 0.38f, 0.62f, 1f);
            }

            string[] names = tab == 0
                ? EndlessTrackManager.SkinNames
                : (tab == 1 ? EndlessTrackManager.TrailNames
                : (tab == 2 ? EndlessTrackManager.EffectNames : JellyAccessoryAndExpressionController.AccessoryNames));
            int equippedIdx = tab == 0
                ? _mgr.SelectedSkinIndex
                : (tab == 1 ? _mgr.SelectedTrailIndex
                : (tab == 2 ? _mgr.SelectedEffectIndex : _mgr.LeagueSystem.SelectedAccessoryIndex));

            for (int i = 0; i < 6; i++)
            {
                _shopItemTitles[i].text = i < names.Length ? names[i] : $"Öğe {i + 1}";
                bool unlocked = tab == 3 ? _mgr.LeagueSystem.IsAccessoryUnlocked(i) : _mgr.MetaSystem.IsCosmeticUnlocked(tab, i);
                bool selected = unlocked && (equippedIdx == i);
                int price = tab == 3 ? JellyAccessoryAndExpressionController.AccessoryPrices[i] : JellyDailyAndMetaSystem.CosmeticPrices[i];

                if (selected)
                {
                    _shopItemBgs[i].color = new Color(0.14f, 0.68f, 0.44f, 1f);
                    _shopItemSubtitles[i].text = "AKTİF / SEÇİLİ";
                    _shopItemSubtitles[i].color = Color.white;
                }
                else if (unlocked)
                {
                    _shopItemBgs[i].color = new Color(0.22f, 0.42f, 0.72f, 1f);
                    _shopItemSubtitles[i].text = "DOKUN VE KULLAN";
                    _shopItemSubtitles[i].color = new Color(0.65f, 0.94f, 1f);
                }
                else
                {
                    bool canAfford = _mgr.MetaSystem.Droplets >= price;
                    _shopItemBgs[i].color = canAfford ? new Color(0.46f, 0.30f, 0.72f, 1f) : new Color(0.16f, 0.24f, 0.38f, 0.95f);
                    _shopItemSubtitles[i].text = $"{price} DAMLA ILE AC";
                    _shopItemSubtitles[i].color = canAfford ? new Color(1f, 0.88f, 0.28f) : new Color(0.72f, 0.78f, 0.88f);
                }
            }
        }

        private void RefreshQuestsOverlay()
        {
            var meta = _mgr.MetaSystem;
            _questsDropletsText.text = $"DAMLA: {meta.Droplets:N0}";

            int[] cur = { meta.DailyPerfectFitsCount, meta.DailyCrystalSmashesCount, meta.DailySplashRunsCompleted };
            int[] max = { JellyDailyAndMetaSystem.QuestTargetPerfects, JellyDailyAndMetaSystem.QuestTargetSmashes, JellyDailyAndMetaSystem.QuestTargetDailyRuns };
            string[] labels =
            {
                $"8 Perfect Fit Geçiş Yap ({Mathf.Min(cur[0], max[0])}/{max[0]})",
                $"3 Kristal Duvar Parçala ({Mathf.Min(cur[1], max[1])}/{max[1]})",
                $"Günlük Parkuru Tamamla ({Mathf.Min(cur[2], max[2])}/{max[2]})"
            };
            int[] rewards = { 85, 85, 120 };

            for (int q = 0; q < 3; q++)
            {
                _questTitleTexts[q].text = labels[q];
                _questSliders[q].value = Mathf.Clamp01(cur[q] / (float)max[q]);
                bool done = meta.IsQuestCompleted(q);
                bool claimed = meta.IsQuestClaimed(q);

                if (claimed)
                {
                    _questBtnBgs[q].color = new Color(0.24f, 0.42f, 0.54f, 1f);
                    _questBtnTexts[q].text = "ALINDI";
                }
                else if (done)
                {
                    _questBtnBgs[q].color = new Color(0.14f, 0.84f, 0.46f, 1f);
                    _questBtnTexts[q].text = $"+{rewards[q]} AL!";
                }
                else
                {
                    _questBtnBgs[q].color = new Color(0.28f, 0.38f, 0.56f, 1f);
                    _questBtnTexts[q].text = $"+{rewards[q]} DAMLA";
                }
            }
        }

        private GameObject CreateContainer(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private GameObject CreateRoundedPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = col;
            return go;
        }

        private Button CreateRoundedButton(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color bg, string label, int fontSize, Action onClick)
        {
            var go = CreateRoundedPanel(parent, name, anchorMin, anchorMax, pos, size, bg);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            CreateText(go.transform, "Label", label, fontSize, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(16f, 8f));
            return btn;
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, FontStyle style, Color col, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var t = go.AddComponent<Text>();
            t.font = _uiFont;
            t.raycastTarget = false;
            t.text = content;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = col;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        private static void AddOutline(GameObject go, Color col, float dist)
        {
            var ol = go.AddComponent<Outline>();
            ol.effectColor = col;
            ol.effectDistance = new Vector2(dist, -dist);
        }

        private static Sprite CreateRoundedRectSprite(int w, int h, int radius)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            float r = radius;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (w - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (h - 1 - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        private static Sprite CreateCircleSprite(int diameter)
        {
            var tex = new Texture2D(diameter, diameter, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[diameter * diameter];
            float r = diameter * 0.5f - 1f;
            Vector2 c = new Vector2((diameter - 1) * 0.5f, (diameter - 1) * 0.5f);
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), c);
                    float alpha = Mathf.Clamp01(r - dist + 0.75f);
                    px[y * diameter + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, diameter, diameter), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateWaterDropletIconSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float taper = Mathf.Lerp(0.72f, 0.08f, Mathf.Clamp01((ny + 0.65f) / 1.45f));
                    float sx = nx / Mathf.Max(0.12f, taper);
                    float sy = (ny + 0.12f) / 0.82f;
                    float d = Mathf.Sqrt(sx * sx + sy * sy);
                    float alpha = Mathf.Clamp01((1f - d) * 10f);
                    if (alpha <= 0.01f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }
                    Color c = Color.Lerp(new Color(0.08f, 0.68f, 0.96f), new Color(0.62f, 0.98f, 1.00f), Mathf.Clamp01((ny + 0.8f) * 0.6f));
                    float glint = Mathf.Clamp01((0.22f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.14f, -0.10f))) * 8f) * 0.75f;
                    c = Color.Lerp(c, Color.white, glint);
                    c.a = alpha;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateJellyMascotIconSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float widthAtY = Mathf.Lerp(0.84f, 0.62f, Mathf.Clamp01((ny + 0.7f) * 0.65f));
                    float sx = nx / widthAtY;
                    float sy = (ny + 0.06f) / 0.80f;
                    float dist = Mathf.Sqrt(sx * sx + sy * sy);
                    float alpha = Mathf.Clamp01((1f - dist) * 14f);
                    if (alpha <= 0.001f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color body = Color.Lerp(new Color(0.92f, 0.28f, 0.16f), new Color(1.00f, 0.56f, 0.32f), Mathf.Clamp01((ny + 0.8f) * 0.65f));
                    float border = Mathf.Clamp01((dist - 0.86f) * 10f);
                    body = Color.Lerp(body, new Color(0.58f, 0.14f, 0.08f), border);

                    float hlDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.24f, 0.38f));
                    float hl = Mathf.Clamp01((0.20f - hlDist) * 10f) * 0.78f;
                    body = Color.Lerp(body, Color.white, hl);

                    float eL = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.22f, -0.02f));
                    float eR = Vector2.Distance(new Vector2(nx, ny), new Vector2(+0.22f, -0.02f));
                    if (eL < 0.11f || eR < 0.11f)
                    {
                        body = new Color(0.08f, 0.10f, 0.16f);
                        float gL = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.25f, 0.02f));
                        float gR = Vector2.Distance(new Vector2(nx, ny), new Vector2(+0.19f, 0.02f));
                        if (gL < 0.04f || gR < 0.04f) body = Color.white;
                    }

                    body.a = alpha;
                    px[y * size + x] = body;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateGoldStarIconSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx) - Mathf.PI * 0.5f;
                    float starR = 0.62f + 0.26f * Mathf.Cos(5f * ang);
                    float d = r - starR;
                    float alpha = Mathf.Clamp01(-d * 18f);
                    if (alpha <= 0.001f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color col = Color.Lerp(new Color(0.96f, 0.62f, 0.04f), new Color(1.00f, 0.94f, 0.34f), Mathf.Clamp01((ny + 0.85f) * 0.65f));
                    float outline = Mathf.Clamp01((d + 0.09f) * 14f);
                    col = Color.Lerp(col, new Color(0.62f, 0.34f, 0.02f), outline);

                    float glint = Mathf.Clamp01((0.26f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.14f, 0.24f))) * 6f) * 0.65f;
                    col = Color.Lerp(col, Color.white, glint);
                    col.a = alpha;
                    px[y * size + x] = col;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
