using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Effects;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.Puzzles;

namespace Canal420.UI
{
    internal static class RetroUIStyle
    {
        // Quiet 1995 cinematic editorial palette: warm matte charcoal surfaces, bone typography, single tungsten ochre accent.
        public static readonly Color ObsidianBackdrop = new Color(0.031f, 0.031f, 0.030f, 0.80f);
        public static readonly Color ObsidianPanel = new Color(0.063f, 0.063f, 0.059f, 0.96f);
        public static readonly Color ObsidianSidebar = new Color(0.047f, 0.047f, 0.044f, 0.98f);
        public static readonly Color ObsidianSubPanel = new Color(0.098f, 0.096f, 0.090f, 0.96f);
        public static readonly Color HudBackdrop = new Color(0.047f, 0.047f, 0.044f, 0.66f);
        public static readonly Color HairlineSlate = new Color(0.918f, 0.902f, 0.863f, 0.12f);
        public static readonly Color BorderAccent = new Color(0.820f, 0.659f, 0.416f, 0.52f);
        public static readonly Color OffWhiteText = new Color(0.918f, 0.902f, 0.863f, 1.0f);
        public static readonly Color MutedSlateText = new Color(0.616f, 0.604f, 0.569f, 1.0f);
        public static readonly Color DimCaptionText = new Color(0.455f, 0.443f, 0.416f, 1.0f);
        public static readonly Color AmberHighlight = new Color(0.820f, 0.659f, 0.416f, 1.0f);
        public static readonly Color PhosphorCyan = new Color(0.710f, 0.745f, 0.722f, 1.0f);
        public static readonly Color OxideCrimson = new Color(0.820f, 0.420f, 0.390f, 1.0f);
        public static readonly Color DangerBg = new Color(0.220f, 0.090f, 0.084f, 0.94f);
        public static readonly Color ButtonIdleBg = new Color(0.106f, 0.104f, 0.098f, 0.96f);
        public static readonly Color ButtonHoverBg = new Color(0.155f, 0.151f, 0.141f, 0.98f);
        public static readonly Color ButtonActiveBg = new Color(0.196f, 0.174f, 0.141f, 0.98f);
        public static readonly Color ButtonPressedBg = new Color(0.082f, 0.080f, 0.076f, 0.98f);
        public static readonly Color DividerLine = new Color(0.918f, 0.902f, 0.863f, 0.09f);

        // Shared 1920x1080 type scale (nothing below TypeCaption = 14px)
        public const int TypeCaption = 14;
        public const int TypeBody = 16;
        public const int TypeLabel = 18;
        public const int TypeHeading = 24;
        public const int TypeDisplay = 68;

        // Shared 1920x1080 HUD safe margin
        public const float HudSafeMargin = 36f;

        private static Texture2D cachedBorderTex;
        private static Sprite cachedBorderSprite;

        internal static void ResetStaticCache()
        {
            cachedBorderTex = null;
            cachedBorderSprite = null;
        }

        public static Font GetLegacyFont()
        {
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public static void ConfigureOverlayCanvas(GameObject canvasObj, int sortingOrder, bool addRaycaster = true)
        {
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            if (canvas == null) canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.vertexColorAlwaysGammaSpace = true;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (addRaycaster && canvasObj.GetComponent<GraphicRaycaster>() == null)
            {
                canvasObj.AddComponent<GraphicRaycaster>();
            }
        }

        public static Sprite GetHollowBorderSprite()
        {
            if (cachedBorderSprite != null)
                return cachedBorderSprite;

            const int size = 16;
            cachedBorderTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Canal420UI_HairlineBorderTex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 edge = new Color32(255, 255, 255, 255);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                    pixels[y * size + x] = isBorder ? edge : clear;
                }
            }

            cachedBorderTex.SetPixels32(pixels);
            cachedBorderTex.Apply(false, true);

            cachedBorderSprite = Sprite.Create(
                cachedBorderTex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(2f, 2f, 2f, 2f)
            );
            cachedBorderSprite.name = "Canal420UI_HairlineBorderSprite";
            cachedBorderSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedBorderSprite;
        }

        public static Image AddHairlineBorder(Transform parent, Color borderColor)
        {
            GameObject borderObj = new GameObject("UI_HairlineBorder");
            borderObj.transform.SetParent(parent, false);
            Image img = borderObj.AddComponent<Image>();
            img.sprite = GetHollowBorderSprite();
            img.type = Image.Type.Sliced;
            img.color = borderColor;
            img.raycastTarget = false;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return img;
        }

        public static Image ApplyPanelSurface(GameObject obj, Color fillColor, Color borderColor)
        {
            Image bg = obj.GetComponent<Image>();
            if (bg == null) bg = obj.AddComponent<Image>();
            bg.sprite = null;
            bg.type = Image.Type.Simple;
            bg.color = fillColor;
            AddHairlineBorder(obj.transform, borderColor);
            return bg;
        }

