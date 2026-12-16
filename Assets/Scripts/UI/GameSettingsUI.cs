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
            cachedBorderTex.Apply(false, false);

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

        public const string PrefKeyVolume = "Canal420_MasterVolume";
        public const string PrefKeyBrightness = "Canal420_Brightness";
        public const string PrefKeyQuality = "Canal420_GraphicsQuality";
        public const string PrefKeyBrightShadows = "Canal420_BrightShadows";
        public const string PrefKeyVSync = "Canal420_VSync";
        public const string PrefKeyResolution = "Canal420_Resolution";
        public const string PrefKeyResWidth = "Canal420_ResWidth";
        public const string PrefKeyResHeight = "Canal420_ResHeight";
        public const string PrefKeyDisplayMode = "Canal420_DisplayMode";
        public const string PrefKeyAntiAliasing = "Canal420_AntiAliasing";
        public const string PrefKeySubtitleScale = "Canal420_SubtitleScale";
        public const string PrefKeyInstantSubtitles = "Canal420_InstantSubtitles";

        public const float MaxBrightness = 1.00f;

        private const float DefaultVolume = 0.85f;
        private const float DefaultBrightness = 0.50f;
        private const int DefaultQualityTier = 2;
        private const bool DefaultBrightShadows = false;
        private const bool DefaultVSyncEnabled = true;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
        private const int DefaultResolutionPreset = 0; // 2560x1664 (Tela interna Retina)
#else
        private const int DefaultResolutionPreset = 3; // Nativa
