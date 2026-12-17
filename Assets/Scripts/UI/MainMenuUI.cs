using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Core.Campaign;
using Canal420.Core.Persistence;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.Puzzles;

namespace Canal420.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        public static MainMenuUI Instance { get; internal set; }
        private static bool suppressAutoBootstrapForTests;
        public static bool SuppressAutoBootstrapForTests
        {
            get
            {
#if UNITY_EDITOR
                if (UnityEditor.SessionState.GetBool("Canal420_TestSuppressAutoBootstrap", false))
                    return true;
#endif
                return suppressAutoBootstrapForTests;
            }
            set
            {
                suppressAutoBootstrapForTests = value;
#if UNITY_EDITOR
                UnityEditor.SessionState.SetBool("Canal420_TestSuppressAutoBootstrap", value);
#endif
            }
        }

        private static bool pendingSkipMainMenuOnLoad = false;
        private static bool pendingSkipStudioLogoOnLoad = false;
        private static bool hasBootstrappedSceneHandle = false;
        private static SceneHandle lastBootstrappedSceneHandle;

        // Live 3D Sala de Estar title camera framing (verified unobstructed sightline across 16:9 / 16:10 / 21:9):
        // Left ~27% dark shelter holds editorial menu; right ~73% frames warm amber floor lamp glow, smoking ashtray & coffee table,
        // rainy south venetian window, VHS rack, and glowing 1995 CRT TV on the right golden rule-of-thirds intersection.
        private static readonly Vector3 ShowcaseCamPos = new Vector3(-1.96f, 1.06f, -2.42f);
        private static readonly Vector3 ShowcaseCamTarget = new Vector3(0.18f, 0.84f, -5.35f);
        private const float ShowcaseCamFov = 45f;

        public static Vector3 ShowcaseCameraPosition => ShowcaseCamPos;
        public static Vector3 ShowcaseCameraTarget => ShowcaseCamTarget;
        public static float ShowcaseCameraFov => ShowcaseCamFov;

        private sealed class MenuRowVisual
        {
            public GameObject root;
            public Button button;
            public Image bgImage;
            public Image accentBar;
            public Text labelText;
            public Text badgeText;
            public RectTransform labelRect;
            public bool isPrimary;
            public bool isCentered;
            public float hoverBlend;
        }

        private GameObject canvasRoot;
        private GameObject mainMenuPanel;
        private CanvasGroup mainMenuGroup;
        private GameObject endScreenPanel;
        private CanvasGroup endScreenGroup;

        private RawImage crtFallbackImage;
        private Texture2D crtFallbackTex;
        private Color32[] crtPixels;
        private const int CrtWidth = 192;
        private const int CrtHeight = 108;
        private float crtUpdateTimer = 0f;
        private float crtSyncBarY = 0.35f;
        private uint crtRngState = 0x4201995u;

        private Texture2D scrimGradTex;
        private Texture2D vignetteTex;

        private readonly List<MenuRowVisual> mainMenuRows = new List<MenuRowVisual>();
        private readonly List<MenuRowVisual> endScreenRows = new List<MenuRowVisual>();
        private MenuRowVisual continueRow;
        private MenuRowVisual playRow;
        private MenuRowVisual optionsRow;
        private MenuRowVisual quitRow;
        private MenuRowVisual endPlayAgainRow;
        private MenuRowVisual endMainMenuRow;
        private MenuRowVisual endQuitRow;
        private GameObject photosensitivityBannerObj;
        private Text photosensitivityTitleText;
        private Text photosensitivityBodyText;
        private Text photosensitivityAckText;
        private int selectedMainIndex = 0;
        private int selectedEndIndex = 0;
        private float navStickCooldown = 0f;

        private Text mainTitleText;
        private Text endTitleText;
        private Text endSubtitleText;
        private Font uiFont;

        // Saved main camera state for clean non-destructive restore when exiting title showcase
        private Camera showcaseCamera;
        private bool hasSavedCameraPose = false;
        private Vector3 savedCamLocalPos;
        private Quaternion savedCamLocalRot;
        private float savedCamFov = 60f;
        private bool isLive3DShowcaseActive = false;

        private bool isMainMenuOpen = false;
        private bool isEndScreenOpen = false;
        private bool isLaunching = false;
        private bool hasEnteredGameplay = false;
        private int lastObservedCheckpointDayIndex = 1;
        private Coroutine launchCoroutine;

        internal GameObject CanvasRootRef => canvasRoot;
        internal bool IsMainMenuOpenForTests { get => isMainMenuOpen; set => isMainMenuOpen = value; }
        internal void BuildUIIfNeededForTests() => BuildUIIfNeeded();

        public static bool IsMainMenuOpen => Instance != null && Instance.isMainMenuOpen;
        public static bool IsAnyOpen => Instance != null && (Instance.isMainMenuOpen || Instance.isEndScreenOpen);
        public bool IsEndScreenOpen => isEndScreenOpen;
        public bool IsLive3DShowcaseActive => isLive3DShowcaseActive;
        public bool IsLaunching => isLaunching;
        public int SelectedButtonIndex => isEndScreenOpen ? selectedEndIndex : selectedMainIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
            pendingSkipMainMenuOnLoad = false;
            pendingSkipStudioLogoOnLoad = false;
            hasBootstrappedSceneHandle = false;
            lastBootstrappedSceneHandle = default;
        }

        internal static void BootstrapForScene(Scene scene)
        {
            if (!Application.isPlaying || Application.isBatchMode || SuppressAutoBootstrapForTests)
                return;

            if (DayManager.Instance == null)
                return;

            Scene targetScene = scene.IsValid() ? scene : SceneManager.GetActiveScene();
            SceneHandle sceneHandle = targetScene.handle;
            if (Instance != null || (hasBootstrappedSceneHandle && lastBootstrappedSceneHandle.Equals(sceneHandle)))
                return;

            hasBootstrappedSceneHandle = true;
            lastBootstrappedSceneHandle = sceneHandle;
            MainMenuUI menu = EnsureExists();
            if (menu != null && !ConsumeSkipMainMenuFlag())
            {
                menu.ShowMainMenu();
            }
        }

        public static MainMenuUI EnsureExists()
        {
            if (Instance != null)
                return Instance;

            MainMenuUI existing = FindAnyObjectByType<MainMenuUI>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("MainMenuUI_Auto");
            if (DayManager.Instance != null)
            {
                go.transform.SetParent(DayManager.Instance.transform, false);
            }
            return go.AddComponent<MainMenuUI>();
        }

        public static void SaveDayCheckpoint(GameDay day)
        {
            SaveDayCheckpoint((int)day);
        }

        public static void SaveDayCheckpoint(int dayIndex)
        {
            int clamped = CampaignSkuRules.ClampDayForActiveSku(dayIndex);
            SaveSlotData slot;
            if (!SaveStorageService.TryLoadSlot(out slot, out _) || slot == null)
            {
                slot = new SaveSlotData();
            }

            slot.currentDayIndex = clamped;
            PopulateSlotProgressFromRuntime(slot);
            SaveStorageService.SaveSlot(slot);
        }

        public static void PersistCurrentProgressToSlot()
        {
            if (!SaveStorageService.TryLoadSlot(out SaveSlotData slot, out _) || slot == null)
                return;

            if (DayManager.Instance != null)
            {
                int activeNum = Mathf.Max((int)DayManager.Instance.CurrentDay, DayManager.Instance.ActiveCampaignDayNumber);
                if (activeNum >= 1 && activeNum <= CampaignSkuRules.ActiveMaxDay)
                    slot.currentDayIndex = activeNum;
            }
            PopulateSlotProgressFromRuntime(slot);
            SaveStorageService.SaveSlot(slot);
        }

        private static void PopulateSlotProgressFromRuntime(SaveSlotData slot)
        {
            if (slot == null)
                return;

            if (DayManager.Instance != null)
            {
                slot.completedFlags = DayManager.Instance.ExportCompletedFlags();
            }
            if (DocumentJournalUI.Instance != null)
            {
                slot.discoveredDocumentIds = DocumentJournalUI.Instance.ExportDiscoveredDocumentIds();
                slot.discoveredClueIds = DocumentJournalUI.Instance.ExportDiscoveredClueIds();
                slot.journalDocuments = DocumentJournalUI.Instance.ExportDocumentRecords();
                slot.journalClues = DocumentJournalUI.Instance.ExportClueRecords();
            }
            if (InventoryState.ExportOwnedItemIds() is List<string> owned && owned.Count > 0)
            {
                slot.carryOverItemIds = owned;
            }
            else if (DayManager.Instance != null)
            {
                slot.carryOverItemIds = new List<string>();
            }
        }

        public static int GetSavedDayCheckpointIndex()
        {
            return SaveStorageService.GetSavedDayIndex(1);
        }

        public static GameDay GetSavedDayCheckpoint()
        {
            int saved = GetSavedDayCheckpointIndex();
            switch (saved)
            {
                case 2: return GameDay.Day2;
                case 3: return GameDay.Day3;
                default: return saved >= 4 ? GameDay.Day4_Prelude : GameDay.Day1;
            }
        }

        public static bool HasSavedDayCheckpoint()
        {
            return SaveStorageService.HasSaveSlot();
        }

        public static void ClearDayCheckpoint()
        {
            SaveStorageService.DeleteSlot();
        }

        public static void SkipMainMenuAndLogoOnNextLoad(bool skipMainMenu, bool skipStudioLogo)
        {
            pendingSkipMainMenuOnLoad = skipMainMenu;
            pendingSkipStudioLogoOnLoad = skipStudioLogo;
        }

        public static bool PeekSkipMainMenuFlag()
        {
            return pendingSkipMainMenuOnLoad;
        }

        public static bool ConsumeSkipMainMenuFlag()
        {
            bool val = pendingSkipMainMenuOnLoad;
            pendingSkipMainMenuOnLoad = false;
            return val;
        }

        public static bool ConsumeSkipStudioLogoFlag()
        {
            bool val = pendingSkipStudioLogoOnLoad;
            pendingSkipStudioLogoOnLoad = false;
            return val;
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
            EnsureEventSystemExists();
            BuildUIIfNeeded();
        }

        private void OnDestroy()
        {
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
            RestoreShowcaseCameraIfNeeded();

            if (isMainMenuOpen || isEndScreenOpen)
            {
                isMainMenuOpen = false;
                isEndScreenOpen = false;
                isLaunching = false;
                ModalCoordinator.PopModal(ModalId.MainMenu, restoreControls: false);
                ModalCoordinator.PopModal(ModalId.EndScreen, restoreControls: false);
                Time.timeScale = 1f;
            }

            if (Instance == this)
            {
                Instance = null;
                hasBootstrappedSceneHandle = false;
                lastBootstrappedSceneHandle = default(SceneHandle);
            }

            DestroyRuntimeTexture(ref crtFallbackTex);
            DestroyRuntimeTexture(ref scrimGradTex);
            DestroyRuntimeTexture(ref vignetteTex);

            if (canvasRoot != null)
            {
                if (Application.isPlaying) Destroy(canvasRoot);
                else DestroyImmediate(canvasRoot);
                canvasRoot = null;
            }
        }

        private static void DestroyRuntimeTexture(ref Texture2D tex)
        {
            if (tex == null) return;
            if (Application.isPlaying) Destroy(tex);
            else DestroyImmediate(tex);
            tex = null;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (isMainMenuOpen)
            {
                if (!ObjectiveHUD.IsBlockingModalOpen) ObjectiveHUD.IsBlockingModalOpen = true;
                if (Time.timeScale < 0.99f && (GameSettingsUI.Instance == null || !GameSettingsUI.Instance.IsOpen))
                {
                    Time.timeScale = 1f;
                }

                bool settingsOpen = GameSettingsUI.Instance != null && GameSettingsUI.Instance.IsOpen;
                if (!settingsOpen)
                {
                    if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
                    if (!Cursor.visible) Cursor.visible = true;
                }

                AnimateRowHighlights(mainMenuRows, selectedMainIndex, dt);

                if (!isLaunching && mainMenuGroup != null && mainMenuGroup.alpha < 1f)
                {
                    mainMenuGroup.alpha = Mathf.MoveTowards(mainMenuGroup.alpha, 1f, dt * 3.0f);
                }

                if (!isLaunching && !settingsOpen)
                {
                    HandleMenuNavigation(mainMenuRows, ref selectedMainIndex, allowEscToOptions: true);
                }

                if (!isLive3DShowcaseActive)
                {
                    UpdateCrtFallbackAnimation(dt);
                }
                return;
            }

            if (isEndScreenOpen)
            {
                if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
                if (!Cursor.visible) Cursor.visible = true;

                UpdateCrtFallbackAnimation(dt);
                AnimateRowHighlights(endScreenRows, selectedEndIndex, dt);

                if (endScreenGroup != null && endScreenGroup.alpha < 1f)
                {
                    endScreenGroup.alpha = Mathf.MoveTowards(endScreenGroup.alpha, 1f, dt * 2.2f);
                }

                HandleMenuNavigation(endScreenRows, ref selectedEndIndex, allowEscToOptions: false);
                return;
            }

            if (DayManager.Instance != null && !DayManager.Instance.IsTransitioning && !DayManager.Instance.IsDemoEnded)
            {
                hasEnteredGameplay = true;
                int currentIdx = Mathf.Max((int)DayManager.Instance.CurrentDay, DayManager.Instance.ActiveCampaignDayNumber);
                int maxAutoSaveDay = CampaignSkuRules.IsDemoSku ? 3 : Mathf.Max(3, CampaignSkuRules.ActiveMaxDay - 1);
                if (currentIdx >= 1 && currentIdx <= maxAutoSaveDay &&
                    currentIdx != lastObservedCheckpointDayIndex)
                {
                    lastObservedCheckpointDayIndex = currentIdx;
                    SaveDayCheckpoint(currentIdx);
                }
            }
        }

        private void LateUpdate()
        {
            if (isMainMenuOpen && isLive3DShowcaseActive && showcaseCamera != null)
            {
                UpdateLiveShowcaseCameraPose();
            }
        }

        public void ShowMainMenu()
        {
            EnsureEventSystemExists();
            BuildUIIfNeeded();

            if (launchCoroutine != null)
            {
                StopCoroutine(launchCoroutine);
                launchCoroutine = null;
            }

            isLaunching = false;
            isEndScreenOpen = false;
            isMainMenuOpen = true;
            ModalCoordinator.PopModal(ModalId.EndScreen, restoreControls: false);
            ModalCoordinator.PushModal(ModalId.MainMenu, forceTimeScaleOneWhenTop: true);

            if (DayManager.Instance != null)
            {
                DayManager.Instance.EnterMainMenuShowcase();
            }

            ActivateShowcaseCameraIfAvailable();

            if (endScreenPanel != null) endScreenPanel.SetActive(false);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
            if (mainMenuGroup != null)
            {
                mainMenuGroup.alpha = 0f;
                mainMenuGroup.interactable = true;
                mainMenuGroup.blocksRaycasts = true;
            }

            RefreshContinueButtonState();
            selectedMainIndex = FindFirstActiveRowIndex(mainMenuRows);
            SnapRowHighlightsImmediate(mainMenuRows, selectedMainIndex);
            SyncBackdropVisibility();

            if (!isLive3DShowcaseActive)
            {
                UpdateCrtFallbackFrame();
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void HideMainMenu()
        {
            if (!isMainMenuOpen)
                return;

            isMainMenuOpen = false;
            isLaunching = false;
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            RestoreShowcaseCameraIfNeeded();
            SyncBackdropVisibility();

            if (DayManager.Instance != null)
            {
                DayManager.Instance.ExitMainMenuShowcase();
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if (!isEndScreenOpen)
            {
                ModalCoordinator.PopModal(
                    ModalId.MainMenu,
                    restoreControls: false,
                    suppressInteractionSeconds: 0.30f);
                Time.timeScale = 1f;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                ModalCoordinator.PopModal(ModalId.MainMenu, restoreControls: false);
            }
        }

        public void ShowEndScreen(string title = null, string subtitle = null)
        {
            EnsureEventSystemExists();
            BuildUIIfNeeded();

            if (launchCoroutine != null)
            {
                StopCoroutine(launchCoroutine);
                launchCoroutine = null;
            }

            isLaunching = false;
            isMainMenuOpen = false;
            isEndScreenOpen = true;
            ModalCoordinator.PopModal(ModalId.MainMenu, restoreControls: false);
            ModalCoordinator.PushModal(ModalId.EndScreen, forceTimeScaleOneWhenTop: true);
            RestoreShowcaseCameraIfNeeded();

            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (endScreenPanel != null) endScreenPanel.SetActive(true);
            if (endScreenGroup != null) endScreenGroup.alpha = 0f;

            selectedEndIndex = FindFirstActiveRowIndex(endScreenRows);
            SnapRowHighlightsImmediate(endScreenRows, selectedEndIndex);
            SyncBackdropVisibility();
            UpdateCrtFallbackFrame();

            if (endTitleText != null) endTitleText.text = string.IsNullOrWhiteSpace(title) ? LocalizationService.Get("game.title", "CANAL 420") : title;
            if (endSubtitleText != null) endSubtitleText.text = string.IsNullOrWhiteSpace(subtitle) ? LocalizationService.Get("menu.end_subtitle", "Fim da demonstração. Obrigado por jogar.") : subtitle;

            PlayerController pc = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
            if (pc != null)
            {
                pc.SetControlsEnabled(false, false, false);
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void ActivateShowcaseCameraIfAvailable()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                PlayerController pc = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
                if (pc != null && pc.CameraTransform != null)
                {
                    cam = pc.CameraTransform.GetComponent<Camera>();
                }
            }

            if (cam == null)
            {
                isLive3DShowcaseActive = false;
                return;
            }

            if (!hasSavedCameraPose || showcaseCamera != cam)
            {
                showcaseCamera = cam;
                savedCamLocalPos = cam.transform.localPosition;
                savedCamLocalRot = cam.transform.localRotation;
                savedCamFov = cam.fieldOfView;
                hasSavedCameraPose = true;
            }

            isLive3DShowcaseActive = true;
            UpdateLiveShowcaseCameraPose();

            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.SnapOcclusionImmediate();
            }
        }

        private void UpdateLiveShowcaseCameraPose()
        {
            if (showcaseCamera == null) return;

            float t = Time.unscaledTime;
            Vector3 drift = new Vector3(
                Mathf.Sin(t * 0.31f) * 0.016f,
                Mathf.Sin(t * 0.48f + 0.8f) * 0.008f,
                Mathf.Cos(t * 0.25f) * 0.010f
            );
            Vector3 targetDrift = new Vector3(
                Mathf.Cos(t * 0.21f) * 0.014f,
                Mathf.Sin(t * 0.36f + 1.4f) * 0.008f,
                0f
            );

            Vector3 camPos = ShowcaseCamPos + drift;
            Vector3 lookAt = ShowcaseCamTarget + targetDrift;

            showcaseCamera.transform.position = camPos;
            showcaseCamera.transform.rotation = Quaternion.LookRotation((lookAt - camPos).normalized, Vector3.up);
            showcaseCamera.fieldOfView = ShowcaseCamFov;
        }

        private void RestoreShowcaseCameraIfNeeded()
        {
            if (hasSavedCameraPose && showcaseCamera != null)
            {
                showcaseCamera.transform.localPosition = savedCamLocalPos;
                showcaseCamera.transform.localRotation = savedCamLocalRot;
                PlayerController pc = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
                showcaseCamera.fieldOfView = pc != null ? pc.BaseFOV : savedCamFov;
            }
            hasSavedCameraPose = false;
            isLive3DShowcaseActive = false;
        }

        private void RefreshContinueButtonState()
        {
            bool hasSave = HasSavedDayCheckpoint();
            if (continueRow != null)
            {
                continueRow.root.SetActive(hasSave);
                if (continueRow.button != null) continueRow.button.interactable = hasSave;
                if (hasSave)
                {
                    int d = GetSavedDayCheckpointIndex();
                    if (continueRow.labelText != null) continueRow.labelText.text = LocalizationService.Get("menu.continue", "Continuar");
                    if (continueRow.badgeText != null)
                    {
                        continueRow.badgeText.text = LocalizationService.Format("menu.day_badge", "Dia {0}", d);
                        continueRow.badgeText.gameObject.SetActive(true);
                    }
                }
            }

            if (playRow != null)
            {
                playRow.isPrimary = !hasSave;
                if (playRow.labelText != null)
                {
                    playRow.labelText.text = hasSave
                        ? LocalizationService.Get("menu.new_game", "Novo jogo")
                        : LocalizationService.Get("menu.play", "Jogar");
                    playRow.labelText.fontSize = hasSave ? 19 : 22;
                    playRow.labelText.fontStyle = hasSave ? FontStyle.Normal : FontStyle.Bold;
                }
                LayoutElement playLe = playRow.root != null ? playRow.root.GetComponent<LayoutElement>() : null;
                if (playLe != null)
                {
                    playLe.preferredHeight = hasSave ? 46f : 52f;
                }
                ApplyRowVisualState(playRow);
            }
        }

        internal void OnPlayClicked()
        {
            if (isLaunching) return;
            PlayMenuClick(0.38f, 0.96f);

            InventoryState.ClearAll();
            DoorInteractable.PlayerHasSafeKey = false;
            SafeBoxPuzzle.CloseAnyOpenKeypad();
            DocumentJournalUI.Instance?.ClearRecords();
            SaveStorageService.DeleteSlot();
            SaveDayCheckpoint(GameDay.Day1);

            bool needsReload = hasEnteredGameplay ||
                (DayManager.Instance != null &&
                 !DayManager.Instance.IsMainMenuShowcaseActive &&
                 (DayManager.Instance.CurrentDay != GameDay.Day1 ||
                  DayManager.Instance.IsTransitioning ||
                  DayManager.Instance.IsDemoEnded));

            launchCoroutine = StartCoroutine(LaunchFromMenuRoutine(
                isContinue: false,
                targetDay: GameDay.Day1,
                reloadScene: needsReload));
        }

        internal void OnContinueClicked()
        {
            if (isLaunching) return;
            if (!SaveStorageService.TryLoadSlot(out SaveSlotData loadedSlot, out _) || loadedSlot == null)
            {
                OnPlayClicked();
                return;
            }

            PlayMenuClick(0.38f, 1.02f);

            int targetDayIndex = CampaignSkuRules.ClampDayForActiveSku(loadedSlot.currentDayIndex);
            GameDay targetDay = targetDayIndex == 2 ? GameDay.Day2 : (targetDayIndex == 3 ? GameDay.Day3 : (targetDayIndex >= 4 ? GameDay.Day4_Prelude : GameDay.Day1));
            InventoryState.ClearAll();
            DoorInteractable.PlayerHasSafeKey = false;
            SafeBoxPuzzle.CloseAnyOpenKeypad();

            DocumentJournalUI journal = DocumentJournalUI.EnsureExists();
            if (journal != null)
            {
                journal.HydrateFromSave(loadedSlot);
            }

            launchCoroutine = StartCoroutine(LaunchFromMenuRoutine(
                isContinue: true,
                targetDay: targetDay,
                reloadScene: false,
                continueSlot: loadedSlot));
        }

        private IEnumerator LaunchFromMenuRoutine(bool isContinue, GameDay targetDay, bool reloadScene, SaveSlotData continueSlot = null)
        {
            isLaunching = true;
            if (mainMenuGroup != null)
            {
                mainMenuGroup.interactable = false;
                mainMenuGroup.blocksRaycasts = false;
            }

            const float fadeDuration = 0.42f;
            float elapsed = 0f;
            float startMenuAlpha = mainMenuGroup != null ? mainMenuGroup.alpha : 1f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeDuration));
                if (mainMenuGroup != null) mainMenuGroup.alpha = Mathf.Lerp(startMenuAlpha, 0f, u);
                if (DayManager.Instance != null) DayManager.Instance.SetBlackFadeAlphaImmediate(u);
                yield return null;
            }

            if (mainMenuGroup != null) mainMenuGroup.alpha = 0f;
            if (DayManager.Instance != null) DayManager.Instance.SetBlackFadeAlphaImmediate(1f);

            launchCoroutine = null;
            isLaunching = false;

            if (reloadScene)
            {
                HideMainMenu();
                SkipMainMenuAndLogoOnNextLoad(skipMainMenu: true, skipStudioLogo: false);
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                yield break;
            }

            hasEnteredGameplay = true;
            if (isContinue)
            {
                lastObservedCheckpointDayIndex = continueSlot != null ? CampaignSkuRules.ClampDayForActiveSku(continueSlot.currentDayIndex) : (int)targetDay;
                HideMainMenu();
                if (DayManager.Instance != null)
                {
                    DayManager.Instance.QueueContinueSlotForNextSetup(continueSlot);
                    DayManager.Instance.TransitionToDay(targetDay, forceImmediateOverride: true, instantCut: true);
                }
            }
            else
            {
                HideMainMenu();
                if (DayManager.Instance != null)
                {
                    DayManager.Instance.BeginNewGameFromMainMenu();
                }
            }
        }

        private void OnOptionsClicked()
        {
            if (isLaunching) return;
            PlayMenuClick(0.32f, 1.0f);
            if (GameSettingsUI.Instance != null)
            {
                GameSettingsUI.Instance.OpenSettingsMenu();
            }
        }

        private void OnPlayAgainFromEndClicked()
        {
            PlayMenuClick(0.38f, 0.96f);
            ResetSessionForSceneReload(skipMainMenu: true, skipStudioLogo: true, clearSaveSlot: true);
        }

        private void OnReturnToMainMenuFromEndClicked()
        {
            PlayMenuClick(0.34f, 0.92f);
            ResetSessionForSceneReload(skipMainMenu: false, skipStudioLogo: true, clearSaveSlot: false);
        }

        private void ResetSessionForSceneReload(bool skipMainMenu, bool skipStudioLogo, bool clearSaveSlot = false)
        {
            isEndScreenOpen = false;
            isMainMenuOpen = false;
            isLaunching = false;
            RestoreShowcaseCameraIfNeeded();
            InventoryState.ClearAll();
            DoorInteractable.PlayerHasSafeKey = false;
            SafeBoxPuzzle.CloseAnyOpenKeypad();
            DocumentJournalUI.Instance?.ClearRecords();
            if (clearSaveSlot)
            {
                SaveStorageService.DeleteSlot();
            }
            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.CloseDocument(restorePlayerControls: false);
            }
            ModalCoordinator.ClearAllModals(restoreControls: false);

            SkipMainMenuAndLogoOnNextLoad(skipMainMenu, skipStudioLogo);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnQuitClicked()
        {
            PlayMenuClick(0.32f, 0.86f);
            PreferenceStore.Save();
            ModalCoordinator.ClearAllModals(restoreControls: false);

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void PlayMenuClick(float vol, float pitch)
        {
            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayMenuClick(vol, pitch);
            }
        }

        private void HandleMenuNavigation(List<MenuRowVisual> rows, ref int selectedIdx, bool allowEscToOptions)
        {
            if (rows == null || rows.Count == 0) return;

            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;

            if (allowEscToOptions && kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (!ObjectiveHUD.WasModalClosedRecently(2))
                {
                    OnOptionsClicked();
                }
                return;
            }

            int dir = 0;
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) dir = -1;
                else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) dir = 1;
            }

            navStickCooldown = Mathf.Max(0f, navStickCooldown - Time.unscaledDeltaTime);
            if (dir == 0 && pad != null)
            {
                if (pad.dpad.up.wasPressedThisFrame) dir = -1;
                else if (pad.dpad.down.wasPressedThisFrame) dir = 1;
                else if (navStickCooldown <= 0f)
                {
                    float sy = pad.leftStick.y.ReadValue();
                    if (sy > 0.65f) { dir = -1; navStickCooldown = 0.22f; }
                    else if (sy < -0.65f) { dir = 1; navStickCooldown = 0.22f; }
                }
            }

            if (dir != 0)
            {
                int next = StepActiveRowIndex(rows, selectedIdx, dir);
                if (next != selectedIdx)
                {
                    selectedIdx = next;
                    PlayMenuClick(0.16f, dir < 0 ? 1.08f : 0.96f);
                }
            }

            bool confirm = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                        || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (confirm && selectedIdx >= 0 && selectedIdx < rows.Count)
            {
                MenuRowVisual active = rows[selectedIdx];
                if (active != null && active.root.activeSelf && active.button != null && active.button.interactable)
                {
                    active.button.onClick.Invoke();
                }
            }
        }

        private static int FindFirstActiveRowIndex(List<MenuRowVisual> rows)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] != null && rows[i].root != null && rows[i].root.activeSelf)
                    return i;
            }
            return 0;
        }

        private static int StepActiveRowIndex(List<MenuRowVisual> rows, int current, int dir)
        {
            int count = rows.Count;
            if (count == 0) return 0;
            for (int step = 1; step <= count; step++)
            {
                int cand = (current + dir * step + count * 4) % count;
                if (rows[cand] != null && rows[cand].root != null && rows[cand].root.activeSelf)
                    return cand;
            }
            return current;
        }

        private static void SnapRowHighlightsImmediate(List<MenuRowVisual> rows, int selectedIdx)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                MenuRowVisual r = rows[i];
                if (r == null) continue;
                r.hoverBlend = (i == selectedIdx) ? 1f : 0f;
                ApplyRowVisualState(r);
            }
        }

        private static void AnimateRowHighlights(List<MenuRowVisual> rows, int selectedIdx, float dt)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                MenuRowVisual r = rows[i];
                if (r == null || r.root == null || !r.root.activeSelf) continue;
                float target = (i == selectedIdx) ? 1f : 0f;
                r.hoverBlend = Mathf.MoveTowards(r.hoverBlend, target, dt * 8.5f);
                ApplyRowVisualState(r);
            }
        }

        private static void ApplyRowVisualState(MenuRowVisual r)
        {
            float b = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(r.hoverBlend));

            if (r.bgImage != null)
            {
                Color activeWash = new Color(0.918f, 0.902f, 0.863f, r.isCentered ? 0.040f : 0.048f);
                Color idleWash = new Color(0.918f, 0.902f, 0.863f, 0.002f);
                r.bgImage.color = Color.Lerp(idleWash, activeWash, b);
            }

            if (r.accentBar != null)
            {
                Color barCol = RetroUIStyle.AmberHighlight;
                barCol.a = Mathf.Lerp(0f, 0.96f, b);
                r.accentBar.color = barCol;
                RectTransform barRt = r.accentBar.rectTransform;
                if (r.isCentered)
                {
                    barRt.sizeDelta = new Vector2(Mathf.Lerp(12f, 56f, b), 2f);
                }
                else
                {
                    barRt.sizeDelta = new Vector2(2f, Mathf.Lerp(8f, 24f, b));
                }
            }

            if (r.labelText != null)
            {
                Color idleTxt = r.isPrimary
                    ? new Color(0.78f, 0.76f, 0.72f, 0.92f)
                    : RetroUIStyle.MutedSlateText;
                Color activeTxt = RetroUIStyle.OffWhiteText;
                r.labelText.color = Color.Lerp(idleTxt, activeTxt, b);
            }

            if (r.labelRect != null && !r.isCentered)
            {
                r.labelRect.offsetMin = new Vector2(Mathf.Lerp(0f, 16f, b), 0f);
                r.labelRect.offsetMax = new Vector2(-84f, 0f);
            }

            if (r.badgeText != null)
            {
                Color badgeIdle = new Color(0.820f, 0.659f, 0.416f, 0.68f);
                Color badgeActive = RetroUIStyle.AmberHighlight;
                r.badgeText.color = Color.Lerp(badgeIdle, badgeActive, b);
            }
        }

        private void UpdateCrtFallbackAnimation(float unscaledDt)
        {
            crtUpdateTimer += unscaledDt;
            crtSyncBarY -= unscaledDt * 0.12f;
            if (crtSyncBarY < -0.15f) crtSyncBarY = 1.15f;

            if (crtUpdateTimer >= 0.06f)
            {
                crtUpdateTimer = 0f;
                UpdateCrtFallbackFrame();
            }
        }

        private void UpdateCrtFallbackFrame()
        {
            if (crtFallbackTex == null || crtPixels == null)
                return;

            for (int y = 0; y < CrtHeight; y++)
            {
                float ny = (float)y / CrtHeight;
                float scanline = (y % 2 == 0) ? 0.80f : 1.0f;
                float syncDist = Mathf.Abs(ny - crtSyncBarY);
                float syncBoost = syncDist < 0.08f ? (1f - syncDist / 0.08f) * 0.05f : 0f;
                float edgeVigY = 1f - Mathf.Pow(Mathf.Abs(ny - 0.5f) * 2f, 2.2f) * 0.45f;

                for (int x = 0; x < CrtWidth; x++)
                {
                    float nx = (float)x / CrtWidth;
                    float edgeVigX = 1f - Mathf.Pow(Mathf.Abs(nx - 0.5f) * 2f, 2.2f) * 0.40f;
                    float vig = Mathf.Clamp01(edgeVigX * edgeVigY);

                    crtRngState ^= crtRngState << 13;
                    crtRngState ^= crtRngState >> 17;
                    crtRngState ^= crtRngState << 5;
                    float n = (crtRngState & 0xFF) / 255f;

                    float snow = (n > 0.965f ? 0.09f : n * 0.026f) + syncBoost;
                    float baseLuma = (0.016f + snow) * scanline * vig;

                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(baseLuma * 210f), 0, 255);
                    byte g = (byte)Mathf.Clamp(Mathf.RoundToInt((baseLuma + 0.004f * vig) * 234f), 0, 255);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt((baseLuma + 0.009f * vig) * 246f), 0, 255);
                    crtPixels[y * CrtWidth + x] = new Color32(r, g, b, 255);
                }
            }

            crtFallbackTex.SetPixels32(crtPixels);
            crtFallbackTex.Apply(false, false);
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

            canvasRoot = new GameObject("HUD_MainMenu_Auto");