        public static void ApplyButtonColors(Button btn, float highlightScale = 1.24f, float pressedScale = 0.84f)
        {
            if (btn == null) return;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(highlightScale, highlightScale, highlightScale, 1f);
            cb.selectedColor = new Color(highlightScale, highlightScale, highlightScale, 1f);
            cb.pressedColor = new Color(pressedScale, pressedScale, pressedScale, 1f);
            cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.5f);
            cb.fadeDuration = 0.12f;
            btn.colors = cb;
        }

        public static void SetSelectableStateColors(Selectable selectable, Color normal, Color hover, Color pressed)
        {
            if (selectable == null) return;
            if (selectable.targetGraphic != null)
            {
                selectable.targetGraphic.color = Color.white;
            }
            selectable.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = selectable.colors;
            cb.normalColor = normal;
            cb.highlightedColor = hover;
            cb.selectedColor = hover;
            cb.pressedColor = pressed;
            cb.disabledColor = new Color(normal.r, normal.g, normal.b, normal.a * 0.45f);
            cb.fadeDuration = 0.12f;
            selectable.colors = cb;
        }

        public static void ApplyCrtFrame(Image img, Color tint)
        {
            if (img == null) return;
            img.sprite = null;
            img.type = Image.Type.Simple;
            img.color = tint;
        }
    }

    public class GameSettingsUI : MonoBehaviour
    {
        public static GameSettingsUI Instance { get; private set; }

        public const string PrefKeyVolume = SettingsStore.KeyVolume;
        public const string PrefKeyBrightness = SettingsStore.KeyBrightness;
        public const string PrefKeyQuality = SettingsStore.KeyQuality;
        public const string PrefKeyBrightShadows = SettingsStore.KeyBrightShadows;
        public const string PrefKeyVSync = SettingsStore.KeyVSync;
        public const string PrefKeyResolution = SettingsStore.KeyResolution;
        public const string PrefKeyResWidth = SettingsStore.KeyResWidth;
        public const string PrefKeyResHeight = SettingsStore.KeyResHeight;
        public const string PrefKeyDisplayMode = SettingsStore.KeyDisplayMode;
        public const string PrefKeyAntiAliasing = SettingsStore.KeyAntiAliasing;
        public const string PrefKeySubtitleScale = SettingsStore.KeySubtitleScale;
        public const string PrefKeyInstantSubtitles = SettingsStore.KeyInstantSubtitles;

        public const float MaxBrightness = SettingsStore.MaxBrightness;

        private const float DefaultVolume = SettingsStore.DefaultVolume;
        private const float DefaultBrightness = SettingsStore.DefaultBrightness;
        private const int DefaultQualityTier = SettingsStore.DefaultQualityTier;
        private const bool DefaultBrightShadows = SettingsStore.DefaultBrightShadows;
        private const bool DefaultVSyncEnabled = SettingsStore.DefaultVSyncEnabled;
        private const int DefaultResolutionPreset = SettingsStore.DefaultResolutionPreset; // Nativa (macOS & Windows)
        private const int DefaultDisplayMode = SettingsStore.DefaultDisplayMode; // 0 = Tela Cheia (FullScreenWindow), 1 = Janela
        private const int DefaultAntiAliasing = SettingsStore.DefaultAntiAliasing; // 0 = Desligado, 1 = FXAA, 2 = SMAA
        private const float DefaultSensitivity = SettingsStore.DefaultSensitivity;
        private const bool DefaultInvertY = SettingsStore.DefaultInvertY;
        private const float DefaultFov = SettingsStore.DefaultFov;
        private const float DefaultHeadbobScale = SettingsStore.DefaultHeadbobScale;
        private const float DefaultSubtitleScale = SettingsStore.DefaultSubtitleScale;
        private const bool DefaultInstantSubtitles = SettingsStore.DefaultInstantSubtitles;
        private const float DefaultBusGain = SettingsStore.DefaultBusGain;
        private const bool DefaultReducedFlashing = SettingsStore.DefaultReducedFlashing;
        private const bool DefaultCrouchToggle = SettingsStore.DefaultCrouchToggle;
        private const bool DefaultSprintToggle = SettingsStore.DefaultSprintToggle;
        private const bool DefaultZoomToggle = SettingsStore.DefaultZoomToggle;

        private static readonly string[] QualityLabels = { "Baixo", "Médio", "Alto", "Ultra" };
        private static readonly string[] QualityLocKeys = { "settings.quality.0", "settings.quality.1", "settings.quality.2", "settings.quality.3" };
        private static readonly string[] AntiAliasingLabels = { "Desligado", "FXAA", "SMAA" };
        private static readonly string[] AntiAliasingLocKeys = { "settings.aa.0", "settings.aa.1", "settings.aa.2" };
        private static readonly string[] TabTitles = { "Vídeo", "Áudio", "Controles", "Jogo" };
        private static readonly string[] SectionHeaders = { "VÍDEO", "ÁUDIO E LEGENDAS", "CONTROLES", "JOGO" };
        private static readonly string[] TabLocKeys = { "settings.tab.video", "settings.tab.audio", "settings.tab.controls", "settings.tab.game" };
        private static readonly string[] SectionHeaderLocKeys = { "settings.header.video", "settings.header.audio", "settings.header.controls", "settings.header.game" };

        private struct ResolutionOption
        {
            public int width;
            public int height;
            public string label;
        }

        private readonly List<ResolutionOption> availableResolutions = new List<ResolutionOption>();

        private GameObject canvasRoot;

        private GameObject modalOverlayObj;
        private CanvasGroup modalCanvasGroup;
        private RectTransform modalCardRect;
        private Text activeSectionTitleText;

        private readonly GameObject[] tabPanels = new GameObject[4];
        private readonly Button[] tabButtons = new Button[4];
        private readonly Image[] tabAccentBars = new Image[4];
        private readonly Text[] tabButtonTexts = new Text[4];
        private int activeTabIndex = 0;

        // Video tab controls
        private Text brightnessLabelText;
        private Slider brightnessSlider;
        private Text brightnessValueText;
        private Text qualityLabelText;
        private readonly Button[] qualityButtons = new Button[4];
        private readonly Image[] qualityButtonBorders = new Image[4];
        private readonly Text[] qualityButtonTexts = new Text[4];
        private Text aaLabelText;
        private readonly Button[] aaButtons = new Button[3];
        private readonly Image[] aaButtonBorders = new Image[3];
        private readonly Text[] aaButtonTexts = new Text[3];
        private Text resolutionLabelText;
        private Text resolutionCurrentText;
        private Text displayModeLabelText;
        private Button displayModeButton;
        private Image displayModeButtonBorder;
        private Text displayModeButtonText;
        private Text brightShadowsLabelText;
        private Text brightShadowsHintText;
        private Button brightShadowsButton;
        private Image brightShadowsButtonBorder;
        private Text brightShadowsButtonText;
        private Text vSyncLabelText;
        private Button vSyncButton;
        private Image vSyncButtonBorder;
        private Text vSyncButtonText;
        private Text reducedFlashingLabelText;
        private Text reducedFlashingHintText;
        private Button reducedFlashingButton;
        private Image reducedFlashingButtonBorder;
        private Text reducedFlashingButtonText;

        // Audio & HUD tab controls
        private Text audioMasterLabelText;
        private Slider audioSlider;
        private Text audioValueText;
        private Text voiceTvBusLabelText;
        private Slider voiceTvBusSlider;
        private Text voiceTvBusValueText;
        private Text ambienceSfxBusLabelText;
        private Slider ambienceSfxBusSlider;
        private Text ambienceSfxBusValueText;
        private Text stingersBusLabelText;
        private Slider stingersBusSlider;
        private Text stingersBusValueText;
        private Text subScaleLabelText;
        private Slider subtitleScaleSlider;
        private Text subtitleScaleValueText;
        private Text instantSubtitlesLabelText;
        private Text instantSubtitlesHintText;
        private Button instantSubtitlesButton;
        private Image instantSubtitlesButtonBorder;
        private Text instantSubtitlesButtonText;

        // Controls tab controls
        private Text sensitivityLabelText;
        private Slider sensitivitySlider;
        private Text sensitivityValueText;
        private Text invertYLabelText;
        private Button invertYButton;
        private Image invertYButtonBorder;
        private Text invertYButtonText;
        private Text fovLabelText;
        private Slider fovSlider;
        private Text fovValueText;
        private Text headbobLabelText;
        private Slider headbobSlider;
        private Text headbobValueText;
        private Button crouchModeButton;
        private Text crouchModeButtonText;
        private Button sprintModeButton;
        private Text sprintModeButtonText;
        private Button zoomModeButton;
        private Text zoomModeButtonText;
        private readonly Dictionary<GameVerb, Text> keybindChipTexts = new Dictionary<GameVerb, Text>();
        private readonly Dictionary<GameVerb, Text> keybindActionTexts = new Dictionary<GameVerb, Text>();
        private Text resetBindsButtonText;
        private Text controlsMapHeaderText;

        // Game tab controls
        private Button languageToggleButton;
        private Image languageToggleButtonBorder;
        private Text languageToggleButtonText;
        private Text languageLabelText;
        private GameObject restartGameBtnObj;
        private GameObject returnToMenuBtnObj;
        private Text restartGameBtnText;
        private Text returnToMenuBtnText;
        private Text quitGameBtnText;
        private RectTransform gameTabContentRect;
        private Text gameSessionHintText;
        private Text closeResumeBtnText;
        private Text sidebarTitleText;
        private Text resetDefaultsBtnText;

        private Font uiFont;

        private bool isSettingsOpen = false;
        private bool suppressSliderCallbacks = false;
        private int openedAtFrame = -10;

        private PlayerController cachedPlayer;

        private RenderPipelineAsset originalQualityPipelineAsset;
        private bool hasCapturedOriginalPipeline = false;
        private UniversalRenderPipelineAsset runtimeUrpClone;

        private float currentVolume = DefaultVolume;
        private float currentBrightness = DefaultBrightness;
        private int currentQualityTier = DefaultQualityTier;
        private int currentResolutionPreset = DefaultResolutionPreset;
        private int currentResolutionIndex = -1;
        private bool hasCustomResolutionSelection = false;
        private int currentResWidth = 0;
        private int currentResHeight = 0;
        private int currentDisplayMode = DefaultDisplayMode;
        private bool currentBrightShadows = DefaultBrightShadows;
        private bool currentVSyncEnabled = DefaultVSyncEnabled;
        private int currentAntiAliasing = DefaultAntiAliasing;

        private float currentSensitivity = DefaultSensitivity;
        private bool currentInvertY = DefaultInvertY;
        private float currentFov = DefaultFov;
        private float currentHeadbobScale = DefaultHeadbobScale;
        private float currentSubtitleScale = DefaultSubtitleScale;
        private bool currentInstantSubtitles = DefaultInstantSubtitles;
        private bool currentReducedFlashing = DefaultReducedFlashing;
        private float currentVoiceTVBusVolume = DefaultBusGain;
        private float currentAmbienceSfxBusVolume = DefaultBusGain;
        private float currentHorrorStingersBusVolume = DefaultBusGain;
        private bool currentCrouchToggle = DefaultCrouchToggle;
        private bool currentSprintToggle = DefaultSprintToggle;
        private bool currentZoomToggle = DefaultZoomToggle;
        private string currentLanguage = SettingsStore.DefaultLanguage;

        private bool pendingProbeRefreshOnBrightnessDrag = false;
        private Coroutine deferredProbeRefreshCoroutine;

        internal const bool DefaultVSyncEnabledForTests = DefaultVSyncEnabled;
        internal const int DefaultResolutionPresetForTests = DefaultResolutionPreset;
        internal GameObject CanvasRootRef => canvasRoot;
        internal bool IsSettingsOpenRef { get => isSettingsOpen; set => isSettingsOpen = value; }
        internal int CurrentQualityTierForTests { get => currentQualityTier; set => currentQualityTier = value; }
        internal int CurrentAntiAliasingForTests { get => currentAntiAliasing; set => currentAntiAliasing = value; }
        internal float CurrentFovForTests { get => currentFov; set => currentFov = value; }
        internal float CurrentVolumeRef => currentVolume;
        internal void OnFovSliderChangedForTests(float val) => OnFovSliderChanged(val);
        internal void ApplyPlayerPreferencesForTests(bool previewCameraFovWhilePaused = false) => ApplyPlayerPreferences(previewCameraFovWhilePaused);
        internal void ApplyQualitySettingForTests() => ApplyQualitySetting();
        internal void ApplyAntiAliasingSettingForTests() => ApplyAntiAliasingSetting();
        internal void BuildUIIfNeededForTests() => BuildUIIfNeeded();
        internal void ReturnToMainMenuFromSettingsForTests() => ReturnToMainMenuFromSettings();
        internal void SetReducedFlashingForTests(bool enabled)
        {
            currentReducedFlashing = enabled;
            SettingsStore.SetReducedFlashing(enabled);
            RefreshToggleVisuals();
        }
        internal void SetBusGroupVolumesForTests(float voiceTv, float ambienceSfx, float stingers)
        {
            currentVoiceTVBusVolume = Mathf.Clamp01(voiceTv);
            currentAmbienceSfxBusVolume = Mathf.Clamp01(ambienceSfx);
            currentHorrorStingersBusVolume = Mathf.Clamp01(stingers);
            SettingsStore.SetVoiceTVBusVolume(currentVoiceTVBusVolume);
            SettingsStore.SetAmbienceSfxBusVolume(currentAmbienceSfxBusVolume);
            SettingsStore.SetHorrorStingersBusVolume(currentHorrorStingersBusVolume);
            ApplyAudioSetting(playTick: false);
            SyncControlsFromCurrentValues();
        }
        internal void SetVerbModesForTests(bool crouchToggle, bool sprintToggle, bool zoomToggle)
        {
            currentCrouchToggle = crouchToggle;
            currentSprintToggle = sprintToggle;
            currentZoomToggle = zoomToggle;
            SettingsStore.SetCrouchToggle(crouchToggle);
            SettingsStore.SetSprintToggle(sprintToggle);
            SettingsStore.SetZoomToggle(zoomToggle);
            RefreshToggleVisuals();
        }
        internal void SetLanguageForTests(string langCode)
        {
            currentLanguage = SettingsStore.NormalizeLanguageCode(langCode);
            LocalizationService.SetLanguage(currentLanguage, savePrefs: true);
            RefreshLocalizedTexts();
            SyncControlsFromCurrentValues();
        }
#if !UNITY_EDITOR
        private bool hasRequestedResolution = false;
        private int lastRequestedWidth = 0;
        private int lastRequestedHeight = 0;
        private FullScreenMode lastRequestedFullScreenMode = FullScreenMode.FullScreenWindow;
#endif

        public bool IsOpen => isSettingsOpen;
        public float CurrentBrightness => currentBrightness;
        public int CurrentQualityTier => currentQualityTier;
        public int CurrentResolutionPreset => currentResolutionPreset;
        public int CurrentDisplayMode => currentDisplayMode;
        public bool IsBrightShadowsEnabled => currentBrightShadows;
        public bool IsVSyncEnabled => currentVSyncEnabled;
        public int CurrentAntiAliasingMode => currentAntiAliasing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
            RetroUIStyle.ResetStaticCache();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
            InputFacade.OnBindingsChanged += RefreshKeybindLabels;

            LoadAllPrefs();
            LocalizationService.SetLanguage(currentLanguage, savePrefs: false);
            BuildDynamicResolutionOptions();
            SyncResolutionIndexWithCurrentTarget();
            ApplyResolutionSetting();
            ApplyVSyncOrFrameRateCap();

            EnsureEventSystemExists();
            BuildUIIfNeeded();
        }

        private void Start()
        {
            ApplyAllSettingsImmediate(playAudioTick: false, savePrefs: false);
#if !UNITY_EDITOR
            StartCoroutine(LogRuntimeVideoConfigCoroutine());
#endif
        }

        private void OnDisable()
        {
            if (isSettingsOpen)
            {
                CloseSettingsMenu(restorePlayerState: ObjectiveHUD.CanReturnToGameplay());
            }
        }

        private void OnDestroy()
        {
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
            InputFacade.OnBindingsChanged -= RefreshKeybindLabels;
            InputFacade.CancelActiveRebind();

            if (isSettingsOpen)
            {
                isSettingsOpen = false;
                ModalCoordinator.PopModal(ModalId.Settings, cachedPlayer, restoreControls: false);
            }
            if (hasCapturedOriginalPipeline)
            {
                QualitySettings.renderPipeline = originalQualityPipelineAsset;
                hasCapturedOriginalPipeline = false;
            }
            if (runtimeUrpClone != null)
            {
                if (Application.isPlaying) Destroy(runtimeUrpClone);
                else DestroyImmediate(runtimeUrpClone);
                runtimeUrpClone = null;
            }

            if (Instance == this)
            {
                Instance = null;
            }

            if (canvasRoot != null)
            {
                if (Application.isPlaying) Destroy(canvasRoot);
                else DestroyImmediate(canvasRoot);
                canvasRoot = null;
            }
        }

        private void LoadAllPrefs()
        {
            currentVolume = SettingsStore.GetVolume();
            currentBrightness = SettingsStore.GetBrightness();
            currentQualityTier = SettingsStore.GetQualityTier();
            currentResolutionPreset = SettingsStore.GetResolutionPreset();
            currentDisplayMode = SettingsStore.GetDisplayMode();
            currentBrightShadows = SettingsStore.GetBrightShadows();
            currentVSyncEnabled = SettingsStore.GetVSyncEnabled();
            currentAntiAliasing = SettingsStore.GetAntiAliasing();

            hasCustomResolutionSelection = SettingsStore.TryGetCustomResolution(out currentResWidth, out currentResHeight);

            currentSensitivity = SettingsStore.GetSensitivity();
            currentInvertY = SettingsStore.GetInvertY();
            currentFov = SettingsStore.GetFov();
            currentHeadbobScale = SettingsStore.GetHeadbobScale();

            currentSubtitleScale = SettingsStore.GetSubtitleScale();
            currentInstantSubtitles = SettingsStore.GetInstantSubtitles();
            currentReducedFlashing = SettingsStore.GetReducedFlashing();
            currentVoiceTVBusVolume = SettingsStore.GetVoiceTVBusVolume();
            currentAmbienceSfxBusVolume = SettingsStore.GetAmbienceSfxBusVolume();
            currentHorrorStingersBusVolume = SettingsStore.GetHorrorStingersBusVolume();
            currentCrouchToggle = SettingsStore.GetCrouchToggle();
            currentSprintToggle = SettingsStore.GetSprintToggle();
            currentZoomToggle = SettingsStore.GetZoomToggle();
            currentLanguage = SettingsStore.GetLanguage();
        }

        private void Update()
        {
            bool inDayTransitionOrEnd = DayManager.Instance != null &&
                                        (DayManager.Instance.IsTransitioning ||
                                         DayManager.Instance.IsDemoEnded);

            bool inMainMenu = MainMenuUI.IsAnyOpen;

            if (inDayTransitionOrEnd && !inMainMenu)
            {
                if (isSettingsOpen)
                {
                    CloseSettingsMenu(restorePlayerState: false);
                }
                return;
            }

            HandleShortcuts();
            AnimateModal();
        }

        private void HandleShortcuts()
        {
            if (InputFacade.IsRebindingOrJustEnded)
                return;

            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;

            if (isSettingsOpen && Time.frameCount > openedAtFrame)
            {
                if (kb != null)
                {
                    if (kb.qKey.wasPressedThisFrame)
                    {
                        SelectTab((activeTabIndex + TabTitles.Length - 1) % TabTitles.Length, playTick: true);
                        return;
                    }
                    if (kb.eKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
                    {
                        SelectTab((activeTabIndex + 1) % TabTitles.Length, playTick: true);
                        return;
                    }
                }
                if (pad != null)
                {
                    if (pad.leftShoulder.wasPressedThisFrame)
                    {
                        SelectTab((activeTabIndex + TabTitles.Length - 1) % TabTitles.Length, playTick: true);
                        return;
                    }
                    if (pad.rightShoulder.wasPressedThisFrame)
                    {
                        SelectTab((activeTabIndex + 1) % TabTitles.Length, playTick: true);
                        return;
                    }
                }
            }

            bool toggleKeyPressed = InputFacade.WasPressedThisFrame(GameVerb.Pause) ||
                                    (isSettingsOpen && pad != null && pad.buttonEast.wasPressedThisFrame);

            if (!toggleKeyPressed)
                return;

            if (isSettingsOpen)
            {
                if (Time.frameCount > openedAtFrame)
                {
                    CloseSettingsMenu(restorePlayerState: true);
                }
                return;
            }

            if (MainMenuUI.IsAnyOpen || ObjectiveHUD.WasModalClosedRecently(2)) return;
            OpenSettingsMenu();
        }

        private void AnimateModal()
        {
            if (modalCanvasGroup == null || !isSettingsOpen)
                return;

            modalCanvasGroup.alpha = Mathf.MoveTowards(modalCanvasGroup.alpha, 1f, Time.unscaledDeltaTime * 7.5f);
            if (modalCardRect != null)
            {
                float s = Mathf.Lerp(0.96f, 1.0f, modalCanvasGroup.alpha);
                modalCardRect.localScale = new Vector3(s, s, 1f);
            }
        }

        public void ToggleSettingsMenu()
        {
            if (isSettingsOpen)
            {
                CloseSettingsMenu(restorePlayerState: true);
            }
            else if (!MainMenuUI.IsAnyOpen && !ObjectiveHUD.WasModalClosedRecently(2))
            {
                OpenSettingsMenu();
            }
        }

        public void OpenSettingsMenu()
        {
            OpenSettingsMenuAtTab(0);
        }

        public void OpenSettingsToControlsTab()
        {
            OpenSettingsMenuAtTab(2);
        }

        private void OpenSettingsMenuAtTab(int tabIndex)
        {
            if (isSettingsOpen)
            {
                SelectTab(tabIndex, playTick: false);
                return;
            }

            // Options is the only view allowed to open on top of the live menu, Day 2 News, or Day 4 epilogue.
            if (!isActiveAndEnabled) return;
            if (!MainMenuUI.IsMainMenuOpen && !ObjectiveHUD.CanOpenGameplayModal(allowTvTuning: true, allowPauseSettings: true)) return;

            EnsureEventSystemExists();
            BuildUIIfNeeded();

            cachedPlayer = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
            isSettingsOpen = true;
            openedAtFrame = Time.frameCount;
            ModalCoordinator.PushModal(ModalId.Settings, cachedPlayer, pauseWorld: !MainMenuUI.IsAnyOpen);

            bool fromMainMenu = MainMenuUI.IsMainMenuOpen;
            if (restartGameBtnObj != null)
            {
                restartGameBtnObj.SetActive(!fromMainMenu);
            }
            if (returnToMenuBtnObj != null)
            {
                returnToMenuBtnObj.SetActive(!fromMainMenu);
            }
            if (gameSessionHintText != null)
            {
                gameSessionHintText.text = fromMainMenu
                    ? LocalizationService.Get("settings.game.hint_menu", "Preferências salvas automaticamente.")
                    : LocalizationService.Get("settings.game.hint_gameplay", "Reiniciar recomeça a partir do Dia 1.");
            }
            if (gameTabContentRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(gameTabContentRect);
            }
            if (closeResumeBtnText != null)
            {
                closeResumeBtnText.text = fromMainMenu
                    ? LocalizationService.Get("settings.back", "VOLTAR")
                    : LocalizationService.Get("settings.resume", "RETOMAR");
            }

            SyncControlsFromCurrentValues();
            SelectTab(tabIndex, playTick: false);

            if (modalOverlayObj != null) modalOverlayObj.SetActive(true);
            if (modalCanvasGroup != null) modalCanvasGroup.alpha = 0f;
            if (modalCardRect != null) modalCardRect.localScale = new Vector3(0.96f, 0.96f, 1f);

            PlayMenuTick(0.32f, 0.96f);
        }

        public void CloseSettingsMenu(bool restorePlayerState = true)
        {
            if (!isSettingsOpen) return;

            InputFacade.CancelActiveRebind();
            FlushPendingBrightnessProbeRefresh();
            isSettingsOpen = false;
            PreferenceStore.Save();

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if (modalOverlayObj != null)
            {
                modalOverlayObj.SetActive(false);
            }

            bool fromMainMenu = MainMenuUI.IsAnyOpen;
            if (cachedPlayer == null) cachedPlayer = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
            ModalCoordinator.PopModal(
                ModalId.Settings,
                cachedPlayer,
                restoreControls: restorePlayerState && !fromMainMenu,
                suppressInteractionSeconds: fromMainMenu ? 0f : 0.20f);

            if (fromMainMenu || restorePlayerState)
            {
                PlayMenuTick(0.28f, 0.88f);
            }
        }

        private void PlayMenuTick(float vol = 0.34f, float pitch = 1.0f)
        {
            if (isActiveAndEnabled && Canal420AudioManager.Instance != null && Canal420AudioManager.Instance.isActiveAndEnabled)
            {
                Canal420AudioManager.Instance.PlayMenuClick(vol, pitch);
            }
        }

        private void SelectTab(int tabIndex, bool playTick = true)
        {
            activeTabIndex = Mathf.Clamp(tabIndex, 0, TabTitles.Length - 1);
            for (int i = 0; i < tabPanels.Length; i++)
            {
                if (tabPanels[i] != null)
                {
                    tabPanels[i].SetActive(i == activeTabIndex);
                }
                bool active = (i == activeTabIndex);
                if (tabButtons[i] != null)
                {
                    RetroUIStyle.SetSelectableStateColors(
                        tabButtons[i],
                        active ? new Color(0.918f, 0.902f, 0.863f, 0.065f) : new Color(0.918f, 0.902f, 0.863f, 0.004f),
                        new Color(0.918f, 0.902f, 0.863f, active ? 0.095f : 0.055f),
                        new Color(0.918f, 0.902f, 0.863f, 0.12f)
                    );
                }
                if (tabAccentBars[i] != null)
                {
                    Color ac = RetroUIStyle.AmberHighlight;
                    ac.a = active ? 1f : 0f;
                    tabAccentBars[i].color = ac;
                }
                if (tabButtonTexts[i] != null)
                {
                    tabButtonTexts[i].color = active ? RetroUIStyle.OffWhiteText : RetroUIStyle.MutedSlateText;
                    tabButtonTexts[i].fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
                }
            }

            if (activeSectionTitleText != null)
            {
                activeSectionTitleText.text = LocalizationService.Get(SectionHeaderLocKeys[activeTabIndex], SectionHeaders[activeTabIndex]);
            }

            if (playTick)
            {
                PlayMenuTick(0.28f, 1.02f);
            }
        }

        private void OnAudioSliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentVolume = Mathf.Clamp01(val);
            SettingsStore.SetVolume(currentVolume);
            ApplyAudioSetting(playTick: true);
            RefreshValueLabels();
        }

        private void OnVoiceTVBusSliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentVoiceTVBusVolume = Mathf.Clamp01(val);
            SettingsStore.SetVoiceTVBusVolume(currentVoiceTVBusVolume);
            ApplyAudioSetting(playTick: true);
            RefreshValueLabels();
        }

        private void OnAmbienceSfxBusSliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentAmbienceSfxBusVolume = Mathf.Clamp01(val);
            SettingsStore.SetAmbienceSfxBusVolume(currentAmbienceSfxBusVolume);
            ApplyAudioSetting(playTick: true);
            RefreshValueLabels();
        }

        private void OnHorrorStingersBusSliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentHorrorStingersBusVolume = Mathf.Clamp01(val);
            SettingsStore.SetHorrorStingersBusVolume(currentHorrorStingersBusVolume);
            ApplyAudioSetting(playTick: true);
            RefreshValueLabels();
        }

        private void ToggleReducedFlashing()
        {
            currentReducedFlashing = !currentReducedFlashing;
            SettingsStore.SetReducedFlashing(currentReducedFlashing);
            RefreshToggleVisuals();
            PlayMenuTick(0.32f, currentReducedFlashing ? 1.08f : 0.92f);
        }

        private void ToggleCrouchMode()
        {
            currentCrouchToggle = !currentCrouchToggle;
            SettingsStore.SetCrouchToggle(currentCrouchToggle);
            RefreshToggleVisuals();
            PlayMenuTick(0.32f, currentCrouchToggle ? 1.08f : 0.92f);
        }

        private void ToggleSprintMode()
        {
            currentSprintToggle = !currentSprintToggle;
            SettingsStore.SetSprintToggle(currentSprintToggle);
            RefreshToggleVisuals();
            PlayMenuTick(0.32f, currentSprintToggle ? 1.08f : 0.92f);
        }

        private void ToggleZoomMode()
        {
            currentZoomToggle = !currentZoomToggle;
            SettingsStore.SetZoomToggle(currentZoomToggle);
            RefreshToggleVisuals();
            PlayMenuTick(0.32f, currentZoomToggle ? 1.08f : 0.92f);
        }

        private void ToggleLanguage()
        {
            currentLanguage = string.Equals(currentLanguage, LocalizationService.EnUs, StringComparison.OrdinalIgnoreCase)
                ? LocalizationService.PtBr
                : LocalizationService.EnUs;
            LocalizationService.SetLanguage(currentLanguage, savePrefs: true);
            RefreshLocalizedTexts();
            RefreshToggleVisuals();
            PlayMenuTick(0.34f, 1.05f);
        }

        private void HandleLanguageChanged(string lang)
        {
            currentLanguage = SettingsStore.NormalizeLanguageCode(lang);
            RefreshLocalizedTexts();
            RefreshToggleVisuals();
            RefreshValueLabels();
            RefreshQualityVisuals();
            RefreshAntiAliasingVisuals();
            RefreshDisplayModeVisuals();
            RefreshBrightShadowsVisuals();
            RefreshVSyncVisuals();
        }

        private void BeginRebindForVerb(GameVerb verb)
        {
            if (InputFacade.IsRebinding)
                return;

            if (keybindChipTexts.TryGetValue(verb, out Text chipTxt) && chipTxt != null)
            {
                chipTxt.text = LocalizationService.Get("settings.controls.listening", "Pressione...");
                chipTxt.color = RetroUIStyle.AmberHighlight;
            }
            PlayMenuTick(0.28f, 1.10f);

            InputFacade.StartInteractiveRebind(
                verb,
                _ =>
                {
                    RefreshKeybindLabels();
                    PlayMenuTick(0.32f, 1.06f);
                },
                () =>
                {
                    RefreshKeybindLabels();
                    PlayMenuTick(0.24f, 0.88f);
                });
        }

        private void OnResetBindingsClicked()
        {
            InputFacade.ResetAllBindingsToDefault(saveToSettings: true);
            RefreshKeybindLabels();
            PlayMenuTick(0.32f, 0.96f);
        }

        private void OnBrightnessSliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentBrightness = Mathf.Clamp(val, 0f, MaxBrightness);
            SettingsStore.SetBrightness(currentBrightness);
            ApplyBrightnessSetting(refreshReflectionProbes: false);
            pendingProbeRefreshOnBrightnessDrag = true;
            ScheduleDeferredBrightnessProbeRefresh();
            RefreshValueLabels();
        }

        private void OnSubtitleScaleSliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentSubtitleScale = Mathf.Clamp(val, 0.85f, 1.35f);
            SettingsStore.SetSubtitleScale(currentSubtitleScale);
            ApplySubtitlePreferences();
            RefreshValueLabels();
        }

        private void ToggleInstantSubtitles()
        {
            currentInstantSubtitles = !currentInstantSubtitles;
            SettingsStore.SetInstantSubtitles(currentInstantSubtitles);
            ApplySubtitlePreferences();
            RefreshToggleVisuals();
            PlayMenuTick(0.32f, currentInstantSubtitles ? 1.08f : 0.92f);
        }

        private void OnSensitivitySliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentSensitivity = Mathf.Clamp(val, 0.25f, 3.0f);
            SettingsStore.SetSensitivity(currentSensitivity);
            ApplyPlayerPreferences();
            RefreshValueLabels();
        }

        private void ToggleInvertY()
        {
            currentInvertY = !currentInvertY;
            SettingsStore.SetInvertY(currentInvertY);
            ApplyPlayerPreferences();
            RefreshToggleVisuals();
            PlayMenuTick(0.32f, currentInvertY ? 1.08f : 0.92f);
        }

        private void OnFovSliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentFov = Mathf.Clamp(Mathf.Round(val), 50f, 85f);
            SettingsStore.SetFov(currentFov);
            ApplyPlayerPreferences(previewCameraFovWhilePaused: true);
            RefreshValueLabels();
        }

        private void OnHeadbobSliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentHeadbobScale = Mathf.Clamp(val, 0f, 1.5f);
            SettingsStore.SetHeadbobScale(currentHeadbobScale);
            ApplyPlayerPreferences();
            RefreshValueLabels();
        }

        private void SelectQualityTier(int tier)
        {
            currentQualityTier = Mathf.Clamp(tier, 0, 3);
            SettingsStore.SetQualityTier(currentQualityTier);
            ApplyQualitySetting();
            RefreshQualityVisuals();
            PlayMenuTick(0.35f, 1.05f);
        }

        private void SelectAntiAliasingMode(int mode)
        {
            currentAntiAliasing = Mathf.Clamp(mode, 0, 2);
            SettingsStore.SetAntiAliasing(currentAntiAliasing);
            ApplyAntiAliasingSetting();
            RefreshAntiAliasingVisuals();
            PlayMenuTick(0.35f, 1.05f);
        }

        private void CycleResolution(int delta)
        {
            if (availableResolutions.Count == 0)
            {
                BuildDynamicResolutionOptions();
            }
            if (availableResolutions.Count == 0)
                return;

            if (currentResolutionIndex < 0 || currentResolutionIndex >= availableResolutions.Count)
            {
                currentResolutionIndex = 0;
            }
            else
            {
                currentResolutionIndex = (currentResolutionIndex + delta + availableResolutions.Count) % availableResolutions.Count;
            }

            ResolutionOption opt = availableResolutions[currentResolutionIndex];
            hasCustomResolutionSelection = true;
            currentResWidth = opt.width;
            currentResHeight = opt.height;
            SettingsStore.SetCustomResolution(currentResWidth, currentResHeight);

            ApplyResolutionSetting(explicitUserChoice: true);
            RefreshResolutionVisuals();
            PlayMenuTick(0.35f, 1.04f);
        }

        private void ToggleDisplayMode()
        {
            currentDisplayMode = currentDisplayMode == 0 ? 1 : 0;
            SettingsStore.SetDisplayMode(currentDisplayMode);
            ApplyResolutionSetting(explicitUserChoice: true);
            RefreshDisplayModeVisuals();
            PlayMenuTick(0.35f, currentDisplayMode == 0 ? 1.06f : 0.94f);
        }

        private void ToggleBrightShadows()
        {
            currentBrightShadows = !currentBrightShadows;
            SettingsStore.SetBrightShadows(currentBrightShadows);
            ApplyBrightShadowsSetting();
            RefreshBrightShadowsVisuals();
            PlayMenuTick(0.35f, currentBrightShadows ? 1.08f : 0.92f);
        }

        private void ToggleVSync()
        {
            currentVSyncEnabled = !currentVSyncEnabled;
            SettingsStore.SetVSyncEnabled(currentVSyncEnabled);
            ApplyVSyncOrFrameRateCap();
            RefreshVSyncVisuals();
            PlayMenuTick(0.35f, currentVSyncEnabled ? 1.08f : 0.92f);
        }

        private void ResetToDefaults()
        {
            currentVolume = DefaultVolume;
            currentBrightness = Mathf.Clamp(DefaultBrightness, 0f, MaxBrightness);
            currentQualityTier = DefaultQualityTier;
            currentResolutionPreset = DefaultResolutionPreset;
            hasCustomResolutionSelection = false;
            currentResWidth = 0;
            currentResHeight = 0;
            currentDisplayMode = DefaultDisplayMode;
            currentBrightShadows = DefaultBrightShadows;
            currentVSyncEnabled = DefaultVSyncEnabled;
            currentAntiAliasing = DefaultAntiAliasing;

            currentSensitivity = DefaultSensitivity;
            currentInvertY = DefaultInvertY;
            currentFov = DefaultFov;
            currentHeadbobScale = DefaultHeadbobScale;
            currentSubtitleScale = DefaultSubtitleScale;
            currentInstantSubtitles = DefaultInstantSubtitles;
            currentReducedFlashing = DefaultReducedFlashing;
            currentVoiceTVBusVolume = DefaultBusGain;
            currentAmbienceSfxBusVolume = DefaultBusGain;
            currentHorrorStingersBusVolume = DefaultBusGain;
            currentCrouchToggle = DefaultCrouchToggle;
            currentSprintToggle = DefaultSprintToggle;
            currentZoomToggle = DefaultZoomToggle;
            currentLanguage = SettingsStore.DefaultLanguage;

            SettingsStore.SetVolume(currentVolume);
            SettingsStore.SetBrightness(currentBrightness);
            SettingsStore.SetQualityTier(currentQualityTier);
            SettingsStore.SetResolutionPreset(currentResolutionPreset);
            SettingsStore.ClearCustomResolution();
            SettingsStore.SetDisplayMode(currentDisplayMode);
            SettingsStore.SetBrightShadows(currentBrightShadows);
            SettingsStore.SetVSyncEnabled(currentVSyncEnabled);
            SettingsStore.SetAntiAliasing(currentAntiAliasing);

            SettingsStore.SetSensitivity(currentSensitivity);
            SettingsStore.SetInvertY(currentInvertY);
            SettingsStore.SetFov(currentFov);
            SettingsStore.SetHeadbobScale(currentHeadbobScale);
            SettingsStore.SetSubtitleScale(currentSubtitleScale);
            SettingsStore.SetInstantSubtitles(currentInstantSubtitles);
            SettingsStore.SetReducedFlashing(currentReducedFlashing);
            SettingsStore.SetVoiceTVBusVolume(currentVoiceTVBusVolume);
            SettingsStore.SetAmbienceSfxBusVolume(currentAmbienceSfxBusVolume);
            SettingsStore.SetHorrorStingersBusVolume(currentHorrorStingersBusVolume);
            SettingsStore.SetCrouchToggle(currentCrouchToggle);
            SettingsStore.SetSprintToggle(currentSprintToggle);
            SettingsStore.SetZoomToggle(currentZoomToggle);
            InputFacade.ResetAllBindingsToDefault(saveToSettings: false);
            LocalizationService.SetLanguage(currentLanguage, savePrefs: true);
            SettingsStore.Save();

            SyncResolutionIndexWithCurrentTarget();
            SyncControlsFromCurrentValues();
            ApplyResolutionSetting(explicitUserChoice: true);
            ApplyAllSettingsImmediate(playAudioTick: true, savePrefs: false);
        }

        public void ApplyAllSettingsImmediate(bool playAudioTick, bool savePrefs)
        {
            ApplyAudioSetting(playAudioTick);
            ApplyBrightnessSetting(refreshReflectionProbes: false);
            ApplyBrightShadowsSetting();
            ApplyResolutionSetting(explicitUserChoice: false);
            ApplyQualitySetting();
            ApplyPlayerPreferences(previewCameraFovWhilePaused: isSettingsOpen);
            ApplySubtitlePreferences();
            RefreshValueLabels();
            RefreshQualityVisuals();
            RefreshAntiAliasingVisuals();
            RefreshResolutionVisuals();
            RefreshDisplayModeVisuals();
            RefreshBrightShadowsVisuals();
            RefreshVSyncVisuals();
            RefreshToggleVisuals();

            if (savePrefs)
            {
                SettingsStore.SetVolume(currentVolume);
                SettingsStore.SetBrightness(currentBrightness);
                SettingsStore.SetQualityTier(currentQualityTier);
                SettingsStore.SetResolutionPreset(currentResolutionPreset);
                SettingsStore.SetDisplayMode(currentDisplayMode);
                SettingsStore.SetBrightShadows(currentBrightShadows);
                SettingsStore.SetVSyncEnabled(currentVSyncEnabled);
                SettingsStore.SetAntiAliasing(currentAntiAliasing);
                SettingsStore.SetSensitivity(currentSensitivity);
                SettingsStore.SetInvertY(currentInvertY);
                SettingsStore.SetFov(currentFov);
                SettingsStore.SetHeadbobScale(currentHeadbobScale);
                SettingsStore.SetSubtitleScale(currentSubtitleScale);
                SettingsStore.SetInstantSubtitles(currentInstantSubtitles);
                SettingsStore.SetReducedFlashing(currentReducedFlashing);
                SettingsStore.SetVoiceTVBusVolume(currentVoiceTVBusVolume);
                SettingsStore.SetAmbienceSfxBusVolume(currentAmbienceSfxBusVolume);
                SettingsStore.SetHorrorStingersBusVolume(currentHorrorStingersBusVolume);
                SettingsStore.SetCrouchToggle(currentCrouchToggle);
                SettingsStore.SetSprintToggle(currentSprintToggle);
                SettingsStore.SetZoomToggle(currentZoomToggle);
                SettingsStore.SetLanguage(currentLanguage);
                SettingsStore.Save();
            }
        }

        private void ApplyPlayerPreferences(bool previewCameraFovWhilePaused = false)
        {
            if (cachedPlayer == null)
            {
                cachedPlayer = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
            }
            if (cachedPlayer != null)
            {
                cachedPlayer.SetRuntimePreferences(currentSensitivity, currentInvertY, currentFov, currentHeadbobScale);
            }

            if (previewCameraFovWhilePaused && isSettingsOpen && !MainMenuUI.IsMainMenuOpen)
            {
                Camera mainCam = GetMainCamera();
                if (mainCam != null)
                {
                    mainCam.fieldOfView = currentFov;
                }
            }
        }

        private void ApplySubtitlePreferences()
        {
            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.SetSubtitlePreferences(currentSubtitleScale, currentInstantSubtitles);
            }
        }

        private void ApplyAudioSetting(bool playTick)
        {
            AudioListener.volume = currentVolume;
            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.ApplyGroupedBusVolumes(
                    currentVoiceTVBusVolume,
                    currentAmbienceSfxBusVolume,
                    currentHorrorStingersBusVolume);
                Canal420AudioManager.Instance.SetUserMasterVolume(currentVolume, playFeedbackTick: playTick);
            }
        }

        private void ApplyBrightnessSetting(bool refreshReflectionProbes = true)
        {
            if (SanityEffects.Instance != null)
            {
                SanityEffects.Instance.SetUserBrightnessNormalized(currentBrightness, applyImmediately: true);
            }

            if (DayManager.Instance != null)
            {
                if (refreshReflectionProbes)
                {
                    DayManager.Instance.SetUserBrightnessNormalized(currentBrightness);
                }
                else
                {
                    DayManager.Instance.SetUserBrightnessNormalizedDeferredProbes(currentBrightness);
                }
            }
        }

        private void ScheduleDeferredBrightnessProbeRefresh()
        {
            if (!isActiveAndEnabled) return;
            if (deferredProbeRefreshCoroutine != null)
            {
                StopCoroutine(deferredProbeRefreshCoroutine);
            }
            deferredProbeRefreshCoroutine = StartCoroutine(DeferredBrightnessProbeRefreshCoroutine());
        }

        private static readonly WaitForSecondsRealtime DeferredProbeRefreshWait = new WaitForSecondsRealtime(0.16f);
        private Camera cachedMainCamera;

        private Camera GetMainCamera()
        {
            if (cachedMainCamera == null || !cachedMainCamera.isActiveAndEnabled)
            {
                cachedMainCamera = Camera.main;
            }
            return cachedMainCamera;
        }

        private System.Collections.IEnumerator DeferredBrightnessProbeRefreshCoroutine()
        {
            yield return DeferredProbeRefreshWait;
            deferredProbeRefreshCoroutine = null;
            FlushPendingBrightnessProbeRefresh();
        }

        private void FlushPendingBrightnessProbeRefresh()
        {
            if (deferredProbeRefreshCoroutine != null)
            {
                StopCoroutine(deferredProbeRefreshCoroutine);
                deferredProbeRefreshCoroutine = null;
            }
            if (!pendingProbeRefreshOnBrightnessDrag) return;
            pendingProbeRefreshOnBrightnessDrag = false;
            if (DayManager.Instance != null)
            {
                DayManager.Instance.RefreshInteriorReflectionProbes();
            }
        }

        private void CancelPendingBrightnessProbeRefresh()
        {
            if (deferredProbeRefreshCoroutine != null)
            {
                StopCoroutine(deferredProbeRefreshCoroutine);
                deferredProbeRefreshCoroutine = null;
            }
            pendingProbeRefreshOnBrightnessDrag = false;
        }

        private void ApplyBrightShadowsSetting()
        {
            if (SanityEffects.Instance != null)
            {
                SanityEffects.Instance.SetBrightShadowsEnabled(currentBrightShadows, applyImmediately: true);
            }

            if (DayManager.Instance != null)
            {
                DayManager.Instance.SetBrightShadowsEnabled(currentBrightShadows);
            }
        }

        private void ApplyQualitySetting()
        {
            UniversalRenderPipelineAsset urp = EnsureRuntimeUrpPipelineClone();
            Camera mainCam = GetMainCamera();
            UniversalAdditionalCameraData camData = mainCam != null ? mainCam.GetComponent<UniversalAdditionalCameraData>() : null;

            switch (currentQualityTier)
            {
                case 0:
                    if (urp != null)
                    {
                        urp.renderScale = 0.80f;
                        urp.msaaSampleCount = 1;
                        urp.shadowDistance = 12f;
                        urp.additionalLightsShadowmapResolution = 2048;
                    }
                    ApplyVSyncOrFrameRateCap();
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    QualitySettings.realtimeReflectionProbes = true;
                    if (camData != null)
                    {
                        camData.dithering = true;
                        camData.SetRenderer(Canal420AssetPaths.RendererIndexNoSsao);
                    }
                    if (SanityEffects.Instance != null) SanityEffects.Instance.SetFilmGrainQualityScale(0f);
                    if (DayManager.Instance != null) DayManager.Instance.ApplyShadowQualityToInteriorLights(enableSoftShadows: false, qualityTier: 0);
                    break;

                case 1:
                    if (urp != null)
                    {
                        urp.renderScale = 0.92f;
                        urp.msaaSampleCount = 1;
                        urp.shadowDistance = 14f;
                        urp.additionalLightsShadowmapResolution = 2048;
                    }
                    ApplyVSyncOrFrameRateCap();
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    QualitySettings.realtimeReflectionProbes = true;
                    if (camData != null)
                    {
                        camData.dithering = true;
                        camData.SetRenderer(Canal420AssetPaths.RendererIndexHalfSsao);
                    }
                    if (SanityEffects.Instance != null) SanityEffects.Instance.SetFilmGrainQualityScale(0.75f);
                    if (DayManager.Instance != null) DayManager.Instance.ApplyShadowQualityToInteriorLights(enableSoftShadows: true, qualityTier: 1);
                    break;

                case 2:
                    if (urp != null)
                    {
                        urp.renderScale = 1.00f;
                        urp.msaaSampleCount = 1;
                        urp.shadowDistance = 16f;
                        urp.additionalLightsShadowmapResolution = 4096;
                    }
                    ApplyVSyncOrFrameRateCap();
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    QualitySettings.realtimeReflectionProbes = true;
                    if (camData != null)
                    {
                        camData.dithering = true;
                        camData.SetRenderer(Canal420AssetPaths.RendererIndexDefault);
                    }
                    if (SanityEffects.Instance != null) SanityEffects.Instance.SetFilmGrainQualityScale(1f);
                    if (DayManager.Instance != null) DayManager.Instance.ApplyShadowQualityToInteriorLights(enableSoftShadows: true, qualityTier: 2);
                    break;

                case 3:
                    if (urp != null)
                    {
                        urp.renderScale = 1.00f;
                        urp.msaaSampleCount = 1;
                        urp.shadowDistance = 18f;
                        urp.additionalLightsShadowmapResolution = 4096;
                    }
                    ApplyVSyncOrFrameRateCap();
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    QualitySettings.realtimeReflectionProbes = true;
                    if (camData != null)
                    {
                        camData.dithering = true;
                        camData.SetRenderer(Canal420AssetPaths.RendererIndexDefault);
                    }
                    if (SanityEffects.Instance != null) SanityEffects.Instance.SetFilmGrainQualityScale(1f);
                    if (DayManager.Instance != null) DayManager.Instance.ApplyShadowQualityToInteriorLights(enableSoftShadows: true, qualityTier: 3);
                    break;
            }

            ApplyAntiAliasingSetting();
        }

        private void ApplyAntiAliasingSetting()
        {
            UniversalRenderPipelineAsset urp = EnsureRuntimeUrpPipelineClone();
            if (urp != null)
            {
                // Keep MSAA disabled when post-process AA (FXAA/SMAA) is active or when AA is Desligado (truly AA-free).
                urp.msaaSampleCount = 1;
            }

            Camera mainCam = GetMainCamera();
            UniversalAdditionalCameraData camData = mainCam != null ? mainCam.GetComponent<UniversalAdditionalCameraData>() : null;
            if (camData == null)
                return;

            switch (currentAntiAliasing)
            {
                case 0:
                    camData.antialiasing = AntialiasingMode.None;
                    break;
                case 1:
                    camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                    break;
                default:
                    camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                    camData.antialiasingQuality = AntialiasingQuality.High;
                    break;
            }
        }

        private void ApplyVSyncOrFrameRateCap()
        {
            QualitySettings.vSyncCount = currentVSyncEnabled ? 1 : 0;
            Application.targetFrameRate = -1;
        }

        private void BuildDynamicResolutionOptions()
        {
            availableResolutions.Clear();
            var seen = new HashSet<long>();
            Resolution[] supported = Screen.resolutions;

            if (supported != null && supported.Length > 0)
            {
                for (int i = 0; i < supported.Length; i++)
                {
                    Resolution r = supported[i];
                    if (r.width < 1024 || r.height < 576)
                        continue;

                    long key = ((long)r.width << 32) | (uint)r.height;
                    if (seen.Add(key))
                    {
                        availableResolutions.Add(new ResolutionOption
                        {
                            width = r.width,
                            height = r.height,
                            label = $"{r.width}×{r.height}"
                        });
                    }
                }
            }

            if (availableResolutions.Count == 0)
            {
                ResolveTargetResolution(0, out int w0, out int h0);
                AddResolutionOptionUnique(seen, w0, h0);
                AddResolutionOptionUnique(seen, 2560, 1440);
                AddResolutionOptionUnique(seen, 1920, 1080);
                AddResolutionOptionUnique(seen, 1280, 720);
            }

            availableResolutions.Sort((a, b) =>
            {
                long pa = (long)a.width * a.height;
                long pb = (long)b.width * b.height;
                int cmp = pb.CompareTo(pa);
                return cmp != 0 ? cmp : b.width.CompareTo(a.width);
            });
        }

        private void AddResolutionOptionUnique(HashSet<long> seen, int w, int h)
        {
            if (w < 640 || h < 480) return;
            long key = ((long)w << 32) | (uint)h;
            if (seen.Add(key))
            {
                availableResolutions.Add(new ResolutionOption
                {
                    width = w,
                    height = h,
                    label = $"{w}×{h}"
                });
            }
        }

        private void SyncResolutionIndexWithCurrentTarget()
        {
            int targetW;
            int targetH;
            if (hasCustomResolutionSelection && currentResWidth >= 640 && currentResHeight >= 480)
            {
                targetW = currentResWidth;
                targetH = currentResHeight;
            }
            else
            {
                ResolveTargetResolution(currentResolutionPreset, out targetW, out targetH);
            }

            currentResolutionIndex = -1;
            for (int i = 0; i < availableResolutions.Count; i++)
            {
                if (availableResolutions[i].width == targetW && availableResolutions[i].height == targetH)
                {
                    currentResolutionIndex = i;
                    break;
                }
            }

            if (currentResolutionIndex < 0 && availableResolutions.Count > 0)
            {
                long targetArea = (long)targetW * targetH;
                long bestDiff = long.MaxValue;
                int bestIdx = 0;
                for (int i = 0; i < availableResolutions.Count; i++)
                {
                    long area = (long)availableResolutions[i].width * availableResolutions[i].height;
                    long diff = Math.Abs(area - targetArea);
                    if (diff < bestDiff)
                    {
                        bestDiff = diff;
                        bestIdx = i;
                    }
                }
                currentResolutionIndex = bestIdx;
            }
        }

        private void ApplyResolutionSetting(bool explicitUserChoice = false)
        {
#if !UNITY_EDITOR
            int targetW;
            int targetH;
            if (hasCustomResolutionSelection && currentResWidth >= 640 && currentResHeight >= 480)
            {
                targetW = currentResWidth;
                targetH = currentResHeight;
            }
            else
            {
                ResolveTargetResolution(currentResolutionPreset, out targetW, out targetH);
            }

            FullScreenMode targetMode = currentDisplayMode == 1
                ? FullScreenMode.Windowed
                : FullScreenMode.FullScreenWindow;

            if (ShouldCallSetResolution(
                Screen.width,
                Screen.height,
                Screen.fullScreenMode,
                targetW,
                targetH,
                targetMode,
                hasRequestedResolution,
                lastRequestedWidth,
                lastRequestedHeight,
                lastRequestedFullScreenMode,
                explicitUserChoice))
            {
                Screen.SetResolution(targetW, targetH, targetMode);
            }

            if (targetW >= 640 && targetH >= 480)
            {
                hasRequestedResolution = true;
                lastRequestedWidth = targetW;
                lastRequestedHeight = targetH;
                lastRequestedFullScreenMode = targetMode;
            }
#endif
        }