#endif
        private const int DefaultDisplayMode = 0; // 0 = Tela Cheia (FullScreenWindow), 1 = Janela
        private const int DefaultAntiAliasing = 2; // 0 = Desligado, 1 = FXAA, 2 = SMAA
        private const float DefaultSensitivity = 1.00f;
        private const bool DefaultInvertY = false;
        private const float DefaultFov = 60f;
        private const float DefaultHeadbobScale = 1.00f;
        private const float DefaultSubtitleScale = 1.00f;
        private const bool DefaultInstantSubtitles = false;

        private static readonly string[] QualityLabels = { "Baixo", "Médio", "Alto", "Ultra" };
        private static readonly string[] AntiAliasingLabels = { "Desligado", "FXAA", "SMAA" };
        private static readonly string[] TabTitles = { "Vídeo", "Áudio", "Controles", "Jogo" };
        private static readonly string[] SectionHeaders = { "VÍDEO", "ÁUDIO E LEGENDAS", "CONTROLES", "JOGO" };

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
        private Slider brightnessSlider;
        private Text brightnessValueText;
        private readonly Button[] qualityButtons = new Button[4];
        private readonly Image[] qualityButtonBorders = new Image[4];
        private readonly Text[] qualityButtonTexts = new Text[4];
        private readonly Button[] aaButtons = new Button[3];
        private readonly Image[] aaButtonBorders = new Image[3];
        private readonly Text[] aaButtonTexts = new Text[3];
        private Text resolutionCurrentText;
        private Button displayModeButton;
        private Image displayModeButtonBorder;
        private Text displayModeButtonText;
        private Button brightShadowsButton;
        private Image brightShadowsButtonBorder;
        private Text brightShadowsButtonText;
        private Button vSyncButton;
        private Image vSyncButtonBorder;
        private Text vSyncButtonText;

        // Audio & HUD tab controls
        private Slider audioSlider;
        private Text audioValueText;
        private Slider subtitleScaleSlider;
        private Text subtitleScaleValueText;
        private Button instantSubtitlesButton;
        private Image instantSubtitlesButtonBorder;
        private Text instantSubtitlesButtonText;

        // Controls tab controls
        private Slider sensitivitySlider;
        private Text sensitivityValueText;
        private Button invertYButton;
        private Image invertYButtonBorder;
        private Text invertYButtonText;
        private Slider fovSlider;
        private Text fovValueText;
        private Slider headbobSlider;
        private Text headbobValueText;

        // Game tab controls
        private GameObject restartGameBtnObj;
        private GameObject returnToMenuBtnObj;
        private RectTransform gameTabContentRect;
        private Text gameSessionHintText;
        private Text closeResumeBtnText;

        private Font uiFont;

        private bool isSettingsOpen = false;
        private bool suppressSliderCallbacks = false;
        private int openedAtFrame = -10;

        private PlayerController cachedPlayer;
        private float savedTimeScale = 1f;
        private bool savedAudioPause;
        private bool savedCanMove = true;
        private bool savedCanLook = true;
        private bool savedCursorLocked = true;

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

        private bool pendingProbeRefreshOnBrightnessDrag = false;
        private Coroutine deferredProbeRefreshCoroutine;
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

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            LoadAllPrefs();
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
            currentVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeyVolume, DefaultVolume));
            currentBrightness = Mathf.Clamp(PlayerPrefs.GetFloat(PrefKeyBrightness, DefaultBrightness), 0f, MaxBrightness);
            currentQualityTier = Mathf.Clamp(PlayerPrefs.GetInt(PrefKeyQuality, DefaultQualityTier), 0, 3);
            currentResolutionPreset = Mathf.Clamp(PlayerPrefs.GetInt(PrefKeyResolution, DefaultResolutionPreset), 0, 3);
            currentDisplayMode = Mathf.Clamp(PlayerPrefs.GetInt(PrefKeyDisplayMode, DefaultDisplayMode), 0, 1);
            currentBrightShadows = PlayerPrefs.GetInt(PrefKeyBrightShadows, DefaultBrightShadows ? 1 : 0) == 1;
            currentVSyncEnabled = PlayerPrefs.GetInt(PrefKeyVSync, DefaultVSyncEnabled ? 1 : 0) == 1;
            currentAntiAliasing = Mathf.Clamp(PlayerPrefs.GetInt(PrefKeyAntiAliasing, DefaultAntiAliasing), 0, 2);

            hasCustomResolutionSelection = PlayerPrefs.HasKey(PrefKeyResWidth) && PlayerPrefs.HasKey(PrefKeyResHeight);
            if (hasCustomResolutionSelection)
            {
                currentResWidth = PlayerPrefs.GetInt(PrefKeyResWidth, 0);
                currentResHeight = PlayerPrefs.GetInt(PrefKeyResHeight, 0);
                if (currentResWidth < 640 || currentResHeight < 480)
                {
                    hasCustomResolutionSelection = false;
                }
            }

            currentSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PlayerController.PrefKeySensitivity, DefaultSensitivity), 0.25f, 3.0f);
            currentInvertY = PlayerPrefs.GetInt(PlayerController.PrefKeyInvertY, DefaultInvertY ? 1 : 0) == 1;
            currentFov = Mathf.Clamp(PlayerPrefs.GetFloat(PlayerController.PrefKeyFov, DefaultFov), 50f, 85f);
            currentHeadbobScale = Mathf.Clamp(PlayerPrefs.GetFloat(PlayerController.PrefKeyHeadbobScale, DefaultHeadbobScale), 0f, 1.5f);

            currentSubtitleScale = Mathf.Clamp(PlayerPrefs.GetFloat(PrefKeySubtitleScale, DefaultSubtitleScale), 0.85f, 1.35f);
            currentInstantSubtitles = PlayerPrefs.GetInt(PrefKeyInstantSubtitles, DefaultInstantSubtitles ? 1 : 0) == 1;
        }

        private void Update()
        {
            bool inDayTransitionOrEnd = DayManager.Instance != null &&
                                        (DayManager.Instance.IsTransitioning ||
                                         DayManager.Instance.IsDemoEnded ||
                                         DayManager.Instance.CurrentDay == GameDay.Day4_Prelude);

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

            bool toggleKeyPressed = (kb != null && (kb.escapeKey.wasPressedThisFrame ||
                                                    kb.oKey.wasPressedThisFrame ||
                                                    kb.f1Key.wasPressedThisFrame)) ||
                                    (pad != null && (pad.startButton.wasPressedThisFrame ||
                                                     (isSettingsOpen && pad.buttonEast.wasPressedThisFrame)));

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

            // Options is the only view allowed to open on top of the live menu.
            if (!isActiveAndEnabled) return;
            if (!MainMenuUI.IsMainMenuOpen && !ObjectiveHUD.CanOpenGameplayModal(allowTvTuning: true)) return;

            EnsureEventSystemExists();
            BuildUIIfNeeded();

            cachedPlayer = FindAnyObjectByType<PlayerController>();
            if (cachedPlayer != null)
            {
                savedCanMove = cachedPlayer.CanMove;
                savedCanLook = cachedPlayer.CanLook;
                savedCursorLocked = cachedPlayer.IsCursorLocked;
                cachedPlayer.SetControlsEnabled(moveEnabled: false, lookEnabled: false, lockCursor: false);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            savedTimeScale = Time.timeScale;
            savedAudioPause = AudioListener.pause;
            isSettingsOpen = true;
            openedAtFrame = Time.frameCount;
            ObjectiveHUD.IsBlockingModalOpen = true;
            Time.timeScale = MainMenuUI.IsAnyOpen ? 1f : 0f;
            AudioListener.pause = !MainMenuUI.IsAnyOpen;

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
                    ? "Preferências salvas automaticamente."
                    : "Reiniciar recomeça a partir do Dia 1.";
            }
            if (gameTabContentRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(gameTabContentRect);
            }
            if (closeResumeBtnText != null)
            {
                closeResumeBtnText.text = fromMainMenu ? "VOLTAR" : "RETOMAR";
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

            FlushPendingBrightnessProbeRefresh();
            isSettingsOpen = false;
            AudioListener.pause = false;
            PlayerPrefs.Save();

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if (modalOverlayObj != null)
            {
                modalOverlayObj.SetActive(false);
            }

            if (MainMenuUI.IsAnyOpen)
            {
                Time.timeScale = 1f;
                ObjectiveHUD.IsBlockingModalOpen = true;
                ObjectiveHUD.NotifyModalClosedThisFrame();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                PlayMenuTick(0.28f, 0.88f);
                return;
            }

            Time.timeScale = restorePlayerState ? savedTimeScale : 1f;
            AudioListener.pause = restorePlayerState && savedAudioPause;
            ObjectiveHUD.IsBlockingModalOpen = false;
            ObjectiveHUD.NotifyModalClosedThisFrame();

            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.SuppressInteractionBriefly(0.20f);
            }

            if (restorePlayerState)
            {
                if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<PlayerController>();
                if (cachedPlayer != null)
                {
                    cachedPlayer.SetControlsEnabled(
                        moveEnabled: savedCanMove,
                        lookEnabled: savedCanLook,
                        lockCursor: savedCursorLocked || savedCanLook
                    );
                }
                else
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }

            if (restorePlayerState)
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
                activeSectionTitleText.text = SectionHeaders[activeTabIndex];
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
            PlayerPrefs.SetFloat(PrefKeyVolume, currentVolume);
            ApplyAudioSetting(playTick: true);
            RefreshValueLabels();
        }

        private void OnBrightnessSliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentBrightness = Mathf.Clamp(val, 0f, MaxBrightness);
            PlayerPrefs.SetFloat(PrefKeyBrightness, currentBrightness);
            ApplyBrightnessSetting(refreshReflectionProbes: false);
            pendingProbeRefreshOnBrightnessDrag = true;
            ScheduleDeferredBrightnessProbeRefresh();
            RefreshValueLabels();
        }

        private void OnSubtitleScaleSliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentSubtitleScale = Mathf.Clamp(val, 0.85f, 1.35f);
            PlayerPrefs.SetFloat(PrefKeySubtitleScale, currentSubtitleScale);
            ApplySubtitlePreferences();
            RefreshValueLabels();
        }

        private void ToggleInstantSubtitles()
        {
            currentInstantSubtitles = !currentInstantSubtitles;
            PlayerPrefs.SetInt(PrefKeyInstantSubtitles, currentInstantSubtitles ? 1 : 0);
            ApplySubtitlePreferences();
            RefreshToggleVisuals();
            PlayMenuTick(0.32f, currentInstantSubtitles ? 1.08f : 0.92f);
        }

        private void OnSensitivitySliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentSensitivity = Mathf.Clamp(val, 0.25f, 3.0f);
            PlayerPrefs.SetFloat(PlayerController.PrefKeySensitivity, currentSensitivity);
            ApplyPlayerPreferences();
            RefreshValueLabels();
        }

        private void ToggleInvertY()
        {
            currentInvertY = !currentInvertY;
            PlayerPrefs.SetInt(PlayerController.PrefKeyInvertY, currentInvertY ? 1 : 0);
            ApplyPlayerPreferences();
            RefreshToggleVisuals();
            PlayMenuTick(0.32f, currentInvertY ? 1.08f : 0.92f);
        }

        private void OnFovSliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentFov = Mathf.Clamp(Mathf.Round(val), 50f, 85f);
            PlayerPrefs.SetFloat(PlayerController.PrefKeyFov, currentFov);
            ApplyPlayerPreferences(previewCameraFovWhilePaused: true);
            RefreshValueLabels();
        }

        private void OnHeadbobSliderChanged(float val)
        {
            if (suppressSliderCallbacks) return;
            currentHeadbobScale = Mathf.Clamp(val, 0f, 1.5f);
            PlayerPrefs.SetFloat(PlayerController.PrefKeyHeadbobScale, currentHeadbobScale);
            ApplyPlayerPreferences();
            RefreshValueLabels();
        }

        private void SelectQualityTier(int tier)
        {
            currentQualityTier = Mathf.Clamp(tier, 0, 3);
            PlayerPrefs.SetInt(PrefKeyQuality, currentQualityTier);
            ApplyQualitySetting();
            RefreshQualityVisuals();
            PlayMenuTick(0.35f, 1.05f);
        }

        private void SelectAntiAliasingMode(int mode)
        {
            currentAntiAliasing = Mathf.Clamp(mode, 0, 2);
            PlayerPrefs.SetInt(PrefKeyAntiAliasing, currentAntiAliasing);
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
            PlayerPrefs.SetInt(PrefKeyResWidth, currentResWidth);
            PlayerPrefs.SetInt(PrefKeyResHeight, currentResHeight);

            ApplyResolutionSetting(explicitUserChoice: true);
            RefreshResolutionVisuals();
            PlayMenuTick(0.35f, 1.04f);
        }

        private void ToggleDisplayMode()
        {
            currentDisplayMode = currentDisplayMode == 0 ? 1 : 0;
            PlayerPrefs.SetInt(PrefKeyDisplayMode, currentDisplayMode);
            ApplyResolutionSetting(explicitUserChoice: true);
            RefreshDisplayModeVisuals();
            PlayMenuTick(0.35f, currentDisplayMode == 0 ? 1.06f : 0.94f);
        }

        private void ToggleBrightShadows()
        {
            currentBrightShadows = !currentBrightShadows;
            PlayerPrefs.SetInt(PrefKeyBrightShadows, currentBrightShadows ? 1 : 0);
            ApplyBrightShadowsSetting();
            RefreshBrightShadowsVisuals();
            PlayMenuTick(0.35f, currentBrightShadows ? 1.08f : 0.92f);
        }

        private void ToggleVSync()
        {
            currentVSyncEnabled = !currentVSyncEnabled;
            PlayerPrefs.SetInt(PrefKeyVSync, currentVSyncEnabled ? 1 : 0);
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

            PlayerPrefs.SetFloat(PrefKeyVolume, currentVolume);
            PlayerPrefs.SetFloat(PrefKeyBrightness, currentBrightness);
            PlayerPrefs.SetInt(PrefKeyQuality, currentQualityTier);
            PlayerPrefs.SetInt(PrefKeyResolution, currentResolutionPreset);
            PlayerPrefs.DeleteKey(PrefKeyResWidth);
            PlayerPrefs.DeleteKey(PrefKeyResHeight);
            PlayerPrefs.SetInt(PrefKeyDisplayMode, currentDisplayMode);
            PlayerPrefs.SetInt(PrefKeyBrightShadows, currentBrightShadows ? 1 : 0);
            PlayerPrefs.SetInt(PrefKeyVSync, currentVSyncEnabled ? 1 : 0);
            PlayerPrefs.SetInt(PrefKeyAntiAliasing, currentAntiAliasing);

            PlayerPrefs.SetFloat(PlayerController.PrefKeySensitivity, currentSensitivity);
            PlayerPrefs.SetInt(PlayerController.PrefKeyInvertY, currentInvertY ? 1 : 0);
            PlayerPrefs.SetFloat(PlayerController.PrefKeyFov, currentFov);
            PlayerPrefs.SetFloat(PlayerController.PrefKeyHeadbobScale, currentHeadbobScale);
            PlayerPrefs.SetFloat(PrefKeySubtitleScale, currentSubtitleScale);
            PlayerPrefs.SetInt(PrefKeyInstantSubtitles, currentInstantSubtitles ? 1 : 0);
            PlayerPrefs.Save();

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
                PlayerPrefs.SetFloat(PrefKeyVolume, currentVolume);
                PlayerPrefs.SetFloat(PrefKeyBrightness, currentBrightness);
                PlayerPrefs.SetInt(PrefKeyQuality, currentQualityTier);
                PlayerPrefs.SetInt(PrefKeyResolution, currentResolutionPreset);
                PlayerPrefs.SetInt(PrefKeyDisplayMode, currentDisplayMode);
                PlayerPrefs.SetInt(PrefKeyBrightShadows, currentBrightShadows ? 1 : 0);
                PlayerPrefs.SetInt(PrefKeyVSync, currentVSyncEnabled ? 1 : 0);
                PlayerPrefs.SetInt(PrefKeyAntiAliasing, currentAntiAliasing);
                PlayerPrefs.SetFloat(PlayerController.PrefKeySensitivity, currentSensitivity);
                PlayerPrefs.SetInt(PlayerController.PrefKeyInvertY, currentInvertY ? 1 : 0);
                PlayerPrefs.SetFloat(PlayerController.PrefKeyFov, currentFov);
                PlayerPrefs.SetFloat(PlayerController.PrefKeyHeadbobScale, currentHeadbobScale);
                PlayerPrefs.SetFloat(PrefKeySubtitleScale, currentSubtitleScale);
                PlayerPrefs.SetInt(PrefKeyInstantSubtitles, currentInstantSubtitles ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        private void ApplyPlayerPreferences(bool previewCameraFovWhilePaused = false)
        {
            if (cachedPlayer == null)
            {
                cachedPlayer = FindAnyObjectByType<PlayerController>();
            }
            if (cachedPlayer != null)
            {
                cachedPlayer.SetRuntimePreferences(currentSensitivity, currentInvertY, currentFov, currentHeadbobScale);
            }

            if (previewCameraFovWhilePaused && isSettingsOpen && !MainMenuUI.IsMainMenuOpen)
            {
                Camera mainCam = Camera.main;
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

        private System.Collections.IEnumerator DeferredBrightnessProbeRefreshCoroutine()
        {
            yield return new WaitForSecondsRealtime(0.16f);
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
            Camera mainCam = Camera.main;
            UniversalAdditionalCameraData camData = mainCam != null ? mainCam.GetComponent<UniversalAdditionalCameraData>() : null;

            switch (currentQualityTier)
            {
                case 0:
                    if (urp != null)
                    {
                        urp.renderScale = 0.80f;
                        urp.msaaSampleCount = 1;
                        urp.shadowDistance = 16f;
                        urp.additionalLightsShadowmapResolution = 2048;
                    }
                    ApplyVSyncOrFrameRateCap();
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    QualitySettings.realtimeReflectionProbes = true;
                    if (camData != null)
                    {
                        camData.dithering = true;
                    }
                    if (SanityEffects.Instance != null) SanityEffects.Instance.SetFilmGrainQualityScale(0f);
                    if (DayManager.Instance != null) DayManager.Instance.ApplyShadowQualityToInteriorLights(enableSoftShadows: false);
                    break;

                case 1:
                    if (urp != null)
                    {
                        urp.renderScale = 0.92f;
                        urp.msaaSampleCount = 2;
                        urp.shadowDistance = 20f;
                        urp.additionalLightsShadowmapResolution = 2048;
                    }
                    ApplyVSyncOrFrameRateCap();
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    QualitySettings.realtimeReflectionProbes = true;
                    if (camData != null)
                    {
                        camData.dithering = true;
                    }
                    if (SanityEffects.Instance != null) SanityEffects.Instance.SetFilmGrainQualityScale(0.75f);
                    if (DayManager.Instance != null) DayManager.Instance.ApplyShadowQualityToInteriorLights(enableSoftShadows: true);
                    break;

                case 2:
                    if (urp != null)
                    {
                        urp.renderScale = 1.00f;
                        urp.msaaSampleCount = 2;
                        urp.shadowDistance = 22f;
                        urp.additionalLightsShadowmapResolution = 4096;
                    }
                    ApplyVSyncOrFrameRateCap();
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    QualitySettings.realtimeReflectionProbes = true;
                    if (camData != null)
                    {
                        camData.dithering = true;
                    }
                    if (SanityEffects.Instance != null) SanityEffects.Instance.SetFilmGrainQualityScale(1f);
                    if (DayManager.Instance != null) DayManager.Instance.ApplyShadowQualityToInteriorLights(enableSoftShadows: true);
                    break;

                case 3:
                    if (urp != null)
                    {
                        urp.renderScale = 1.00f;
                        urp.msaaSampleCount = 4;
                        urp.shadowDistance = 26f;
                        urp.additionalLightsShadowmapResolution = 4096;
                    }
                    ApplyVSyncOrFrameRateCap();
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    QualitySettings.realtimeReflectionProbes = true;
                    if (camData != null)
                    {
                        camData.dithering = true;
                    }
                    if (SanityEffects.Instance != null) SanityEffects.Instance.SetFilmGrainQualityScale(1f);
                    if (DayManager.Instance != null) DayManager.Instance.ApplyShadowQualityToInteriorLights(enableSoftShadows: true);
                    break;
            }

            ApplyAntiAliasingSetting();
        }

        private void ApplyAntiAliasingSetting()
        {
            Camera mainCam = Camera.main;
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
        }

        private void RefreshValueLabels()
        {
            if (audioValueText != null)
                audioValueText.text = $"{Mathf.RoundToInt(currentVolume * 100f)}%";

            if (brightnessValueText != null)
                brightnessValueText.text = $"{Mathf.RoundToInt(currentBrightness * 100f)}%";

            if (subtitleScaleValueText != null)
                subtitleScaleValueText.text = $"{Mathf.RoundToInt(currentSubtitleScale * 100f)}%";

            if (sensitivityValueText != null)
                sensitivityValueText.text = $"{currentSensitivity:F2}x";

            if (fovValueText != null)
                fovValueText.text = $"{Mathf.RoundToInt(currentFov)}°";

            if (headbobValueText != null)
                headbobValueText.text = currentHeadbobScale <= 0.02f ? "Desligado" : $"{Mathf.RoundToInt(currentHeadbobScale * 100f)}%";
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
            ApplyToggleButtonStyle(displayModeButton, displayModeButtonBorder, displayModeButtonText, isFullscreen, isFullscreen ? "Tela cheia" : "Janela");
        }

        private void RefreshBrightShadowsVisuals()
        {
            ApplyToggleButtonStyle(brightShadowsButton, brightShadowsButtonBorder, brightShadowsButtonText, currentBrightShadows, currentBrightShadows ? "Ligado" : "Desligado");
        }

        private void RefreshVSyncVisuals()
        {
            ApplyToggleButtonStyle(vSyncButton, vSyncButtonBorder, vSyncButtonText, currentVSyncEnabled, currentVSyncEnabled ? "Ligado" : "Desligado");
        }

        private void RefreshToggleVisuals()
        {
            ApplyToggleButtonStyle(instantSubtitlesButton, instantSubtitlesButtonBorder, instantSubtitlesButtonText, currentInstantSubtitles, currentInstantSubtitles ? "Ligado" : "Desligado");
            ApplyToggleButtonStyle(invertYButton, invertYButtonBorder, invertYButtonText, currentInvertY, currentInvertY ? "Ligado" : "Desligado");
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
            const float cardH = 688f;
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

            Text titleTxt = CreateLabel(
                sidebarObj.transform,
                "Header_Title",
                "OPÇÕES",
                RetroUIStyle.TypeHeading,
                FontStyle.Bold,
                RetroUIStyle.OffWhiteText,
                TextAnchor.MiddleLeft
            );
            PositionTopBox(titleTxt.rectTransform, 32f, -34f, sidebarW - 64f, 34f);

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
            CreateActionButton(
                sidebarObj.transform,
                "Btn_ResetDefaults",
                "Restaurar padrão",
                new Vector2(32f, -(cardH - 126f)),
                new Vector2(sidebarW - 64f, 38f),
                RetroUIStyle.ButtonIdleBg,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.MutedSlateText,
                RetroUIStyle.TypeCaption,
                FontStyle.Normal,
                ResetToDefaults
            );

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
            CreateRowHeader(parent, "Brightness_Label", "Brilho", out brightnessValueText, "50%", 0f, w);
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
            Text qualTitle = CreateLabel(parent, "Quality_Label", "Qualidade gráfica", RetroUIStyle.TypeBody, FontStyle.Normal, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(qualTitle.rectTransform, 0f, -84f, w, 24f);

            float qBtnW = (w - 30f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                int tierIndex = i;
                Button qBtn = CreateActionButton(
                    parent,
                    $"Btn_Quality_{QualityLabels[i]}",
                    QualityLabels[i],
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
            Text aaTitle = CreateLabel(parent, "AA_Label", "Anti-aliasing", RetroUIStyle.TypeBody, FontStyle.Normal, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(aaTitle.rectTransform, 0f, -176f, w, 24f);

            float aaBtnW = (w - 20f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                int aaMode = i;
                Button aaBtn = CreateActionButton(
                    parent,
                    $"Btn_AA_{i}",
                    AntiAliasingLabels[i],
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
            Text resTitle = CreateLabel(parent, "Resolution_Label", "Resolução", RetroUIStyle.TypeBody, FontStyle.Normal, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(resTitle.rectTransform, 0f, -296f, 240f, 38f);

            CreateActionButton(parent, "Btn_Res_Prev", "‹", new Vector2(w - 252f, -296f), new Vector2(38f, 38f), RetroUIStyle.ButtonIdleBg, RetroUIStyle.HairlineSlate, RetroUIStyle.OffWhiteText, 20, FontStyle.Bold, () => CycleResolution(-1));
            GameObject resBox = new GameObject("Res_Value_Box");
            resBox.transform.SetParent(parent, false);
            Image resBg = RetroUIStyle.ApplyPanelSurface(resBox, RetroUIStyle.ObsidianSubPanel, RetroUIStyle.HairlineSlate);
            PositionTopBox(resBg.rectTransform, w - 208f, -296f, 164f, 38f);

            resolutionCurrentText = CreateLabel(resBox.transform, "Resolution_Value", "1920×1080", RetroUIStyle.TypeBody, FontStyle.Bold, RetroUIStyle.OffWhiteText, TextAnchor.MiddleCenter);
            StretchFull(resolutionCurrentText.rectTransform, 6f, 6f, 0f, 0f);
            CreateActionButton(parent, "Btn_Res_Next", "›", new Vector2(w - 38f, -296f), new Vector2(38f, 38f), RetroUIStyle.ButtonIdleBg, RetroUIStyle.HairlineSlate, RetroUIStyle.OffWhiteText, 20, FontStyle.Bold, () => CycleResolution(1));

            // Display Mode
            CreateToggleRow(parent, "DisplayMode", "Modo de tela", null, -354f, w, ToggleDisplayMode, out displayModeButton, out displayModeButtonBorder, out displayModeButtonText);

            // VSync
            CreateToggleRow(parent, "VSync", "VSync", null, -412f, w, ToggleVSync, out vSyncButton, out vSyncButtonBorder, out vSyncButtonText);

            // Bright Shadows
            CreateToggleRow(parent, "BrightShadows", "Sombras claras", "Clareia áreas escuras sem alterar a iluminação.", -472f, w, ToggleBrightShadows, out brightShadowsButton, out brightShadowsButtonBorder, out brightShadowsButtonText);
        }

        private void BuildAudioHudTab(Transform parent, float w)
        {
            CreateRowHeader(parent, "Audio_Label", "Volume geral", out audioValueText, "85%", 0f, w);
            audioSlider = CreateStyledSlider(
                parent,
                "Audio_Slider",
                0f,
                -30f,
                w,
                0f,
                1f,
                RetroUIStyle.AmberHighlight,
                OnAudioSliderChanged
            );

            CreateDivider(parent, 0f, -86f, w);

            CreateRowHeader(parent, "SubScale_Label", "Tamanho da legenda", out subtitleScaleValueText, "100%", -112f, w);
            subtitleScaleSlider = CreateStyledSlider(
                parent,
                "SubScale_Slider",
                0f,
                -142f,
                w,
                0.85f,
                1.35f,
                RetroUIStyle.AmberHighlight,
                OnSubtitleScaleSliderChanged
            );

            CreateToggleRow(
                parent,
                "InstantSubtitles",
                "Legendas instantâneas",
                "Exibe o texto completo sem animação de digitação.",
                -204f,
                w,
                ToggleInstantSubtitles,
                out instantSubtitlesButton,
                out instantSubtitlesButtonBorder,
                out instantSubtitlesButtonText
            );
        }

        private void BuildControlsTab(Transform parent, float w)
        {
            CreateRowHeader(parent, "Sensitivity_Label", "Sensibilidade", out sensitivityValueText, "1.00x", 0f, w);
            sensitivitySlider = CreateStyledSlider(
                parent,
                "Sensitivity_Slider",
                0f,
                -28f,
                w,
                0.25f,
                3.00f,
                RetroUIStyle.AmberHighlight,
                OnSensitivitySliderChanged
            );

            CreateRowHeader(parent, "Fov_Label", "Campo de visão", out fovValueText, "60°", -68f, w);
            fovSlider = CreateStyledSlider(
                parent,
                "Fov_Slider",
                0f,
                -96f,
                w,
                50f,
                85f,
                RetroUIStyle.AmberHighlight,
                OnFovSliderChanged
            );

            CreateRowHeader(parent, "Headbob_Label", "Balanço de câmera", out headbobValueText, "100%", -136f, w);
            headbobSlider = CreateStyledSlider(
                parent,
                "Headbob_Slider",
                0f,
                -164f,
                w,
                0f,
                1.5f,
                RetroUIStyle.AmberHighlight,
                OnHeadbobSliderChanged
            );

            CreateToggleRow(
                parent,
                "InvertY",
                "Inverter eixo Y",
                null,
                -212f,
                w,
                ToggleInvertY,
                out invertYButton,
                out invertYButtonBorder,
                out invertYButtonText
            );

            CreateDivider(parent, 0f, -270f, w);

            Text mapHeader = CreateLabel(parent, "ControlsMap_Header", "ATALHOS", RetroUIStyle.TypeCaption, FontStyle.Bold, RetroUIStyle.DimCaptionText, TextAnchor.MiddleLeft);
            PositionTopBox(mapHeader.rectTransform, 0f, -290f, w, 22f);

            (string key, string action)[] leftBindings =
            {
                ("WASD", "Mover"),
                ("Shift", "Correr"),
                ("Ctrl / C", "Agachar"),
                ("Botão Dir.", "Aproximar olhar"),
                ("E / Clique", "Interagir"),
                ("F", "Lanterna")
            };

            (string key, string action)[] rightBindings =
            {
                ("V", "Foco da lanterna"),
                ("I", "Itens"),
                ("J", "Anotações"),
                ("Tab", "Objetivo"),
                ("Esc", "Pausa e opções"),
                ("A / D / Scroll", "Sintonizar TV")
            };

            float colGap = 28f;
            float colW = (w - colGap) * 0.5f;
            for (int r = 0; r < leftBindings.Length; r++)
            {
                float rowY = -324f - r * 38f;
                CreateKeybindRow(parent, 0f, rowY, colW, leftBindings[r].key, leftBindings[r].action);
                CreateKeybindRow(parent, colW + colGap, rowY, colW, rightBindings[r].key, rightBindings[r].action);
            }
        }

        private void CreateKeybindRow(Transform parent, float x, float topY, float colW, string keyLabel, string actionLabel)
        {
            GameObject keyChip = new GameObject($"Key_{keyLabel}");
            keyChip.transform.SetParent(parent, false);
            Image chipBg = RetroUIStyle.ApplyPanelSurface(keyChip, RetroUIStyle.ObsidianSubPanel, RetroUIStyle.HairlineSlate);
            chipBg.raycastTarget = false;
            PositionTopBox(chipBg.rectTransform, x, topY, 128f, 30f);

            Text keyTxt = CreateLabel(keyChip.transform, "KeyLabel", keyLabel, RetroUIStyle.TypeCaption, FontStyle.Bold, RetroUIStyle.OffWhiteText, TextAnchor.MiddleCenter);
            StretchFull(keyTxt.rectTransform, 6f, 6f, 0f, 0f);

            Text actTxt = CreateLabel(parent, $"Act_{actionLabel}", actionLabel, RetroUIStyle.TypeCaption, FontStyle.Normal, RetroUIStyle.MutedSlateText, TextAnchor.MiddleLeft);
            PositionTopBox(actTxt.rectTransform, x + 142f, topY, colW - 142f, 30f);
        }

        private void BuildGameTab(Transform parent, float w)
        {
            GameObject stackObj = new GameObject("GameSession_Stack");
            stackObj.transform.SetParent(parent, false);
            gameTabContentRect = stackObj.AddComponent<RectTransform>();
            PositionTopBox(gameTabContentRect, 0f, 0f, w, 340f);

            VerticalLayoutGroup vlg = stackObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Button restartBtn = CreateLayoutActionButton(
                stackObj.transform,
                "Btn_RestartGame",
                "Reiniciar do Dia 1",
                48f,
                RetroUIStyle.ButtonIdleBg,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.OffWhiteText,
                RestartGameFromMenu
            );
            restartGameBtnObj = restartBtn.gameObject;

            Button menuBtn = CreateLayoutActionButton(
                stackObj.transform,
                "Btn_ReturnToMainMenu",
                "Voltar ao menu principal",
                48f,
                RetroUIStyle.ButtonIdleBg,
                RetroUIStyle.HairlineSlate,
                RetroUIStyle.OffWhiteText,
                ReturnToMainMenuFromSettings
            );
            returnToMenuBtnObj = menuBtn.gameObject;

            CreateLayoutActionButton(
                stackObj.transform,
                "Btn_QuitGame",
                "Sair do jogo",
                48f,
                RetroUIStyle.DangerBg,
                new Color(0.820f, 0.420f, 0.390f, 0.34f),
                RetroUIStyle.OxideCrimson,
                QuitGameFromMenu
            );

            gameSessionHintText = CreateLabel(
                stackObj.transform,
                "GameSession_Hint",
                "Reiniciar recomeça a partir do Dia 1.",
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

        private void CreateRowHeader(Transform parent, string name, string title, out Text valueText, string initialVal, float topY, float w)
        {
            Text lbl = CreateLabel(parent, name, title, RetroUIStyle.TypeBody, FontStyle.Normal, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(lbl.rectTransform, 0f, topY, w * 0.72f, 24f);

            valueText = CreateLabel(parent, name + "_Value", initialVal, RetroUIStyle.TypeCaption, FontStyle.Bold, RetroUIStyle.MutedSlateText, TextAnchor.MiddleRight);
            PositionTopBox(valueText.rectTransform, w * 0.72f, topY, w * 0.28f, 24f);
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
            out Text btnText)
        {
            bool hasHint = !string.IsNullOrEmpty(hint);
            Text t = CreateLabel(parent, keyName + "_Label", title, RetroUIStyle.TypeBody, FontStyle.Normal, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(t.rectTransform, 0f, topY, w - 180f, hasHint ? 24f : 38f);

            if (hasHint)
            {
                Text h = CreateLabel(parent, keyName + "_Hint", hint, RetroUIStyle.TypeCaption, FontStyle.Normal, RetroUIStyle.DimCaptionText, TextAnchor.MiddleLeft);
                PositionTopBox(h.rectTransform, 0f, topY - 25f, w - 180f, 20f);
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
            PlayerPrefs.Save();

            isSettingsOpen = false;
            AudioListener.pause = false;
            Time.timeScale = 1f;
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

            MainMenuUI menu = MainMenuUI.EnsureExists();
            if (menu != null)
            {
                menu.ShowMainMenu();
            }
        }

        private void RestartGameFromMenu()
        {
            CancelPendingBrightnessProbeRefresh();
            PlayerPrefs.Save();

            isSettingsOpen = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            InventoryState.ClearAll();
            DoorInteractable.PlayerHasSafeKey = false;
            ObjectiveHUD.IsBlockingModalOpen = false;
            SafeBoxPuzzle.CloseAnyOpenKeypad();
            DocumentJournalUI.Instance?.ClearRecords();
            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.CloseDocument(restorePlayerControls: false);
            }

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
            PlayerPrefs.Save();

            isSettingsOpen = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            ObjectiveHUD.IsBlockingModalOpen = false;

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