#if UNITY_EDITOR
            // O preview de teste pertence ao host efêmero e nunca à cena salva.
            if (!Application.isPlaying)
            {
                canvasRoot.hideFlags = HideFlags.DontSaveInEditor;
                canvasRoot.transform.SetParent(transform, false);
            }
#endif
            RetroUIStyle.ConfigureOverlayCanvas(canvasRoot, sortingOrder: 120, addRaycaster: true);

            crtFallbackTex = new Texture2D(CrtWidth, CrtHeight, TextureFormat.RGBA32, false)
            {
                name = "MainMenu_CRTFallbackTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            crtPixels = new Color32[CrtWidth * CrtHeight];
            UpdateCrtFallbackFrame();

            scrimGradTex = BuildLeftGradientScrimTexture();
            vignetteTex = BuildSoftVignetteTexture();

            // Fallback dark backdrop (ONLY shown on EndScreen or if no 3D camera exists — NEVER blocks the live 3D title scene)
            GameObject crtBgObj = new GameObject("CRT_Standby_Backdrop");
            crtBgObj.transform.SetParent(canvasRoot.transform, false);
            crtFallbackImage = crtBgObj.AddComponent<RawImage>();
            crtFallbackImage.texture = crtFallbackTex;
            crtFallbackImage.color = Color.white;
            crtFallbackImage.raycastTarget = false;
            StretchFull(crtFallbackImage.rectTransform);

            BuildMainMenuPanel();
            BuildEndScreenPanel();

            mainMenuPanel.SetActive(false);
            endScreenPanel.SetActive(false);
            SyncBackdropVisibility();
        }

        private void SyncBackdropVisibility()
        {
            if (crtFallbackImage != null)
            {
                bool showFallback = isEndScreenOpen || (isMainMenuOpen && !isLive3DShowcaseActive);
                if (crtFallbackImage.gameObject.activeSelf != showFallback)
                    crtFallbackImage.gameObject.SetActive(showFallback);
            }
        }

        private static Texture2D BuildLeftGradientScrimTexture()
        {
            const int w = 256;
            Texture2D tex = new Texture2D(w, 1, TextureFormat.RGBA32, false)
            {
                name = "MainMenu_LeftScrimGrad",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color32[] px = new Color32[w];
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                // Soft warm-charcoal editorial shelter behind the left menu column (0..0.24),
                // smooth filmic feather (0.24..0.44), and crystal-clear 0% alpha over the 3D room & CRT TV (0.44..1.0).
                float a;
                if (u < 0.24f)
                {
                    a = Mathf.Lerp(0.86f, 0.66f, u / 0.24f);
                }
                else if (u < 0.44f)
                {
                    float t = (u - 0.24f) / 0.20f;
                    a = Mathf.Lerp(0.66f, 0.0f, Mathf.SmoothStep(0f, 1f, t));
                }
                else
                {
                    a = 0f;
                }
                px[x] = new Color32(8, 8, 7, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D BuildSoftVignetteTexture()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "MainMenu_VignetteTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = (y / (float)(size - 1) - 0.5f) * 2f;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x / (float)(size - 1) - 0.5f) * 2f;
                    float r = Mathf.Sqrt(dx * dx * 0.78f + dy * dy * 1.12f);
                    float edge = Mathf.SmoothStep(0.72f, 1.38f, r);
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(edge * 0.36f) * 255f);
                    px[y * size + x] = new Color32(5, 5, 5, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private void BuildMainMenuPanel()
        {
            mainMenuPanel = new GameObject("MainMenu_Panel");
            mainMenuPanel.transform.SetParent(canvasRoot.transform, false);
            mainMenuGroup = mainMenuPanel.AddComponent<CanvasGroup>();
            Image hitBlock = mainMenuPanel.AddComponent<Image>();
            hitBlock.color = new Color(0f, 0f, 0f, 0.001f);
            hitBlock.raycastTarget = true;
            StretchFull(hitBlock.rectTransform);

            // 1. Left-to-right gradient scrim keeping the live 3D living room & glowing CRT unobstructed
            GameObject scrimObj = new GameObject("Overlay_LeftScrim");
            scrimObj.transform.SetParent(mainMenuPanel.transform, false);
            RawImage scrimImg = scrimObj.AddComponent<RawImage>();
            scrimImg.texture = scrimGradTex;
            scrimImg.color = Color.white;
            scrimImg.raycastTarget = false;
            StretchFull(scrimImg.rectTransform);

            // 2. Subtle optical lens vignette
            GameObject vigObj = new GameObject("Overlay_Vignette");
            vigObj.transform.SetParent(mainMenuPanel.transform, false);
            RawImage vigImg = vigObj.AddComponent<RawImage>();
            vigImg.texture = vignetteTex;
            vigImg.color = Color.white;
            vigImg.raycastTarget = false;
            StretchFull(vigImg.rectTransform);

            // 3. Restrained Left Editorial Column (title + subtle hairline + borderless actions)
            GameObject column = new GameObject("MainMenu_Column");
            column.transform.SetParent(mainMenuPanel.transform, false);
            RectTransform colRt = column.AddComponent<RectTransform>();
            colRt.anchorMin = new Vector2(0f, 0.5f);
            colRt.anchorMax = new Vector2(0f, 0.5f);
            colRt.pivot = new Vector2(0f, 0.5f);
            colRt.anchoredPosition = new Vector2(104f, 8f);
            colRt.sizeDelta = new Vector2(440f, 430f);

            mainTitleText = CreateText(
                column.transform,
                "Title_Canal420",
                LocalizationService.Get("game.title", "CANAL 420"),
                RetroUIStyle.TypeDisplay,
                FontStyle.Bold,
                RetroUIStyle.OffWhiteText,
                TextAnchor.MiddleLeft);
            mainTitleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetTopLeftBox(mainTitleText.rectTransform, 0f, 0f, 440f, 84f);
            Shadow titleShadow = mainTitleText.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            titleShadow.effectDistance = new Vector2(0f, -3f);

            GameObject accentRule = new GameObject("Title_Hairline");
            accentRule.transform.SetParent(column.transform, false);
            Image ruleImg = accentRule.AddComponent<Image>();
            ruleImg.color = new Color(0.820f, 0.659f, 0.416f, 0.55f);
            ruleImg.raycastTarget = false;
            SetTopLeftBox(ruleImg.rectTransform, 2f, -96f, 52f, 1f);

            GameObject btnStack = new GameObject("Menu_ButtonStack");
            btnStack.transform.SetParent(column.transform, false);
            RectTransform stackRt = btnStack.AddComponent<RectTransform>();
            SetTopLeftBox(stackRt, 0f, -148f, 340f, 260f);
            VerticalLayoutGroup vlg = btnStack.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            mainMenuRows.Clear();
            continueRow = CreateMenuRow(btnStack.transform, "Btn_Continue", LocalizationService.Get("menu.continue", "Continuar"), primary: true, centered: false, OnContinueClicked, mainMenuRows, isMainMenu: true);
            playRow = CreateMenuRow(btnStack.transform, "Btn_Play", LocalizationService.Get("menu.play", "Jogar"), primary: true, centered: false, OnPlayClicked, mainMenuRows, isMainMenu: true);
            optionsRow = CreateMenuRow(btnStack.transform, "Btn_Options", LocalizationService.Get("menu.options", "Opções"), primary: false, centered: false, OnOptionsClicked, mainMenuRows, isMainMenu: true);
            quitRow = CreateMenuRow(btnStack.transform, "Btn_Quit", LocalizationService.Get("menu.quit", "Sair"), primary: false, centered: false, OnQuitClicked, mainMenuRows, isMainMenu: true);

            BuildPhotosensitivityBanner();
        }

        private void BuildPhotosensitivityBanner()
        {
            photosensitivityBannerObj = new GameObject("Photosensitivity_Notice");
            photosensitivityBannerObj.transform.SetParent(mainMenuPanel.transform, false);
            Image bg = RetroUIStyle.ApplyPanelSurface(photosensitivityBannerObj, RetroUIStyle.ObsidianPanel, RetroUIStyle.HairlineSlate);
            RectTransform rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(104f, 36f);
            rt.sizeDelta = new Vector2(560f, 76f);

            photosensitivityTitleText = CreateText(
                photosensitivityBannerObj.transform,
                "Photo_Title",
                LocalizationService.Get("menu.photosensitivity_title", "AVISO DE FOTOSSENSIBILIDADE"),
                RetroUIStyle.TypeCaption,
                FontStyle.Bold,
                RetroUIStyle.AmberHighlight,
                TextAnchor.MiddleLeft);
            SetTopLeftBox(photosensitivityTitleText.rectTransform, 14f, -8f, 410f, 20f);

            photosensitivityBodyText = CreateText(
                photosensitivityBannerObj.transform,
                "Photo_Body",
                LocalizationService.Get("menu.photosensitivity_body", "Este jogo contém flashes sutis de luz, estática de TV e oscilações elétricas. Você pode ativar 'Reduzir flashes' em Opções > Vídeo."),
                RetroUIStyle.TypeCaption,
                FontStyle.Normal,
                RetroUIStyle.MutedSlateText,
                TextAnchor.UpperLeft);
            SetTopLeftBox(photosensitivityBodyText.rectTransform, 14f, -30f, 418f, 40f);

            GameObject ackObj = new GameObject("Btn_PhotoAck");
            ackObj.transform.SetParent(photosensitivityBannerObj.transform, false);
            Image ackBg = RetroUIStyle.ApplyPanelSurface(ackObj, RetroUIStyle.ButtonIdleBg, RetroUIStyle.HairlineSlate);
            RectTransform ackRt = ackBg.rectTransform;
            ackRt.anchorMin = new Vector2(1f, 0.5f);
            ackRt.anchorMax = new Vector2(1f, 0.5f);
            ackRt.pivot = new Vector2(1f, 0.5f);
            ackRt.anchoredPosition = new Vector2(-14f, 0f);
            ackRt.sizeDelta = new Vector2(104f, 34f);

            Button ackBtn = ackObj.AddComponent<Button>();
            ackBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            ackBtn.targetGraphic = ackBg;
            RetroUIStyle.SetSelectableStateColors(ackBtn, RetroUIStyle.ButtonIdleBg, RetroUIStyle.ButtonHoverBg, RetroUIStyle.ButtonPressedBg);
            ackBtn.onClick.AddListener(AcknowledgePhotosensitivityNotice);

            photosensitivityAckText = CreateText(
                ackObj.transform,
                "Label",
                LocalizationService.Get("menu.photosensitivity_ack", "Entendi"),
                RetroUIStyle.TypeCaption,
                FontStyle.Bold,
                RetroUIStyle.OffWhiteText,
                TextAnchor.MiddleCenter);
            StretchFull(photosensitivityAckText.rectTransform);

            photosensitivityBannerObj.SetActive(!SettingsStore.GetPhotosensitivityAcknowledged());
        }

        private void AcknowledgePhotosensitivityNotice()
        {
            SettingsStore.SetPhotosensitivityAcknowledged(true);
            SettingsStore.Save();
            if (photosensitivityBannerObj != null)
            {
                photosensitivityBannerObj.SetActive(false);
            }
            PlayMenuClick(0.28f, 1.02f);
        }

        private void HandleLanguageChanged(string _)
        {
            if (mainTitleText != null) mainTitleText.text = LocalizationService.Get("game.title", "CANAL 420");
            RefreshContinueButtonState();
            if (optionsRow?.labelText != null) optionsRow.labelText.text = LocalizationService.Get("menu.options", "Opções");
            if (quitRow?.labelText != null) quitRow.labelText.text = LocalizationService.Get("menu.quit", "Sair");
            if (endTitleText != null) endTitleText.text = LocalizationService.Get("game.title", "CANAL 420");
            if (endSubtitleText != null) endSubtitleText.text = LocalizationService.Get("menu.end_subtitle", "Fim da demonstração. Obrigado por jogar.");
            if (endPlayAgainRow?.labelText != null) endPlayAgainRow.labelText.text = LocalizationService.Get("menu.play_again", "Jogar novamente");
            if (endMainMenuRow?.labelText != null) endMainMenuRow.labelText.text = LocalizationService.Get("menu.main_menu", "Menu principal");
            if (endQuitRow?.labelText != null) endQuitRow.labelText.text = LocalizationService.Get("menu.quit", "Sair");
            if (photosensitivityTitleText != null) photosensitivityTitleText.text = LocalizationService.Get("menu.photosensitivity_title", "AVISO DE FOTOSSENSIBILIDADE");
            if (photosensitivityBodyText != null) photosensitivityBodyText.text = LocalizationService.Get("menu.photosensitivity_body", "Este jogo contém flashes sutis de luz, estática de TV e oscilações elétricas. Você pode ativar 'Reduzir flashes' em Opções > Vídeo.");
            if (photosensitivityAckText != null) photosensitivityAckText.text = LocalizationService.Get("menu.photosensitivity_ack", "Entendi");
        }

        private void BuildEndScreenPanel()
        {
            endScreenPanel = new GameObject("EndScreen_Panel");
            endScreenPanel.transform.SetParent(canvasRoot.transform, false);
            endScreenGroup = endScreenPanel.AddComponent<CanvasGroup>();
            Image bg = endScreenPanel.AddComponent<Image>();
            bg.color = new Color(0.031f, 0.031f, 0.030f, 0.94f);
            bg.raycastTarget = true;
            StretchFull(bg.rectTransform);

            GameObject contentObj = new GameObject("EndScreen_Content");
            contentObj.transform.SetParent(endScreenPanel.transform, false);
            RectTransform cardRt = contentObj.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(540f, 390f);

            VerticalLayoutGroup vlg = contentObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(24, 24, 16, 16);
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            endTitleText = CreateText(contentObj.transform, "End_Title", LocalizationService.Get("game.title", "CANAL 420"), 52, FontStyle.Bold, RetroUIStyle.OffWhiteText, TextAnchor.MiddleCenter);
            endTitleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;

            GameObject ruleHost = new GameObject("End_RuleHost");
            ruleHost.transform.SetParent(contentObj.transform, false);
            ruleHost.AddComponent<LayoutElement>().preferredHeight = 8f;
            GameObject rule = new GameObject("End_Rule");
            rule.transform.SetParent(ruleHost.transform, false);
            Image ruleImg = rule.AddComponent<Image>();
            ruleImg.color = new Color(0.820f, 0.659f, 0.416f, 0.45f);
            ruleImg.raycastTarget = false;
            RectTransform ruleRt = ruleImg.rectTransform;
            ruleRt.anchorMin = new Vector2(0.5f, 0.5f);
            ruleRt.anchorMax = new Vector2(0.5f, 0.5f);
            ruleRt.pivot = new Vector2(0.5f, 0.5f);
            ruleRt.sizeDelta = new Vector2(48f, 1f);

            endSubtitleText = CreateText(contentObj.transform, "End_Subtitle", LocalizationService.Get("menu.end_subtitle", "Fim da demonstração. Obrigado por jogar."), RetroUIStyle.TypeLabel, FontStyle.Normal, RetroUIStyle.MutedSlateText, TextAnchor.MiddleCenter);
            endSubtitleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;

            GameObject spacer = new GameObject("End_Spacer");
            spacer.transform.SetParent(contentObj.transform, false);
            spacer.AddComponent<LayoutElement>().preferredHeight = 24f;

            endScreenRows.Clear();
            endPlayAgainRow = CreateMenuRow(contentObj.transform, "Btn_End_PlayAgain", LocalizationService.Get("menu.play_again", "Jogar novamente"), primary: true, centered: true, OnPlayAgainFromEndClicked, endScreenRows, isMainMenu: false);
            endMainMenuRow = CreateMenuRow(contentObj.transform, "Btn_End_MainMenu", LocalizationService.Get("menu.main_menu", "Menu principal"), primary: false, centered: true, OnReturnToMainMenuFromEndClicked, endScreenRows, isMainMenu: false);
            endQuitRow = CreateMenuRow(contentObj.transform, "Btn_End_Quit", LocalizationService.Get("menu.quit", "Sair"), primary: false, centered: true, OnQuitClicked, endScreenRows, isMainMenu: false);
        }

        private MenuRowVisual CreateMenuRow(
            Transform parent,
            string name,
            string label,
            bool primary,
            bool centered,
            UnityEngine.Events.UnityAction onClick,
            List<MenuRowVisual> targetList,
            bool isMainMenu)
        {
            int rowIndex = targetList.Count;

            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            LayoutElement le = obj.AddComponent<LayoutElement>();
            le.preferredHeight = primary ? 52f : 46f;

            Image bg = obj.AddComponent<Image>();
            bg.color = new Color(0.918f, 0.902f, 0.863f, 0.002f);

            Button btn = obj.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);

            // Subtle ochre selection indicator (left vertical bar for left-aligned main menu; bottom underline for centered end screen)
            GameObject barObj = new GameObject("AccentBar");
            barObj.transform.SetParent(obj.transform, false);
            Image barImg = barObj.AddComponent<Image>();
            barImg.color = RetroUIStyle.AmberHighlight;
            barImg.raycastTarget = false;
            RectTransform barRt = barImg.rectTransform;
            if (centered)
            {
                barRt.anchorMin = new Vector2(0.5f, 0f);
                barRt.anchorMax = new Vector2(0.5f, 0f);
                barRt.pivot = new Vector2(0.5f, 0f);
                barRt.anchoredPosition = new Vector2(0f, 3f);
                barRt.sizeDelta = new Vector2(48f, 2f);
            }
            else
            {
                barRt.anchorMin = new Vector2(0f, 0.5f);
                barRt.anchorMax = new Vector2(0f, 0.5f);
                barRt.pivot = new Vector2(0f, 0.5f);
                barRt.anchoredPosition = new Vector2(0f, 0f);
                barRt.sizeDelta = new Vector2(2f, 22f);
            }

            // Main typographic label
            Text txt = CreateText(
                obj.transform,
                "Label",
                label,
                centered ? 18 : (primary ? 22 : 19),
                primary ? FontStyle.Bold : FontStyle.Normal,
                RetroUIStyle.OffWhiteText,
                centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
            Shadow lblShadow = txt.gameObject.AddComponent<Shadow>();
            lblShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            lblShadow.effectDistance = new Vector2(0f, -1.5f);

            RectTransform lblRt = txt.rectTransform;
            lblRt.anchorMin = new Vector2(0f, 0f);
            lblRt.anchorMax = new Vector2(1f, 1f);
            lblRt.pivot = new Vector2(centered ? 0.5f : 0f, 0.5f);
            lblRt.offsetMin = centered ? Vector2.zero : new Vector2(0f, 0f);
            lblRt.offsetMax = centered ? Vector2.zero : new Vector2(-84f, 0f);

            // Quiet right-aligned checkpoint tag (e.g. "Dia 2" on Continuar)
            Text badge = CreateText(
                obj.transform,
                "Badge",
                string.Empty,
                RetroUIStyle.TypeCaption,
                FontStyle.Normal,
                RetroUIStyle.AmberHighlight,
                TextAnchor.MiddleRight);
            RectTransform badgeRt = badge.rectTransform;
            badgeRt.anchorMin = new Vector2(1f, 0f);
            badgeRt.anchorMax = new Vector2(1f, 1f);
            badgeRt.pivot = new Vector2(1f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(-12f, 0f);
            badgeRt.sizeDelta = new Vector2(76f, 0f);
            badge.gameObject.SetActive(false);

            EventTrigger trigger = obj.AddComponent<EventTrigger>();
            EventTrigger.Entry enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enterEntry.callback.AddListener(_ =>
            {
                if (isMainMenu)
                {
                    if (selectedMainIndex != rowIndex && !isLaunching &&
                        (GameSettingsUI.Instance == null || !GameSettingsUI.Instance.IsOpen))
                    {
                        selectedMainIndex = rowIndex;
                        PlayMenuClick(0.14f, 1.06f);
                    }
                }
                else
                {
                    if (selectedEndIndex != rowIndex)
                    {
                        selectedEndIndex = rowIndex;
                        PlayMenuClick(0.14f, 1.06f);
                    }
                }
            });
            trigger.triggers.Add(enterEntry);

            MenuRowVisual visual = new MenuRowVisual
            {
                root = obj,
                button = btn,
                bgImage = bg,
                accentBar = barImg,
                labelText = txt,
                badgeText = badge,
                labelRect = lblRt,
                isPrimary = primary,
                isCentered = centered,
                hoverBlend = 0f
            };
            targetList.Add(visual);
            ApplyRowVisualState(visual);
            return visual;
        }

        private Text CreateText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static void SetTopLeftBox(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