#if !UNITY_EDITOR
        private System.Collections.IEnumerator LogRuntimeVideoConfigCoroutine()
        {
            for (int f = 0; f < 4; f++)
            {
                yield return null;
            }

            int rendW = Display.main != null ? Display.main.renderingWidth : Screen.width;
            int rendH = Display.main != null ? Display.main.renderingHeight : Screen.height;
            string qualityName = QualitySettings.names != null &&
                QualitySettings.GetQualityLevel() >= 0 &&
                QualitySettings.GetQualityLevel() < QualitySettings.names.Length
                ? QualitySettings.names[QualitySettings.GetQualityLevel()]
                : QualitySettings.GetQualityLevel().ToString();
            var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset
                ?? GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            string urpSummary = urp != null
                ? $"renderScale={urp.renderScale:F2} msaa={urp.msaaSampleCount} shadowDist={urp.shadowDistance:F0} addShadow={urp.additionalLightsShadowmapResolution}"
                : "urp=null";

            Debug.Log(
                $"[Canal 420] Video: Screen={Screen.width}x{Screen.height} CurRes={Screen.currentResolution.width}x{Screen.currentResolution.height} " +
                $"Rend={rendW}x{rendH} Mode={Screen.fullScreenMode} VSync={QualitySettings.vSyncCount} Quality={qualityName} {urpSummary}");
        }
#endif

        public static bool ShouldCallSetResolution(
            int actualWidth,
            int actualHeight,
            FullScreenMode actualMode,
            int targetWidth,
            int targetHeight,
            FullScreenMode targetMode,
            bool hasRequested,
            int lastWidth,
            int lastHeight,
            FullScreenMode lastMode,
            bool explicitUserChoice)
        {
            if (targetWidth < 640 || targetHeight < 480)
                return false;

            if (actualWidth == targetWidth && actualHeight == targetHeight && actualMode == targetMode)
                return false;

            if (!explicitUserChoice &&
                hasRequested &&
                lastWidth == targetWidth &&
                lastHeight == targetHeight &&
                lastMode == targetMode)
            {
                return false;
            }

            return true;
        }

        private static void ResolveTargetResolution(int preset, out int width, out int height)
        {
            int sysW = Display.main != null ? Display.main.systemWidth : 0;
            int sysH = Display.main != null ? Display.main.systemHeight : 0;
            Resolution cur = Screen.currentResolution;
            ResolveTargetResolutionFromCandidates(
                preset,
                Screen.resolutions,
                sysW,
                sysH,
                cur.width,
                cur.height,
                out width,
                out height);
        }

        public static void ResolveTargetResolutionFromCandidates(
            int preset,
            Resolution[] supportedResolutions,
            int sysWidth,
            int sysHeight,
            int currentResWidth,
            int currentResHeight,
            out int width,
            out int height)
        {
            int bestSupportedW = 0;
            int bestSupportedH = 0;
            if (supportedResolutions != null && supportedResolutions.Length > 0)
            {
                long bestPixels = -1;
                double bestRefresh = -1d;
                for (int i = 0; i < supportedResolutions.Length; i++)
                {
                    Resolution r = supportedResolutions[i];
                    if (r.width < 640 || r.height < 480)
                        continue;

                    long pixels = (long)r.width * r.height;
                    double hz = r.refreshRateRatio.value;
                    if (pixels > bestPixels || (pixels == bestPixels && hz > bestRefresh))
                    {
                        bestPixels = pixels;
                        bestRefresh = hz;
                        bestSupportedW = r.width;
                        bestSupportedH = r.height;
                    }
                }
            }

            switch (preset)
            {
                case 0:
                    width = 2560;
                    height = 1664;
                    break;
                case 1:
                    width = 2560;
                    height = 1440;
                    break;
                case 2:
                    width = 1920;
                    height = 1080;
                    break;
                default:
                    width = bestSupportedW;
                    height = bestSupportedH;

                    if (width <= 0 || height <= 0)
                    {
                        width = sysWidth;
                        height = sysHeight;
                    }
                    if (width <= 0 || height <= 0)
                    {
                        width = currentResWidth;
                        height = currentResHeight;
                    }
                    if (width <= 0 || height <= 0)
                    {
                        width = 1920;
                        height = 1080;
                    }
                    return;
            }

            if (bestSupportedW > 0 && bestSupportedH > 0 && (width > bestSupportedW || height > bestSupportedH))
            {
                width = bestSupportedW;
                height = bestSupportedH;
            }
        }

        private UniversalRenderPipelineAsset EnsureRuntimeUrpPipelineClone()
        {
            if (runtimeUrpClone != null)
                return runtimeUrpClone;

            RenderPipelineAsset currentAsset = QualitySettings.renderPipeline != null
                ? QualitySettings.renderPipeline
                : GraphicsSettings.currentRenderPipeline;

            if (currentAsset is UniversalRenderPipelineAsset urpSource)
            {
                originalQualityPipelineAsset = QualitySettings.renderPipeline;
                hasCapturedOriginalPipeline = true;
                runtimeUrpClone = Instantiate(urpSource);
                runtimeUrpClone.name = urpSource.name + "_RuntimeClone";
                QualitySettings.renderPipeline = runtimeUrpClone;
            }

            return runtimeUrpClone;
        }

        private void SyncControlsFromCurrentValues()
        {
            suppressSliderCallbacks = true;
            if (audioSlider != null) audioSlider.value = currentVolume;
            if (voiceTvBusSlider != null) voiceTvBusSlider.value = currentVoiceTVBusVolume;
            if (ambienceSfxBusSlider != null) ambienceSfxBusSlider.value = currentAmbienceSfxBusVolume;
            if (stingersBusSlider != null) stingersBusSlider.value = currentHorrorStingersBusVolume;
            if (brightnessSlider != null) brightnessSlider.value = currentBrightness;
            if (subtitleScaleSlider != null) subtitleScaleSlider.value = currentSubtitleScale;
            if (sensitivitySlider != null) sensitivitySlider.value = currentSensitivity;
            if (fovSlider != null) fovSlider.value = currentFov;
            if (headbobSlider != null) headbobSlider.value = currentHeadbobScale;
            suppressSliderCallbacks = false;

            RefreshValueLabels();
            RefreshQualityVisuals();
            RefreshAntiAliasingVisuals();
            RefreshResolutionVisuals();
            RefreshDisplayModeVisuals();
            RefreshBrightShadowsVisuals();
            RefreshVSyncVisuals();
            RefreshToggleVisuals();
            RefreshKeybindLabels();
            RefreshLocalizedTexts();
        }

        private void RefreshValueLabels()
        {
            if (audioValueText != null)
                audioValueText.text = $"{Mathf.RoundToInt(currentVolume * 100f)}%";

            if (voiceTvBusValueText != null)
                voiceTvBusValueText.text = $"{Mathf.RoundToInt(currentVoiceTVBusVolume * 100f)}%";

            if (ambienceSfxBusValueText != null)
                ambienceSfxBusValueText.text = $"{Mathf.RoundToInt(currentAmbienceSfxBusVolume * 100f)}%";

            if (stingersBusValueText != null)
                stingersBusValueText.text = $"{Mathf.RoundToInt(currentHorrorStingersBusVolume * 100f)}%";

            if (brightnessValueText != null)
                brightnessValueText.text = $"{Mathf.RoundToInt(currentBrightness * 100f)}%";

            if (subtitleScaleValueText != null)
                subtitleScaleValueText.text = $"{Mathf.RoundToInt(currentSubtitleScale * 100f)}%";

            if (sensitivityValueText != null)
                sensitivityValueText.text = $"{currentSensitivity:F2}x";

            if (fovValueText != null)
                fovValueText.text = $"{Mathf.RoundToInt(currentFov)}°";

            if (headbobValueText != null)
                headbobValueText.text = currentHeadbobScale <= 0.02f ? LocalizationService.Get("common.off", "Desligado") : $"{Mathf.RoundToInt(currentHeadbobScale * 100f)}%";
        }

        private void RefreshQualityVisuals()
        {
            for (int i = 0; i < 4; i++)
            {
                bool active = (i == currentQualityTier);
                if (qualityButtons[i] != null)
                {
                    RetroUIStyle.SetSelectableStateColors(
                        qualityButtons[i],
                        active ? RetroUIStyle.ButtonActiveBg : RetroUIStyle.ButtonIdleBg,
                        active ? new Color(0.245f, 0.218f, 0.176f, 0.98f) : RetroUIStyle.ButtonHoverBg,
                        RetroUIStyle.ButtonPressedBg
                    );
                }

                if (qualityButtonBorders[i] != null)
                    qualityButtonBorders[i].color = active ? RetroUIStyle.BorderAccent : RetroUIStyle.HairlineSlate;

                if (qualityButtonTexts[i] != null)
                {
                    qualityButtonTexts[i].color = active ? RetroUIStyle.OffWhiteText : RetroUIStyle.MutedSlateText;
                    qualityButtonTexts[i].fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
                }
            }
        }

        private void RefreshAntiAliasingVisuals()
        {
            for (int i = 0; i < 3; i++)
            {
                bool active = (i == currentAntiAliasing);
                if (aaButtons[i] != null)
                {
                    RetroUIStyle.SetSelectableStateColors(
                        aaButtons[i],
                        active ? RetroUIStyle.ButtonActiveBg : RetroUIStyle.ButtonIdleBg,
                        active ? new Color(0.245f, 0.218f, 0.176f, 0.98f) : RetroUIStyle.ButtonHoverBg,
                        RetroUIStyle.ButtonPressedBg
                    );
                }

                if (aaButtonBorders[i] != null)
                    aaButtonBorders[i].color = active ? RetroUIStyle.BorderAccent : RetroUIStyle.HairlineSlate;

                if (aaButtonTexts[i] != null)
                {
                    aaButtonTexts[i].color = active ? RetroUIStyle.OffWhiteText : RetroUIStyle.MutedSlateText;
                    aaButtonTexts[i].fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
                }
            }
        }

        private void RefreshResolutionVisuals()
        {
            if (resolutionCurrentText == null)
                return;

            if (hasCustomResolutionSelection && currentResWidth >= 640 && currentResHeight >= 480)
            {
                resolutionCurrentText.text = $"{currentResWidth}×{currentResHeight}";
            }
            else if (currentResolutionIndex >= 0 && currentResolutionIndex < availableResolutions.Count)
            {
                resolutionCurrentText.text = availableResolutions[currentResolutionIndex].label;
            }
            else
            {
                ResolveTargetResolution(currentResolutionPreset, out int w, out int h);
                resolutionCurrentText.text = $"{w}×{h}";
            }
        }

        private void RefreshDisplayModeVisuals()
        {
            bool isFullscreen = currentDisplayMode == 0;
            string label = isFullscreen
                ? LocalizationService.Get("settings.display.fullscreen", "Tela cheia")
                : LocalizationService.Get("settings.display.windowed", "Janela");
            ApplyToggleButtonStyle(displayModeButton, displayModeButtonBorder, displayModeButtonText, isFullscreen, label);
        }

        private void RefreshBrightShadowsVisuals()
        {
            string onLabel = LocalizationService.Get("common.on", "Ligado");
            string offLabel = LocalizationService.Get("common.off", "Desligado");
            ApplyToggleButtonStyle(brightShadowsButton, brightShadowsButtonBorder, brightShadowsButtonText, currentBrightShadows, currentBrightShadows ? onLabel : offLabel);
        }

        private void RefreshVSyncVisuals()
        {
            string onLabel = LocalizationService.Get("common.on", "Ligado");
            string offLabel = LocalizationService.Get("common.off", "Desligado");
            ApplyToggleButtonStyle(vSyncButton, vSyncButtonBorder, vSyncButtonText, currentVSyncEnabled, currentVSyncEnabled ? onLabel : offLabel);
        }

        private void RefreshToggleVisuals()
        {
            string onLabel = LocalizationService.Get("common.on", "Ligado");
            string offLabel = LocalizationService.Get("common.off", "Desligado");
            string toggleLabel = LocalizationService.Get("settings.controls.mode_toggle", "Alternar");
            string holdLabel = LocalizationService.Get("settings.controls.mode_hold", "Segurar");

            ApplyToggleButtonStyle(instantSubtitlesButton, instantSubtitlesButtonBorder, instantSubtitlesButtonText, currentInstantSubtitles, currentInstantSubtitles ? onLabel : offLabel);
            ApplyToggleButtonStyle(invertYButton, invertYButtonBorder, invertYButtonText, currentInvertY, currentInvertY ? onLabel : offLabel);
            ApplyToggleButtonStyle(reducedFlashingButton, reducedFlashingButtonBorder, reducedFlashingButtonText, currentReducedFlashing, currentReducedFlashing ? onLabel : offLabel);

            if (crouchModeButtonText != null)
            {
                crouchModeButtonText.text = (LocalizationService.Get("settings.controls.crouch_mode", "Agachar (Modo)") + ": " + (currentCrouchToggle ? toggleLabel : holdLabel));
            }
            if (sprintModeButtonText != null)
            {
                sprintModeButtonText.text = (LocalizationService.Get("settings.controls.sprint_mode", "Correr (Modo)") + ": " + (currentSprintToggle ? toggleLabel : holdLabel));
            }
            if (zoomModeButtonText != null)
            {
                zoomModeButtonText.text = (LocalizationService.Get("settings.controls.zoom_mode", "Aproximar olhar (Modo)") + ": " + (currentZoomToggle ? toggleLabel : holdLabel));
            }

            if (languageToggleButton != null)
            {
                bool isEn = string.Equals(currentLanguage, LocalizationService.EnUs, StringComparison.OrdinalIgnoreCase);
                string langLabel = isEn
                    ? LocalizationService.Get("settings.game.lang_enus", "English (US)")
                    : LocalizationService.Get("settings.game.lang_ptbr", "Português (BR)");
                ApplyToggleButtonStyle(languageToggleButton, languageToggleButtonBorder, languageToggleButtonText, isEn, langLabel);
            }
        }

        private void RefreshKeybindLabels()
        {
            for (int i = 0; i < InputFacade.RebindableVerbs.Length; i++)
            {
                GameVerb v = InputFacade.RebindableVerbs[i];
                if (keybindChipTexts.TryGetValue(v, out Text chipTxt) && chipTxt != null)
                {
                    chipTxt.text = InputFacade.GetBindingDisplayString(v);
                    chipTxt.color = InputFacade.HasCustomOverride(v) ? RetroUIStyle.AmberHighlight : RetroUIStyle.OffWhiteText;
                }
            }
        }

        private void RefreshLocalizedTexts()
        {
            if (sidebarTitleText != null)
                sidebarTitleText.text = LocalizationService.Get("settings.title", "OPÇÕES");
            if (resetDefaultsBtnText != null)
                resetDefaultsBtnText.text = LocalizationService.Get("settings.reset_defaults", "Restaurar padrão");
            if (closeResumeBtnText != null)
                closeResumeBtnText.text = MainMenuUI.IsAnyOpen
                    ? LocalizationService.Get("settings.back", "VOLTAR")
                    : LocalizationService.Get("settings.resume", "RETOMAR");

            for (int i = 0; i < tabButtonTexts.Length; i++)
            {
                if (tabButtonTexts[i] != null)
                    tabButtonTexts[i].text = LocalizationService.Get(TabLocKeys[i], TabTitles[i]);
            }
            if (activeSectionTitleText != null)
            {
                activeSectionTitleText.text = LocalizationService.Get(SectionHeaderLocKeys[activeTabIndex], SectionHeaders[activeTabIndex]);
            }
            for (int i = 0; i < qualityButtonTexts.Length; i++)
            {
                if (qualityButtonTexts[i] != null)
                    qualityButtonTexts[i].text = LocalizationService.Get(QualityLocKeys[i], QualityLabels[i]);
            }
            for (int i = 0; i < aaButtonTexts.Length; i++)
            {
                if (aaButtonTexts[i] != null)
                    aaButtonTexts[i].text = LocalizationService.Get(AntiAliasingLocKeys[i], AntiAliasingLabels[i]);
            }
            if (brightnessLabelText != null)
                brightnessLabelText.text = LocalizationService.Get("settings.video.brightness", "Brilho");
            if (qualityLabelText != null)
                qualityLabelText.text = LocalizationService.Get("settings.video.quality", "Qualidade gráfica");
            if (aaLabelText != null)
                aaLabelText.text = LocalizationService.Get("settings.video.aa", "Anti-aliasing");
            if (resolutionLabelText != null)
                resolutionLabelText.text = LocalizationService.Get("settings.video.resolution", "Resolução");
            if (displayModeLabelText != null)
                displayModeLabelText.text = LocalizationService.Get("settings.video.display_mode", "Modo de tela");
            if (vSyncLabelText != null)
                vSyncLabelText.text = LocalizationService.Get("settings.video.vsync", "VSync");
            if (brightShadowsLabelText != null)
                brightShadowsLabelText.text = LocalizationService.Get("settings.video.bright_shadows", "Sombras claras");
            if (brightShadowsHintText != null)
                brightShadowsHintText.text = LocalizationService.Get("settings.video.bright_shadows_hint", "Clareia áreas escuras sem alterar a iluminação.");
            if (reducedFlashingLabelText != null)
                reducedFlashingLabelText.text = LocalizationService.Get("settings.video.reduced_flashing", "Reduzir flashes");
            if (reducedFlashingHintText != null)
                reducedFlashingHintText.text = LocalizationService.Get("settings.video.reduced_flashing_hint", "Suaviza flashes subliminares, estática CRT e oscilações de luz.");

            if (audioMasterLabelText != null)
                audioMasterLabelText.text = LocalizationService.Get("settings.audio.master", "Volume geral (Master)");
            if (voiceTvBusLabelText != null)
                voiceTvBusLabelText.text = LocalizationService.Get("settings.audio.voice_tv", "Voz / TV");
            if (ambienceSfxBusLabelText != null)
                ambienceSfxBusLabelText.text = LocalizationService.Get("settings.audio.ambience_sfx", "Ambiente / Efeitos");
            if (stingersBusLabelText != null)
                stingersBusLabelText.text = LocalizationService.Get("settings.audio.stingers", "Tensão / Stingers");
            if (subScaleLabelText != null)
                subScaleLabelText.text = LocalizationService.Get("settings.audio.sub_scale", "Tamanho da legenda");
            if (instantSubtitlesLabelText != null)
                instantSubtitlesLabelText.text = LocalizationService.Get("settings.audio.instant_subs", "Legendas instantâneas");
            if (instantSubtitlesHintText != null)
                instantSubtitlesHintText.text = LocalizationService.Get("settings.audio.instant_subs_hint", "Exibe o texto completo sem animação de digitação.");

            if (sensitivityLabelText != null)
                sensitivityLabelText.text = LocalizationService.Get("settings.controls.sensitivity", "Sensibilidade");
            if (fovLabelText != null)
                fovLabelText.text = LocalizationService.Get("settings.controls.fov", "Campo de visão");
            if (headbobLabelText != null)
                headbobLabelText.text = LocalizationService.Get("settings.controls.headbob", "Balanço de câmera");
            if (invertYLabelText != null)
                invertYLabelText.text = LocalizationService.Get("settings.controls.invert_y", "Inverter eixo Y");

            if (controlsMapHeaderText != null)
                controlsMapHeaderText.text = LocalizationService.Get("settings.controls.shortcuts_header", "ATALHOS (CLIQUE PARA REDEFINIR)");
            if (resetBindsButtonText != null)
                resetBindsButtonText.text = LocalizationService.Get("settings.controls.reset_binds", "Redefinir atalhos");
            if (languageLabelText != null)
                languageLabelText.text = LocalizationService.Get("settings.game.language", "Idioma");
            if (restartGameBtnText != null)
                restartGameBtnText.text = LocalizationService.Get("settings.game.restart", "Reiniciar do Dia 1");
            if (returnToMenuBtnText != null)
                returnToMenuBtnText.text = LocalizationService.Get("settings.game.return_menu", "Voltar ao menu principal");
            if (quitGameBtnText != null)
                quitGameBtnText.text = LocalizationService.Get("settings.game.quit", "Sair do jogo");
            if (gameSessionHintText != null)
            {
                gameSessionHintText.text = MainMenuUI.IsMainMenuOpen
                    ? LocalizationService.Get("settings.game.hint_menu", "Preferências salvas automaticamente.")
                    : LocalizationService.Get("settings.game.hint_gameplay", "Reiniciar recomeça a partir do Dia 1.");
            }

            foreach (var kv in keybindActionTexts)
            {
                if (kv.Value != null)
                    kv.Value.text = GetLocalizedVerbLabel(kv.Key);
            }
        }

        private static string GetLocalizedVerbLabel(GameVerb verb)
        {
            switch (verb)
            {
                case GameVerb.Move: return LocalizationService.Get("verb.move", "Mover");
                case GameVerb.Interact: return LocalizationService.Get("verb.interact", "Interagir");
                case GameVerb.Crouch: return LocalizationService.Get("verb.crouch", "Agachar");
                case GameVerb.Sprint: return LocalizationService.Get("verb.sprint", "Correr");
                case GameVerb.Zoom: return LocalizationService.Get("verb.zoom", "Aproximar olhar");
                case GameVerb.Flashlight: return LocalizationService.Get("verb.flashlight", "Lanterna");
                case GameVerb.FocusFlashlight: return LocalizationService.Get("verb.focus_flashlight", "Foco da lanterna");
                case GameVerb.ObjectiveHUD: return LocalizationService.Get("verb.objective", "Objetivo");
                case GameVerb.Journal: return LocalizationService.Get("verb.journal", "Anotações");
                case GameVerb.Inventory: return LocalizationService.Get("verb.inventory", "Itens");
                case GameVerb.Pause: return LocalizationService.Get("verb.pause", "Pausa e opções");
                default: return verb.ToString();
            }
        }

        private static void ApplyToggleButtonStyle(Button btn, Image border, Text txt, bool isOn, string label)
        {
            if (btn != null)
            {
                RetroUIStyle.SetSelectableStateColors(
                    btn,
                    isOn ? RetroUIStyle.ButtonActiveBg : RetroUIStyle.ButtonIdleBg,
                    isOn ? new Color(0.245f, 0.218f, 0.176f, 0.98f) : RetroUIStyle.ButtonHoverBg,
                    RetroUIStyle.ButtonPressedBg
                );
            }
            if (border != null)
            {
                border.color = isOn ? RetroUIStyle.BorderAccent : RetroUIStyle.HairlineSlate;
            }
            if (txt != null)
            {
                txt.text = label;
                txt.color = isOn ? RetroUIStyle.OffWhiteText : RetroUIStyle.MutedSlateText;
                txt.fontStyle = isOn ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        private static void EnsureEventSystemExists()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
                return;

            GameObject esObj = new GameObject("EventSystem_Auto");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildUIIfNeeded()
        {
            if (canvasRoot != null) return;

            uiFont = RetroUIStyle.GetLegacyFont();

            canvasRoot = new GameObject("HUD_Configuracoes_Auto");
#if UNITY_EDITOR
            // O preview de teste pertence ao host efêmero e nunca à cena salva.
            if (!Application.isPlaying)
            {
                canvasRoot.hideFlags = HideFlags.DontSaveInEditor;
                canvasRoot.transform.SetParent(transform, false);
            }
#endif
            RetroUIStyle.ConfigureOverlayCanvas(canvasRoot, sortingOrder: 140, addRaycaster: true);

            BuildSettingsModal();
            SyncControlsFromCurrentValues();
        }

        private void BuildSettingsModal()
        {
            modalOverlayObj = new GameObject("Modal_Configuracoes_Overlay");
            modalOverlayObj.transform.SetParent(canvasRoot.transform, false);
            RectTransform overlayRect = modalOverlayObj.AddComponent<RectTransform>();
            StretchFull(overlayRect, 0f, 0f, 0f, 0f);

            Image dimBg = modalOverlayObj.AddComponent<Image>();
            dimBg.color = RetroUIStyle.ObsidianBackdrop;
            Button backdropCloseBtn = modalOverlayObj.AddComponent<Button>();
            backdropCloseBtn.transition = Selectable.Transition.None;
            backdropCloseBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            backdropCloseBtn.onClick.AddListener(() => CloseSettingsMenu(restorePlayerState: true));

            modalCanvasGroup = modalOverlayObj.AddComponent<CanvasGroup>();

            const float cardW = 1040f;
            const float cardH = 740f;
            const float sidebarW = 248f;
            const float contentPad = 40f;
            float contentW = cardW - sidebarW - (contentPad * 2f);

            GameObject cardObj = new GameObject("Settings_Card_Body");
            cardObj.transform.SetParent(modalOverlayObj.transform, false);
            Image cardBg = RetroUIStyle.ApplyPanelSurface(cardObj, RetroUIStyle.ObsidianPanel, RetroUIStyle.HairlineSlate);

            modalCardRect = cardBg.rectTransform;
            modalCardRect.anchorMin = new Vector2(0.5f, 0.5f);
            modalCardRect.anchorMax = new Vector2(0.5f, 0.5f);
            modalCardRect.pivot = new Vector2(0.5f, 0.5f);
            modalCardRect.anchoredPosition = Vector2.zero;
            modalCardRect.sizeDelta = new Vector2(cardW, cardH);

            Button swallowClick = cardObj.AddComponent<Button>();
            swallowClick.transition = Selectable.Transition.None;
            swallowClick.navigation = new Navigation { mode = Navigation.Mode.None };

            // Left Sidebar Rail
            GameObject sidebarObj = new GameObject("Settings_Sidebar");
            sidebarObj.transform.SetParent(cardObj.transform, false);
            Image sidebarBg = sidebarObj.AddComponent<Image>();
            sidebarBg.color = RetroUIStyle.ObsidianSidebar;
            sidebarBg.raycastTarget = false;
            PositionTopBox(sidebarBg.rectTransform, 1f, -1f, sidebarW - 1f, cardH - 2f);

            GameObject railDiv = new GameObject("Sidebar_Divider");
            railDiv.transform.SetParent(cardObj.transform, false);
            Image railDivImg = railDiv.AddComponent<Image>();
            railDivImg.color = RetroUIStyle.DividerLine;
            railDivImg.raycastTarget = false;
            PositionTopBox(railDivImg.rectTransform, sidebarW, -1f, 1f, cardH - 2f);

            sidebarTitleText = CreateLabel(
                sidebarObj.transform,
                "Header_Title",
                LocalizationService.Get("settings.title", "OPÇÕES"),
                RetroUIStyle.TypeHeading,
                FontStyle.Bold,
                RetroUIStyle.OffWhiteText,
                TextAnchor.MiddleLeft
            );
            PositionTopBox(sidebarTitleText.rectTransform, 32f, -34f, sidebarW - 64f, 34f);

            // Sidebar Category Tabs
            for (int i = 0; i < 4; i++)
            {
                int tabIdx = i;
                GameObject tabObj = new GameObject($"Btn_Tab_{i}");
                tabObj.transform.SetParent(sidebarObj.transform, false);
                Image tabBg = tabObj.AddComponent<Image>();
                tabBg.color = Color.white;
                PositionTopBox(tabBg.rectTransform, 0f, -104f - i * 54f, sidebarW - 1f, 48f);

                Button tabBtn = tabObj.AddComponent<Button>();
                tabBtn.navigation = new Navigation { mode = Navigation.Mode.None };
                tabBtn.targetGraphic = tabBg;
                tabBtn.onClick.AddListener(() => SelectTab(tabIdx));

                GameObject barObj = new GameObject("Active_Bar");
                barObj.transform.SetParent(tabObj.transform, false);
                Image barImg = barObj.AddComponent<Image>();
                barImg.color = RetroUIStyle.AmberHighlight;
                barImg.raycastTarget = false;
                RectTransform barRt = barImg.rectTransform;
                barRt.anchorMin = new Vector2(0f, 0.5f);
                barRt.anchorMax = new Vector2(0f, 0.5f);
                barRt.pivot = new Vector2(0f, 0.5f);
                barRt.anchoredPosition = new Vector2(0f, 0f);
                barRt.sizeDelta = new Vector2(3f, 24f);

                Text tabLbl = CreateLabel(
                    tabObj.transform,
                    "Label",
                    TabTitles[i],
                    RetroUIStyle.TypeBody,
                    FontStyle.Normal,
                    RetroUIStyle.MutedSlateText,
                    TextAnchor.MiddleLeft
                );
                StretchFull(tabLbl.rectTransform, 32f, 20f, 0f, 0f);

                tabButtons[i] = tabBtn;
                tabAccentBars[i] = barImg;
                tabButtonTexts[i] = tabLbl;
            }

            // Sidebar Footer Actions
            Button resetDefBtn = CreateActionButton(
                sidebarObj.transform,
                "Btn_ResetDefaults",
                LocalizationService.Get("settings.reset_defaults", "Restaurar padrão"),
                new Vector2(32f, -(cardH - 126f)),
                new Vector2(sidebarW - 64f, 38f),
                RetroUIStyle.ButtonIdleBg,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.MutedSlateText,
                RetroUIStyle.TypeCaption,
                FontStyle.Normal,
                ResetToDefaults
            );
            resetDefaultsBtnText = resetDefBtn.GetComponentInChildren<Text>();

            Button closeResumeBtn = CreateActionButton(
                sidebarObj.transform,
                "Btn_CloseResume",
                "RETOMAR",
                new Vector2(32f, -(cardH - 76f)),
                new Vector2(sidebarW - 64f, 44f),
                RetroUIStyle.ButtonActiveBg,
                RetroUIStyle.BorderAccent,
                RetroUIStyle.OffWhiteText,
                RetroUIStyle.TypeBody,
                FontStyle.Bold,
                () => CloseSettingsMenu(restorePlayerState: true)
            );
            closeResumeBtnText = closeResumeBtn.GetComponentInChildren<Text>();

            // Right Content Pane Header
            activeSectionTitleText = CreateLabel(
                cardObj.transform,
                "Section_Header",
                SectionHeaders[0],
                RetroUIStyle.TypeCaption,
                FontStyle.Bold,
                RetroUIStyle.DimCaptionText,
                TextAnchor.MiddleLeft
            );
            PositionTopBox(activeSectionTitleText.rectTransform, sidebarW + contentPad, -38f, contentW - 48f, 24f);

            Button closeXBtn = CreateActionButton(
                cardObj.transform,
                "Btn_Close_X",
                "×",
                new Vector2(cardW - 60f, -28f),
                new Vector2(36f, 36f),
                new Color(0.918f, 0.902f, 0.863f, 0.004f),
                new Color(0f, 0f, 0f, 0f),
                RetroUIStyle.MutedSlateText,
                22,
                FontStyle.Normal,
                () => CloseSettingsMenu(restorePlayerState: true)
            );
            RetroUIStyle.SetSelectableStateColors(
                closeXBtn,
                new Color(0.918f, 0.902f, 0.863f, 0.004f),
                new Color(0.918f, 0.902f, 0.863f, 0.10f),
                new Color(0.918f, 0.902f, 0.863f, 0.16f)
            );

            // Tab Content Containers
            for (int i = 0; i < 4; i++)
            {
                GameObject tabRoot = new GameObject($"TabPanel_{i}");
                tabRoot.transform.SetParent(cardObj.transform, false);
                RectTransform tr = tabRoot.AddComponent<RectTransform>();
                PositionTopBox(tr, sidebarW + contentPad, -84f, contentW, cardH - 116f);
                tabPanels[i] = tabRoot;
            }

            BuildVideoTab(tabPanels[0].transform, contentW);
            BuildAudioHudTab(tabPanels[1].transform, contentW);
            BuildControlsTab(tabPanels[2].transform, contentW);
            BuildGameTab(tabPanels[3].transform, contentW);

            SelectTab(0, playTick: false);
            modalOverlayObj.SetActive(false);
        }

        private void BuildVideoTab(Transform parent, float w)
        {
            // Brightness
            brightnessLabelText = CreateRowHeader(parent, "Brightness_Label", LocalizationService.Get("settings.video.brightness", "Brilho"), out brightnessValueText, "50%", 0f, w);
            brightnessSlider = CreateStyledSlider(
                parent,
                "Brightness_Slider",
                0f,
                -30f,
                w,
                0f,
                MaxBrightness,
                RetroUIStyle.AmberHighlight,
                OnBrightnessSliderChanged
            );

            // Quality
            qualityLabelText = CreateLabel(parent, "Quality_Label", LocalizationService.Get("settings.video.quality", "Qualidade gráfica"), RetroUIStyle.TypeBody, FontStyle.Normal, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(qualityLabelText.rectTransform, 0f, -84f, w, 24f);

            float qBtnW = (w - 30f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                int tierIndex = i;
                Button qBtn = CreateActionButton(
                    parent,
                    $"Btn_Quality_{QualityLabels[i]}",
                    LocalizationService.Get(QualityLocKeys[i], QualityLabels[i]),
                    new Vector2(i * (qBtnW + 10f), -114f),
                    new Vector2(qBtnW, 38f),
                    RetroUIStyle.ButtonIdleBg,
                    RetroUIStyle.HairlineSlate,
                    RetroUIStyle.MutedSlateText,
                    RetroUIStyle.TypeBody,
                    FontStyle.Normal,
                    () => SelectQualityTier(tierIndex),
                    out Image qBorder
                );
                qualityButtons[i] = qBtn;
                qualityButtonBorders[i] = qBorder;
                qualityButtonTexts[i] = qBtn.GetComponentInChildren<Text>();
            }

            // Anti-Aliasing
            aaLabelText = CreateLabel(parent, "AA_Label", LocalizationService.Get("settings.video.aa", "Anti-aliasing"), RetroUIStyle.TypeBody, FontStyle.Normal, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(aaLabelText.rectTransform, 0f, -176f, w, 24f);

            float aaBtnW = (w - 20f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                int aaMode = i;
                Button aaBtn = CreateActionButton(
                    parent,
                    $"Btn_AA_{i}",
                    LocalizationService.Get(AntiAliasingLocKeys[i], AntiAliasingLabels[i]),
                    new Vector2(i * (aaBtnW + 10f), -206f),
                    new Vector2(aaBtnW, 38f),
                    RetroUIStyle.ButtonIdleBg,
                    RetroUIStyle.HairlineSlate,
                    RetroUIStyle.MutedSlateText,
                    RetroUIStyle.TypeBody,
                    FontStyle.Normal,
                    () => SelectAntiAliasingMode(aaMode),
                    out Image aaBorder
                );
                aaButtons[i] = aaBtn;
                aaButtonBorders[i] = aaBorder;
                aaButtonTexts[i] = aaBtn.GetComponentInChildren<Text>();
            }

            CreateDivider(parent, 0f, -268f, w);

            // Resolution (Dynamic)
            resolutionLabelText = CreateLabel(parent, "Resolution_Label", LocalizationService.Get("settings.video.resolution", "Resolução"), RetroUIStyle.TypeBody, FontStyle.Normal, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(resolutionLabelText.rectTransform, 0f, -296f, 240f, 38f);

            CreateActionButton(parent, "Btn_Res_Prev", "‹", new Vector2(w - 252f, -296f), new Vector2(38f, 38f), RetroUIStyle.ButtonIdleBg, RetroUIStyle.HairlineSlate, RetroUIStyle.OffWhiteText, 20, FontStyle.Bold, () => CycleResolution(-1));
            GameObject resBox = new GameObject("Res_Value_Box");
            resBox.transform.SetParent(parent, false);
            Image resBg = RetroUIStyle.ApplyPanelSurface(resBox, RetroUIStyle.ObsidianSubPanel, RetroUIStyle.HairlineSlate);
            PositionTopBox(resBg.rectTransform, w - 208f, -296f, 164f, 38f);

            resolutionCurrentText = CreateLabel(resBox.transform, "Resolution_Value", "1920×1080", RetroUIStyle.TypeBody, FontStyle.Bold, RetroUIStyle.OffWhiteText, TextAnchor.MiddleCenter);
            StretchFull(resolutionCurrentText.rectTransform, 6f, 6f, 0f, 0f);
            CreateActionButton(parent, "Btn_Res_Next", "›", new Vector2(w - 38f, -296f), new Vector2(38f, 38f), RetroUIStyle.ButtonIdleBg, RetroUIStyle.HairlineSlate, RetroUIStyle.OffWhiteText, 20, FontStyle.Bold, () => CycleResolution(1));

            // Display Mode
            CreateToggleRow(parent, "DisplayMode", LocalizationService.Get("settings.video.display_mode", "Modo de tela"), null, -354f, w, ToggleDisplayMode, out displayModeButton, out displayModeButtonBorder, out displayModeButtonText, out displayModeLabelText, out _);

            // VSync
            CreateToggleRow(parent, "VSync", LocalizationService.Get("settings.video.vsync", "VSync"), null, -412f, w, ToggleVSync, out vSyncButton, out vSyncButtonBorder, out vSyncButtonText, out vSyncLabelText, out _);

            // Bright Shadows
            CreateToggleRow(parent, "BrightShadows", LocalizationService.Get("settings.video.bright_shadows", "Sombras claras"), LocalizationService.Get("settings.video.bright_shadows_hint", "Clareia áreas escuras sem alterar a iluminação."), -464f, w, ToggleBrightShadows, out brightShadowsButton, out brightShadowsButtonBorder, out brightShadowsButtonText, out brightShadowsLabelText, out brightShadowsHintText);

            // Reduced Flashing (Photosensitivity)
            CreateToggleRow(
                parent,
                "ReducedFlashing",
                LocalizationService.Get("settings.video.reduced_flashing", "Reduzir flashes"),
                LocalizationService.Get("settings.video.reduced_flashing_hint", "Suaviza flashes subliminares, estática CRT e oscilações de luz."),
                -528f,
                w,
                ToggleReducedFlashing,
                out reducedFlashingButton,
                out reducedFlashingButtonBorder,
                out reducedFlashingButtonText,
                out reducedFlashingLabelText,
                out reducedFlashingHintText
            );
        }

        private void BuildAudioHudTab(Transform parent, float w)
        {
            audioMasterLabelText = CreateRowHeader(parent, "Audio_Label", LocalizationService.Get("settings.audio.master", "Volume geral (Master)"), out audioValueText, "85%", 0f, w);
            audioSlider = CreateStyledSlider(
                parent,
                "Audio_Slider",
                0f,
                -28f,
                w,
                0f,
                1f,
                RetroUIStyle.AmberHighlight,
                OnAudioSliderChanged
            );

            voiceTvBusLabelText = CreateRowHeader(parent, "VoiceTVBus_Label", LocalizationService.Get("settings.audio.voice_tv", "Voz / TV"), out voiceTvBusValueText, "100%", -66f, w);
            voiceTvBusSlider = CreateStyledSlider(
                parent,
                "VoiceTVBus_Slider",
                0f,
                -94f,
                w,
                0f,
                1f,
                RetroUIStyle.AmberHighlight,
                OnVoiceTVBusSliderChanged
            );

            ambienceSfxBusLabelText = CreateRowHeader(parent, "AmbienceSfxBus_Label", LocalizationService.Get("settings.audio.ambience_sfx", "Ambiente / Efeitos"), out ambienceSfxBusValueText, "100%", -132f, w);
            ambienceSfxBusSlider = CreateStyledSlider(
                parent,
                "AmbienceSfxBus_Slider",
                0f,
                -160f,
                w,
                0f,
                1f,
                RetroUIStyle.AmberHighlight,
                OnAmbienceSfxBusSliderChanged
            );

            stingersBusLabelText = CreateRowHeader(parent, "StingersBus_Label", LocalizationService.Get("settings.audio.stingers", "Tensão / Stingers"), out stingersBusValueText, "100%", -198f, w);
            stingersBusSlider = CreateStyledSlider(
                parent,
                "StingersBus_Slider",
                0f,
                -226f,
                w,
                0f,
                1f,
                RetroUIStyle.AmberHighlight,
                OnHorrorStingersBusSliderChanged
            );

            CreateDivider(parent, 0f, -276f, w);

            subScaleLabelText = CreateRowHeader(parent, "SubScale_Label", LocalizationService.Get("settings.audio.sub_scale", "Tamanho da legenda"), out subtitleScaleValueText, "100%", -298f, w);
            subtitleScaleSlider = CreateStyledSlider(
                parent,
                "SubScale_Slider",
                0f,
                -326f,
                w,
                0.85f,
                1.35f,
                RetroUIStyle.AmberHighlight,
                OnSubtitleScaleSliderChanged
            );

            CreateToggleRow(
                parent,
                "InstantSubtitles",
                LocalizationService.Get("settings.audio.instant_subs", "Legendas instantâneas"),
                LocalizationService.Get("settings.audio.instant_subs_hint", "Exibe o texto completo sem animação de digitação."),
                -382f,
                w,
                ToggleInstantSubtitles,
                out instantSubtitlesButton,
                out instantSubtitlesButtonBorder,
                out instantSubtitlesButtonText,
                out instantSubtitlesLabelText,
                out instantSubtitlesHintText
            );
        }

        private void BuildControlsTab(Transform parent, float w)
        {
            sensitivityLabelText = CreateRowHeader(parent, "Sensitivity_Label", LocalizationService.Get("settings.controls.sensitivity", "Sensibilidade"), out sensitivityValueText, "1.00x", 0f, w);
            sensitivitySlider = CreateStyledSlider(
                parent,
                "Sensitivity_Slider",
                0f,
                -26f,
                w,
                0.25f,
                3.00f,
                RetroUIStyle.AmberHighlight,
                OnSensitivitySliderChanged
            );

            fovLabelText = CreateRowHeader(parent, "Fov_Label", LocalizationService.Get("settings.controls.fov", "Campo de visão"), out fovValueText, "60°", -64f, w);
            fovSlider = CreateStyledSlider(
                parent,
                "Fov_Slider",
                0f,
                -90f,
                w,
                50f,
                85f,
                RetroUIStyle.AmberHighlight,
                OnFovSliderChanged
            );

            headbobLabelText = CreateRowHeader(parent, "Headbob_Label", LocalizationService.Get("settings.controls.headbob", "Balanço de câmera"), out headbobValueText, "100%", -128f, w);
            headbobSlider = CreateStyledSlider(
                parent,
                "Headbob_Slider",
                0f,
                -154f,
                w,
                0f,
                1.5f,
                RetroUIStyle.AmberHighlight,
                OnHeadbobSliderChanged
            );

            CreateToggleRow(
                parent,
                "InvertY",
                LocalizationService.Get("settings.controls.invert_y", "Inverter eixo Y"),
                null,
                -196f,
                w,
                ToggleInvertY,
                out invertYButton,
                out invertYButtonBorder,
                out invertYButtonText,
                out invertYLabelText,
                out _
            );

            float modeBtnW = (w - 16f) / 3f;
            crouchModeButton = CreateActionButton(
                parent,
                "Btn_CrouchMode",
                "Agachar: Alternar",
                new Vector2(0f, -246f),
                new Vector2(modeBtnW, 32f),
                RetroUIStyle.ButtonIdleBg,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.OffWhiteText,
                RetroUIStyle.TypeCaption,
                FontStyle.Normal,
                ToggleCrouchMode
            );
            crouchModeButtonText = crouchModeButton.GetComponentInChildren<Text>();

            sprintModeButton = CreateActionButton(
                parent,
                "Btn_SprintMode",
                "Correr: Segurar",
                new Vector2(modeBtnW + 8f, -246f),
                new Vector2(modeBtnW, 32f),
                RetroUIStyle.ButtonIdleBg,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.OffWhiteText,
                RetroUIStyle.TypeCaption,
                FontStyle.Normal,
                ToggleSprintMode
            );
            sprintModeButtonText = sprintModeButton.GetComponentInChildren<Text>();

            zoomModeButton = CreateActionButton(
                parent,
                "Btn_ZoomMode",
                "Zoom: Segurar",
                new Vector2((modeBtnW + 8f) * 2f, -246f),
                new Vector2(modeBtnW, 32f),
                RetroUIStyle.ButtonIdleBg,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.OffWhiteText,
                RetroUIStyle.TypeCaption,
                FontStyle.Normal,
                ToggleZoomMode
            );
            zoomModeButtonText = zoomModeButton.GetComponentInChildren<Text>();

            CreateDivider(parent, 0f, -292f, w);

            controlsMapHeaderText = CreateLabel(
                parent,
                "ControlsMap_Header",
                LocalizationService.Get("settings.controls.shortcuts_header", "ATALHOS (CLIQUE PARA REDEFINIR)"),
                RetroUIStyle.TypeCaption,
                FontStyle.Bold,
                RetroUIStyle.DimCaptionText,
                TextAnchor.MiddleLeft
            );
            PositionTopBox(controlsMapHeaderText.rectTransform, 0f, -306f, w - 180f, 24f);

            Button resetBindsBtn = CreateActionButton(
                parent,
                "Btn_ResetKeybinds",
                LocalizationService.Get("settings.controls.reset_binds", "Redefinir atalhos"),
                new Vector2(w - 170f, -304f),
                new Vector2(170f, 28f),
                RetroUIStyle.ButtonIdleBg,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.MutedSlateText,
                RetroUIStyle.TypeCaption,
                FontStyle.Normal,
                OnResetBindingsClicked
            );
            resetBindsButtonText = resetBindsBtn.GetComponentInChildren<Text>();

            keybindChipTexts.Clear();
            keybindActionTexts.Clear();
            float colGap = 24f;
            float colW = (w - colGap) * 0.5f;
            int half = (InputFacade.RebindableVerbs.Length + 1) / 2;
            for (int i = 0; i < InputFacade.RebindableVerbs.Length; i++)
            {
                GameVerb verb = InputFacade.RebindableVerbs[i];
                int col = i < half ? 0 : 1;
                int row = i < half ? i : (i - half);
                float x = col * (colW + colGap);
                float rowY = -342f - row * 40f;
                CreateInteractiveKeybindRow(parent, x, rowY, colW, verb);
            }
        }

        private void CreateInteractiveKeybindRow(Transform parent, float x, float topY, float colW, GameVerb verb)
        {
            Button chipBtn = CreateActionButton(
                parent,
                $"Key_{verb}",
                InputFacade.GetBindingDisplayString(verb),
                new Vector2(x, topY),
                new Vector2(126f, 32f),
                RetroUIStyle.ObsidianSubPanel,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.OffWhiteText,
                RetroUIStyle.TypeCaption,
                FontStyle.Bold,
                () => BeginRebindForVerb(verb)
            );
            Text keyTxt = chipBtn.GetComponentInChildren<Text>();
            if (keyTxt != null)
            {
                keyTxt.alignment = TextAnchor.MiddleCenter;
                keybindChipTexts[verb] = keyTxt;
            }

            Text actTxt = CreateLabel(parent, $"Act_{verb}", GetLocalizedVerbLabel(verb), RetroUIStyle.TypeCaption, FontStyle.Normal, RetroUIStyle.MutedSlateText, TextAnchor.MiddleLeft);
            PositionTopBox(actTxt.rectTransform, x + 138f, topY, colW - 138f, 32f);
            keybindActionTexts[verb] = actTxt;
        }

        private void BuildGameTab(Transform parent, float w)
        {
            GameObject stackObj = new GameObject("GameSession_Stack");
            stackObj.transform.SetParent(parent, false);
            gameTabContentRect = stackObj.AddComponent<RectTransform>();
            PositionTopBox(gameTabContentRect, 0f, 0f, w, 420f);

            VerticalLayoutGroup vlg = stackObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            GameObject langRowObj = new GameObject("Language_Row");
            langRowObj.transform.SetParent(stackObj.transform, false);
            langRowObj.AddComponent<LayoutElement>().preferredHeight = 44f;

            languageLabelText = CreateLabel(
                langRowObj.transform,
                "Language_Label",
                LocalizationService.Get("settings.game.language", "Idioma"),
                RetroUIStyle.TypeBody,
                FontStyle.Normal,
                RetroUIStyle.OffWhiteText,
                TextAnchor.MiddleLeft
            );
            PositionTopBox(languageLabelText.rectTransform, 0f, -3f, w - 210f, 38f);

            languageToggleButton = CreateActionButton(
                langRowObj.transform,
                "Btn_Language_Toggle",
                "Português (BR)",
                new Vector2(w - 200f, -3f),
                new Vector2(200f, 38f),
                RetroUIStyle.ButtonIdleBg,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.OffWhiteText,
                RetroUIStyle.TypeBody,
                FontStyle.Normal,
                ToggleLanguage,
                out languageToggleButtonBorder
            );
            languageToggleButtonText = languageToggleButton.GetComponentInChildren<Text>();

            Button restartBtn = CreateLayoutActionButton(
                stackObj.transform,
                "Btn_RestartGame",
                LocalizationService.Get("settings.game.restart", "Reiniciar do Dia 1"),
                48f,
                RetroUIStyle.ButtonIdleBg,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.OffWhiteText,
                RestartGameFromMenu
            );
            restartGameBtnObj = restartBtn.gameObject;
            restartGameBtnText = restartBtn.GetComponentInChildren<Text>();

            Button menuBtn = CreateLayoutActionButton(
                stackObj.transform,
                "Btn_ReturnToMainMenu",
                LocalizationService.Get("settings.game.return_menu", "Voltar ao menu principal"),
                48f,
                RetroUIStyle.ButtonIdleBg,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.OffWhiteText,
                ReturnToMainMenuFromSettings
            );
            returnToMenuBtnObj = menuBtn.gameObject;
            returnToMenuBtnText = menuBtn.GetComponentInChildren<Text>();

            Button quitBtn = CreateLayoutActionButton(
                stackObj.transform,
                "Btn_QuitGame",
                LocalizationService.Get("settings.game.quit", "Sair do jogo"),
                48f,
                RetroUIStyle.DangerBg,
                new Color(0.820f, 0.420f, 0.390f, 0.34f),
                RetroUIStyle.OxideCrimson,
                QuitGameFromMenu
            );
            quitGameBtnText = quitBtn.GetComponentInChildren<Text>();

            gameSessionHintText = CreateLabel(
                stackObj.transform,
                "GameSession_Hint",
                LocalizationService.Get("settings.game.hint_gameplay", "Reiniciar recomeça a partir do Dia 1."),
                RetroUIStyle.TypeCaption,
                FontStyle.Normal,
                RetroUIStyle.DimCaptionText,
                TextAnchor.MiddleLeft
            );
            LayoutElement hintLe = gameSessionHintText.gameObject.AddComponent<LayoutElement>();
            hintLe.preferredHeight = 32f;
        }

        private Button CreateLayoutActionButton(
            Transform parent,
            string name,
            string label,
            float height,
            Color bgColor,
            Color borderColor,
            Color textColor,
            UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            LayoutElement le = btnObj.AddComponent<LayoutElement>();
            le.preferredHeight = height;

            Image bg = RetroUIStyle.ApplyPanelSurface(btnObj, Color.white, borderColor);

            Button btn = btnObj.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.targetGraphic = bg;
            Color hoverCol = new Color(
                Mathf.Clamp01(bgColor.r + 0.06f),
                Mathf.Clamp01(bgColor.g + 0.055f),
                Mathf.Clamp01(bgColor.b + 0.05f),
                Mathf.Clamp01(bgColor.a + 0.04f)
            );
            Color pressCol = new Color(bgColor.r * 0.80f, bgColor.g * 0.80f, bgColor.b * 0.80f, bgColor.a);
            RetroUIStyle.SetSelectableStateColors(btn, bgColor, hoverCol, pressCol);
            btn.onClick.AddListener(onClick);

            Text txt = CreateLabel(
                btnObj.transform,
                "Label",
                label,
                RetroUIStyle.TypeBody,
                FontStyle.Normal,
                textColor,
                TextAnchor.MiddleLeft
            );
            StretchFull(txt.rectTransform, 20f, 20f, 0f, 0f);
            return btn;
        }

        private Text CreateRowHeader(Transform parent, string name, string title, out Text valueText, string initialVal, float topY, float w)
        {
            Text lbl = CreateLabel(parent, name, title, RetroUIStyle.TypeBody, FontStyle.Normal, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(lbl.rectTransform, 0f, topY, w * 0.72f, 24f);

            valueText = CreateLabel(parent, name + "_Value", initialVal, RetroUIStyle.TypeCaption, FontStyle.Bold, RetroUIStyle.MutedSlateText, TextAnchor.MiddleRight);
            PositionTopBox(valueText.rectTransform, w * 0.72f, topY, w * 0.28f, 24f);
            return lbl;
        }

        private void CreateToggleRow(
            Transform parent,
            string keyName,
            string title,
            string hint,
            float topY,
            float w,
            UnityEngine.Events.UnityAction onClick,
            out Button toggleBtn,
            out Image btnBorder,
            out Text btnText,
            out Text labelText,
            out Text hintText)
        {
            bool hasHint = !string.IsNullOrEmpty(hint);
            labelText = CreateLabel(parent, keyName + "_Label", title, RetroUIStyle.TypeBody, FontStyle.Normal, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(labelText.rectTransform, 0f, topY, w - 180f, hasHint ? 24f : 38f);

            hintText = null;
            if (hasHint)
            {
                hintText = CreateLabel(parent, keyName + "_Hint", hint, RetroUIStyle.TypeCaption, FontStyle.Normal, RetroUIStyle.DimCaptionText, TextAnchor.MiddleLeft);
                PositionTopBox(hintText.rectTransform, 0f, topY - 25f, w - 180f, 20f);
            }

            toggleBtn = CreateActionButton(
                parent,
                $"Btn_{keyName}_Toggle",
                "Desligado",
                new Vector2(w - 160f, topY),
                new Vector2(160f, 38f),
                RetroUIStyle.ButtonIdleBg,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.MutedSlateText,
                RetroUIStyle.TypeBody,
                FontStyle.Normal,
                onClick,
                out btnBorder
            );
            btnText = toggleBtn.GetComponentInChildren<Text>();
        }

        private void ReturnToMainMenuFromSettings()
        {
            CancelPendingBrightnessProbeRefresh();
            PreferenceStore.Save();

            isSettingsOpen = false;
            if (modalOverlayObj != null)
            {
                modalOverlayObj.SetActive(false);
            }

            SafeBoxPuzzle.CloseAnyOpenKeypad();
            DocumentJournalUI.Instance?.CloseJournal(restorePlayerControls: false);
            InventoryInspectorUI.Instance?.CloseInspector(restorePlayerControls: false);
            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.CloseDocument(restorePlayerControls: false);
                InteractionSystem.Instance.ClearOverridePrompt();
                InteractionSystem.Instance.ClearSubtitleImmediate();
            }
            ModalCoordinator.ClearAllModals(restoreControls: false);

            MainMenuUI menu = MainMenuUI.EnsureExists();
            if (menu != null)
            {
                menu.ShowMainMenu();
            }
        }

        private void RestartGameFromMenu()
        {
            CancelPendingBrightnessProbeRefresh();
            PreferenceStore.Save();

            isSettingsOpen = false;
            InventoryState.ClearAll();
            DoorInteractable.PlayerHasSafeKey = false;
            SafeBoxPuzzle.CloseAnyOpenKeypad();
            DocumentJournalUI.Instance?.ClearRecords();
            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.CloseDocument(restorePlayerControls: false);
            }
            ModalCoordinator.ClearAllModals(restoreControls: false);

            MainMenuUI.SkipMainMenuAndLogoOnNextLoad(skipMainMenu: true, skipStudioLogo: true);

            if (modalOverlayObj != null)
            {
                modalOverlayObj.SetActive(false);
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void QuitGameFromMenu()
        {
            CancelPendingBrightnessProbeRefresh();
            PreferenceStore.Save();

            isSettingsOpen = false;
            ModalCoordinator.ClearAllModals(restoreControls: false);

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private Slider CreateStyledSlider(
            Transform parent,
            string name,
            float leftX,
            float topY,
            float width,
            float minVal,
            float maxVal,
            Color fillColor,
            UnityEngine.Events.UnityAction<float> onChanged)
        {
            GameObject sliderRoot = new GameObject(name);
            sliderRoot.transform.SetParent(parent, false);
            Image hitArea = sliderRoot.AddComponent<Image>();
            hitArea.color = new Color(0f, 0f, 0f, 0.004f);
            PositionTopBox(hitArea.rectTransform, leftX, topY, width, 26f);

            GameObject bgObj = new GameObject("Track_Bg");
            bgObj.transform.SetParent(sliderRoot.transform, false);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.918f, 0.902f, 0.863f, 0.12f);
            bgImg.raycastTarget = false;
            RectTransform bgRect = bgImg.rectTransform;
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(1f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(0f, 4f);

            GameObject fillArea = new GameObject("Fill_Area");
            fillArea.transform.SetParent(sliderRoot.transform, false);
            RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRect.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRect.anchoredPosition = Vector2.zero;
            fillAreaRect.sizeDelta = new Vector2(-12f, 4f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillArea.transform, false);
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;
            RectTransform fillRect = fillImg.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0.5f, 0.5f);
            fillRect.sizeDelta = Vector2.zero;

            GameObject handleSlideArea = new GameObject("Handle_Slide_Area");
            handleSlideArea.transform.SetParent(sliderRoot.transform, false);
            RectTransform slideAreaRect = handleSlideArea.AddComponent<RectTransform>();
            slideAreaRect.anchorMin = new Vector2(0f, 0f);
            slideAreaRect.anchorMax = new Vector2(1f, 1f);
            slideAreaRect.offsetMin = new Vector2(6f, 0f);
            slideAreaRect.offsetMax = new Vector2(-6f, 0f);

            GameObject handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(handleSlideArea.transform, false);
            Image handleImg = handleObj.AddComponent<Image>();
            handleImg.color = RetroUIStyle.OffWhiteText;
            RectTransform handleRect = handleImg.rectTransform;
            handleRect.sizeDelta = new Vector2(10f, 18f);

            Slider slider = sliderRoot.AddComponent<Slider>();
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.wholeNumbers = false;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImg;
            RetroUIStyle.SetSelectableStateColors(slider, RetroUIStyle.OffWhiteText, RetroUIStyle.AmberHighlight, RetroUIStyle.AmberHighlight);
            slider.onValueChanged.AddListener(onChanged);

            return slider;
        }

        private Button CreateActionButton(
            Transform parent,
            string name,
            string label,
            Vector2 topLeftPos,
            Vector2 size,
            Color bgColor,
            Color borderColor,
            Color textColor,
            int fontSize,
            FontStyle fontStyle,
            UnityEngine.Events.UnityAction onClick)
        {
            return CreateActionButton(parent, name, label, topLeftPos, size, bgColor, borderColor, textColor, fontSize, fontStyle, onClick, out _);
        }

        private Button CreateActionButton(
            Transform parent,
            string name,
            string label,
            Vector2 topLeftPos,
            Vector2 size,
            Color bgColor,
            Color borderColor,
            Color textColor,
            int fontSize,
            FontStyle fontStyle,
            UnityEngine.Events.UnityAction onClick,
            out Image borderImage)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            Image bg = btnObj.AddComponent<Image>();
            bg.color = Color.white;
            PositionTopBox(bg.rectTransform, topLeftPos.x, topLeftPos.y, size.x, size.y);

            borderImage = borderColor.a > 0.001f ? RetroUIStyle.AddHairlineBorder(btnObj.transform, borderColor) : null;

            Button btn = btnObj.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.targetGraphic = bg;
            Color hoverCol = new Color(
                Mathf.Clamp01(bgColor.r + 0.055f),
                Mathf.Clamp01(bgColor.g + 0.052f),
                Mathf.Clamp01(bgColor.b + 0.048f),
                Mathf.Clamp01(bgColor.a + 0.04f)
            );
            Color pressCol = new Color(bgColor.r * 0.80f, bgColor.g * 0.80f, bgColor.b * 0.80f, bgColor.a);
            RetroUIStyle.SetSelectableStateColors(btn, bgColor, hoverCol, pressCol);
            btn.onClick.AddListener(onClick);

            Text txt = CreateLabel(
                btnObj.transform,
                "Label",
                label,
                fontSize,
                fontStyle,
                textColor,
                TextAnchor.MiddleCenter
            );
            StretchFull(txt.rectTransform, 6f, 6f, 0f, 0f);
            return btn;
        }

        private void CreateDivider(Transform parent, float leftX, float topY, float width)
        {
            GameObject div = new GameObject("Divider");
            div.transform.SetParent(parent, false);
            Image img = div.AddComponent<Image>();
            img.color = RetroUIStyle.DividerLine;
            img.raycastTarget = false;
            PositionTopBox(img.rectTransform, leftX, topY, width, 1f);
        }

        private Text CreateLabel(
            Transform parent,
            string name,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor anchor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = anchor;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static void PositionTopBox(RectTransform rt, float leftX, float topY, float width, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(leftX, topY);
            rt.sizeDelta = new Vector2(width, height);
        }

        private static void StretchFull(RectTransform rt, float left, float right, float bottom, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}
