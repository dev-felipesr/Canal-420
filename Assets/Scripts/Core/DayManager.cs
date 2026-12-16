using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Canal420.Audio;
using Canal420.Effects;
using Canal420.Events;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.Puzzles;
using Canal420.UI;

namespace Canal420.Core
{
    public enum GameDay
    {
        Day1 = 1,
        Day2 = 2,
        Day3 = 3,
        Day4_Prelude = 4
    }

    public class DayManager : MonoBehaviour
    {
        public static DayManager Instance { get; private set; }

        [Header("Estado Inicial")]
        [SerializeField] private GameDay startingDay = GameDay.Day1;
        [SerializeField] private bool showOpeningTitleOnStart = true;

        [Header("Logo do Estúdio (Introdução)")]
        [SerializeField] private bool showStudioLogoOnStart = true;
        [SerializeField] private Texture2D studioLogoTexture;
        [SerializeField] private float studioLogoFadeInDuration = 1.5625f;
        [SerializeField] private float studioLogoHoldDuration = 2.25f;
        [SerializeField] private float studioLogoFadeOutDuration = 1.4375f;
        [SerializeField] private float studioLogoPostBlackPause = 0.45f;

        [Header("Grupos da Hierarquia (Cena Única)")]
        [SerializeField] private GameObject casaBase;
        [SerializeField] private GameObject propsDia1;
        [SerializeField] private GameObject propsDia2;
        [SerializeField] private GameObject propsDia3;
        [SerializeField] private GameObject quartoFilhas;

        [Header("Pontos de Posicionamento (Spawn Points)")]
        [SerializeField] private Transform spawnDia1;
        [SerializeField] private Transform spawnSofaSentado;
        [SerializeField] private Transform spawnSofaLevantar;
        [SerializeField] private Transform spawnDia2Sofa;
        [SerializeField] private Transform spawnDia3;
        [SerializeField] private Transform spawnDia4QuartoFilhas;

        [Header("Referências Principais")]
        [SerializeField] private PlayerController player;
        [SerializeField] private SanityEffects sanityEffects;
        [SerializeField] private TVController tvController;
        [SerializeField] private ObjectiveHUD objectiveHUD;
        [SerializeField] private Canal420AudioManager audioManager;
        [SerializeField] private DoorInteractable officeDoor;
        [SerializeField] private DoorInteractable corridorLockedDoor;
        [SerializeField] private Transform sofaRootTransform;
        [SerializeField] private Light houseMainLight;
        [SerializeField] private Light[] houseInteriorLights;
        [SerializeField] private Light day3RestoredCircuitLight;
        [SerializeField] private Light[] secondaryMotivatedLights;
        [SerializeField] private Light[] architecturalFillLights;
        [SerializeField] private ReflectionProbe[] interiorReflectionProbes;

        [Header("Progressão do Dia 1 (Burnout + Chave do Escritório + Pilhas)")]
        [SerializeField] private bool requireDay1TasksBeforeTV = true;
        [SerializeField] private List<string> day1RequiredTaskIds = new List<string>
        {
            "lavar_rosto",
            "checar_secretaria",
            "olhar_papeis",
            "checar_calendario"
        };

        [Header("Progressão do Dia 2 (Depressoras + Fita da Secretária + Corredor -> Plantão 1994)")]
        [SerializeField] private int day2EventsNeededForTV = 5;

        [Header("Dia 3: Jumpscare de Margaret na Porta")]
        [SerializeField] private GameObject margaretJumpscareObject;
        [SerializeField] private AudioSource margaretJumpscareAudio;

        [Header("Dia 4: Prelúdio no Quarto das Filhas")]
        [SerializeField] private float day4PreludeDuration = 17.5f;

        [Header("Lore Ambiental e Interações Opcionais")]
        [SerializeField] private InspectableObject stoveTopInspectable;
        [SerializeField] private InspectableObject ovenPlateInspectable;
        [SerializeField] private InspectableObject vcrInspectable;
        [SerializeField] private InspectableObject vhsNatal93Inspectable;
        [SerializeField] private InspectableObject vhsAniv94Inspectable;
        [SerializeField] private InspectableObject vhsNaoApagar94Inspectable;
        [SerializeField] private InspectableObject fridgeNotesInspectable;
        [SerializeField] private InspectableObject mantleClockInspectable;

        [Header("Dia 3/4: Interações e Alvos do Quarto das Filhas")]
        [SerializeField] private InspectableObject daughtersBed1Inspectable;
        [SerializeField] private InspectableObject daughtersBed2Inspectable;
        [SerializeField] private InspectableObject daughtersDollInspectable;
        [SerializeField] private InspectableObject daughtersWallDrawingInspectable;
        [SerializeField] private InspectableObject daughtersMusicBoxInspectable;
        [SerializeField] private Transform daughtersBoardedWindowTarget;

        private GameDay currentDay;
        private GameDay lastAppliedLightingDay;
        private readonly HashSet<string> completedDay1Tasks = new HashSet<string>();
        private readonly HashSet<string> completedDay2LinearEvents = new HashSet<string>();
        private readonly HashSet<string> completedDay3Clues = new HashSet<string>();
        private bool day2NewsTriggered = false;
        private bool day3PictureFrameFell;
        private bool day3PanelChecked;
        private bool day3SafeUnlocked = false;
        private bool day3DoorTrapWaitingForEntry = false;
        private bool isTransitioning = false;
        private bool demoEnded = false;
        private bool corridorDoorSubscribed = false;
        private bool officeDoorSubscribed = false;

        private HallucinationTrigger day2ShadowTrigger;
        private HallucinationTrigger day2FramesTrigger;
        private HallucinationTrigger day2WhispersTrigger;

        private Light eastCorridorLight;
        private Light centerCorridorLight;
        private Light westCorridorLight;
        private Light daughtersRoomLight;
        private Light livingRoomLight;
        private Light kitchenLight;
        private const float DayTwoWarmIntensity = 0.90f;
        private const float DayTwoLivingLoad = 0.56f;
        private Light margaretFlashLight;
        private Light margaretFaceGrazeLight;
        private float daughtersRoomTrapScale = 0f;
        private float eastCorridorBaseIntensity = 0.45f;
        private Color eastCorridorBaseColor = new Color(0.94f, 0.76f, 0.54f);
        private float currentReflectionProbeBaseIntensity = DayOneProbeIntensity;
        public const float DayOneProbeIntensity = 0.64f;
        public static readonly Color DayOneSky = new Color(0.052f, 0.058f, 0.070f);
        public static readonly Color DayOneEquator = new Color(0.064f, 0.065f, 0.068f);
        public static readonly Color DayOneGround = new Color(0.032f, 0.028f, 0.024f);
        public static readonly Color DayOneFog = new Color(0.011f, 0.0105f, 0.010f);
        public const float DayOneFogDensity = 0.0040f;
        public const float DayOneSpill = 0.15f;
        private const float AfterCutProbeIntensity = 0.08f;
        private static readonly int TrapBlackout = Shader.PropertyToID("_Canal420TrapBlackout");
        private static readonly int DawnFactor = Shader.PropertyToID("_Canal420DawnFactor");
        private static readonly Color MargaretLampTint = new Color(1.00f, 0.785f, 0.565f);
        private int corridorAutoSputterSuppressDepth = 0;
        private float userBrightnessNormalized = 0.50f;
        private bool softShadowsEnabledByQuality = true;
        private bool brightShadowsEnabled = false;
        private int lastProbeRefreshFrame = -1;
        private bool suppressNextProbeRefresh = false;

        private PsychologicalHorrorDirector horrorDirector;
        private MirrorHauntController mirrorHaunt;
        private FlashlightController flashlightController;
        private InspectableObject cachedFrontDoorInspectable;
        private GameObject cachedKitchenDrawerFlashlightVisual;
        private readonly List<WatcherHallucination> cachedWatchers = new List<WatcherHallucination>();
        private Collider[] cachedSofaColliders;

        private bool hasRecordedDay2EndPose = false;
        private Vector3 recordedDay2EndPos = new Vector3(-0.84f, 0.02f, -4.55f);
        private float recordedDay2EndYaw = 180f;

        private bool day3MandatoryPillTaken = false;
        private bool day3BaseStimulantActive = false;
        private readonly Queue<string> pendingDay3Clues = new Queue<string>();
        private bool isStimulantBoostOrReboundActive = false;

        private bool skipStudioLogoOnThisLoad = false;
        private int day3CapsulesConsumedCount = 0;
        private bool day3PostCrashVertigoActive = false;
        private float day3BlackoutVertigo01 = 0f;
        private float day3VertigoHeartbeatTimer = 0f;
        private bool day3Phase1VertigoHintShown = false;
        private bool day3Phase2VertigoHintShown = false;
        private bool day3VertigoWasDrivingModulation = false;

        private bool day2OpenDoorwayFlashPlayed = false;
        private bool hasPickedNaoApagarVhsDay2 = false;
        private bool hasTriggeredVcrTapeTearDay2 = false;
        private GameObject cachedVhsNaoApagarVisualRoot;
        private readonly List<GameObject> cachedVhsNaoApagarExtraVisuals = new List<GameObject>();

        private DaughtersRoomVisit daughtersRoomVisit;

        private Coroutine activeTransitionCoroutine;
        private Coroutine day4EndingCoroutine;
        private Coroutine day2BeckonCoroutine;
        private Coroutine day3CircuitRestoreCoroutine;
        private Coroutine day3ClueReactionCoroutine;
        private Coroutine day3SiegeCoroutine;
        private Coroutine day3DoorTrapCoroutine;
        private Coroutine day2DoorScareCoroutine;
        private Coroutine day2TVActivationCoroutine;
        private Coroutine vcrStaticTearCoroutine;
        private Coroutine activeCutsceneLookCoroutine;
        private Coroutine stimulantEffectCoroutine;
        private bool probeRefreshPending;
        private Coroutine probeRefreshCoroutine;
        private ReflectionProbe inFlightProbe;
        private int inFlightProbeRenderId = -1;
        private Coroutine doorProbeRefreshCoroutine;
        private float nextDoorProbeRefreshTime = -10f;
#if UNITY_EDITOR
        private bool editModeProbeRefreshSubscribed = false;
        private bool editModeProbeRefreshPending;
        private int editModeProbeNextIndex = 0;
        private ReflectionProbe editModeActiveProbe;
        private int editModeActiveProbeRenderId = -1;
        private double editModeProbeStartTime = 0.0;
        private double editModeNextLaunchTime = 0.0;
#endif

        private GameObject transitionCanvasObject;
        private CanvasGroup blackFadeGroup;
        private CanvasGroup titleCanvasGroup;
        private CanvasGroup subCanvasGroup;
        private Text dayCardTitleText;
        private Text dayCardSubText;
        private GameObject endDemoHintObj;
        private GameObject day4GazePromptPillObj;
        private Text day4GazePromptPillText;

        private GameObject studioLogoRoot;
        private CanvasGroup studioLogoGroup;

        public GameDay CurrentDay => currentDay;
        public Transform SofaSitPoint => spawnSofaSentado;
        public bool IsTransitioning => isTransitioning;
        public bool IsDemoEnded => demoEnded;
        public bool IsStimulantBoostOrReboundActive => isStimulantBoostOrReboundActive;
        private bool IsInteriorProbeInFlight =>
            inFlightProbe != null && inFlightProbe.isActiveAndEnabled && inFlightProbeRenderId >= 0 &&
            !inFlightProbe.IsFinishedRendering(inFlightProbeRenderId);

        public bool IsRefreshingReflectionProbes => probeRefreshCoroutine != null || doorProbeRefreshCoroutine != null || IsInteriorProbeInFlight;

        public bool HasCompletedDay3Clue(string taskId)
        {
            if (string.IsNullOrWhiteSpace(taskId)) return false;
            return completedDay3Clues.Contains(DayProgressionRules.CanonicalClueId(NormalizeKey(taskId)));
        }

        private void Awake()
        {
            Instance = this;
            userBrightnessNormalized = Mathf.Clamp(PlayerPrefs.GetFloat(GameSettingsUI.PrefKeyBrightness, 0.50f), 0f, GameSettingsUI.MaxBrightness);
            softShadowsEnabledByQuality = PlayerPrefs.GetInt(GameSettingsUI.PrefKeyQuality, 2) > 0;
            brightShadowsEnabled = PlayerPrefs.GetInt(GameSettingsUI.PrefKeyBrightShadows, 0) == 1;

            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                flashlightController = player.GetComponent<FlashlightController>();
                if (flashlightController == null) flashlightController = player.gameObject.AddComponent<FlashlightController>();
            }
            if (sanityEffects == null) sanityEffects = FindAnyObjectByType<SanityEffects>();
            if (tvController == null) tvController = FindAnyObjectByType<TVController>();
            if (objectiveHUD == null) objectiveHUD = GetComponent<ObjectiveHUD>();
            if (objectiveHUD == null) objectiveHUD = FindAnyObjectByType<ObjectiveHUD>();
            if (objectiveHUD == null) objectiveHUD = gameObject.AddComponent<ObjectiveHUD>();

            if (audioManager == null) audioManager = GetComponent<Canal420AudioManager>();
            if (audioManager == null) audioManager = FindAnyObjectByType<Canal420AudioManager>();
            if (audioManager == null) audioManager = gameObject.AddComponent<Canal420AudioManager>();

            horrorDirector = GetComponent<PsychologicalHorrorDirector>();
            if (horrorDirector == null) horrorDirector = FindAnyObjectByType<PsychologicalHorrorDirector>();
            if (horrorDirector == null) horrorDirector = gameObject.AddComponent<PsychologicalHorrorDirector>();

            HorrorScreenOverlay.EnsureExists();

            if (GetComponent<GameSettingsUI>() == null && FindAnyObjectByType<GameSettingsUI>() == null)
            {
                gameObject.AddComponent<GameSettingsUI>();
            }

            if (margaretJumpscareObject != null)
            {
                margaretJumpscareObject.SetActive(false);
            }

            CacheRoomLights();
            DisableLegacyHeadlightAndMainLight();
            ValidateSpawnReferences();
            BuildTransitionOverlayUI();

            skipStudioLogoOnThisLoad = MainMenuUI.ConsumeSkipStudioLogoFlag();
            bool willOpenMainMenu = Application.isPlaying
                && !Application.isBatchMode
                && !MainMenuUI.SuppressAutoBootstrapForTests
                && !MainMenuUI.PeekSkipMainMenuFlag();

            if (willOpenMainMenu && blackFadeGroup != null)
            {
                blackFadeGroup.alpha = 0f;
            }

            bool willPlayStudioLogo = showOpeningTitleOnStart
                && showStudioLogoOnStart
                && startingDay == GameDay.Day1
                && !skipStudioLogoOnThisLoad
                && !willOpenMainMenu;
            if (willPlayStudioLogo)
            {
                EnsureStudioLogoUIReady();
                if (player != null)
                {
                    player.SetControlsEnabled(moveEnabled: false, lookEnabled: false, lockCursor: true);
                }
                if (audioManager != null)
                {
                    float silenceSpan = 0.25f + Mathf.Max(0.15f, studioLogoFadeInDuration) + Mathf.Max(0f, studioLogoHoldDuration) + Mathf.Max(0.15f, studioLogoFadeOutDuration);
                    audioManager.PulseSilenceDread(silenceSpan, 0.35f);
                }
            }
        }

        private void OnEnable()
        {
            InspectableObject.OnTaskCompleted += HandleTaskCompleted;
            InspectableObject.OnLockedRequirementAttempted += HandleLockedRequirementAttempted;
            TVController.OnMissingRemoteBatteriesAttempted += HandleDay1MissingRemoteBatteries;
            HallucinationTrigger.OnHallucinationCompleted += HandleHallucinationCompleted;
            FallingPictureFrame.OnPictureFrameFell += HandleDay3PictureFrameFell;
            SafeBoxPuzzle.OnSafeNoPowerExamined += HandleDay3SafeNoPowerExamined;
            SafeBoxPuzzle.OnSafeUnlockedGlobal += HandleDay3SafeUnlocked;
            SubscribeDoorEvents();
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Shader.SetGlobalFloat(TrapBlackout, 0f);
                Shader.SetGlobalFloat(DawnFactor, 0f);
            }
            InspectableObject.OnTaskCompleted -= HandleTaskCompleted;
            InspectableObject.OnLockedRequirementAttempted -= HandleLockedRequirementAttempted;
            TVController.OnMissingRemoteBatteriesAttempted -= HandleDay1MissingRemoteBatteries;
            HallucinationTrigger.OnHallucinationCompleted -= HandleHallucinationCompleted;
            FallingPictureFrame.OnPictureFrameFell -= HandleDay3PictureFrameFell;
            SafeBoxPuzzle.OnSafeNoPowerExamined -= HandleDay3SafeNoPowerExamined;
            SafeBoxPuzzle.OnSafeUnlockedGlobal -= HandleDay3SafeUnlocked;
            UnsubscribeDoorEvents();
            CancelRuntimeProbeRefresh();
#if UNITY_EDITOR
            CancelEditModeProbeRefresh();
#endif
        }

        private void OnDestroy()
        {
            probeRefreshCoroutine = null;
            inFlightProbe = null;
            inFlightProbeRenderId = -1;
#if UNITY_EDITOR
            CancelEditModeProbeRefresh();
#endif
            foreach (var pair in fixtureMaterials)
            {
                Renderer fixture = pair.Key;
                var (source, live) = pair.Value;
                if (fixture != null && fixture.sharedMaterial == live) fixture.sharedMaterial = source;
                if (live != null) Destroy(live);
            }
            fixtureMaterials.Clear();
            if (Instance == this) Instance = null;
            if (transitionCanvasObject != null) Destroy(transitionCanvasObject);
            lampVisualCache.Clear();
        }

        private static string GetLampIdentifier(Light l)
        {
            if (l == null) return string.Empty;
            return l.transform.parent != null
                ? $"{l.transform.parent.name}_{l.name}".ToLowerInvariant()
                : l.name.ToLowerInvariant();
        }

        private void CacheRoomLights()
        {
            eastCorridorLight = null;
            centerCorridorLight = null;
            westCorridorLight = null;
            daughtersRoomLight = null;
            livingRoomLight = null;
            kitchenLight = null;
            if (houseInteriorLights == null) return;

            for (int i = 0; i < houseInteriorLights.Length; i++)
            {
                Light l = houseInteriorLights[i];
                if (l == null) continue;
                string n = GetLampIdentifier(l);
                if (n.Contains("corredor_leste"))
                {
                    eastCorridorLight = l;
                }
                else if (n.Contains("corredor_centro"))
                {
                    centerCorridorLight = l;
                }
                else if (n.Contains("corredor_oeste"))
                {
                    westCorridorLight = l;
                }
                else if (n.Contains("quartofilhas"))
                {
                    daughtersRoomLight = l;
                }
                else if (n.Contains("sala")) livingRoomLight = l;
                else if (n.Contains("cozinha")) kitchenLight = l;
            }
        }

        public void SetCorridorAutoSputterSuppressed(bool suppressed)
        {
            if (suppressed)
                corridorAutoSputterSuppressDepth++;
            else
                corridorAutoSputterSuppressDepth = Mathf.Max(0, corridorAutoSputterSuppressDepth - 1);
        }

        private void DisableLegacyHeadlightAndMainLight()
        {
            if (houseMainLight != null)
            {
                houseMainLight.intensity = 0f;
                houseMainLight.enabled = false;
            }

            if (player != null && player.CameraTransform != null)
            {
                Transform legacyHeadlight = player.CameraTransform.Find("Luz_Adaptacao_Escuro");
                if (legacyHeadlight != null)
                {
                    if (legacyHeadlight.TryGetComponent<Light>(out Light l))
                    {
                        l.intensity = 0f;
                        l.enabled = false;
                    }
                    Destroy(legacyHeadlight.gameObject);
                }
            }
        }

        private void SubscribeDoorEvents()
        {
            if (!corridorDoorSubscribed && corridorLockedDoor != null)
            {
                corridorLockedDoor.OnLockedAttemptEvent += HandleCorridorDoorLockedAttempt;
                corridorLockedDoor.OnUnlockedAndOpenedEvent += HandleCorridorDoorUnlockedDay3;
                corridorDoorSubscribed = true;
            }

            if (!officeDoorSubscribed && officeDoor != null)
            {
                officeDoor.OnLockedAttemptEvent += HandleOfficeDoorLockedAttempt;
                officeDoor.OnUnlockedAndOpenedEvent += HandleOfficeDoorUnlocked;
                officeDoorSubscribed = true;
            }
        }

        private void UnsubscribeDoorEvents()
        {
            if (corridorDoorSubscribed && corridorLockedDoor != null)
            {
                corridorLockedDoor.OnLockedAttemptEvent -= HandleCorridorDoorLockedAttempt;
                corridorLockedDoor.OnUnlockedAndOpenedEvent -= HandleCorridorDoorUnlockedDay3;
            }
            corridorDoorSubscribed = false;

            if (officeDoorSubscribed && officeDoor != null)
            {
                officeDoor.OnLockedAttemptEvent -= HandleOfficeDoorLockedAttempt;
                officeDoor.OnUnlockedAndOpenedEvent -= HandleOfficeDoorUnlocked;
            }
            officeDoorSubscribed = false;
        }

        private void ValidateSpawnReferences()
        {
            if (spawnSofaSentado != null && spawnDia2Sofa != null)
            {
                string sitName = spawnSofaSentado.name.ToLowerInvariant();
                string day2Name = spawnDia2Sofa.name.ToLowerInvariant();
                if (sitName.Contains("dia2") && day2Name.Contains("sentado"))
                {
                    (spawnSofaSentado, spawnDia2Sofa) = (spawnDia2Sofa, spawnSofaSentado);
                }
            }
        }

        private bool openingPendingMainMenu = false;
        private bool isMainMenuShowcaseActive = false;

        public bool IsMainMenuShowcaseActive => isMainMenuShowcaseActive;

        public void SetBlackFadeAlphaImmediate(float alpha)
        {
            if (blackFadeGroup != null)
            {
                blackFadeGroup.alpha = Mathf.Clamp01(alpha);
            }
        }

        public void EnterMainMenuShowcase()
        {
            isMainMenuShowcaseActive = true;
            isTransitioning = false;
            demoEnded = false;
            day3DoorTrapWaitingForEntry = false;
            hasRecordedDay2EndPose = false;
            StopAllCoroutines();
            activeTransitionCoroutine = null;
            day4EndingCoroutine = null;
            StopTransientDayCoroutines();
            lastProbeRefreshFrame = -1;
            HideDay4GazePrompt();

            if (blackFadeGroup != null) blackFadeGroup.alpha = 0f;
            if (titleCanvasGroup != null) titleCanvasGroup.alpha = 0f;
            if (subCanvasGroup != null) subCanvasGroup.alpha = 0f;
            if (studioLogoGroup != null) studioLogoGroup.alpha = 0f;
            if (studioLogoRoot != null) studioLogoRoot.SetActive(false);
            if (endDemoHintObj != null) endDemoHintObj.SetActive(false);

            SafeBoxPuzzle.CloseAnyOpenKeypad();
            DocumentJournalUI.Instance?.CloseJournal(restorePlayerControls: false);
            InventoryInspectorUI.Instance?.CloseInspector(restorePlayerControls: false);
            if (objectiveHUD != null)
            {
                objectiveHUD.SetHUDVisible(false, immediate: true);
            }
            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.CloseDocument(restorePlayerControls: false);
                InteractionSystem.Instance.ClearOverridePrompt();
                InteractionSystem.Instance.ClearSubtitleImmediate();
            }

            day3BlackoutVertigo01 = 0f;
            day3PostCrashVertigoActive = false;
            day3VertigoWasDrivingModulation = false;
            StopAndResetStimulantEffectsImmediate(clearPlayerDrugState: true);

            if (player != null)
            {
                player.SetControlsEnabled(moveEnabled: false, lookEnabled: false, lockCursor: false);
                player.SetDepressantEffect(false);
                player.SetActivatingDrugEffect(false);
                player.ResetChemicalEffectsImmediate();
                player.ResetTransientCameraEffects();
                player.ResetCrouchImmediate();
                player.SetHorrorCameraInfluence(0f, 0f);
            }
            if (flashlightController != null)
            {
                flashlightController.SetEquipped(false, turnOnImmediately: false, playSound: false);
                flashlightController.SetAnomalyIntensity(0f);
            }
            if (sanityEffects != null)
            {
                sanityEffects.ClearSpikesImmediate();
                sanityEffects.ClearStimulantModulationImmediate();
                sanityEffects.SetPsychologicalState(PsychologicalState.Day1_Burnout, immediate: true);
                sanityEffects.SetProximityDread(0f);
            }
            if (HorrorScreenOverlay.Instance != null)
            {
                HorrorScreenOverlay.Instance.ClearImmediate();
            }
            if (horrorDirector != null)
            {
                horrorDirector.ConfigureForDay(GameDay.Day1, player, audioManager, houseInteriorLights, eastCorridorLight, corridorLockedDoor);
            }
            if (margaretJumpscareObject != null) margaretJumpscareObject.SetActive(false);
            SetMargaretChiaroscuroLightsActive(false, 0f);

            FaucetWaterController bathroomFaucet = FindAnyObjectByType<FaucetWaterController>(FindObjectsInactive.Include);
            if (bathroomFaucet != null) bathroomFaucet.ResetImmediate();
            RefreshWatchersCacheAndDisarmAll();

            // Clean, spoiler-free Sala de Estar for the live 3D title showcase
            if (casaBase != null)
            {
                casaBase.SetActive(true);
                ResetFreeInteriorDoors();
                ResetAllContainersInGroup(casaBase, GameDay.Day1);
            }
            if (propsDia1 != null) propsDia1.SetActive(false);
            if (propsDia2 != null) propsDia2.SetActive(false);
            if (propsDia3 != null) propsDia3.SetActive(false);
            if (quartoFilhas != null) quartoFilhas.SetActive(false);

            ApplyAtmosphericLightingForDay(GameDay.Day1);

            if (tvController != null)
            {
                tvController.SetMainMenuShowcaseActive(true);
            }

            if (audioManager != null)
            {
                audioManager.ResetTransientAudioForTransition();
                audioManager.SetDayAmbienceMood(1);
                audioManager.SetRoomAcousticProfile("Sala");
                audioManager.SnapOcclusionImmediate();
            }
        }

        public void ExitMainMenuShowcase()
        {
            if (!isMainMenuShowcaseActive)
                return;

            isMainMenuShowcaseActive = false;
            if (tvController != null)
            {
                tvController.SetMainMenuShowcaseActive(false);
            }
            if (audioManager != null)
            {
                audioManager.SetRoomAcousticProfile("auto");
            }
        }

        private void Start()
        {
            if (showOpeningTitleOnStart)
            {
                // O menu principal (AfterSceneLoad) já está aberto neste ponto: a abertura do Dia 1 só começa
                // depois que o jogador escolhe JOGAR/CONTINUAR (senão a transição inicial fecharia o menu na hora).
                if (MainMenuUI.IsMainMenuOpen)
                {
                    openingPendingMainMenu = true;
                    if (!isMainMenuShowcaseActive)
                    {
                        EnterMainMenuShowcase();
                    }
                    StartCoroutine(StartOpeningAfterMainMenuRoutine());
                }
                else
                {
                    BeginOpeningTransition();
                }
            }
            else
            {
                ApplyDaySetupImmediate(startingDay, enablePlayerControlsNow: true);
                if (objectiveHUD != null) objectiveHUD.SetHUDVisible(startingDay != GameDay.Day4_Prelude, immediate: true);
            }
        }

        public void BeginNewGameFromMainMenu()
        {
            openingPendingMainMenu = false;
            if (isTransitioning || activeTransitionCoroutine != null)
                return;

            BeginOpeningTransition();
        }

        private void BeginOpeningTransition()
        {
            ExitMainMenuShowcase();
            bool playStudioLogo = showStudioLogoOnStart && startingDay == GameDay.Day1 && !skipStudioLogoOnThisLoad;
            activeTransitionCoroutine = StartCoroutine(TransitionRoutine(startingDay, instantCutToBlack: true, playStudioLogoIntro: playStudioLogo));
        }

        private IEnumerator StartOpeningAfterMainMenuRoutine()
        {
            while (MainMenuUI.IsMainMenuOpen)
                yield return null;

            // CONTINUAR já pode ter disparado TransitionToDay para outro dia.
            if (!openingPendingMainMenu)
                yield break;

            openingPendingMainMenu = false;
            if (isTransitioning || activeTransitionCoroutine != null)
                yield break;

            BeginOpeningTransition();
        }

        private void Update()
        {
            if (MainMenuUI.IsAnyOpen)
                return;

            if (demoEnded && !MainMenuUI.IsAnyOpen && Keyboard.current != null)
            {
                if (Keyboard.current.rKey.wasPressedThisFrame)
                {
                    InventoryState.ClearAll();
                    DoorInteractable.PlayerHasSafeKey = false;
                    ObjectiveHUD.IsBlockingModalOpen = false;
                    SafeBoxPuzzle.CloseAnyOpenKeypad();
                    MainMenuUI.SkipMainMenuAndLogoOnNextLoad(skipMainMenu: true, skipStudioLogo: true);
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                    return;
                }

                if (Keyboard.current.escapeKey.wasPressedThisFrame)
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                    return;
                }
            }

            if (ObjectiveHUD.IsGameplayInputSuppressed) return;
            UpdateAmbientHorrorAtmosphere();
            UpdateDay3SystemicVertigo();
        }

        private void UpdateAmbientHorrorAtmosphere()
        {
            if (isTransitioning || currentDay == GameDay.Day4_Prelude || player == null)
            {
                if (sanityEffects != null) sanityEffects.SetProximityDread(0f);
                if (audioManager != null)
                {
                    audioManager.SetDreadProximityWeight(0f);
                    audioManager.SetCorridorFlickerBuzz(0f);
                }
                return;
            }

            if (corridorAutoSputterSuppressDepth == 0
                && eastCorridorLight != null
                && eastCorridorLight.enabled
                && eastCorridorBaseIntensity > 0.02f)
            {
                // Ageing contact in the east arm only. The filament cools during a
                // dip and needs longer to recover. Scripted blackouts still cut instantly.
                bool strained = currentDay == GameDay.Day3 && (day3SafeUnlocked || completedDay3Clues.Count >= 2);
                float t = Time.time;
                float contact = Mathf.PerlinNoise(t * (strained ? 5.7f : 2.6f), 2.3f);
                float threshold = strained ? 0.34f : currentDay == GameDay.Day1 ? 0.17f : 0.235f;
                float dip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(threshold + 0.06f, threshold - 0.07f, contact));
                float voltage = 0.965f + 0.065f * Mathf.PerlinNoise(1.7f, t * 0.69f) - dip * (strained ? 0.76f : 0.44f);
                float previous = Mathf.Clamp01(eastCorridorLight.intensity / eastCorridorBaseIntensity);
                float response = 1f - Mathf.Exp(-Time.deltaTime * (voltage < previous ? 31f : 13f));
                float sputter = Mathf.Lerp(previous, voltage, response);
                eastCorridorLight.intensity = eastCorridorBaseIntensity * sputter;
                // Cooling tungsten filament shifts physically warmer during voltage dips (strictly sat <= 0.45).
                float dipCool = Mathf.Clamp01((1f - sputter) * 1.15f);
                eastCorridorLight.color = Color.Lerp(eastCorridorBaseColor, new Color(0.94f, 0.67f, 0.52f), dipCool * 0.62f);
                SyncFixtureEmissive(eastCorridorLight, sputter);
                if (audioManager != null)
                {
                    audioManager.SetCorridorFlickerBuzz(Mathf.Clamp01(sputter));
                }
            }
            else if (corridorAutoSputterSuppressDepth == 0
                     && (eastCorridorLight == null || !eastCorridorLight.enabled || eastCorridorBaseIntensity <= 0.02f))
            {
                if (audioManager != null) audioManager.SetCorridorFlickerBuzz(0f);
            }

            if (day3DoorTrapWaitingForEntry)
            {
                // False calm while the unlocked door stands open: subtle visual tension, near-total acoustic silence
                if (sanityEffects != null) sanityEffects.SetProximityDread(0.34f);
                if (audioManager != null) audioManager.SetDreadProximityWeight(0.06f);
                return;
            }

            Vector3 p = player.transform.position;
            float dread = 0f;
            bool inCorridorMainBranch = (p.z >= 0.45f && p.z <= 2.15f && p.x >= -0.20f && p.x <= 2.60f);
            bool inCorridorNorthWing = (p.x >= 0.90f && p.x <= 2.60f && p.z >= 0.45f && p.z <= 6.10f);
            if (inCorridorMainBranch || inCorridorNorthWing)
            {
                Vector3 doorPos = corridorLockedDoor != null
                    ? corridorLockedDoor.GetClosedDoorCenterWorld()
                    : new Vector3(2.60f, 0f, 4.60f);
                float distToDoor = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(doorPos.x, doorPos.z));
                float distFactor = Mathf.InverseLerp(5.40f, 1.05f, distToDoor);
                // Day 1 has zero corridor dread warping; Day 2/3 drive subtle audio tension only (no perspective warp)
                float dayScale = currentDay == GameDay.Day1 ? 0.0f : (currentDay == GameDay.Day2 ? 0.72f : 0.90f);
                dread = distFactor * dayScale;
            }
            else if (currentDay == GameDay.Day3 && completedDay3Clues.Count > 0)
            {
                dread = Mathf.Clamp01(completedDay3Clues.Count * 0.08f + (day3SafeUnlocked ? 0.16f : 0f));
            }

            if (sanityEffects != null) sanityEffects.SetProximityDread(dread);
            // When standing right in front of the locked door with the safe key on Day 3, drop the drone into heavy silence before unlocking
            float audioDread = (currentDay == GameDay.Day3 && day3SafeUnlocked && dread > 0.72f)
                ? Mathf.Lerp(dread, 0.12f, Mathf.InverseLerp(0.72f, 0.96f, dread))
                : dread;
            if (audioManager != null) audioManager.SetDreadProximityWeight(audioDread);
        }

        private static string NormalizeKey(string raw)
        {
            return string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim().ToLowerInvariant();
        }

        private void HandleTaskCompleted(string taskId)
        {
            string normalized = NormalizeKey(taskId);
            if (string.IsNullOrEmpty(normalized))
                return;

            if (currentDay == GameDay.Day1)
            {
                completedDay1Tasks.Add(normalized);
                if (objectiveHUD != null)
                {
                    objectiveHUD.MarkCompleted(normalized);
                }
                if (normalized == "olhar_papeis")
                {
                    if (horrorDirector != null) horrorDirector.NotifyDay1OfficePapersRead();
                }
            }
            else if (currentDay == GameDay.Day2)
            {
                if (normalized == "frascos_calmantes_dia2")
                {
                    if (objectiveHUD != null) objectiveHUD.MarkCompleted("frascos_calmantes_dia2");
                    RegisterDay2LinearProgress("frascos_calmantes_dia2");
                }
                else if (normalized == "espelho_dia2_opc" || normalized == "espelho_banheiro_dia2")
                {
                    if (mirrorHaunt == null) mirrorHaunt = FindAnyObjectByType<MirrorHauntController>(FindObjectsInactive.Include);
                    if (mirrorHaunt != null) mirrorHaunt.TriggerImmediateMirrorFlash();
                }
                else if (normalized == "vhs_nao_apagar_94_opc")
                {
                    if (!hasPickedNaoApagarVhsDay2)
                    {
                        hasPickedNaoApagarVhsDay2 = true;
                        SetVhsNaoApagarVisualsVisible(false);
                        RefreshRackVcrInspectableState(GameDay.Day2);
                    }
                }
                else if (normalized == "vcr_visor_opc")
                {
                    if (hasPickedNaoApagarVhsDay2 && !hasTriggeredVcrTapeTearDay2 && (tvController == null || !tvController.IsCutsceneActive))
                    {
                        hasTriggeredVcrTapeTearDay2 = true;
                        if (vcrStaticTearCoroutine != null) StopCoroutine(vcrStaticTearCoroutine);
                        vcrStaticTearCoroutine = StartCoroutine(RunDay2VcrMangledTapeTearRoutine());
                        RefreshRackVcrInspectableState(GameDay.Day2);
                    }
                }
                else if (normalized == "pegar_fita_banheiro_dia2")
                {
                    if (objectiveHUD != null)
                    {
                        objectiveHUD.MarkCompleted("pegar_fita_banheiro_dia2");
                        objectiveHUD.AddOrUpdateObjective(
                            "secretaria_fita_dia2",
                            "Ouvir a fita na secretária eletrônica",
                            completed: completedDay2LinearEvents.Contains("secretaria_fita_dia2"),
                            visible: true
                        );
                    }
                    // Spawn the real 3D PS1 figure standing motionless in the bathroom doorway behind Cian
                    // (reflected directly in the planar bathroom mirror until Cian turns around!)
                    if (mirrorHaunt == null) mirrorHaunt = FindAnyObjectByType<MirrorHauntController>(FindObjectsInactive.Include);
                    if (mirrorHaunt != null) mirrorHaunt.TriggerDay2DoorwayApparition();
                }
                else if (normalized == "secretaria_fita_dia2")
                {
                    if (objectiveHUD != null)
                    {
                        objectiveHUD.MarkCompleted("pegar_fita_banheiro_dia2");
                        objectiveHUD.MarkCompleted("secretaria_fita_dia2");
                        objectiveHUD.AddOrUpdateObjective(
                            "sussurros_porta_trancada",
                            "Verificar o barulho no fim do corredor",
                            completed: false,
                            visible: true
                        );
                        objectiveHUD.PromoteObjectiveToFront("sussurros_porta_trancada");
                    }

                    // Strict sequential Day 2 corridor progression: arm ONLY Trigger_1 (Vulto) first.
                    // Trigger_2 (Quadros) arms ONLY after Trigger_1 completes, and Trigger_3 ONLY after Trigger_2.
                    // (Do NOT arm redundant corridor watchers in Day 2.)
                    if (day2ShadowTrigger != null && !day2ShadowTrigger.HasTriggered)
                    {
                        day2ShadowTrigger.SetArmed(true);
                    }
                    if (horrorDirector != null) horrorDirector.NotifyDay2TapeHeard();
                    if (day2BeckonCoroutine != null) StopCoroutine(day2BeckonCoroutine);
                    day2BeckonCoroutine = StartCoroutine(PlayEastCorridorBeckonCueRoutine());

                    RegisterDay2LinearProgress("secretaria_fita_dia2");
                }
            }
            else if (currentDay == GameDay.Day3)
            {
                if (normalized == "espelho_dia3_opc")
                {
                    if (mirrorHaunt == null) mirrorHaunt = FindAnyObjectByType<MirrorHauntController>(FindObjectsInactive.Include);
                    if (mirrorHaunt != null) mirrorHaunt.TriggerImmediateMirrorFlash();
                    HorrorScreenOverlay.EnsureExists()?.TriggerSubliminalFlash(SubliminalType.HollowEyes, 0.095f, 0.38f);
                    if (audioManager != null) audioManager.PlaySubliminalCue(FoleySoundId.TVSubliminalBurst, 0.65f, 0f);
                }
                else if (day3DoorTrapWaitingForEntry && normalized.StartsWith("qf_", System.StringComparison.Ordinal))
                {
                    HandleDaughtersRoomClimaxPropInspected(normalized);
                }
                else if (normalized == "pegar_lanterna_dia3")
                {
                    SetKitchenDrawerFlashlightVisualVisible(false);
                    EnsureFlashlightController();
                    if (flashlightController != null)
                    {
                        flashlightController.SetShadowQuality(softShadowsEnabledByQuality);
                        flashlightController.SetEquipped(true, turnOnImmediately: true, playSound: true);
                    }
                    if (horrorDirector != null) horrorDirector.NotifyDay3FlashlightCollected();
                    if (objectiveHUD != null)
                    {
                        objectiveHUD.MarkCompleted("pegar_lanterna_dia3");
                        RefreshDay3Objective();
                    }
                }
                else if (normalized == "engolir_capsula_dia3")
                {
                    day3CapsulesConsumedCount++;
                    day3PostCrashVertigoActive = false;
                    day3BlackoutVertigo01 = 0f;
                    day3VertigoHeartbeatTimer = 0f;
                    day3VertigoWasDrivingModulation = false;

                    if (!day3MandatoryPillTaken)
                    {
                        day3MandatoryPillTaken = true;
                        bool alreadyCrashedFromNewspaper = completedDay3Clues.Contains("arquivo_metalico_opc");
                        if (!alreadyCrashedFromNewspaper)
                        {
                            day3BaseStimulantActive = true;
                            if (player != null) player.SetActivatingDrugEffect(true);
                        }
                        if (objectiveHUD != null)
                        {
                            objectiveHUD.MarkCompleted("engolir_capsula_dia3");
                            RefreshDay3Objective();
                        }
                    }
                    TriggerStimulantDrySwallowBoost();
                }
                else if (normalized == "pegar_fusivel_dia3")
                {
                    if (objectiveHUD != null)
                    {
                        objectiveHUD.MarkCompleted("pegar_fusivel_dia3");
                        RefreshDay3Objective();
                    }
                    if (horrorDirector != null) horrorDirector.TriggerFuseGrabKnockCue();
                }
                else if (normalized == "restaurar_energia_dia3")
                {
                    InventoryState.AddItem("energia_corredor_ativa");
                    if (horrorDirector != null) horrorDirector.NotifyDay3PowerRestored();
                    if (day3CircuitRestoreCoroutine != null) StopCoroutine(day3CircuitRestoreCoroutine);
                    day3CircuitRestoreCoroutine = StartCoroutine(RestoreDay3CorridorCircuitLightsRoutine());

                    if (objectiveHUD != null)
                    {
                        objectiveHUD.MarkCompleted("pegar_fusivel_dia3");
                        objectiveHUD.MarkCompleted("restaurar_energia_dia3");
                        RefreshDay3Objective();
                    }
                }
                else if (normalized == "agenda_margaret_dia3_opc"
                      || normalized == "bilhete_margaret_dia3_opc"
                      || normalized == "calendario_folha_anterior_opc"
                      || normalized == "calendario_d3_opc"
                      || normalized == "chave_arquivo_pessoal_dia3"
                      || normalized == "arquivo_metalico_opc")
                {
                    string clueId = DayProgressionRules.CanonicalClueId(normalized);
                    if (day3DoorTrapWaitingForEntry || !completedDay3Clues.Add(clueId)) return;

                    // Register the discovery once. The audiovisual reaction still waits for the reader to close.
                    if (clueId == "arquivo_metalico_opc" && horrorDirector != null)
                        horrorDirector.NotifyDay3NewspaperRead();
                    pendingDay3Clues.Enqueue(clueId);
                    if (day3ClueReactionCoroutine == null)
                        day3ClueReactionCoroutine = StartCoroutine(DrainDay3ClueReactions());
                }
            }
        }

        private IEnumerator DrainDay3ClueReactions()
        {
            while (pendingDay3Clues.Count > 0)
            {
                yield return NarrativeTime.Wait(0.38f);
                if (currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry) break;

                string clueId = pendingDay3Clues.Dequeue();
                int clueCount = completedDay3Clues.Count - pendingDay3Clues.Count;
                yield return RunDay3ClueReactionRoutine(clueId, clueCount);
            }
            pendingDay3Clues.Clear();
            day3ClueReactionCoroutine = null;
        }

        private void CancelDay3ClueReactions()
        {
            if (day3ClueReactionCoroutine != null) StopCoroutine(day3ClueReactionCoroutine);
            day3ClueReactionCoroutine = null;
            pendingDay3Clues.Clear();
        }

        private IEnumerator RunDay3ClueReactionRoutine(string clueId, int clueCount)
        {
            float esc01 = day3SafeUnlocked ? 1.0f : Mathf.Clamp01(clueCount / 4f);
            if (sanityEffects != null) sanityEffects.SetDay3TensionEscalation(esc01);
            if (horrorDirector != null) horrorDirector.NotifyDay3ClueDiscovered(clueCount);

            Vector3 lockedDoorSoundPos = corridorLockedDoor != null
                ? corridorLockedDoor.GetClosedDoorCenterWorld() + Vector3.up * 1.32f
                : new Vector3(2.60f, 1.32f, 4.60f);

            if (clueId == "agenda_margaret_dia3_opc")
            {
                // Torn planner on Margaret's nightstand: restrained quiet wood creak outside bedroom doorway (zero fake buzz/hiss)
                if (audioManager != null)
                {
                    audioManager.PlayFoley3DPanned(FoleySoundId.DistantFloorCreak, new Vector3(-1.75f, 0.08f, 1.60f), 0.62f, 1.0f, 14f, 0.90f);
                }
            }
            else if (clueId == "bilhete_margaret_dia3_opc")
            {
                // Margaret's folded note ("encosta a porta do corredor devagar"): office door quietly creaks slightly inward
                if (officeDoor != null && officeDoor.IsOpen)
                {
                    officeDoor.OpenToPartialAngle(24f, 22f, playSound: true);
                }
                SyncKitchenOvenForDay(GameDay.Day3);
            }
            else if (clueId == "calendario_folha_anterior_opc")
            {
                // Subtle knock from the locked room + brief 10/09 subliminal bleed
                HorrorScreenOverlay.EnsureExists()?.TriggerSubliminalFlash(SubliminalType.Date1009, 0.095f, 0.36f);
                if (audioManager != null)
                {
                    audioManager.PlaySubliminalCue(FoleySoundId.TVSubliminalBurst, 0.50f, 0f);
                    audioManager.PlayFoley3DPanned(FoleySoundId.DoorKnockWood, lockedDoorSoundPos, 0.72f, 1.2f, 20f, 0.84f);
                }
            }
            else if (clueId == "chave_arquivo_pessoal_dia3")
            {
                // Finding the small key in Margaret's coat pocket: clean, quiet realism — zero weird white-noise hiss or forced shake
            }
            else if (clueId == "arquivo_metalico_opc")
            {
                // Reading the 1994 Newspaper Clipping: Cian's stimulant-fueled denial crashes gradually
                BeginDay3NewspaperChemicalCrash();
                if (audioManager != null)
                {
                    audioManager.PulseSilenceDread(0.92f, 0.70f);
                }
                if (sanityEffects != null)
                {
                    sanityEffects.TriggerHallucinationSpike(0.55f, 0.80f, allowSubliminalFlash: false);
                }

                yield return NarrativeTime.Wait(0.68f);
                if (currentDay == GameDay.Day3 && !isTransitioning && !day3DoorTrapWaitingForEntry && audioManager != null)
                {
                    audioManager.PlayFoley3DPanned(FoleySoundId.DoorKnockWood, lockedDoorSoundPos, 0.84f, 1.2f, 22f, 0.80f);
                    yield return NarrativeTime.Wait(0.32f);
                    if (currentDay == GameDay.Day3 && !isTransitioning && !day3DoorTrapWaitingForEntry)
                    {
                        audioManager.PlayFoley3DPanned(FoleySoundId.DoorKnockWood, lockedDoorSoundPos, 0.90f, 1.2f, 22f, 0.76f);
                    }
                }
            }
        }

        public void RecordDay2EndPose(Vector3 worldPos, float yawDeg)
        {
            recordedDay2EndPos = new Vector3(worldPos.x, 0.02f, worldPos.z);
            recordedDay2EndYaw = yawDeg;
            hasRecordedDay2EndPose = true;
        }

        private void ResolveDay3WakeupPose(out Vector3 pos, out Quaternion rot)
        {
            if (hasRecordedDay2EndPose)
            {
                hasRecordedDay2EndPose = false;
                pos = recordedDay2EndPos;
                // Keep clear of Day 3's overturned dining chair (0.62, -1.42) if player happened to stand right there
                Vector2 chairPos = new Vector2(0.62f, -1.42f);
                Vector2 p2 = new Vector2(pos.x, pos.z);
                float distToChair = Vector2.Distance(p2, chairPos);
                if (distToChair < 0.78f)
                {
                    Vector2 pushDir = distToChair > 0.01f ? (p2 - chairPos).normalized : Vector2.left;
                    Vector2 nudged = chairPos + pushDir * 0.82f;
                    pos = new Vector3(Mathf.Clamp(nudged.x, -2.40f, 0.95f), 0.02f, Mathf.Clamp(nudged.y, -5.05f, 0.10f));
                }
                rot = Quaternion.Euler(0f, recordedDay2EndYaw, 0f);
                return;
            }

            if (spawnDia3 != null)
            {
                pos = spawnDia3.position;
                rot = spawnDia3.rotation;
                return;
            }

            pos = new Vector3(-0.84f, 0.02f, -4.55f);
            rot = Quaternion.Euler(0f, 180f, 0f);
        }

        private void EnsureFlashlightController()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (player != null && flashlightController == null)
            {
                flashlightController = player.GetComponent<FlashlightController>();
                if (flashlightController == null) flashlightController = player.gameObject.AddComponent<FlashlightController>();
            }
        }

        private void SetKitchenDrawerFlashlightVisualVisible(bool visible)
        {
            if (cachedKitchenDrawerFlashlightVisual == null && casaBase != null)
            {
                Transform[] nodes = casaBase.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < nodes.Length; i++)
                {
                    if (nodes[i] != null && nodes[i].name == "Lanterna_Sem_Tampa")
                    {
                        cachedKitchenDrawerFlashlightVisual = nodes[i].gameObject;
                        break;
                    }
                }
            }
            if (cachedKitchenDrawerFlashlightVisual != null)
            {
                cachedKitchenDrawerFlashlightVisual.SetActive(visible);
            }
        }

        public bool IsDay3PrePillGateBlocked(out string blockedReason)
        {
            blockedReason = string.Empty;
            return false;
        }

        private void UpdateDay3SystemicVertigo()
        {
            bool activeWindow = currentDay == GameDay.Day3
                && !isTransitioning
                && !day3DoorTrapWaitingForEntry
                && !isStimulantBoostOrReboundActive
                && player != null
                && ((!day3MandatoryPillTaken && InventoryState.HasItem("lanterna_dia3")) || day3PostCrashVertigoActive);

            if (!activeWindow)
            {
                if (!isStimulantBoostOrReboundActive && (day3BlackoutVertigo01 > 0.001f || day3VertigoWasDrivingModulation))
                {
                    day3BlackoutVertigo01 = Mathf.MoveTowards(day3BlackoutVertigo01, 0f, Time.deltaTime * 1.5f);
                    if (player != null)
                    {
                        player.SetChemicalVertigo(day3BlackoutVertigo01);
                    }
                    if (day3BlackoutVertigo01 <= 0.001f)
                    {
                        day3BlackoutVertigo01 = 0f;
                        day3VertigoWasDrivingModulation = false;
                        if (sanityEffects != null) sanityEffects.ClearStimulantModulationImmediate();
                    }
                    else if (sanityEffects != null)
                    {
                        sanityEffects.SetStimulantModulation(0f, day3BlackoutVertigo01 * 0.72f, 0f);
                    }
                }
                return;
            }

            bool isMoving = player.Controller != null && new Vector2(player.Controller.velocity.x, player.Controller.velocity.z).magnitude > 0.25f;
            float clueScale = Mathf.Clamp01((completedDay3Clues.Count + (InventoryState.HasItem("energia_corredor_ativa") ? 1 : 0)) / 4f);
            float moveRate = Mathf.Lerp(0.055f, 0.095f, clueScale) * (player.IsSprinting ? 1.35f : 1.0f);
            float idleFloor = day3PostCrashVertigoActive ? 0.28f : 0.22f;

            if (isMoving)
            {
                day3BlackoutVertigo01 = Mathf.MoveTowards(day3BlackoutVertigo01, 0.92f, Time.deltaTime * moveRate);
            }
            else
            {
                day3BlackoutVertigo01 = Mathf.MoveTowards(day3BlackoutVertigo01, idleFloor, Time.deltaTime * 0.12f);
            }

            player.SetChemicalVertigo(day3BlackoutVertigo01);

            float beatPulse01 = 0f;
            if (day3BlackoutVertigo01 >= 0.45f)
            {
                float sev = Mathf.InverseLerp(0.45f, 0.92f, day3BlackoutVertigo01);
                float interval = Mathf.Lerp(1.25f, 0.78f, sev);
                day3VertigoHeartbeatTimer -= Time.deltaTime;
                if (day3VertigoHeartbeatTimer <= 0f)
                {
                    day3VertigoHeartbeatTimer = interval;
                    if (audioManager != null)
                    {
                        float beatVol = Mathf.Lerp(0.42f, 0.86f, sev);
                        float beatPitch = Mathf.Lerp(1.02f, 0.90f, sev);
                        audioManager.PlayFoley2D(FoleySoundId.HeavyHeartbeatThud, beatVol, beatPitch);
                    }
                }

                float sinceBeat = Mathf.Max(0f, interval - day3VertigoHeartbeatTimer);
                if (sinceBeat < 0.72f)
                {
                    beatPulse01 = Mathf.Clamp01(Mathf.Exp(-sinceBeat * 5.8f) + 0.52f * Mathf.Exp(-Mathf.Abs(sinceBeat - 0.175f) * 20f));
                }
            }
            else
            {
                day3VertigoHeartbeatTimer = 0f;
            }

            if (sanityEffects != null)
            {
                sanityEffects.SetStimulantModulation(0f, day3BlackoutVertigo01 * 0.72f, beatPulse01);
            }
            day3VertigoWasDrivingModulation = true;

            if (day3BlackoutVertigo01 >= 0.48f && (InteractionSystem.Instance == null || !InteractionSystem.Instance.IsDocumentOpen))
            {
                if (!day3MandatoryPillTaken && !day3Phase1VertigoHintShown)
                {
                    day3Phase1VertigoHintShown = true;
                    if (InteractionSystem.Instance != null)
                    {
                        InteractionSystem.Instance.ShowSubtitle(
                            "Minha vista tá escurecendo de novo... preciso tomar aquelas pílulas na sala antes que eu apague.",
                            5.6f);
                    }
                    if (objectiveHUD != null)
                    {
                        objectiveHUD.SetObjectiveVisible("engolir_capsula_dia3", true);
                    }
                }
                else if (day3PostCrashVertigoActive && day3CapsulesConsumedCount < 2 && !day3Phase2VertigoHintShown)
                {
                    day3Phase2VertigoHintShown = true;
                    if (InteractionSystem.Instance != null)
                    {
                        InteractionSystem.Instance.ShowSubtitle(
                            "A tontura voltou com tudo... ainda tem mais uma cápsula na cartela da sala.",
                            5.6f);
                    }
                    if (objectiveHUD != null)
                    {
                        objectiveHUD.SetObjectiveVisible("engolir_capsula_dia3", true);
                    }
                }
            }
        }

        public bool CanConsumeStimulantCapsule(out string blockedReason)
        {
            blockedReason = string.Empty;
            if (currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry)
            {
                blockedReason = "Agora não.";
                return false;
            }

            if (!InventoryState.HasItem("lanterna_dia3"))
            {
                blockedReason = "Tá escuro demais, não consigo nem ver o que tô pegando.";
                RefreshDay3Objective();
                return false;
            }

            // The clipping may be waiting behind another clue. Do not consume a dose
            // that its pending crash would immediately cancel.
            if (isStimulantBoostOrReboundActive || pendingDay3Clues.Contains("arquivo_metalico_opc"))
                return false;

            return true;
        }

        public void TriggerStimulantDrySwallowBoost()
        {
            if (currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry)
                return;

            float startSpeedBlend = player != null
                ? player.CurrentStimulantSpeedBlend
                : (day3BaseStimulantActive ? 1f : 0f);
            StopAndResetStimulantEffectsImmediate(clearPlayerDrugState: false);
            stimulantEffectCoroutine = StartCoroutine(RunStimulantDrySwallowRoutine(startSpeedBlend));
        }

        private void BeginDay3NewspaperChemicalCrash()
        {
            day3BaseStimulantActive = false;
            if (currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry)
            {
                StopAndResetStimulantEffectsImmediate(clearPlayerDrugState: true);
                return;
            }

            float startSpeedBlend = player != null ? player.CurrentStimulantSpeedBlend : 1f;
            float startRebound = sanityEffects != null ? sanityEffects.CurrentChemicalRebound01 : 0f;
            if (stimulantEffectCoroutine != null)
            {
                StopCoroutine(stimulantEffectCoroutine);
                stimulantEffectCoroutine = null;
            }
            if (audioManager != null) audioManager.SetStimulantRoomToneClarity(0f);
            stimulantEffectCoroutine = StartCoroutine(RunNewspaperChemicalCrashRoutine(startSpeedBlend, startRebound));
        }

        private void StopAndResetStimulantEffectsImmediate(bool clearPlayerDrugState)
        {
            if (stimulantEffectCoroutine != null)
            {
                StopCoroutine(stimulantEffectCoroutine);
                stimulantEffectCoroutine = null;
            }

            isStimulantBoostOrReboundActive = false;
            day3BlackoutVertigo01 = 0f;
            day3VertigoHeartbeatTimer = 0f;
            day3VertigoWasDrivingModulation = false;
            if (audioManager != null) audioManager.SetStimulantRoomToneClarity(0f);
            if (sanityEffects != null) sanityEffects.ClearStimulantModulationImmediate();

            if (player != null)
            {
                if (clearPlayerDrugState)
                {
                    player.SetActivatingDrugEffect(false);
                }
                player.ResetChemicalEffectsImmediate();
            }
        }

        private IEnumerator RunStimulantDrySwallowRoutine(float startSpeedBlend)
        {
            const float stabilizeDuration = 14.0f;
            const float reboundDuration = 8.0f;
            const float totalDuration = stabilizeDuration + reboundDuration;
            const float beatInterval = 0.86f;

            isStimulantBoostOrReboundActive = true;
            float elapsed = 0f;
            float nextBeatTime = stabilizeDuration + 0.12f;
            float lastBeatTime = -10f;

            while (elapsed < totalDuration)
            {
                if (currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry)
                {
                    StopAndResetStimulantEffectsImmediate(clearPlayerDrugState: !day3BaseStimulantActive);
                    yield break;
                }

                float dt = NarrativeTime.DeltaTime;
                if (dt <= 0f)
                {
                    yield return null;
                    continue;
                }
                elapsed += dt;

                if (elapsed < stabilizeDuration)
                {
                    // 0..14s: temporary stabilization of tremor/buzz/focus while sustaining activatingDrugMoveSpeed
                    float rampIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 1.10f));
                    float tailFade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - (stabilizeDuration - 1.15f)) / 1.15f));
                    float stab01 = rampIn * tailFade;
                    float currentSpeedBlend = Mathf.Lerp(startSpeedBlend, 1f, rampIn);

                    if (player != null)
                    {
                        player.SetChemicalEffectModifiers(
                            speedBlend01: currentSpeedBlend,
                            speedMultiplier: 1f,
                            lookDrag01: 0f,
                            eyeDropMeters: 0f,
                            pitchOffsetDeg: 0f,
                            rollOffsetDeg: 0f,
                            fovOffsetDeg: 0.9f * stab01);
                    }

                    if (sanityEffects != null) sanityEffects.SetStimulantModulation(stab01, 0f, 0f);
                    if (audioManager != null) audioManager.SetStimulantRoomToneClarity(stab01);
                }
                else
                {
                    // 14..22s: 8s chemical rebound — subtle FOV narrowing, vignette/grain pulse + heavy heartbeat, momentary camera weight
                    float rebElapsed = elapsed - stabilizeDuration;
                    float u = Mathf.Clamp01(rebElapsed / reboundDuration);
                    float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.22f));
                    float recover = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.66f) / 0.34f));
                    float rebound01 = rise * recover;

                    if (elapsed >= nextBeatTime && rebound01 > 0.16f)
                    {
                        lastBeatTime = elapsed;
                        nextBeatTime = elapsed + beatInterval;
                        float beatVol = Mathf.Lerp(0.55f, 0.94f, rebound01);
                        float beatPitch = Mathf.Lerp(1.04f, 0.90f, u);
                        if (audioManager != null) audioManager.PlayFoley2D(FoleySoundId.HeavyHeartbeatThud, beatVol, beatPitch);
                    }

                    float sinceBeat = elapsed - lastBeatTime;
                    float beatPulse01 = (sinceBeat >= 0f && sinceBeat < 0.72f)
                        ? Mathf.Clamp01(Mathf.Exp(-sinceBeat * 5.8f) + 0.56f * Mathf.Exp(-Mathf.Abs(sinceBeat - 0.175f) * 20f))
                        : 0f;

                    float speedBlend = day3BaseStimulantActive ? 1f : Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, u));
                    float speedMult = 1f - (0.12f * rebound01);
                    float fovNarrow = -rebound01 * (2.5f + 1.8f * beatPulse01);
                    float camWeightPitch = rebound01 * (1.45f + 0.55f * beatPulse01);
                    float camWeightRoll = Mathf.Sin(elapsed * 1.85f) * 1.10f * rebound01;

                    if (player != null)
                    {
                        player.SetChemicalEffectModifiers(
                            speedBlend01: speedBlend,
                            speedMultiplier: speedMult,
                            lookDrag01: rebound01 * 0.85f,
                            eyeDropMeters: rebound01 * 0.045f,
                            pitchOffsetDeg: camWeightPitch,
                            rollOffsetDeg: camWeightRoll,
                            fovOffsetDeg: fovNarrow);
                    }

                    if (sanityEffects != null) sanityEffects.SetStimulantModulation(0f, rebound01, beatPulse01);
                    if (audioManager != null) audioManager.SetStimulantRoomToneClarity(0f);
                }

                yield return null;
            }

            StopAndResetStimulantEffectsImmediate(clearPlayerDrugState: !day3BaseStimulantActive);
        }

        private IEnumerator RunNewspaperChemicalCrashRoutine(float startSpeedBlend, float startRebound)
        {
            const float crashDuration = 4.6f;
            const float beatInterval = 0.92f;

            isStimulantBoostOrReboundActive = true;
            float clampedStartSpeed = Mathf.Clamp01(startSpeedBlend);
            float clampedStartRebound = Mathf.Clamp01(startRebound);
            float elapsed = 0f;
            float nextBeatTime = 0.25f;
            float lastBeatTime = -10f;

            while (elapsed < crashDuration)
            {
                if (currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry)
                {
                    StopAndResetStimulantEffectsImmediate(clearPlayerDrugState: true);
                    yield break;
                }

                float dt = NarrativeTime.DeltaTime;
                if (dt <= 0f)
                {
                    yield return null;
                    continue;
                }
                elapsed += dt;
                float u = Mathf.Clamp01(elapsed / crashDuration);

                // Smooth gradual drop from current stimulant speed down to normalMoveSpeed (0.0) without snapping
                float speedBlend = Mathf.Lerp(clampedStartSpeed, 0f, Mathf.SmoothStep(0f, 1f, u));
                float waveEnv = Mathf.Sin(u * Mathf.PI);
                float carryEnv = clampedStartRebound * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.35f)));
                float crashEnv = Mathf.Clamp01(Mathf.Max(waveEnv, carryEnv));
                float speedMult = 1f - (0.09f * crashEnv);

                if (elapsed >= nextBeatTime && crashEnv > 0.24f)
                {
                    lastBeatTime = elapsed;
                    nextBeatTime = elapsed + beatInterval;
                    if (audioManager != null) audioManager.PlayFoley2D(FoleySoundId.HeavyHeartbeatThud, 0.62f + 0.28f * crashEnv, Mathf.Lerp(0.96f, 0.84f, u));
                }

                float sinceBeat = elapsed - lastBeatTime;
                float beatPulse01 = (sinceBeat >= 0f && sinceBeat < 0.72f)
                    ? Mathf.Clamp01(Mathf.Exp(-sinceBeat * 5.8f) + 0.52f * Mathf.Exp(-Mathf.Abs(sinceBeat - 0.175f) * 20f))
                    : 0f;

                if (player != null)
                {
                    player.SetChemicalEffectModifiers(
                        speedBlend01: speedBlend,
                        speedMultiplier: speedMult,
                        lookDrag01: crashEnv * 0.78f,
                        eyeDropMeters: crashEnv * 0.040f,
                        pitchOffsetDeg: crashEnv * (1.25f + 0.45f * beatPulse01),
                        rollOffsetDeg: Mathf.Sin(elapsed * 1.65f) * 0.90f * crashEnv,
                        fovOffsetDeg: -crashEnv * (2.2f + 1.3f * beatPulse01));
                }

                if (sanityEffects != null) sanityEffects.SetStimulantModulation(0f, crashEnv * 0.88f, beatPulse01);
                if (audioManager != null) audioManager.SetStimulantRoomToneClarity(0f);

                yield return null;
            }

            StopAndResetStimulantEffectsImmediate(clearPlayerDrugState: true);
            if (currentDay == GameDay.Day3 && !isTransitioning && !day3DoorTrapWaitingForEntry && day3CapsulesConsumedCount < 2)
            {
                day3PostCrashVertigoActive = true;
                day3BlackoutVertigo01 = 0.22f;
            }
        }

        private Light FindSecondaryLightContaining(string tokenLower)
        {
            if (secondaryMotivatedLights == null) return null;
            for (int i = 0; i < secondaryMotivatedLights.Length; i++)
            {
                Light sec = secondaryMotivatedLights[i];
                if (sec != null && sec.name.ToLowerInvariant().Contains(tokenLower))
                {
                    return sec;
                }
            }
            return null;
        }

        private IEnumerator PlayEastCorridorBeckonCueRoutine()
        {
            yield return NarrativeTime.Wait(1.35f);
            if (currentDay != GameDay.Day2 || isTransitioning) yield break;

            if (audioManager != null)
            {
                Vector3 eastPos = eastCorridorLight != null
                    ? eastCorridorLight.transform.position
                    : new Vector3(1.78f, 2.55f, 4.03f);
                audioManager.PlayFoley3D(FoleySoundId.BulbFlickerBuzz, eastPos, 0.78f);
                audioManager.PlayFoley3D(FoleySoundId.DistantFloorCreak, new Vector3(eastPos.x, 0.1f, Mathf.Max(2.2f, eastPos.z - 0.8f)), 0.85f);
            }
        }

        private IEnumerator RestoreDay3CorridorCircuitLightsRoutine()
        {
            if (day3RestoredCircuitLight != null)
            {
                day3RestoredCircuitLight.enabled = true;
            }

            Vector3 buzzPos = westCorridorLight != null
                ? westCorridorLight.transform.position
                : (eastCorridorLight != null ? eastCorridorLight.transform.position : new Vector3(-0.42f, 2.55f, 1.28f));

            for (int step = 0; step < 3; step++)
            {
                if (currentDay != GameDay.Day3 || isTransitioning)
                {
                    day3CircuitRestoreCoroutine = null;
                    yield break;
                }

                bool on = (step % 2 == 0);
                SetDay3CircuitLightsState(on, on ? 0.55f : 0f);
                if (step == 0 && audioManager != null)
                {
                    audioManager.SetPowerGridState(true);
                }
                if (step == 1)
                {
                    ArmWatchersForDay(GameDay.Day3, "dia3_energia");
                }
                if (on && audioManager != null)
                {
                    audioManager.PlayFoley3D(FoleySoundId.BulbFlickerBuzz, buzzPos, 0.75f);
                }
                yield return new WaitForSeconds(0.11f);
            }

            if (currentDay == GameDay.Day3 && !isTransitioning)
            {
                SetDay3CircuitLightsState(true, 1f);
                RefreshInteriorReflectionProbes();
            }
            day3CircuitRestoreCoroutine = null;
        }

        private void SetDay3CircuitLightsState(bool enabledState, float intensityScale)
        {
            float lampMult = GetUserLampMultiplier();
            float ambMult = GetUserAmbientMultiplier();
            bool on = enabledState && intensityScale > 0.01f;
            float warmIntensity = 0.62f * lampMult;
            float coolIntensity = 0.76f * lampMult;

            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    string n = GetLampIdentifier(l);
                    if (n.Contains("corredor_oeste"))
                    {
                        l.enabled = on;
                        l.color = new Color(0.95f, 0.76f, 0.54f);
                        l.intensity = on ? (day3SafeUnlocked ? 0.18f : 0.48f) * intensityScale * lampMult : 0f;
                        SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                    else if (n.Contains("corredor_centro"))
                    {
                        float siegeScale = day3SafeUnlocked ? 0.42f : 1.0f;
                        l.enabled = on;
                        l.color = Color.Lerp(new Color(0.95f, 0.76f, 0.54f), new Color(0.98f, 0.90f, 0.78f), 0.44f);
                        l.intensity = on ? 0.56f * intensityScale * siegeScale * lampMult : 0f;
                        SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                    else if (n.Contains("corredor_leste"))
                    {
                        l.enabled = on;
                        eastCorridorBaseColor = new Color(0.92f, 0.72f, 0.52f);
                        l.color = eastCorridorBaseColor;
                        eastCorridorBaseIntensity = on ? (0.46f * intensityScale * lampMult) : 0f;
                        l.intensity = eastCorridorBaseIntensity;
                        SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                    else if (n.Contains("escritorio"))
                    {
                        l.enabled = on;
                        l.color = new Color(0.90f, 0.92f, 0.91f);
                        l.intensity = on ? (day3SafeUnlocked ? 0.14f : 0.34f) * intensityScale * lampMult : 0f;
                        SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                    else if (n.Contains("cozinha"))
                    {
                        l.enabled = on;
                        l.color = new Color(0.88f, 0.91f, 0.89f);
                        l.intensity = on ? (day3SafeUnlocked ? coolIntensity * 0.28f : coolIntensity) * intensityScale : 0f;
                        SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                    else if (n.Contains("banheiro"))
                    {
                        l.enabled = on;
                        l.color = new Color(0.79f, 0.906f, 0.98f);
                        l.intensity = on ? (day3SafeUnlocked ? coolIntensity * 0.22f : coolIntensity * 0.44f) * intensityScale : 0f;
                        SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                    else if (n.Contains("quarto_cian"))
                    {
                        l.enabled = on;
                        l.color = new Color(0.95f, 0.76f, 0.54f);
                        l.intensity = on ? (day3SafeUnlocked ? warmIntensity * 0.22f : warmIntensity * 0.34f) * intensityScale : 0f;
                        SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                }
            }

            if (day3RestoredCircuitLight != null)
            {
                day3RestoredCircuitLight.enabled = on;
                day3RestoredCircuitLight.color = new Color(1.00f, 0.815f, 0.595f);
                day3RestoredCircuitLight.intensity = on ? (day3SafeUnlocked ? 0.42f : RestoredDeskPower) * intensityScale * lampMult : 0f;
                SyncBankerLampVisual(day3RestoredCircuitLight, on, Mathf.Clamp01(intensityScale * (day3SafeUnlocked ? 0.38f : 0.92f)));
            }

            if (secondaryMotivatedLights != null)
            {
                for (int i = 0; i < secondaryMotivatedLights.Length; i++)
                {
                    Light sec = secondaryMotivatedLights[i];
                    if (sec == null) continue;
                    string sn = sec.name.ToLowerInvariant();
                    if (sn.Contains("abajur_margaret"))
                    {
                        sec.enabled = on;
                        sec.color = MargaretLampTint;
                        sec.intensity = on ? (day3SafeUnlocked ? 0.26f : 0.68f) * intensityScale * lampMult : 0f;
                        SyncSecondaryFixtureVisual(sec, on, sec.color, on ? (day3SafeUnlocked ? 0.30f : 0.90f) * intensityScale : 0f);
                    }
                    else if (sn.Contains("arandela_banheiro"))
                    {
                        sec.enabled = on;
                        sec.color = new Color(0.92f, 0.94f, 0.96f);
                        sec.intensity = on ? (day3SafeUnlocked ? 0.24f : 0.78f) * intensityScale * lampMult : 0f;
                        SyncSecondaryFixtureVisual(sec, on, sec.color, on ? (day3SafeUnlocked ? 0.28f : 0.80f) * intensityScale : 0f);
                    }
                }
            }

            SyncKitchenSpill(on ? (day3SafeUnlocked ? 0.09f : 0.10f) * intensityScale * ambMult : 0f);

            SyncInteriorReflectionProbeIntensities(GameDay.Day3, circuitActive: on, blackoutOverride: false);
        }

        private void HandleLockedRequirementAttempted(string taskId)
        {
            string normalized = NormalizeKey(taskId);
            if (objectiveHUD == null || string.IsNullOrEmpty(normalized))
                return;

            if (currentDay == GameDay.Day2 && normalized == "secretaria_fita_dia2")
            {
                if (!InventoryState.HasItem("fita_secretaria"))
                {
                    objectiveHUD.SetObjectiveVisible("pegar_fita_banheiro_dia2", true);
                }
            }
            else if (currentDay == GameDay.Day3 && normalized == "restaurar_energia_dia3")
            {
                day3PanelChecked = true;
                RefreshDay3Objective();
            }
        }

        private void HandleOfficeDoorLockedAttempt()
        {
            if (currentDay != GameDay.Day1 || objectiveHUD == null)
                return;

            if (!InventoryState.HasItem("chave_escritorio"))
            {
                objectiveHUD.SetObjectiveVisible("pegar_chave_escritorio", true);
            }
        }

        private void HandleOfficeDoorUnlocked()
        {
            if (currentDay != GameDay.Day1 || objectiveHUD == null)
                return;

            objectiveHUD.MarkCompleted("pegar_chave_escritorio");
            objectiveHUD.MarkCompleted("destrancar_escritorio_dia1");
        }

        private void HandleDay1MissingRemoteBatteries()
        {
            if (currentDay != GameDay.Day1 || objectiveHUD == null)
                return;

            if (!InventoryState.HasItem("pilhas_controle"))
            {
                objectiveHUD.SetObjectiveVisible("pilhas_controle_task", true);
            }
        }

        private void HandleHallucinationCompleted(string hallucinationId)
        {
            string normalized = NormalizeKey(hallucinationId);
            if (currentDay != GameDay.Day2 || string.IsNullOrEmpty(normalized))
                return;

            if (normalized == "vulto_corredor")
            {
                // Avoid double-silhouette overlap if player rushed past corner watcher straight into Vulto
                DisarmUntriggeredWatchersForDay(GameDay.Day2);
                if (day2FramesTrigger != null && !day2FramesTrigger.HasTriggered) day2FramesTrigger.SetArmed(true);
            }
            else if (normalized == "quadros_familia_alterados" &&
                     day2WhispersTrigger != null &&
                     !day2WhispersTrigger.HasTriggered &&
                     !completedDay2LinearEvents.Contains("sussurros_porta_trancada") &&
                     !day2NewsTriggered && day2TVActivationCoroutine == null)
            {
                day2WhispersTrigger.SetArmed(true);
            }

            if (objectiveHUD != null)
            {
                objectiveHUD.MarkCompleted(normalized, silentCompletion: true);
            }
            RegisterDay2LinearProgress(normalized);
        }

        private void HandleCorridorDoorLockedAttempt()
        {
            if (currentDay != GameDay.Day2 || isTransitioning)
                return;

            bool tapeHeard = completedDay2LinearEvents.Contains("secretaria_fita_dia2");
            if (!tapeHeard)
            {
                if (InteractionSystem.Instance != null)
                {
                    InteractionSystem.Instance.ShowSubtitle(
                        "Tá trancada... não vai abrir.",
                        4.6f
                    );
                }
                return;
            }

            bool firstPostTapeAttempt = !completedDay2LinearEvents.Contains("sussurros_porta_trancada");
            if (firstPostTapeAttempt)
            {
                if (day2WhispersTrigger != null && !day2WhispersTrigger.HasTriggered)
                {
                    day2WhispersTrigger.SetArmed(false);
                }
                if (day2DoorScareCoroutine != null) StopCoroutine(day2DoorScareCoroutine);
                day2DoorScareCoroutine = StartCoroutine(RunDay2LockedDoorScareRoutine());
                if (SanityEffects.Instance != null)
                {
                    SanityEffects.Instance.TriggerHallucinationSpike(0.60f, 1.05f, allowSubliminalFlash: false);
                }
            }

            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.ShowSubtitle(
                    "Não tem ninguém aí dentro...",
                    5.2f
                );
            }

            if (objectiveHUD != null) objectiveHUD.MarkCompleted("sussurros_porta_trancada", silentCompletion: true);
            RegisterDay2LinearProgress("sussurros_porta_trancada");
        }

        public bool CanPlayDay2OpenDoorwayFlash()
        {
            return currentDay == GameDay.Day2 && !day2OpenDoorwayFlashPlayed;
        }

        public void MarkDay2OpenDoorwayFlashPlayed()
        {
            day2OpenDoorwayFlashPlayed = true;
        }

        private IEnumerator RunDay2LockedDoorScareRoutine()
        {
            Vector3 doorSoundPos = corridorLockedDoor != null
                ? corridorLockedDoor.GetClosedDoorCenterWorld() + Vector3.up * 1.30f
                : new Vector3(2.60f, 1.30f, 4.60f);

            // Let initial knob clack settle, then knock sharply from inside behind solid wood
            yield return NarrativeTime.Wait(0.18f);
            if (currentDay != GameDay.Day2) yield break;

            if (corridorLockedDoor != null) corridorLockedDoor.TriggerLockedRattle(0.20f);
            if (!day2OpenDoorwayFlashPlayed && (day2WhispersTrigger == null || !day2WhispersTrigger.HasTriggered))
            {
                day2OpenDoorwayFlashPlayed = true;
                HorrorScreenOverlay.EnsureExists()?.TriggerSubliminalFlash(SubliminalType.OpenDoorway, 0.095f, 0.34f);
                if (audioManager != null) audioManager.PlaySubliminalCue(FoleySoundId.TVSubliminalBurst, 0.48f, 0f);
            }
            if (audioManager != null)
            {
                audioManager.PlayFoley3DPanned(FoleySoundId.DoorKnockWood, doorSoundPos, 0.90f, 0.8f, 12f, 0.78f);
            }

            yield return NarrativeTime.Wait(0.21f);
            if (currentDay != GameDay.Day2) yield break;

            if (corridorLockedDoor != null) corridorLockedDoor.TriggerLockedRattle(0.16f);
            if (audioManager != null)
            {
                audioManager.PlayFoley3DPanned(FoleySoundId.DoorKnockWood, doorSoundPos, 0.96f, 0.8f, 12f, 0.72f);
            }
        }

        private void RegisterDay2LinearProgress(string linearKey)
        {
            completedDay2LinearEvents.Add(linearKey);

            if (day2NewsTriggered || day2TVActivationCoroutine != null) return;
            if (completedDay2LinearEvents.Contains("sussurros_porta_trancada") &&
                !completedDay2LinearEvents.Contains("frascos_calmantes_dia2") && objectiveHUD != null)
            {
                objectiveHUD.SetObjectiveVisible("frascos_calmantes_dia2", true);
                objectiveHUD.PromoteObjectiveToFront("frascos_calmantes_dia2");
            }
            if (DayProgressionRules.CanStartDay2News(completedDay2LinearEvents, day2EventsNeededForTV))
            {
                float activationDelay = linearKey == "frascos_calmantes_dia2" ? 1.25f : 3.20f;
                day2TVActivationCoroutine = StartCoroutine(DelayedDay2TVActivationRoutine(activationDelay));
            }
        }

        private IEnumerator DelayedDay2TVActivationRoutine(float delaySeconds)
        {
            yield return null;
            if (InteractionSystem.Instance != null && InteractionSystem.Instance.IsDocumentOpen)
                delaySeconds = Mathf.Max(2.80f, delaySeconds);

            yield return NarrativeTime.Wait(delaySeconds);
            // Let the optional tape finish releasing the screen before the broadcast takes over.
            while (currentDay == GameDay.Day2 && !isTransitioning && tvController != null &&
                   (vcrStaticTearCoroutine != null || !tvController.isActiveAndEnabled || ObjectiveHUD.IsGameplayInputSuppressed))
                yield return null;

            day2TVActivationCoroutine = null;
            if (currentDay != GameDay.Day2 || isTransitioning || tvController == null) yield break;

            tvController.ActivateDay2AutonomousNews();
            day2NewsTriggered = tvController.IsDay2NewsActive;
            if (day2NewsTriggered && objectiveHUD != null)
            {
                objectiveHUD.MarkCompleted("sussurros_porta_trancada", silentCompletion: true);
                objectiveHUD.PromoteObjectiveToFront("assistir_plantao_dia2");
            }
        }

        private void RefreshDay3Objective()
        {
            if (objectiveHUD == null || day3DoorTrapWaitingForEntry) return;
            bool hasFuse = InventoryState.HasItem("fusivel_reserva");
            string next = DayProgressionRules.NextDay3Objective(day3SafeUnlocked,
                InventoryState.HasItem("energia_corredor_ativa"), day3PictureFrameFell,
                hasFuse, day3PanelChecked, day3MandatoryPillTaken, InventoryState.HasItem("lanterna_dia3"));
            if (hasFuse || day3PanelChecked)
                objectiveHUD.SetObjectiveLabel("restaurar_energia_dia3", "Trocar o fusível no quadro de força");

            objectiveHUD.SetObjectiveVisible(next, true);
            objectiveHUD.PromoteObjectiveToFront(next);
        }

        private void HandleDay3PictureFrameFell()
        {
            if (currentDay != GameDay.Day3) return;
            day3PictureFrameFell = true;
            if (objectiveHUD != null) objectiveHUD.MarkCompleted("retrato_margaret_dia3", silentCompletion: true);
            RefreshDay3Objective();
        }

        private void HandleDay3SafeNoPowerExamined()
        {
            if (currentDay == GameDay.Day3) RefreshDay3Objective();
        }

        private void HandleDay3SafeUnlocked()
        {
            if (currentDay != GameDay.Day3 || day3SafeUnlocked) return;
            day3SafeUnlocked = true;
            if (objectiveHUD != null)
            {
                objectiveHUD.MarkCompleted("pegar_fusivel_dia3");
                objectiveHUD.MarkCompleted("restaurar_energia_dia3");
                objectiveHUD.MarkCompleted("cofre_1009_dia3");
                RefreshDay3Objective();
            }
            SyncFrontDoorForDay(GameDay.Day3);
            if (sanityEffects != null) sanityEffects.SetDay3TensionEscalation(1.0f);
            if (horrorDirector != null) horrorDirector.NotifyDay3SafeUnlocked();

            // Pre-activate Quarto_Filhas in eerie low-key penumbra using its physical ceiling fixture so there is zero frame hitch when unlocking the door
            PrepareDaughtersRoomForDay3Trap(1.0f);

            if (day3SiegeCoroutine != null) StopCoroutine(day3SiegeCoroutine);
            day3SiegeCoroutine = StartCoroutine(RunDay3SafeUnlockedSiegeRoutine());
        }

        private IEnumerator RunDay3SafeUnlockedSiegeRoutine()
        {
            yield return NarrativeTime.Wait(0.75f);
            if (currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry)
            {
                day3SiegeCoroutine = null;
                yield break;
            }

            float lampMult = GetUserLampMultiplier();
            float ambMult = GetUserAmbientMultiplier();
            float coolIntensity = 0.76f * lampMult;
            float warmIntensity = 0.62f * lampMult;

            // Step 1: Dim distant rooms (Kitchen, Bathroom) to a dying brownout so the house closes in around the corridor while staying navigable
            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    string n = GetLampIdentifier(l);
                    if (n.Contains("cozinha"))
                    {
                        l.enabled = true;
                        l.intensity = coolIntensity * 0.28f;
                        SyncLampFixtureVisual(l, true, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                    else if (n.Contains("banheiro"))
                    {
                        l.enabled = true;
                        l.intensity = coolIntensity * 0.22f;
                        SyncLampFixtureVisual(l, true, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                }
            }

            Light bathSconce = FindSecondaryLightContaining("arandela_banheiro");
            if (bathSconce != null)
            {
                bathSconce.enabled = true;
                bathSconce.intensity = 0.24f * lampMult;
                SyncSecondaryFixtureVisual(bathSconce, true, bathSconce.color, 0.28f);
            }

            SyncKitchenSpill(0.09f * ambMult);

            if (audioManager != null)
            {
                audioManager.PlayFoley3DPanned(FoleySoundId.LightSwitchClick, new Vector3(-4.20f, 1.40f, 1.28f), 0.85f, 1.0f, 18f, 0.90f);
            }

            yield return NarrativeTime.Wait(0.55f);
            if (currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry)
            {
                day3SiegeCoroutine = null;
                yield break;
            }

            lampMult = GetUserLampMultiplier();
            warmIntensity = 0.62f * lampMult;

            // Step 2: Dim Bedroom & Office lights to low brownout, close open interior doors, and narrow corridor lighting to the East/North end
            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    string n = GetLampIdentifier(l);
                    if (n.Contains("quarto_cian"))
                    {
                        l.enabled = true;
                        l.intensity = warmIntensity * 0.22f;
                        SyncLampFixtureVisual(l, true, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                }
            }

            Light abajur = FindSecondaryLightContaining("abajur_margaret");
            if (abajur != null)
            {
                abajur.enabled = true;
                abajur.intensity = 0.26f * lampMult;
                SyncSecondaryFixtureVisual(abajur, true, abajur.color, 0.30f);
            }

            if (officeDoor != null && officeDoor.IsOpen)
            {
                officeDoor.SetDoorOpen(false, playSound: true);
            }

            SetDay3CircuitLightsState(true, 1f);
            if (audioManager != null)
            {
                audioManager.PlayFoley3DPanned(FoleySoundId.PowerCutDown, new Vector3(2.00f, 1.80f, 0.46f), 0.82f, 1.2f, 18f, 0.92f);
            }

            RefreshInteriorReflectionProbes();
            day3SiegeCoroutine = null;
        }

        private void PrepareDaughtersRoomForDay3Trap(float lampIntensityScale)
        {
            daughtersRoomTrapScale = Mathf.Max(0f, lampIntensityScale);
            if (quartoFilhas == null) return;
            if (!quartoFilhas.activeSelf)
            {
                quartoFilhas.SetActive(true);
            }
            EnsureDaughtersRoomInteractables();
            SetDaughtersRoomInteractablesEnabled(false);
            RefreshDaughtersRoomTrapLight();
        }

        private void RefreshDaughtersRoomTrapLight()
        {
            if (daughtersRoomLight == null)
            {
                CacheRoomLights();
            }

            if (daughtersRoomLight != null)
            {
                bool active = daughtersRoomTrapScale > 0.01f;
                Color trapColor = new Color(0.68f, 0.80f, 0.95f);
                daughtersRoomLight.enabled = active;
                daughtersRoomLight.color = trapColor;
                daughtersRoomLight.intensity = active ? (0.32f * daughtersRoomTrapScale * GetUserLampMultiplier()) : 0f;
                SyncLampFixtureVisual(daughtersRoomLight, active, trapColor, ComputeCeilingEmissionWeight(daughtersRoomLight.intensity));
            }
        }

        public bool CanSitAtTVDay1(out string blockedReason, out bool missingOnlyBatteries)
        {
            blockedReason = string.Empty;
            missingOnlyBatteries = false;

            if (!requireDay1TasksBeforeTV)
                return true;

            if (!DayProgressionRules.HasCompletedDay1Tasks(completedDay1Tasks, day1RequiredTaskIds))
            {
                blockedReason = "Se eu sentar agora eu vou apagar. Melhor resolver o resto antes.";
                return false;
            }

            if (!InventoryState.HasItem("pilhas_controle"))
            {
                missingOnlyBatteries = true;
                blockedReason = "O controle tá sem pilha... acho que tem na lanterna da cozinha.";
                return false;
            }

            return true;
        }

        private void ResetAllInspectablesInGroup(GameObject groupRoot)
        {
            if (groupRoot == null) return;
            InspectableObject[] items = groupRoot.GetComponentsInChildren<InspectableObject>(true);
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null)
                {
                    items[i].SetInteractableState(true, resetUsedState: true);
                }
            }
        }

        private void ResetAllContainersInGroup(GameObject groupRoot, GameDay day)
        {
            if (groupRoot == null) return;
            AnimatedContainerInteractable[] containers = groupRoot.GetComponentsInChildren<AnimatedContainerInteractable>(true);
            for (int i = 0; i < containers.Length; i++)
            {
                if (containers[i] != null)
                {
                    containers[i].ResetForDay(day);
                }
            }
        }

        private void ResetFreeInteriorDoors()
        {
            if (casaBase == null) return;
            DoorInteractable[] doors = casaBase.GetComponentsInChildren<DoorInteractable>(true);
            for (int i = 0; i < doors.Length; i++)
            {
                DoorInteractable door = doors[i];
                if (door == null || door == officeDoor || door == corridorLockedDoor)
                    continue;
                door.ConfigureLockState(locked: false, allowSafeKey: false, forceCloseImmediately: true);
            }
        }

        private void ResetDay2SceneObjects()
        {
            day2ShadowTrigger = null;
            day2FramesTrigger = null;
            day2WhispersTrigger = null;

            if (propsDia2 == null) return;

            Light[] corridorFlickerLights = BuildCorridorFlickerLightArray();
            HallucinationTrigger[] triggers = propsDia2.GetComponentsInChildren<HallucinationTrigger>(true);

            for (int i = 0; i < triggers.Length; i++)
            {
                HallucinationTrigger trig = triggers[i];
                if (trig == null) continue;

                trig.ResetHallucinationState();
                trig.SetLightsToFlicker(corridorFlickerLights);

                trig.SetArmed(false);

                string id = trig.NormalizedId;
                if (id == "vulto_corredor")
                {
                    day2ShadowTrigger = trig;
                }
                else if (id == "quadros_familia_alterados")
                {
                    day2FramesTrigger = trig;
                }
                else if (id == "sussurros_porta_trancada" || id == "pre_sussurros_corredor")
                {
                    day2WhispersTrigger = trig;
                }
            }

            ResetAllInspectablesInGroup(propsDia2);
        }

        private Light[] BuildCorridorFlickerLightArray()
        {
            var list = new List<Light>();
            if (westCorridorLight != null) list.Add(westCorridorLight);
            if (centerCorridorLight != null) list.Add(centerCorridorLight);
            if (eastCorridorLight != null) list.Add(eastCorridorLight);
            return list.ToArray();
        }

        private void PopulateObjectivesForDay(GameDay day)
        {
            if (objectiveHUD == null) return;

            switch (day)
            {
                case GameDay.Day1:
                    objectiveHUD.ConfigureDayHeader("DIA 1", new Color(0.86f, 0.86f, 0.86f, 0.92f));
                    objectiveHUD.AddOrUpdateObjective("lavar_rosto", "Lavar o rosto no banheiro", false, true);
                    objectiveHUD.AddOrUpdateObjective("checar_secretaria", "Ouvir a secretária eletrônica", false, true);
                    objectiveHUD.AddOrUpdateObjective("pegar_chave_escritorio", "Achar a chave do escritório na cozinha", false, false);
                    objectiveHUD.AddOrUpdateObjective("destrancar_escritorio_dia1", "Abrir o escritório", false, true);
                    objectiveHUD.AddOrUpdateObjective("olhar_papeis", "Conferir os papéis na mesa", false, true);
                    objectiveHUD.AddOrUpdateObjective("checar_calendario", "Confirmar a data no calendário", false, true);
                    objectiveHUD.AddOrUpdateObjective("pilhas_controle_task", "Pegar pilhas na cozinha", false, false);
                    objectiveHUD.AddOrUpdateObjective("ligar_tv_dia1", "Sentar na sala e ligar a TV", false, true);
                    break;

                case GameDay.Day2:
                    objectiveHUD.ConfigureDayHeader("DIA 2", new Color(0.86f, 0.86f, 0.86f, 0.92f));
                    objectiveHUD.AddOrUpdateObjective("frascos_calmantes_dia2", "Ver os frascos na mesa da sala", false, true);
                    objectiveHUD.AddOrUpdateObjective("pegar_fita_banheiro_dia2", "Achar a fita da secretária", false, false);
                    objectiveHUD.AddOrUpdateObjective("secretaria_fita_dia2", "Checar a secretária apitando no corredor", false, true);
                    objectiveHUD.AddOrUpdateObjective("vulto_corredor", "Ir até o corredor", false, false);
                    objectiveHUD.AddOrUpdateObjective("quadros_familia_alterados", "Seguir pelo corredor leste", false, false);
                    objectiveHUD.AddOrUpdateObjective("sussurros_porta_trancada", "Verificar o barulho no fim do corredor", false, false);
                    break;

                case GameDay.Day3:
                    objectiveHUD.ConfigureDayHeader("DIA 3", new Color(0.86f, 0.86f, 0.86f, 0.92f));
                    objectiveHUD.AddOrUpdateObjective("pegar_lanterna_dia3", "Pegar a lanterna na gaveta da cozinha", false, true);
                    objectiveHUD.AddOrUpdateObjective("engolir_capsula_dia3", "Tomar as pílulas na mesa da sala", false, false);
                    objectiveHUD.AddOrUpdateObjective("restaurar_energia_dia3", "Checar o quadro de força na cozinha", false, false);
                    objectiveHUD.AddOrUpdateObjective("pegar_fusivel_dia3", "Procurar um fusível no banheiro", false, false);
                    objectiveHUD.AddOrUpdateObjective("retrato_margaret_dia3", "Examinar o retrato de Margaret no corredor", false, false);
                    objectiveHUD.AddOrUpdateObjective("cofre_1009_dia3", "Abrir o cofre atrás do retrato", false, false);
                    objectiveHUD.AddOrUpdateObjective("destrancar_porta_dia3", "Abrir a porta no fim do corredor", false, false);
                    objectiveHUD.AddOrUpdateObjective("entrar_quarto_dia3", "Entrar no quarto", false, false);
                    break;

                case GameDay.Day4_Prelude:
                    objectiveHUD.ClearObjectives();
                    objectiveHUD.SetHUDVisible(false, immediate: true);
                    break;
            }
        }

        public void TransitionToDay(GameDay targetDay, bool forceImmediateOverride = false, bool instantCut = false)
        {
            if (isTransitioning && !forceImmediateOverride)
                return;

            openingPendingMainMenu = false;
            ExitMainMenuShowcase();

            if (activeTransitionCoroutine != null)
            {
                StopCoroutine(activeTransitionCoroutine);
                activeTransitionCoroutine = null;
            }

            if (day4EndingCoroutine != null)
            {
                StopCoroutine(day4EndingCoroutine);
                day4EndingCoroutine = null;
            }

            activeTransitionCoroutine = StartCoroutine(TransitionRoutine(targetDay, instantCut));
        }

        private void StopTransientDayCoroutines(bool keepDoorTrapRoutine = false)
        {
            if (day2BeckonCoroutine != null)
            {
                StopCoroutine(day2BeckonCoroutine);
                day2BeckonCoroutine = null;
            }
            if (day3CircuitRestoreCoroutine != null)
            {
                StopCoroutine(day3CircuitRestoreCoroutine);
                day3CircuitRestoreCoroutine = null;
            }
            CancelDay3ClueReactions();
            if (day3SiegeCoroutine != null)
            {
                StopCoroutine(day3SiegeCoroutine);
                day3SiegeCoroutine = null;
            }
            if (!keepDoorTrapRoutine && day3DoorTrapCoroutine != null)
            {
                StopCoroutine(day3DoorTrapCoroutine);
                day3DoorTrapCoroutine = null;
            }
            if (day2DoorScareCoroutine != null)
            {
                StopCoroutine(day2DoorScareCoroutine);
                day2DoorScareCoroutine = null;
            }
            if (day2TVActivationCoroutine != null)
            {
                StopCoroutine(day2TVActivationCoroutine);
                day2TVActivationCoroutine = null;
            }
            if (vcrStaticTearCoroutine != null)
            {
                StopCoroutine(vcrStaticTearCoroutine);
                vcrStaticTearCoroutine = null;
            }
            if (activeCutsceneLookCoroutine != null)
            {
                StopCoroutine(activeCutsceneLookCoroutine);
                activeCutsceneLookCoroutine = null;
            }
            if (stimulantEffectCoroutine != null)
            {
                StopCoroutine(stimulantEffectCoroutine);
                stimulantEffectCoroutine = null;
            }
            CancelRuntimeProbeRefresh();
            isStimulantBoostOrReboundActive = false;
            day3BlackoutVertigo01 = 0f;
            day3VertigoHeartbeatTimer = 0f;
            day3VertigoWasDrivingModulation = false;
            if (audioManager != null) audioManager.SetStimulantRoomToneClarity(0f);
            if (sanityEffects != null) sanityEffects.ClearStimulantModulationImmediate();
            if (player != null) player.ResetChemicalEffectsImmediate();
        }

        private IEnumerator TransitionRoutine(GameDay targetDay, bool instantCutToBlack, bool playStudioLogoIntro = false)
        {
            isTransitioning = true;
            ExitMainMenuShowcase();
            StopTransientDayCoroutines();
            HideDay4GazePrompt();

            if (MainMenuUI.IsMainMenuOpen && MainMenuUI.Instance != null)
            {
                MainMenuUI.Instance.HideMainMenu();
            }

            if (GameSettingsUI.Instance != null)
            {
                GameSettingsUI.Instance.CloseSettingsMenu(restorePlayerState: false);
            }
            ObjectiveHUD.IsBlockingModalOpen = false;
            SafeBoxPuzzle.CloseAnyOpenKeypad();
            DocumentJournalUI.Instance?.CloseJournal(restorePlayerControls: false);
            InventoryInspectorUI.Instance?.CloseInspector(restorePlayerControls: false);

            if (objectiveHUD != null)
            {
                objectiveHUD.SetHUDVisible(false, immediate: true);
            }

            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.CloseDocument(restorePlayerControls: false);
                InteractionSystem.Instance.ClearOverridePrompt();
                InteractionSystem.Instance.ClearSubtitleImmediate();
            }

            if (player != null)
            {
                // Keep exact seated/standing eye height locked while fading to black so Cian never stands up mid-fadeout.
                player.FreezeCurrentEyeHeightForFade();
                player.SetControlsEnabled(moveEnabled: false, lookEnabled: false, lockCursor: true);
                player.SetHorrorCameraInfluence(0f, 0f);
            }

            if (sanityEffects != null)
            {
                sanityEffects.ClearSpikesImmediate();
            }
            if (HorrorScreenOverlay.Instance != null)
            {
                HorrorScreenOverlay.Instance.ClearImmediate();
            }

            titleCanvasGroup.alpha = 0f;
            subCanvasGroup.alpha = 0f;
            if (studioLogoGroup != null) studioLogoGroup.alpha = 0f;
            if (studioLogoRoot != null) studioLogoRoot.SetActive(false);

            if (instantCutToBlack)
            {
                blackFadeGroup.alpha = 1f;
            }
            else
            {
                bool drowsyDay1SleepFade = targetDay == GameDay.Day2;
                float fadeOutDuration = drowsyDay1SleepFade ? 2.05f : 1.85f;
                if (audioManager != null)
                {
                    audioManager.FadeOutAndStopTVLoop(fadeOutDuration);
                }

                float startAlpha = blackFadeGroup.alpha;
                float elapsed = 0f;
                while (elapsed < fadeOutDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeOutDuration));
                    blackFadeGroup.alpha = Mathf.Lerp(startAlpha, 1f, t);

                    if (drowsyDay1SleepFade && player != null)
                    {
                        // Continua abaixando suavemente o olhar enquanto adormece no sofá ao fim do Dia 1
                        player.SetPostureAndFovOffset(
                            Mathf.Lerp(14.0f, 19.5f, t),
                            Mathf.Lerp(-3.2f, -5.2f, t),
                            Mathf.Lerp(-10.5f, -12.0f, t));
                    }
                    yield return null;
                }
                blackFadeGroup.alpha = 1f;
            }

            if (player != null)
            {
                player.ClearWakeupEyeHeightOverride();
                player.ResetTransientCameraEffects();
                player.SetHorrorCameraInfluence(0f, 0f);
            }

            if (!(instantCutToBlack && targetDay == GameDay.Day4_Prelude))
            {
                if (audioManager != null) audioManager.ResetTransientAudioForTransition();
            }

            if (sanityEffects != null)
            {
                sanityEffects.ClearSpikesImmediate();
            }
            if (HorrorScreenOverlay.Instance != null)
            {
                HorrorScreenOverlay.Instance.ClearImmediate();
            }

            if (playStudioLogoIntro)
            {
                yield return PlayStudioLogoIntroRoutine();
            }
            else
            {
                float blackHold = (instantCutToBlack && targetDay == GameDay.Day4_Prelude) ? 0.20f : 0.35f;
                yield return new WaitForSeconds(blackHold);
            }

            ApplyDaySetupImmediate(targetDay, enablePlayerControlsNow: false);

            GetDayCardTexts(targetDay, out string title, out string subtitle);
            if (!string.IsNullOrEmpty(title))
            {
                dayCardTitleText.text = title;
                dayCardSubText.text = subtitle;

                if (audioManager != null && targetDay == GameDay.Day3)
                {
                    audioManager.PlayFoley2D(FoleySoundId.DreadSubPulse, 0.52f, 0.86f);
                }

                float titleInElapsed = 0f;
                const float titleInDur = 0.85f;
                while (titleInElapsed < titleInDur)
                {
                    titleInElapsed += Time.deltaTime;
                    titleCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(titleInElapsed / titleInDur));
                    yield return null;
                }
                titleCanvasGroup.alpha = 1f;

                yield return new WaitForSeconds(0.20f);

                float subInElapsed = 0f;
                const float subInDur = 0.70f;
                while (subInElapsed < subInDur)
                {
                    subInElapsed += Time.deltaTime;
                    subCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(subInElapsed / subInDur));
                    yield return null;
                }
                subCanvasGroup.alpha = 1f;

                yield return new WaitForSeconds(2.15f);

                float cardOutElapsed = 0f;
                const float cardOutDur = 0.80f;
                while (cardOutElapsed < cardOutDur)
                {
                    cardOutElapsed += Time.deltaTime;
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cardOutElapsed / cardOutDur));
                    titleCanvasGroup.alpha = a;
                    subCanvasGroup.alpha = a;
                    yield return null;
                }
                titleCanvasGroup.alpha = 0f;
                subCanvasGroup.alpha = 0f;
                dayCardTitleText.text = string.Empty;
                dayCardSubText.text = string.Empty;

                yield return new WaitForSeconds(0.30f);
            }
            else
            {
                yield return new WaitForSeconds(0.15f);
            }

            float startWakePitch = targetDay == GameDay.Day2 ? 11f : (targetDay == GameDay.Day3 ? -8.0f : 6.5f);
            float startWakeRoll = targetDay == GameDay.Day2 ? -4.5f : (targetDay == GameDay.Day3 ? 26.0f : -2.0f);
            float startWakeFov = targetDay == GameDay.Day3 ? -7.0f : -5.5f;
            if (player != null)
            {
                player.SetPostureAndFovOffset(startWakePitch, startWakeRoll, startWakeFov, snapFov: true);
            }

            float openEyesDuration = targetDay == GameDay.Day4_Prelude ? 2.15f : (targetDay == GameDay.Day3 ? 1.60f : 1.85f);
            float openElapsed = 0f;
            bool lookUnlockedEarly = false;

            while (openElapsed < openEyesDuration)
            {
                openElapsed += Time.deltaTime;
                float u = Mathf.Clamp01(openElapsed / openEyesDuration);
                float easedClear = Mathf.SmoothStep(0f, 1f, u);

                blackFadeGroup.alpha = 1f - easedClear;

                // On Day 3, keep Cian collapsed sideways on the floor while eyes open; stand-up animation follows immediately
                if (player != null && targetDay != GameDay.Day3)
                {
                    float postureEase = 1f - easedClear;
                    player.SetPostureAndFovOffset(
                        startWakePitch * postureEase,
                        startWakeRoll * postureEase,
                        startWakeFov * postureEase
                    );
                }

                if (targetDay != GameDay.Day3 && !lookUnlockedEarly && u >= 0.78f)
                {
                    lookUnlockedEarly = true;
                    if (player != null)
                    {
                        player.SetControlsEnabled(moveEnabled: false, lookEnabled: true, lockCursor: true);
                    }
                }

                yield return null;
            }

            blackFadeGroup.alpha = 0f;

            ShowWakeupMonologue(targetDay);

            if (targetDay == GameDay.Day2 && player != null && spawnSofaSentado != null)
            {
                player.ResetPostureAndFovOffsets(snap: false);
                Vector3 sitPos = spawnSofaSentado.position;
                Vector3 standPos = GetSofaStandUpWorldPosition();
                const float standUpDuration = 0.90f;
                float standElapsed = 0f;
                while (standElapsed < standUpDuration)
                {
                    standElapsed += Time.deltaTime;
                    float u = Mathf.Clamp01(standElapsed / standUpDuration);
                    float moveEase = Mathf.SmoothStep(0f, 1f, u);
                    player.transform.position = Vector3.Lerp(sitPos, standPos, moveEase);
                    player.UpdateWakeupStandEase(1.12f, u);
                    yield return null;
                }
                player.transform.position = standPos;
                Physics.SyncTransforms();
                player.ClearWakeupEyeHeightOverride();
                SetSofaCollisionEnabled(true);
            }
            else if (targetDay == GameDay.Day3 && player != null)
            {
                // Collapsed-on-floor -> 2-stage weighted stand-up camera animation (0.28m -> 0.92m -> 1.65m)
                yield return new WaitForSeconds(0.45f);
                if (audioManager != null)
                {
                    audioManager.PlayFoley2D(FoleySoundId.ClothInspect, 0.72f, 0.88f);
                    audioManager.PlayFoley3D(FoleySoundId.DistantFloorCreak, player.transform.position, 0.56f);
                }

                const float riseDuration = 1.95f;
                float riseElapsed = 0f;
                bool stage2FoleyPlayed = false;
                while (riseElapsed < riseDuration)
                {
                    riseElapsed += Time.deltaTime;
                    float u = Mathf.Clamp01(riseElapsed / riseDuration);
                    float eyeY;
                    float curPitch;
                    float curRoll;
                    float curFov;

                    if (u < 0.55f)
                    {
                        float s = Mathf.SmoothStep(0f, 1f, u / 0.55f);
                        eyeY = Mathf.Lerp(0.28f, 0.92f, s);
                        curRoll = Mathf.Lerp(26.0f, 7.0f, s) + Mathf.Sin(s * Mathf.PI) * 2.4f;
                        curPitch = Mathf.Lerp(-8.0f, 6.5f, s);
                        curFov = Mathf.Lerp(-7.0f, -2.5f, s);
                    }
                    else
                    {
                        if (!stage2FoleyPlayed)
                        {
                            stage2FoleyPlayed = true;
                            if (audioManager != null)
                            {
                                audioManager.PlayFoley2D(FoleySoundId.ClothInspect, 0.60f, 0.96f);
                            }
                        }
                        float s = Mathf.SmoothStep(0f, 1f, (u - 0.55f) / 0.45f);
                        eyeY = Mathf.Lerp(0.92f, 1.65f, s);
                        curRoll = Mathf.Lerp(7.0f, 0f, s) - Mathf.Sin(s * Mathf.PI) * 1.4f;
                        curPitch = Mathf.Lerp(6.5f, 0f, s);
                        curFov = Mathf.Lerp(-2.5f, 0f, s);
                    }

                    player.SetWakeupEyeHeightTarget(eyeY, snapCameraY: true);
                    player.SetPostureAndFovOffset(curPitch, curRoll, curFov, snapFov: false);
                    yield return null;
                }

                player.ClearWakeupEyeHeightOverride();
                player.ResetPostureAndFovOffsets(snap: false);
            }
            else if (player != null)
            {
                player.ResetPostureAndFovOffsets(snap: false);
            }

            RestorePlayerControlForCurrentDay();

            if (objectiveHUD != null && targetDay != GameDay.Day4_Prelude)
            {
                objectiveHUD.SetHUDVisible(true);
            }

            isTransitioning = false;
            activeTransitionCoroutine = null;

            if (targetDay == GameDay.Day4_Prelude)
            {
                day4EndingCoroutine = StartCoroutine(RunDay4PreludeEndingRoutine());
            }
        }

        private void ApplyDaySetupImmediate(GameDay day, bool enablePlayerControlsNow = true)
        {
            currentDay = day;
            if (day != GameDay.Day3) hasRecordedDay2EndPose = false;
            demoEnded = false;
            if (endDemoHintObj != null) endDemoHintObj.SetActive(false);
            HideDay4GazePrompt();

            if (Application.isPlaying && !Application.isBatchMode && !MainMenuUI.SuppressAutoBootstrapForTests &&
                (day == GameDay.Day1 || day == GameDay.Day2 || day == GameDay.Day3))
            {
                MainMenuUI.SaveDayCheckpoint(day);
            }

            InventoryState.ClearAll();
            DoorInteractable.PlayerHasSafeKey = false;
            if (objectiveHUD != null) objectiveHUD.ClearEventHides();
            CacheRoomLights();
            DisableLegacyHeadlightAndMainLight();

            if (audioManager != null)
            {
                audioManager.SetDayAmbienceMood((int)day);
                audioManager.SetRoomAcousticProfile(day == GameDay.Day4_Prelude ? "QuartoFilhas" : "auto");
            }

            if (casaBase != null)
            {
                casaBase.SetActive(true);
                ResetAllInspectablesInGroup(casaBase);
                ResetFreeInteriorDoors();
            }
            EnsureEnvironmentalLoreInspectables();
            RestoreVhsNaoApagarVisualsIfNeeded();

            if (propsDia1 != null) propsDia1.SetActive(day == GameDay.Day1);
            if (propsDia2 != null) propsDia2.SetActive(day == GameDay.Day2);
            if (propsDia3 != null) propsDia3.SetActive(day == GameDay.Day3);
            if (quartoFilhas != null) quartoFilhas.SetActive(day == GameDay.Day4_Prelude);

            if (margaretJumpscareObject != null) margaretJumpscareObject.SetActive(false);
            SetMargaretChiaroscuroLightsActive(false, 0f);
            daughtersRoomTrapScale = 0f;
            if (day3RestoredCircuitLight != null) day3RestoredCircuitLight.enabled = false;
            completedDay3Clues.Clear();
            day3SafeUnlocked = false;
            day3DoorTrapWaitingForEntry = false;
            day3MandatoryPillTaken = false;
            day3BaseStimulantActive = false;
            day3PictureFrameFell = false;
            day3PanelChecked = false;
            CancelDay3ClueReactions();
            day3CapsulesConsumedCount = 0;
            day3PostCrashVertigoActive = false;
            day3BlackoutVertigo01 = 0f;
            day3VertigoHeartbeatTimer = 0f;
            day3Phase1VertigoHintShown = false;
            day3Phase2VertigoHintShown = false;
            day3VertigoWasDrivingModulation = false;
            day2OpenDoorwayFlashPlayed = false;
            hasPickedNaoApagarVhsDay2 = false;
            hasTriggeredVcrTapeTearDay2 = false;
            daughtersRoomVisit = null;
            StopAndResetStimulantEffectsImmediate(clearPlayerDrugState: true);
            SetKitchenDrawerFlashlightVisualVisible(true);
            EnsureFlashlightController();
            if (flashlightController != null)
            {
                flashlightController.SetEquipped(false, turnOnImmediately: false, playSound: false);
            }

            if (mirrorHaunt == null) mirrorHaunt = FindAnyObjectByType<MirrorHauntController>(FindObjectsInactive.Include);
            if (mirrorHaunt != null) mirrorHaunt.ConfigureForDay(day);
            FaucetWaterController bathroomFaucet = FindAnyObjectByType<FaucetWaterController>(FindObjectsInactive.Include);
            if (bathroomFaucet != null) bathroomFaucet.ResetImmediate();

            RefreshWatchersCacheAndDisarmAll();

            if (tvController != null)
            {
                tvController.ConfigureForDay(day);
            }

            switch (day)
            {
                case GameDay.Day1:
                    completedDay1Tasks.Clear();
                    ResetAllInspectablesInGroup(propsDia1);
                    ResetAllContainersInGroup(casaBase, GameDay.Day1);
                    ResetAllContainersInGroup(propsDia1, GameDay.Day1);

                    if (officeDoor != null)
                    {
                        officeDoor.ConfigureLockState(
                            locked: true,
                            allowSafeKey: false,
                            forceCloseImmediately: true,
                            keyItemId: "chave_escritorio"
                        );
                    }

                    if (corridorLockedDoor != null)
                        corridorLockedDoor.ConfigureLockState(locked: true, allowSafeKey: false, forceCloseImmediately: true);

                    if (player != null)
                    {
                        SetSofaCollisionEnabled(true);
                        player.DisableRestrictedLook();
                        player.SetDepressantEffect(false);
                        player.SetActivatingDrugEffect(false);
                        if (spawnDia1 != null) player.TeleportTo(spawnDia1);
                    }

                    if (sanityEffects != null)
                        sanityEffects.SetPsychologicalState(PsychologicalState.Day1_Burnout, immediate: true);

                    ApplyAtmosphericLightingForDay(GameDay.Day1);
                    break;

                case GameDay.Day2:
                    completedDay2LinearEvents.Clear();
                    day2NewsTriggered = false;

                    ResetDay2SceneObjects();
                    ResetAllContainersInGroup(casaBase, GameDay.Day2);
                    ResetAllContainersInGroup(propsDia2, GameDay.Day2);

                    if (officeDoor != null)
                        officeDoor.ConfigureLockState(locked: false, allowSafeKey: false, forceCloseImmediately: false);

                    if (corridorLockedDoor != null)
                    {
                        corridorLockedDoor.ConfigureLockState(locked: true, allowSafeKey: false, forceCloseImmediately: true);
                        corridorLockedDoor.SetSuppressDefaultLockedSubtitle(true);
                    }

                    if (player != null)
                    {
                        player.DisableRestrictedLook();
                        player.SetActivatingDrugEffect(false);
                        player.SetDepressantEffect(true);
                        if (!enablePlayerControlsNow && spawnSofaSentado != null)
                        {
                            SetSofaCollisionEnabled(false);
                            player.SetCharacterControllerEnabledForCutscene(false);
                            player.TeleportTo(spawnSofaSentado);
                            player.SetWakeupEyeHeightImmediate(1.12f);
                        }
                        else
                        {
                            SetSofaCollisionEnabled(true);
                            if (spawnDia2Sofa != null)
                            {
                                player.TeleportTo(spawnDia2Sofa);
                            }
                        }
                    }

                    if (sanityEffects != null)
                        sanityEffects.SetPsychologicalState(PsychologicalState.Day2_Depressant, immediate: true);

                    ApplyAtmosphericLightingForDay(GameDay.Day2);
                    break;

                case GameDay.Day3:
                    ResetAllInspectablesInGroup(propsDia3);
                    ResetAllContainersInGroup(casaBase, GameDay.Day3);
                    ResetAllContainersInGroup(propsDia3, GameDay.Day3);

                    if (propsDia3 != null)
                    {
                        SafeBoxPuzzle[] safes = propsDia3.GetComponentsInChildren<SafeBoxPuzzle>(true);
                        for (int i = 0; i < safes.Length; i++)
                        {
                            if (safes[i] != null) safes[i].ResetSafeState();
                        }

                        FallingPictureFrame[] frames = propsDia3.GetComponentsInChildren<FallingPictureFrame>(true);
                        for (int i = 0; i < frames.Length; i++)
                        {
                            if (frames[i] != null) frames[i].ResetFrameState();
                        }
                    }

                    if (officeDoor != null)
                        officeDoor.ConfigureLockState(locked: false, allowSafeKey: false, forceCloseImmediately: false);

                    if (corridorLockedDoor != null)
                        corridorLockedDoor.ConfigureLockState(locked: true, allowSafeKey: true, forceCloseImmediately: true);

                    if (player != null)
                    {
                        SetSofaCollisionEnabled(true);
                        player.DisableRestrictedLook();
                        player.SetDepressantEffect(false);
                        player.SetActivatingDrugEffect(false);
                        ResolveDay3WakeupPose(out Vector3 d3Pos, out Quaternion d3Rot);
                        player.TeleportTo(d3Pos, d3Rot);
                        if (!enablePlayerControlsNow)
                        {
                            player.SetWakeupEyeHeightImmediate(0.28f);
                        }
                    }

                    if (sanityEffects != null)
                        sanityEffects.SetPsychologicalState(PsychologicalState.Day3_Hallucinogen, immediate: true);

                    ApplyAtmosphericLightingForDay(GameDay.Day3);
                    break;

                case GameDay.Day4_Prelude:
                    if (officeDoor != null)
                        officeDoor.ConfigureLockState(locked: true, allowSafeKey: false, forceCloseImmediately: true);

                    if (corridorLockedDoor != null)
                        corridorLockedDoor.ConfigureLockState(locked: true, allowSafeKey: false, forceCloseImmediately: true);

                    if (player != null)
                    {
                        SetSofaCollisionEnabled(true);
                        player.SetActivatingDrugEffect(false);
                        player.SetDepressantEffect(true);
                        if (spawnDia4QuartoFilhas != null) player.TeleportTo(spawnDia4QuartoFilhas);
                        player.EnableRestrictedLook(130f, -28f, 28f, customEyeHeight: 1.30f);
                    }

                    if (sanityEffects != null)
                        sanityEffects.SetPsychologicalState(PsychologicalState.Day4_MelancholicPrelude, immediate: true);

                    ApplyAtmosphericLightingForDay(GameDay.Day4_Prelude);
                    break;
            }

            PopulateObjectivesForDay(day);
            SyncClocksForDay(day);
            SyncFrontDoorForDay(day);
            SyncKitchenOvenForDay(day);
            SyncRackVcrAndTapesForDay(day);
            SyncFridgeNotesDocument();
            SyncMantleClockInspectable(day);

            if (horrorDirector == null)
            {
                horrorDirector = GetComponent<PsychologicalHorrorDirector>();
                if (horrorDirector == null) horrorDirector = gameObject.AddComponent<PsychologicalHorrorDirector>();
            }
            horrorDirector.ConfigureForDay(day, player, audioManager, houseInteriorLights, eastCorridorLight, corridorLockedDoor);

            if (audioManager != null)
            {
                audioManager.SnapOcclusionImmediate();
            }

            if (enablePlayerControlsNow)
            {
                RestorePlayerControlForCurrentDay();
            }
            else if (player != null)
            {
                player.SetControlsEnabled(moveEnabled: false, lookEnabled: false, lockCursor: true);
            }
        }

        private void RefreshWatchersCacheAndDisarmAll()
        {
            corridorAutoSputterSuppressDepth = 0;
            cachedWatchers.Clear();
            WatcherHallucination[] found = FindObjectsByType<WatcherHallucination>(FindObjectsInactive.Include);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null)
                {
                    found[i].ResetForDay();
                    cachedWatchers.Add(found[i]);
                }
            }
        }

        private void DisarmUntriggeredWatchersForDay(GameDay targetDay)
        {
            for (int i = 0; i < cachedWatchers.Count; i++)
            {
                WatcherHallucination w = cachedWatchers[i];
                if (w == null || w.HasTriggered) continue;
                string wn = w.gameObject.name.ToLowerInvariant();
                if ((targetDay == GameDay.Day2 && (wn.Contains("d2") || wn.Contains("dia2")))
                    || (targetDay == GameDay.Day3 && (wn.Contains("d3") || wn.Contains("dia3"))))
                {
                    w.DisarmAndHide();
                }
            }
        }

        private void ArmWatchersForDay(GameDay targetDay, string contextFilter)
        {
            if (cachedWatchers.Count == 0)
            {
                WatcherHallucination[] found = FindObjectsByType<WatcherHallucination>(FindObjectsInactive.Include);
                cachedWatchers.AddRange(found);
            }

            Light[] corridorLights = BuildCorridorFlickerLightArray();
            string filterLower = string.IsNullOrEmpty(contextFilter) ? string.Empty : contextFilter.ToLowerInvariant();
            for (int i = 0; i < cachedWatchers.Count; i++)
            {
                WatcherHallucination w = cachedWatchers[i];
                if (w == null || w.HasTriggered) continue;

                string wn = w.gameObject.name.ToLowerInvariant();
                if (targetDay == GameDay.Day2 && (wn.Contains("d2") || wn.Contains("dia2") || wn.Contains(filterLower)))
                {
                    if (corridorLights != null && corridorLights.Length > 0) w.SetLightsToPulse(corridorLights);
                    w.ArmWatcher();
                }
                else if (targetDay == GameDay.Day3 && (wn.Contains("d3") || wn.Contains("dia3") || wn.Contains(filterLower)))
                {
                    if (corridorLights != null && corridorLights.Length > 0) w.SetLightsToPulse(corridorLights);
                    w.ArmWatcher();
                }
            }
        }

        private void RestorePlayerControlForCurrentDay()
        {
            if (player == null) return;

            if (currentDay == GameDay.Day4_Prelude)
            {
                if (!player.IsRestrictedLook)
                {
                    player.EnableRestrictedLook(130f, -28f, 28f, customEyeHeight: 1.30f);
                }
                else
                {
                    player.SetControlsEnabled(moveEnabled: false, lookEnabled: true, lockCursor: true);
                }
                player.SetCursorLocked(true);
            }
            else
            {
                player.DisableRestrictedLook();
                player.SetControlsEnabled(moveEnabled: true, lookEnabled: true, lockCursor: true);
            }
        }

        public void SetUserBrightnessNormalized(float normalized01)
        {
            userBrightnessNormalized = Mathf.Clamp(normalized01, 0f, GameSettingsUI.MaxBrightness);
            RefreshLightingSettings();
        }

        public void SetUserBrightnessNormalizedDeferredProbes(float normalized01)
        {
            suppressNextProbeRefresh = true;
            try
            {
                SetUserBrightnessNormalized(normalized01);
            }
            finally
            {
                suppressNextProbeRefresh = false;
            }
        }

        public void SetBrightShadowsEnabled(bool enabled)
        {
            brightShadowsEnabled = enabled;
            RefreshLightingSettings();
        }

        private void RefreshLightingSettings()
        {
            // The trap sequence owns the lamps until it hands control to Day 4.
            if (currentDay == GameDay.Day3 && day3DoorTrapCoroutine != null) return;
            ApplyAtmosphericLightingForDay(ResolveEditableLightingDay());
        }

        private GameDay ResolveEditableLightingDay()
        {
            if (System.Enum.IsDefined(typeof(GameDay), currentDay))
                return currentDay;
            if (System.Enum.IsDefined(typeof(GameDay), lastAppliedLightingDay))
                return lastAppliedLightingDay;
            return startingDay;
        }

        public void ApplyShadowQualityToInteriorLights(bool enableSoftShadows)
        {
            softShadowsEnabledByQuality = enableSoftShadows;
            LightShadows casterMode = enableSoftShadows ? LightShadows.Soft : LightShadows.Hard;

            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    l.shadows = casterMode;
                }
            }

            if (day3RestoredCircuitLight != null)
            {
                day3RestoredCircuitLight.shadows = casterMode;
            }

            if (secondaryMotivatedLights != null)
            {
                for (int i = 0; i < secondaryMotivatedLights.Length; i++)
                {
                    Light sec = secondaryMotivatedLights[i];
                    if (sec == null) continue;
                    sec.shadows = casterMode;
                }
            }

            if (architecturalFillLights != null)
            {
                for (int i = 0; i < architecturalFillLights.Length; i++)
                {
                    Light fill = architecturalFillLights[i];
                    if (fill == null) continue;
                    fill.shadows = casterMode;
                }
            }

            if (margaretFlashLight != null)
            {
                margaretFlashLight.shadows = casterMode;
            }

            if (tvController != null)
            {
                tvController.SetTvLightShadowMode(casterMode);
            }

            if (flashlightController != null)
            {
                flashlightController.SetShadowQuality(enableSoftShadows);
            }
        }

        private float GetUserAmbientMultiplier()
        {
            return userBrightnessNormalized < 0.5f
                ? Mathf.Lerp(0.58f, 1.0f, userBrightnessNormalized / 0.5f)
                : Mathf.Lerp(1.0f, 2.42f, (userBrightnessNormalized - 0.5f) / 0.50f);
        }

        private float GetUserLampMultiplier()
        {
            return userBrightnessNormalized < 0.5f
                ? Mathf.Lerp(0.75f, 1.0f, userBrightnessNormalized / 0.5f)
                : Mathf.Lerp(1.0f, 1.70f, (userBrightnessNormalized - 0.5f) / 0.50f);
        }

        private static Color ScaleLinear(Color srgbColor, float linearMultiplier)
        {
            return (srgbColor.linear * Mathf.Max(0f, linearMultiplier)).gamma;
        }

        private void ApplyShadowCornerAmbient(
            Color normalSky, Color normalEquator, Color normalGround,
            Color clearSky, Color clearEquator, Color clearGround,
            float ambMult)
        {
            if (!brightShadowsEnabled)
            {
                RenderSettings.ambientSkyColor = ScaleLinear(normalSky, ambMult);
                RenderSettings.ambientEquatorColor = ScaleLinear(normalEquator, ambMult);
                RenderSettings.ambientGroundColor = ScaleLinear(normalGround, ambMult);
                return;
            }

            float clearScale = userBrightnessNormalized < 0.5f
                ? Mathf.Lerp(0.72f, 1.0f, userBrightnessNormalized / 0.5f)
                : Mathf.Lerp(1.0f, 1.42f, (userBrightnessNormalized - 0.5f) / 0.50f);

            RenderSettings.ambientSkyColor = ScaleLinear(clearSky, clearScale);
            RenderSettings.ambientEquatorColor = ScaleLinear(clearEquator, clearScale);
            RenderSettings.ambientGroundColor = ScaleLinear(clearGround, clearScale);
        }

        private void ApplyAtmosphericLightingForDay(GameDay day)
        {
            if (System.Enum.IsDefined(typeof(GameDay), day))
            {
                lastAppliedLightingDay = day;
            }
            DisableLegacyHeadlightAndMainLight();
            Shader.SetGlobalFloat(TrapBlackout, 0f);
            Shader.SetGlobalFloat(DawnFactor, day == GameDay.Day4_Prelude ? 1f : 0f);

            RenderSettings.skybox = null;
            RenderSettings.sun = null;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = brightShadowsEnabled ? 0.52f : 0.28f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            float ambMult = GetUserAmbientMultiplier();
            float lampMult = GetUserLampMultiplier();

            bool day3CircuitActiveForProbes = day == GameDay.Day3 && InventoryState.HasItem("energia_corredor_ativa");

            switch (day)
            {
                case GameDay.Day1:
                    ApplyShadowCornerAmbient(
                        DayOneSky,
                        DayOneEquator,
                        DayOneGround,
                        new Color(0.156f, 0.153f, 0.148f),
                        new Color(0.194f, 0.190f, 0.184f),
                        new Color(0.122f, 0.119f, 0.115f),
                        ambMult
                    );
                    RenderSettings.fogColor = DayOneFog;
                    RenderSettings.fogDensity = DayOneFogDensity;

                    ConfigureRoomLamps(
                        day: GameDay.Day1,
                        warmTungstenColor: new Color(1.00f, 0.81f, 0.595f),
                        warmIntensity: 1.34f * lampMult,
                        coolFluorescentColor: new Color(0.84f, 0.935f, 0.955f),
                        coolIntensity: 1.64f * lampMult,
                        eastCorridorIntensity: 0.48f * lampMult,
                        blackoutCorridorCircuit: false
                    );
                    ConfigureSecondaryAndFillLights(GameDay.Day1, ambMult, lampMult, corridorRestored: true);
                    break;

                case GameDay.Day2:
                    ApplyShadowCornerAmbient(
                        new Color(0.039f, 0.052f, 0.059f),
                        new Color(0.049f, 0.058f, 0.057f),
                        new Color(0.024f, 0.024f, 0.024f),
                        new Color(0.146f, 0.144f, 0.142f),
                        new Color(0.182f, 0.180f, 0.177f),
                        new Color(0.114f, 0.112f, 0.110f),
                        ambMult
                    );
                    RenderSettings.fogColor = new Color(0.0085f, 0.0085f, 0.009f);
                    RenderSettings.fogDensity = 0.0054f;

                    ConfigureRoomLamps(
                        day: GameDay.Day2,
                        warmTungstenColor: new Color(0.89f, 0.834f, 0.683f),
                        warmIntensity: DayTwoWarmIntensity * lampMult,
                        coolFluorescentColor: new Color(0.703f, 0.91f, 0.875f),
                        coolIntensity: 1.28f * lampMult,
                        eastCorridorIntensity: 0.36f * lampMult,
                        blackoutCorridorCircuit: false
                    );
                    ConfigureSecondaryAndFillLights(GameDay.Day2, ambMult, lampMult, corridorRestored: true);
                    break;

                case GameDay.Day3:
                    ApplyShadowCornerAmbient(
                        new Color(0.032f, 0.040f, 0.052f),
                        new Color(0.045f, 0.051f, 0.054f),
                        new Color(0.020f, 0.020f, 0.021f),
                        new Color(0.128f, 0.128f, 0.132f),
                        new Color(0.160f, 0.160f, 0.165f),
                        new Color(0.098f, 0.098f, 0.101f),
                        ambMult
                    );
                    RenderSettings.fogColor = new Color(0.0045f, 0.0045f, 0.005f);
                    RenderSettings.fogDensity = 0.0062f;

                    bool circuitActive = day3CircuitActiveForProbes;
                    ConfigureRoomLamps(
                        day: GameDay.Day3,
                        warmTungstenColor: new Color(0.95f, 0.76f, 0.54f),
                        warmIntensity: 0.62f * lampMult,
                        coolFluorescentColor: new Color(0.88f, 0.91f, 0.89f),
                        coolIntensity: 0.76f * lampMult,
                        eastCorridorIntensity: 0.0f,
                        blackoutCorridorCircuit: !circuitActive
                    );
                    ConfigureSecondaryAndFillLights(GameDay.Day3, ambMult, lampMult, corridorRestored: circuitActive);

                    if (circuitActive)
                    {
                        SetDay3CircuitLightsState(true, 1f);
                        if (Application.isPlaying && audioManager != null)
                        {
                            audioManager.SetPowerGridState(true);
                        }
                    }
                    if (daughtersRoomTrapScale > 0.01f && (day3SafeUnlocked || day3DoorTrapWaitingForEntry))
                    {
                        RefreshDaughtersRoomTrapLight();
                    }
                    break;

                case GameDay.Day4_Prelude:
                    ApplyShadowCornerAmbient(
                        new Color(0.072f, 0.086f, 0.104f),
                        new Color(0.078f, 0.090f, 0.096f),
                        new Color(0.042f, 0.047f, 0.054f),
                        new Color(0.140f, 0.140f, 0.144f),
                        new Color(0.176f, 0.176f, 0.180f),
                        new Color(0.108f, 0.108f, 0.112f),
                        ambMult
                    );
                    RenderSettings.fogColor = new Color(0.012f, 0.013f, 0.014f);
                    RenderSettings.fogDensity = 0.0048f;

                    ConfigureRoomLamps(
                        day: GameDay.Day4_Prelude,
                        warmTungstenColor: new Color(0.82f, 0.89f, 0.96f),
                        warmIntensity: 1.24f * lampMult,
                        coolFluorescentColor: new Color(0.82f, 0.89f, 0.96f),
                        coolIntensity: 1.24f * lampMult,
                        eastCorridorIntensity: 0.0f,
                        blackoutCorridorCircuit: true
                    );
                    ConfigureSecondaryAndFillLights(GameDay.Day4_Prelude, ambMult, lampMult, corridorRestored: false);
                    break;
            }

            SyncAppliancePowerIndicators(day, blackoutOverride: false);
            if (isMainMenuShowcaseActive)
            {
                ApplyMainMenuShowcaseLightingOverlay(lampMult);
            }
            SyncInteriorReflectionProbeIntensities(day, day3CircuitActiveForProbes, blackoutOverride: false);
            ApplyShadowQualityToInteriorLights(softShadowsEnabledByQuality);
            if (Application.isPlaying && !suppressNextProbeRefresh)
            {
                RefreshInteriorReflectionProbes();
            }
        }

        private void ApplyMainMenuShowcaseLightingOverlay(float lampMult)
        {
            // Cinematic late-night chiaroscuro: low overhead fill so the cold phosphor cyan CRT TV on the right
            // and the warm amber corner floor lamp on the left sculpt dramatic contrast across the living room.
            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    string n = GetLampIdentifier(l);
                    if (n.Contains("sala"))
                    {
                        l.enabled = true;
                        l.color = new Color(0.95f, 0.76f, 0.54f);
                        l.intensity = 0.15f * lampMult;
                        SyncLampFixtureVisual(l, true, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                    else if (n.Contains("cozinha") || n.Contains("corredor"))
                    {
                        l.enabled = true;
                        l.intensity = 0.10f * lampMult;
                        SyncLampFixtureVisual(l, true, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                }
            }

            // With the kitchen in standby there is no visible bounce at the arch.
            SyncKitchenSpill(0f);
            Light floorLamp = FindSecondaryLightContaining("luminaria_coluna_sala");
            if (floorLamp != null)
            {
                floorLamp.enabled = true;
                floorLamp.color = new Color(1.00f, 0.76f, 0.56f);
                floorLamp.intensity = 0.58f * lampMult;
                SyncSecondaryFixtureVisual(floorLamp, true, floorLamp.color, 0.92f);
            }
        }

        private void ConfigureRoomLamps(
            GameDay day,
            Color warmTungstenColor,
            float warmIntensity,
            Color coolFluorescentColor,
            float coolIntensity,
            float eastCorridorIntensity,
            bool blackoutCorridorCircuit)
        {
            eastCorridorBaseIntensity = eastCorridorIntensity;
            if (houseInteriorLights == null) return;

            for (int i = 0; i < houseInteriorLights.Length; i++)
            {
                Light l = houseInteriorLights[i];
                if (l == null) continue;

                string n = GetLampIdentifier(l);
                if (day == GameDay.Day4_Prelude)
                {
                    bool isDaughtersLamp = n.Contains("quartofilhas");
                    l.enabled = isDaughtersLamp;
                    l.color = new Color(0.82f, 0.89f, 0.96f);
                    l.intensity = isDaughtersLamp ? warmIntensity : 0f;
                    SyncLampFixtureVisual(l, isDaughtersLamp && l.intensity > 0.02f, l.color, isDaughtersLamp ? ComputeCeilingEmissionWeight(l.intensity) : 0f);
                    continue;
                }

                // True total blackout at Day 3 start until circuit breaker is restored
                if (day == GameDay.Day3 && blackoutCorridorCircuit)
                {
                    l.enabled = false;
                    l.intensity = 0f;
                    SyncLampFixtureVisual(l, false, Color.black, 0f);
                    continue;
                }

                if ((blackoutCorridorCircuit || day == GameDay.Day3) &&
                    (n.Contains("sala") || n.Contains("quartofilhas")))
                {
                    l.enabled = false;
                    l.intensity = 0f;
                    SyncLampFixtureVisual(l, false, Color.black, 0f);
                    continue;
                }

                if (blackoutCorridorCircuit &&
                    (n.Contains("corredor") || n.Contains("escritorio")))
                {
                    l.enabled = false;
                    l.intensity = 0f;
                    SyncLampFixtureVisual(l, false, Color.black, 0f);
                    continue;
                }

                l.enabled = true;
                if (n.Contains("corredor_leste"))
                {
                    eastCorridorBaseColor = day == GameDay.Day2
                        ? new Color(0.90f, 0.76f, 0.59f)
                        : new Color(0.94f, 0.75f, 0.535f);
                    l.color = eastCorridorBaseColor;
                    l.intensity = eastCorridorIntensity;
                    SyncLampFixtureVisual(l, eastCorridorIntensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                }
                else if (n.Contains("banheiro"))
                {
                    l.enabled = true;
                    l.color = new Color(0.79f, 0.906f, 0.98f);
                    if (day == GameDay.Day3)
                    {
                        l.intensity = day3SafeUnlocked ? coolIntensity * 0.22f : coolIntensity * 0.44f;
                    }
                    else
                    {
                        // Restrained ceiling fill so the vanity sconce over the mirror anchors the damp bathroom.
                        l.intensity = coolIntensity * 0.72f;
                    }
                    SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                }
                else if (n.Contains("cozinha"))
                {
                    l.enabled = true;
                    l.color = coolFluorescentColor;
                    if (day == GameDay.Day3 && day3SafeUnlocked)
                    {
                        l.intensity = coolIntensity * 0.28f;
                    }
                    else
                    {
                        l.intensity = coolIntensity;
                    }
                    SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                }
                else if (n.Contains("quarto_cian"))
                {
                    // Subdued, slightly desaturated overhead so deep corner shadows frame Margaret's warm amber bedside vigil.
                    l.enabled = true;
                    if (day == GameDay.Day1)
                    {
                        l.color = Color.Lerp(warmTungstenColor, new Color(0.94f, 0.89f, 0.80f), 0.24f);
                        l.intensity = warmIntensity * 0.64f;
                    }
                    else if (day == GameDay.Day2)
                    {
                        l.color = Color.Lerp(warmTungstenColor, new Color(0.84f, 0.88f, 0.88f), 0.22f);
                        l.intensity = warmIntensity * 0.56f;
                    }
                    else if (day == GameDay.Day3)
                    {
                        l.color = warmTungstenColor;
                        l.intensity = day3SafeUnlocked ? warmIntensity * 0.22f : warmIntensity * 0.34f;
                    }
                    else
                    {
                        l.color = warmTungstenColor;
                        l.intensity = warmIntensity * 0.64f;
                    }
                    SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                }
                else if (n.Contains("escritorio"))
                {
                    l.color = new Color(0.84f, 0.93f, 0.97f);
                    // Cool overhead stays subdued so the green banker lamp carves an intimate warm desk island.
                    l.intensity = day == GameDay.Day1 ? coolIntensity * 0.70f : coolIntensity * 0.64f;
                    SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                }
                else if (n.Contains("sala"))
                {
                    l.color = warmTungstenColor;
                    l.intensity = warmIntensity * (day == GameDay.Day2 ? DayTwoLivingLoad : 0.76f);
                    SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                }
                else if (n.Contains("corredor_oeste") || n.Contains("corredor_centro"))
                {
                    bool west = n.Contains("corredor_oeste");
                    float load = day == GameDay.Day2 ? (west ? 0.60f : 0.48f) : (west ? 0.68f : 0.56f);
                    if (west)
                    {
                        l.color = day == GameDay.Day2
                            ? Color.Lerp(warmTungstenColor, new Color(0.85f, 0.87f, 0.85f), 0.14f)
                            : Color.Lerp(warmTungstenColor, new Color(0.95f, 0.86f, 0.72f), 0.16f);
                    }
                    else
                    {
                        l.color = Color.Lerp(warmTungstenColor, new Color(0.98f, 0.90f, 0.78f), 0.42f);
                    }
                    l.intensity = warmIntensity * load;
                    SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                }
                else
                {
                    l.color = warmTungstenColor;
                    l.intensity = warmIntensity;
                    SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                }
            }
        }

        // One source of reflected colour, including restores, settings changes and the safe sequence.
        private void SyncKitchenSpill(float flux)
        {
            if (architecturalFillLights == null) return;
            if (kitchenLight == null) CacheRoomLights();
            Light kitchen = kitchenLight;
            bool lit = kitchen != null && kitchen.enabled && kitchen.intensity > 0f && flux > 0f;
            foreach (Light spill in architecturalFillLights)
            {
                if (spill == null) continue;
                if (kitchen != null) spill.color = kitchen.color;
                spill.intensity = lit ? flux : 0f;
                spill.enabled = lit;
            }
        }

        public void SetBroadcastCeilingDip(float progress)
        {
            if (currentDay != GameDay.Day2 || isTransitioning) return;
            if (livingRoomLight == null) CacheRoomLights();
            Light ceiling = livingRoomLight;
            if (ceiling == null || !ceiling.enabled) return;
            float load = Mathf.SmoothStep(DayTwoWarmIntensity * DayTwoLivingLoad, 0.18f, progress);
            ceiling.intensity = load * GetUserLampMultiplier();
            SyncLampFixtureVisual(ceiling, true, ceiling.color, ComputeCeilingEmissionWeight(ceiling.intensity));
        }

        private void ConfigureSecondaryAndFillLights(GameDay day, float ambMult, float lampMult, bool corridorRestored)
        {
            if (day3RestoredCircuitLight != null)
            {
                bool deskLampLit = (day == GameDay.Day1) || (day == GameDay.Day3 && corridorRestored);
                day3RestoredCircuitLight.enabled = deskLampLit;
                day3RestoredCircuitLight.color = new Color(1.00f, 0.815f, 0.595f);
                day3RestoredCircuitLight.intensity = deskLampLit
                    ? (day == GameDay.Day1 ? DeskPower : day3SafeUnlocked ? 0.42f : RestoredDeskPower) * lampMult
                    : 0f;
                SyncBankerLampVisual(day3RestoredCircuitLight, deskLampLit, day == GameDay.Day1 ? 0.68f : (day3SafeUnlocked ? 0.38f : 0.92f));
            }

            if (secondaryMotivatedLights != null)
            {
                for (int i = 0; i < secondaryMotivatedLights.Length; i++)
                {
                    Light sec = secondaryMotivatedLights[i];
                    if (sec == null) continue;
                    string sn = sec.name.ToLowerInvariant();

                    if (sn.Contains("abajur_margaret"))
                    {
                        bool on = day == GameDay.Day1 || day == GameDay.Day2 || (day == GameDay.Day3 && corridorRestored);
                        float baseVal = day == GameDay.Day1 ? 0.62f : (day == GameDay.Day2 ? 0.44f : (day3SafeUnlocked ? 0.26f : 0.68f));
                        sec.enabled = on;
                        sec.color = MargaretLampTint;
                        sec.intensity = on ? baseVal * lampMult : 0f;
                        SyncSecondaryFixtureVisual(sec, on, sec.color, on ? (day == GameDay.Day3 && day3SafeUnlocked ? 0.30f : 0.90f) : 0f);
                    }
                    else if (sn.Contains("luminaria_coluna_sala"))
                    {
                        bool on = day == GameDay.Day1 || day == GameDay.Day2;
                        float baseVal = day == GameDay.Day1 ? 0.54f : 0.40f;
                        sec.enabled = on;
                        sec.color = new Color(1.00f, 0.795f, 0.57f);
                        sec.intensity = on ? baseVal * lampMult : 0f;
                        SyncSecondaryFixtureVisual(sec, on, sec.color, on ? 0.85f : 0f);
                    }
                    else if (sn.Contains("arandela_banheiro"))
                    {
                        bool on = day == GameDay.Day1 || day == GameDay.Day2 || (day == GameDay.Day3 && corridorRestored);
                        float baseVal = day == GameDay.Day1 ? 0.96f : (day == GameDay.Day2 ? 0.88f : (day3SafeUnlocked ? 0.24f : 0.78f));
                        sec.enabled = on;
                        sec.color = new Color(0.92f, 0.94f, 0.96f);
                        sec.intensity = on ? baseVal * lampMult : 0f;
                        SyncSecondaryFixtureVisual(sec, on, sec.color, on ? (day == GameDay.Day3 && day3SafeUnlocked ? 0.28f : 0.80f) : 0f);
                    }
                    else
                    {
                        sec.enabled = false;
                        sec.intensity = 0f;
                        SyncSecondaryFixtureVisual(sec, false, Color.black, 0f);
                    }
                }
            }

            float spill = day switch
            {
                GameDay.Day1 => DayOneSpill,
                GameDay.Day2 => 0.11f,
                GameDay.Day3 when corridorRestored => day3SafeUnlocked ? 0.09f : 0.10f,
                _ => 0f
            };
            SyncKitchenSpill(spill * ambMult);
        }

        // The same inner faces delimit static batches and diffuse light transport.
        // XZ min, XZ max. Keep the two legs of the hall separate at the elbow.
        private static readonly Vector4[] RoomBounds =
        {
            new Vector4(-6.54f, -5.84f, -2.94f, 0.38f),
            new Vector4(-2.78f, -5.84f,  1.32f, 0.38f),
            new Vector4( 1.48f, -5.84f,  6.34f, 0.38f),
            new Vector4( 2.68f,  0.54f,  6.34f, 6.04f),
            new Vector4(-6.54f,  0.54f,  2.52f, 2.02f),
            new Vector4( 1.04f,  2.02f,  2.52f, 6.04f),
            new Vector4(-6.54f,  2.18f, -3.52f, 6.04f),
            new Vector4(-3.36f,  2.18f,  0.88f, 6.04f)
        };

        private static int InteriorCell(Vector3 p)
        {
            for (int i = 0; i < RoomBounds.Length; ++i)
            {
                Vector4 r = RoomBounds[i];
                if (p.x >= r.x && p.z >= r.y && p.x <= r.z && p.z <= r.w) return i;
            }
            return -1;
        }

        private static readonly string[] RoomNames =
            { "Copa", "Sala", "Escritorio", "Filhas", "Corredor", "AlaLeste", "Banheiro", "Casal" };

        public static string InteriorRoom(Vector3 p)
        {
            int cell = InteriorCell(p);
            return cell < 0 ? null : RoomNames[cell];
        }

        // URP rendering layer 4 marks a diffuse return. Layers 1..3 encode its cell.
        // Leave layer 0 clear so regular URP Lit surfaces never receive an unbounded point light.
        public static uint CeilingReturnMask(Vector3 p)
        {
            int cell = InteriorCell(p);
            if (cell < 0) throw new System.ArgumentOutOfRangeException(nameof(p), p, "Plafon fora da residência.");
            return 16u | ((uint)cell << 1);
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void UploadRoomBounds()
        {
            Shader.SetGlobalVectorArray("_CanalRoomBounds", RoomBounds);
            Shader.SetGlobalFloat(DawnFactor, 0f);
        }

        // Always follows the actual lamp, including brownouts.
        public const float CeilingReturn = 0.198f;

        // Default + a ceiling tag. Tile scatters a cooler return than wood.
        public static uint CeilingSourceMask(Vector3 p)
        {
            bool tile = InteriorRoom(p) is "Banheiro" or "Copa";
            return 1u | (1u << 5) | (tile ? (1u << 6) : 0u);
        }
        public const float DeskPower = 0.44f;
        private const float RestoredDeskPower = 0.62f;
        public const float ProbeShadowDistance = 7.5f;
        public const float ProbeWallPaddingXZ = 0.15f;
        public const float ProbeVerticalPaddingY = 0.24f;
        public const float ProbeWallBlendDistance = 0.07f;

        public float CurrentReflectionProbeBaseIntensity => currentReflectionProbeBaseIntensity;

        public static float ComputeCeilingEmissionWeight(float lightIntensity)
        {
            if (lightIntensity <= 0.01f) return 0f;
            return Mathf.Pow(Mathf.Clamp(lightIntensity / 1.65f, 0f, 1.20f), 0.52f);
        }

        private void SyncInteriorReflectionProbeIntensities(GameDay day, bool circuitActive, bool blackoutOverride)
        {
            float baseInt;
            if (blackoutOverride)
            {
                baseInt = AfterCutProbeIntensity;
            }
            else
            {
                switch (day)
                {
                    case GameDay.Day1:
                        baseInt = isMainMenuShowcaseActive ? 0.56f : DayOneProbeIntensity;
                        break;
                    case GameDay.Day2:
                        baseInt = 0.64f;
                        break;
                    case GameDay.Day3:
                        baseInt = !circuitActive ? 0.36f : (day3SafeUnlocked ? 0.42f : 0.56f);
                        break;
                    case GameDay.Day4_Prelude:
                        baseInt = 0.70f;
                        break;
                    default:
                        baseInt = 0.72f;
                        break;
                }
                if (brightShadowsEnabled)
                {
                    baseInt = Mathf.Min(0.96f, baseInt + 0.18f);
                }
            }

            SetProbeFlux(baseInt);
        }

        private void SetProbeFlux(float baseInt)
        {
            // The CRT also reads this value. Its delayed reset must respect a power cut.
            currentReflectionProbeBaseIntensity = baseInt;
            if (interiorReflectionProbes == null) return;
            for (int i = 0; i < interiorReflectionProbes.Length; i++)
            {
                ReflectionProbe probe = interiorReflectionProbes[i];
                if (probe == null) continue;
                probe.intensity = baseInt;
                probe.shadowDistance = ProbeShadowDistance;
            }
        }

        public static void SyncBankerLampVisual(Light deskLight, bool isLit, float emissionWeight)
        {
            if (deskLight == null || deskLight.transform.parent == null) return;
            Transform desk = deskLight.transform.parent;

            Transform onState = desk.Find("Estado_Ligado_Luminaria");
            Transform offState = desk.Find("Estado_Desligado_Luminaria");
            if (onState != null) onState.gameObject.SetActive(isLit);
            if (offState != null) offState.gameObject.SetActive(!isLit);

            if (isLit && onState != null)
            {
                float drive = emissionWeight <= 0.001f ? 0f
                    : (deskLight.intensity > 0.01f
                        ? Mathf.Pow(Mathf.Clamp(deskLight.intensity / RestoredDeskPower, 0f, 1.15f), 0.52f)
                        : Mathf.Clamp01(emissionWeight));
                // Linear HDR radiance calibrated to URP Bloom threshold 1.28 gamma (1.76 linear / 0.88 knee):
                // emerald cased glass stays richly translucent below bloom while underside diffuser holds soft halation.
                ApplyEmissiveBlock(onState.Find("Luminaria_Cupula"), true, new Color(0.18f, 0.68f, 0.28f), drive * 1.85f, new Color(0.14f, 0.44f, 0.20f, 1f));
                ApplyEmissiveBlock(onState.Find("Luminaria_Vidro_Verde"), true, new Color(1.00f, 0.90f, 0.68f), drive * 2.15f, new Color(0.92f, 0.88f, 0.76f, 1f));
                ApplyEmissiveBlock(onState.Find("Bulbo_Luminaria_Escritorio"), true, new Color(1.00f, 0.92f, 0.72f), drive * 2.80f, new Color(1.00f, 0.95f, 0.84f, 1f));
            }
        }

        public static void SyncSecondaryFixtureVisual(Light sec, bool isLit, Color glowTint, float emissionWeight)
        {
            if (sec == null || sec.transform.parent == null) return;
            Transform parent = sec.transform.parent;

            Transform onState = parent.Find("Estado_Ligado");
            Transform offState = parent.Find("Estado_Desligado");
            if (onState != null) onState.gameObject.SetActive(isLit);
            if (offState != null) offState.gameObject.SetActive(!isLit);

            if (!isLit || onState == null) return;

            // Couple linear HDR glass/cloth radiance directly to actual Light intensity so linen shades
            // glow richly without wall/cloth bloom blowout while vanity glass and exposed bulbs carry crisp halation.
            bool isPointShade = sec.type == LightType.Point;
            float refFlux = isPointShade ? 0.58f : 1.00f;
            float drive = emissionWeight <= 0.001f ? 0f
                : (sec.intensity > 0.01f
                    ? Mathf.Pow(Mathf.Clamp(sec.intensity / refFlux, 0f, 1.15f), 0.52f)
                    : Mathf.Clamp01(emissionWeight));

            for (int i = 0; i < onState.childCount; i++)
            {
                Transform child = onState.GetChild(i);
                string cn = child.name;
                if (cn.Contains("Bulbo_") || cn.Contains("Tubo_"))
                {
                    ApplyEmissiveBlock(child, true, glowTint, drive * (isPointShade ? 2.60f : 2.75f), new Color(1.00f, 0.95f, 0.86f, 1f));
                }
                else
                {
                    float shadeGain = isPointShade ? 1.40f : 2.35f;
                    ApplyEmissiveBlock(child, true, glowTint, drive * shadeGain, new Color(0.92f, 0.89f, 0.82f, 1f));
                }
            }
        }

        private sealed class LampVisualCache
        {
            public Transform fixtureRoot;
            public Transform onState;
            public Transform offState;
            public Light halo;
            public Renderer plafonRenderer;
            public Renderer cupulaRenderer;
            public Renderer bulboRenderer;
            public bool hasEmissive;
            public bool lastLit;
            public float lastWeight;
            public Color lastTint;
        }

        private static readonly System.Collections.Generic.Dictionary<EntityId, LampVisualCache> lampVisualCache =
            new System.Collections.Generic.Dictionary<EntityId, LampVisualCache>();
        private static MaterialPropertyBlock sharedEmissiveBlock;
        private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PropColor = Shader.PropertyToID("_Color");
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");

        private static readonly int DiffuserMode = Shader.PropertyToID("_DiffuserMode");
        private static readonly int DiffuserCenter = Shader.PropertyToID("_DiffuserCenter");
        private static readonly int DiffuserScale = Shader.PropertyToID("_DiffuserScale");

        // Use world bounds so static batching cannot change the optical centre.
        private static void SetDiffuserBounds(Renderer fixture, Material mat, MaterialPropertyBlock preview)
        {
            if (mat == null || !mat.HasProperty(DiffuserMode) || mat.GetFloat(DiffuserMode) < 0.5f) return;
            Bounds bounds = fixture.bounds;
            Vector3 e = bounds.extents;
            var inv = new Vector4(1f / Mathf.Max(e.x, 0.001f), 1f / Mathf.Max(e.y, 0.001f), 1f / Mathf.Max(e.z, 0.001f), 0f);
            if (preview != null)
            {
                preview.SetVector(DiffuserCenter, bounds.center);
                preview.SetVector(DiffuserScale, inv);
                return;
            }
            mat.SetVector(DiffuserCenter, bounds.center);
            mat.SetVector(DiffuserScale, inv);
        }

        // Fixtures fade independently. Bound the number of copies by the number of actual
        // renderers, never by the number of intermediate colors in a flicker or day transition.
        private readonly Dictionary<Renderer, (Material source, Material live)> fixtureMaterials = new();

        internal static void SetFixtureColors(Renderer fixture, Color surface, Color emission)
        {
            if (fixture == null) return;
            // Always upload HDR _EmissionColor via SetVector as raw linear RGB so EditMode (MaterialPropertyBlock)
            // and PlayMode (Material) deliver 100% identical radiance without SetColor gamma/clamping divergence.
            Vector4 linearEmission = new Vector4(emission.r, emission.g, emission.b, 1f);
            if (!Application.isPlaying || Instance == null)
            {
                // Non-persistent light preview. Never dirty the material asset in the editor.
                sharedEmissiveBlock ??= new MaterialPropertyBlock();
                fixture.GetPropertyBlock(sharedEmissiveBlock);
                SetDiffuserBounds(fixture, fixture.sharedMaterial, sharedEmissiveBlock);
                sharedEmissiveBlock.SetColor(PropBaseColor, surface);
                sharedEmissiveBlock.SetColor(PropColor, surface);
                sharedEmissiveBlock.SetVector(PropEmissionColor, linearEmission);
                fixture.SetPropertyBlock(sharedEmissiveBlock);
                return;
            }

            var cache = Instance.fixtureMaterials;
            if (!cache.TryGetValue(fixture, out var materials))
            {
                Material source = fixture.sharedMaterial;
                if (source == null) return;
                var live = new Material(source) { hideFlags = HideFlags.DontSave };
                if (live.HasProperty(PropEmissionColor)) live.EnableKeyword("_EMISSION");
                SetDiffuserBounds(fixture, live, null);
                cache.Add(fixture, materials = (source, live));
                fixture.SetPropertyBlock(null);
                fixture.sharedMaterial = live;
            }
            // A haunting can temporarily take ownership of the answering machine LED.
            // Update its normal state in the background without replacing the override.
            Material mat = materials.live;
            if (mat.HasProperty(PropBaseColor)) mat.SetColor(PropBaseColor, surface);
            else if (mat.HasProperty(PropColor)) mat.SetColor(PropColor, surface);
            if (mat.HasProperty(PropEmissionColor)) mat.SetVector(PropEmissionColor, linearEmission);
        }

        private static void ApplyEmissiveBlock(Transform target, bool isLit, Color glowTint, float linearRadiance, Color baseAlbedo)
        {
            if (target == null || !target.TryGetComponent<Renderer>(out Renderer r)) return;
            ApplyEmissiveBlock(r, isLit, glowTint, linearRadiance, baseAlbedo);
        }

        private static void ApplyEmissiveBlock(Renderer r, bool isLit, Color glowTint, float linearRadiance, Color baseAlbedo)
        {
            if (r == null) return;
            Color surfaceColor = isLit ? Color.Lerp(baseAlbedo, glowTint, 0.45f) : baseAlbedo;
            Color emissive = isLit ? glowTint.linear * Mathf.Max(0f, linearRadiance) : Color.black;
            SetFixtureColors(r, surfaceColor, emissive);
        }

        public static void SyncFixtureEmissive(Light l, float normalizedIntensity)
        {
            if (l == null) return;
            bool lit = l.enabled && l.intensity > 0.02f && normalizedIntensity > 0.01f;
            float weight = lit ? ComputeCeilingEmissionWeight(l.intensity) : 0f;
            SyncLampFixtureVisual(l, lit, l.color, weight);
        }

        public static void SyncLampFixtureVisual(Light l, bool isLit, Color glowTint, float emissionWeight)
        {
            if (l == null || l.transform.parent == null) return;
            Transform fixtureRoot = l.transform.parent;
            // Anchor ceiling diffuser linear HDR radiance strictly to the real Light intensity so EditMode,
            // Day transitions, brownouts, and corridor sputters share one physically coherent curve.
            float effectiveDrive = 0f;
            if (isLit && emissionWeight > 0.001f)
            {
                effectiveDrive = l.intensity > 0.01f ? ComputeCeilingEmissionWeight(l.intensity) : Mathf.Clamp01(emissionWeight);
            }

            if (!Application.isPlaying)
            {
                Transform editOn = fixtureRoot.Find("Estado_Ligado");
                Transform editOff = fixtureRoot.Find("Estado_Desligado");
                if (editOn != null && editOn.gameObject.activeSelf != isLit) editOn.gameObject.SetActive(isLit);
                if (editOff != null && editOff.gameObject.activeSelf != !isLit) editOff.gameObject.SetActive(!isLit);

                if (editOn != null)
                {
                    Light editHalo = editOn.GetComponentInChildren<Light>(true);
                    if (editHalo != null && editHalo != l)
                    {
                        editHalo.enabled = isLit && l.intensity > 0.02f;
                        editHalo.color = glowTint;
                        editHalo.intensity = editHalo.enabled ? l.intensity * CeilingReturn : 0f;
                    }

                    if (isLit)
                    {
                        ApplyEmissiveBlock(editOn.Find("Plafon_Teto"), true, glowTint, effectiveDrive * 0.72f, new Color(0.95f, 0.92f, 0.85f, 1f));
                        ApplyEmissiveBlock(editOn.Find("Cupula_Fosca"), true, glowTint, effectiveDrive * 2.55f, new Color(0.90f, 0.88f, 0.82f, 1f));
                        ApplyEmissiveBlock(editOn.Find("Bulbo_Interno"), true, glowTint, effectiveDrive * 3.10f, new Color(1.00f, 0.96f, 0.88f, 1f));
                    }
                }
                return;
            }

            EntityId key = l.GetEntityId();
            if (!lampVisualCache.TryGetValue(key, out LampVisualCache cached) || cached.fixtureRoot != fixtureRoot)
            {
                Transform onStateFound = fixtureRoot.Find("Estado_Ligado");
                Transform offStateFound = fixtureRoot.Find("Estado_Desligado");
                cached = new LampVisualCache
                {
                    fixtureRoot = fixtureRoot,
                    onState = onStateFound,
                    offState = offStateFound,
                    halo = onStateFound != null ? onStateFound.GetComponentInChildren<Light>(true) : null,
                    plafonRenderer = onStateFound != null && onStateFound.Find("Plafon_Teto") != null ? onStateFound.Find("Plafon_Teto").GetComponent<Renderer>() : null,
                    cupulaRenderer = onStateFound != null && onStateFound.Find("Cupula_Fosca") != null ? onStateFound.Find("Cupula_Fosca").GetComponent<Renderer>() : null,
                    bulboRenderer = onStateFound != null && onStateFound.Find("Bulbo_Interno") != null ? onStateFound.Find("Bulbo_Interno").GetComponent<Renderer>() : null,
                    hasEmissive = false
                };
                lampVisualCache[key] = cached;
            }

            if (cached.onState != null && cached.onState.gameObject.activeSelf != isLit)
                cached.onState.gameObject.SetActive(isLit);
            if (cached.offState != null && cached.offState.gameObject.activeSelf != !isLit)
                cached.offState.gameObject.SetActive(!isLit);

            if (cached.onState != null)
            {
                Light halo = cached.halo;
                if (halo != null && halo != l)
                {
                    bool haloShouldEnable = isLit && l.intensity > 0.02f;
                    float haloTargetIntensity = haloShouldEnable ? l.intensity * CeilingReturn : 0f;
                    if (halo.enabled != haloShouldEnable) halo.enabled = haloShouldEnable;
                    if (halo.color != glowTint) halo.color = glowTint;
                    if (!haloShouldEnable || Mathf.Abs(halo.intensity - haloTargetIntensity) > 0.0005f) halo.intensity = haloTargetIntensity;
                }

                if (isLit)
                {
                    float dr = glowTint.r - cached.lastTint.r;
                    float dg = glowTint.g - cached.lastTint.g;
                    float db = glowTint.b - cached.lastTint.b;
                    float colorDeltaSq = dr * dr + dg * dg + db * db;
                    if (!cached.hasEmissive
                        || !cached.lastLit
                        || Mathf.Abs(effectiveDrive - cached.lastWeight) > 0.012f
                        || colorDeltaSq > 0.0001f)
                    {
                        ApplyEmissiveBlock(cached.plafonRenderer, true, glowTint, effectiveDrive * 0.72f, new Color(0.95f, 0.92f, 0.85f, 1f));
                        ApplyEmissiveBlock(cached.cupulaRenderer, true, glowTint, effectiveDrive * 2.55f, new Color(0.90f, 0.88f, 0.82f, 1f));
                        ApplyEmissiveBlock(cached.bulboRenderer, true, glowTint, effectiveDrive * 3.10f, new Color(1.00f, 0.96f, 0.88f, 1f));
                        cached.hasEmissive = true;
                        cached.lastWeight = effectiveDrive;
                        cached.lastTint = glowTint;
                    }
                    cached.lastLit = true;
                }
                else
                {
                    cached.lastLit = false;
                }
            }
        }

        private static Transform FindDescendant(Transform root, string exactName)
        {
            if (root == null || string.IsNullOrEmpty(exactName)) return null;
            Transform direct = root.Find(exactName);
            if (direct != null) return direct;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == exactName) return child;
                Transform found = FindDescendant(child, exactName);
                if (found != null) return found;
            }
            return null;
        }

        private static Transform FindDescendantChild(Transform root, string parentName, string childName)
        {
            Transform parent = FindDescendant(root, parentName);
            return parent != null ? parent.Find(childName) : null;
        }

        private void SyncAppliancePowerIndicators(GameDay day, bool blackoutOverride)
        {
            if (casaBase == null) return;

            bool livingRoomPowered = !blackoutOverride && (day == GameDay.Day1 || day == GameDay.Day2);
            bool bedroomPowered = !blackoutOverride && day != GameDay.Day4_Prelude;

            Transform tvLed = FindDescendantChild(casaBase.transform, "TV_Sala", "LED_Standby_TV");
            ApplyEmissiveBlock(tvLed, livingRoomPowered, new Color(0.95f, 0.10f, 0.08f), 1.55f, new Color(0.14f, 0.05f, 0.05f, 1f));

            Transform vcrVisor = FindDescendantChild(casaBase.transform, "Rack_TV", "Visor_VCR");
            ApplyEmissiveBlock(vcrVisor, livingRoomPowered, new Color(0.18f, 0.55f, 0.22f), 1.65f, new Color(0.05f, 0.07f, 0.06f, 1f));

            Transform alarm = FindDescendant(casaBase.transform, "Despertador_CriadoMudo");
            if (alarm != null && blackoutOverride && alarm.TryGetComponent<AnalogClockController>(out AnalogClockController alarmClock))
            {
                alarmClock.SetRunning(false);
            }
        }

        private void SyncClocksForDay(GameDay day)
        {
            if (casaBase == null) return;

            Transform alarmTr = FindDescendant(casaBase.transform, "Despertador_CriadoMudo");
            if (alarmTr != null && alarmTr.TryGetComponent<AnalogClockController>(out AnalogClockController alarmClock))
            {
                switch (day)
                {
                    case GameDay.Day1:
                        alarmClock.SetClockTime(17, 40, 0f, running: true);
                        break;
                    case GameDay.Day2:
                        alarmClock.SetClockTime(10, 15, 0f, running: true);
                        break;
                    case GameDay.Day3:
                        alarmClock.SetClockTime(3, 12, 0f, running: false);
                        break;
                    default:
                        alarmClock.SetClockTime(23, 40, 0f, running: false);
                        break;
                }
            }

            Transform alarmSpotTr = FindDescendant(casaBase.transform, "Despertador_Interagir");
            if (alarmSpotTr != null && alarmSpotTr.TryGetComponent<InspectableObject>(out InspectableObject alarmInsp))
            {
                switch (day)
                {
                    case GameDay.Day1:
                        alarmInsp.ConfigureTask(
                            id: "despertador_quarto_opc",
                            prompt: "Olhar o despertador",
                            subtitle: "Cinco e quarenta. Já parece tarde da noite.",
                            repeatSubtitle: "Cinco e quarenta.",
                            linear: false,
                            sound: FoleySoundId.MetalInspect
                        );
                        break;
                    case GameDay.Day2:
                        alarmInsp.ConfigureTask(
                            id: "despertador_quarto_opc",
                            prompt: "Olhar o despertador",
                            subtitle: "Já passa das dez... perdi a hora do escritório.",
                            repeatSubtitle: "Dez e quinze. E eu nem liguei pra avisar.",
                            linear: false,
                            sound: FoleySoundId.MetalInspect
                        );
                        break;
                    case GameDay.Day3:
                        alarmInsp.ConfigureTask(
                            id: "despertador_quarto_opc",
                            prompt: "Olhar o despertador",
                            subtitle: "Três e doze... será que esse relógio parou?",
                            repeatSubtitle: "Continua marcando três e doze.",
                            linear: false,
                            sound: FoleySoundId.MetalInspect
                        );
                        break;
                }
                alarmInsp.SetInteractableState(day != GameDay.Day4_Prelude, resetUsedState: true);
            }

            Transform shelfClockTr = FindDescendantChild(casaBase.transform, "Estante_Sala", "Relogio_Estante_Parado");
            if (shelfClockTr != null && shelfClockTr.TryGetComponent<AnalogClockController>(out AnalogClockController mantleClock))
            {
                mantleClock.SetClockTime(23, 40, 18f, running: false);
            }
        }

        private void SyncFrontDoorForDay(GameDay day)
        {
            if (cachedFrontDoorInspectable == null && casaBase != null)
            {
                InspectableObject[] allBase = casaBase.GetComponentsInChildren<InspectableObject>(true);
                for (int i = 0; i < allBase.Length; i++)
                {
                    if (allBase[i] != null && allBase[i].gameObject.name == "Porta_Rua_Interagir")
                    {
                        cachedFrontDoorInspectable = allBase[i];
                        break;
                    }
                }
            }

            if (cachedFrontDoorInspectable == null)
                return;

            switch (day)
            {
                case GameDay.Day1:
                    cachedFrontDoorInspectable.ConfigureTask(
                        id: "porta_rua_opc",
                        prompt: "Olhar a porta da rua",
                        subtitle: "Duas voltas na chave e a corrente. A rua tá vazia... não vou abrir isso.",
                        repeatSubtitle: "Cheio de folheto velho por baixo.",
                        linear: false,
                        sound: FoleySoundId.DoorLocked
                    );
                    break;
                case GameDay.Day2:
                    cachedFrontDoorInspectable.ConfigureTask(
                        id: "porta_rua_opc",
                        prompt: "Testar a porta da rua",
                        subtitle: "A corrente tá travada... e eu nem tenho força pra mexer nisso agora.",
                        repeatSubtitle: "Não consigo nem pensar em sair na rua.",
                        linear: false,
                        sound: FoleySoundId.DoorLocked
                    );
                    break;
                case GameDay.Day3:
                    if (day3SafeUnlocked)
                    {
                        cachedFrontDoorInspectable.ConfigureTask(
                            id: "porta_rua_opc",
                            prompt: "Olhar a porta da rua",
                            subtitle: "Essa chave não é daqui. Eu sei qual porta ela abre.",
                            repeatSubtitle: "Não é essa porta.",
                            linear: false,
                            sound: FoleySoundId.DoorLocked
                        );
                    }
                    else
                    {
                        cachedFrontDoorInspectable.ConfigureTask(
                            id: "porta_rua_opc",
                            prompt: "Forçar a porta da rua",
                            subtitle: "Não adianta tentar abrir agora... não é lá fora que isso vai se resolver.",
                            repeatSubtitle: "Não vou sair por aqui.",
                            linear: false,
                            sound: FoleySoundId.DoorLocked
                        );
                    }
                    break;
            }

            cachedFrontDoorInspectable.SetInteractableState(day != GameDay.Day4_Prelude, resetUsedState: true);
        }

        public void RefreshInteriorReflectionProbes()
        {
            if (interiorReflectionProbes == null) return;
            if (!Application.isPlaying)
            {
#if UNITY_EDITOR
                QueueSerializedEditModeProbeRefresh();
#endif
                return;
            }

            if (!isActiveAndEnabled || lastProbeRefreshFrame == Time.frameCount) return;
            lastProbeRefreshFrame = Time.frameCount;
            if (doorProbeRefreshCoroutine != null)
            {
                StopCoroutine(doorProbeRefreshCoroutine);
                doorProbeRefreshCoroutine = null;
            }
            if (probeRefreshCoroutine != null)
            {
                // Finish all rooms before refreshing ones rendered with earlier lighting.
                probeRefreshPending = true;
                return;
            }
            probeRefreshCoroutine = StartCoroutine(RefreshProbePasses());
        }

        private void CancelRuntimeProbeRefresh()
        {
            if (probeRefreshCoroutine != null) StopCoroutine(probeRefreshCoroutine);
            probeRefreshCoroutine = null;
            if (doorProbeRefreshCoroutine != null) StopCoroutine(doorProbeRefreshCoroutine);
            doorProbeRefreshCoroutine = null;
            probeRefreshPending = false;
            lastProbeRefreshFrame = -1;
        }

        public void NotifyInteriorDoorSettled(Vector3 doorWorldPos)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || interiorReflectionProbes == null) return;
            if (isTransitioning || currentDay == GameDay.Day4_Prelude || day3DoorTrapCoroutine != null) return;
            if (probeRefreshCoroutine != null || doorProbeRefreshCoroutine != null) return;
            if (Time.unscaledTime < nextDoorProbeRefreshTime) return;
            if (IsInteriorProbeInFlight || ProceduralCRTFeed.IsAnyProbeRenderInFlight) return;

            nextDoorProbeRefreshTime = Time.unscaledTime + 0.90f;
            doorProbeRefreshCoroutine = StartCoroutine(RefreshDoorAdjacentProbesRoutine(doorWorldPos));
        }

        private IEnumerator RefreshDoorAdjacentProbesRoutine(Vector3 doorWorldPos)
        {
            yield return null;
            if (probeRefreshCoroutine != null || isTransitioning || day3DoorTrapCoroutine != null)
            {
                doorProbeRefreshCoroutine = null;
                yield break;
            }

            while (IsInteriorProbeInFlight || ProceduralCRTFeed.IsAnyProbeRenderInFlight)
                yield return null;

            inFlightProbe = null;
            inFlightProbeRenderId = -1;
            int refreshed = 0;
            for (int i = 0; i < interiorReflectionProbes.Length && refreshed < 2; i++)
            {
                ReflectionProbe probe = interiorReflectionProbes[i];
                if (probe == null || !probe.isActiveAndEnabled) continue;
                Bounds padded = probe.bounds;
                padded.Expand(0.55f);
                if (!padded.Contains(doorWorldPos)) continue;

                if (probe.shadowDistance < ProbeShadowDistance - 0.1f) probe.shadowDistance = ProbeShadowDistance;
                inFlightProbeRenderId = probe.RenderProbe();
                inFlightProbe = probe;
                refreshed++;
                while (IsInteriorProbeInFlight)
                    yield return null;

                inFlightProbe = null;
                inFlightProbeRenderId = -1;
                yield return null;
            }
            doorProbeRefreshCoroutine = null;
        }

        private IEnumerator RefreshProbePasses()
        {
            // Coalesce requests made while the scene settles in this frame.
            yield return null;
            do
            {
                probeRefreshPending = false;
                yield return StaggeredReflectionProbeRefreshRoutine();
            } while (probeRefreshPending);
            probeRefreshCoroutine = null;
        }

#if UNITY_EDITOR
        private void QueueSerializedEditModeProbeRefresh()
        {
            if (Application.isBatchMode || interiorReflectionProbes == null || interiorReflectionProbes.Length == 0)
                return;

            if (editModeProbeRefreshSubscribed)
            {
                editModeProbeRefreshPending = editModeProbeNextIndex > 0;
                return;
            }
            editModeProbeRefreshSubscribed = true;
            UnityEditor.EditorApplication.update += StepEditModeSerializedProbeRefresh;
        }

        private void CancelEditModeProbeRefresh()
        {
            if (editModeProbeRefreshSubscribed)
            {
                editModeProbeRefreshSubscribed = false;
                UnityEditor.EditorApplication.update -= StepEditModeSerializedProbeRefresh;
            }
            editModeActiveProbe = null;
            editModeActiveProbeRenderId = -1;
            editModeProbeStartTime = 0.0;
            editModeNextLaunchTime = 0.0;
            editModeProbeNextIndex = 0;
            editModeProbeRefreshPending = false;
        }

        private void StepEditModeSerializedProbeRefresh()
        {
            if (this == null || Application.isPlaying || Application.isBatchMode || interiorReflectionProbes == null)
            {
                CancelEditModeProbeRefresh();
                return;
            }

            const double MaxEditWaitSeconds = 2.5;
            const double EditBreathSeconds = 0.15;
            double now = UnityEditor.EditorApplication.timeSinceStartup;

            if (editModeActiveProbe != null && editModeActiveProbeRenderId >= 0)
            {
                if (editModeActiveProbe.gameObject.activeInHierarchy &&
                    !editModeActiveProbe.IsFinishedRendering(editModeActiveProbeRenderId) &&
                    (now - editModeProbeStartTime) < MaxEditWaitSeconds)
                {
                    return;
                }
                editModeActiveProbe = null;
                editModeActiveProbeRenderId = -1;
                editModeNextLaunchTime = now + EditBreathSeconds;
                return;
            }

            if (now < editModeNextLaunchTime)
                return;

            while (editModeProbeNextIndex < interiorReflectionProbes.Length)
            {
                ReflectionProbe probe = interiorReflectionProbes[editModeProbeNextIndex++];
                if (probe != null && probe.gameObject.activeInHierarchy && probe.enabled)
                {
                    if (probe.shadowDistance < ProbeShadowDistance - 0.1f) probe.shadowDistance = ProbeShadowDistance;
                    editModeActiveProbe = probe;
                    editModeActiveProbeRenderId = probe.RenderProbe();
                    editModeProbeStartTime = now;
                    return;
                }
            }

            if (editModeProbeRefreshPending)
            {
                editModeProbeRefreshPending = false;
                editModeProbeNextIndex = 0;
                return;
            }
            CancelEditModeProbeRefresh();
        }
#endif

        private IEnumerator StaggeredReflectionProbeRefreshRoutine()
        {
            if (interiorReflectionProbes == null) yield break;

            // A cancelled coroutine cannot cancel a GPU render. Keep the ticket until
            // Unity reports completion, even if the player paused for more than 45 frames.
            while (IsInteriorProbeInFlight || ProceduralCRTFeed.IsAnyProbeRenderInFlight)
                yield return null;

            inFlightProbe = null;
            inFlightProbeRenderId = -1;
            foreach (ReflectionProbe probe in interiorReflectionProbes)
            {
                if (probe == null || !probe.isActiveAndEnabled) continue;
                if (probe.shadowDistance < ProbeShadowDistance - 0.1f) probe.shadowDistance = ProbeShadowDistance;
                inFlightProbeRenderId = probe.RenderProbe();
                inFlightProbe = probe;
                while (IsInteriorProbeInFlight)
                    yield return null;

                inFlightProbe = null;
                inFlightProbeRenderId = -1;
                yield return null;
            }
        }

        private void SetJumpscareBlackoutLighting()
        {
            ApplyJumpscareBlackoutLightingInternal(preserveFlashlight: false);
        }

        private void ApplyJumpscareBlackoutLightingInternal(bool preserveFlashlight)
        {
            if (!preserveFlashlight && flashlightController != null)
            {
                flashlightController.ForceBlackout(true);
            }
            SetDay3CircuitLightsState(false, 0f);
            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    l.enabled = false;
                    l.intensity = 0f;
                    SyncLampFixtureVisual(l, false, Color.black, 0f);
                }
            }

            if (secondaryMotivatedLights != null)
            {
                for (int i = 0; i < secondaryMotivatedLights.Length; i++)
                {
                    Light sec = secondaryMotivatedLights[i];
                    if (sec != null)
                    {
                        sec.enabled = false;
                        sec.intensity = 0f;
                        SyncSecondaryFixtureVisual(sec, false, Color.black, 0f);
                    }
                }
            }

            if (architecturalFillLights != null)
            {
                for (int i = 0; i < architecturalFillLights.Length; i++)
                {
                    if (architecturalFillLights[i] != null)
                    {
                        architecturalFillLights[i].enabled = false;
                        architecturalFillLights[i].intensity = 0f;
                    }
                }
            }

            SyncAppliancePowerIndicators(currentDay, blackoutOverride: true);
            if (propsDia3 != null)
            {
                var safe = propsDia3.GetComponentInChildren<SafeBoxPuzzle>(true);
                if (safe != null) safe.CutDisplayPower();
            }
            if (Application.isPlaying && audioManager != null)
            {
                audioManager.SetPowerGridState(false);
            }
            RestoreJumpscareBlackoutAmbient();
        }

        private void SetPitchBlackTrapDarkness()
        {
            Shader.SetGlobalFloat(TrapBlackout, 1f);
            SetProbeFlux(0f);
            RenderSettings.ambientSkyColor = Color.black;
            RenderSettings.ambientEquatorColor = Color.black;
            RenderSettings.ambientGroundColor = Color.black;
            RenderSettings.reflectionIntensity = 0f;
        }

        private void RestoreJumpscareBlackoutAmbient()
        {
            Shader.SetGlobalFloat(TrapBlackout, 0f);
            SyncInteriorReflectionProbeIntensities(currentDay, circuitActive: false, blackoutOverride: true);
            RenderSettings.reflectionIntensity = brightShadowsEnabled ? 0.52f : 0.28f;
            if (brightShadowsEnabled)
            {
                RenderSettings.ambientSkyColor = new Color(0.056f, 0.056f, 0.058f);
                RenderSettings.ambientEquatorColor = new Color(0.076f, 0.076f, 0.078f);
                RenderSettings.ambientGroundColor = new Color(0.042f, 0.042f, 0.044f);
            }
            else
            {
                RenderSettings.ambientSkyColor = new Color(0.016f, 0.016f, 0.017f);
                RenderSettings.ambientEquatorColor = new Color(0.024f, 0.024f, 0.025f);
                RenderSettings.ambientGroundColor = new Color(0.010f, 0.010f, 0.010f);
            }
        }

        private void HandleCorridorDoorUnlockedDay3()
        {
            if (currentDay == GameDay.Day3 && !isTransitioning && !day3DoorTrapWaitingForEntry)
            {
                if (objectiveHUD != null)
                {
                    objectiveHUD.MarkCompleted("destrancar_porta_dia3", silentCompletion: true);
                    objectiveHUD.SetObjectiveVisible("entrar_quarto_dia3", true);
                    objectiveHUD.PromoteObjectiveToFront("entrar_quarto_dia3");
                }
                TriggerMargaretAttackSequence();
            }
        }

        public void TriggerMargaretAttackSequence()
        {
            if (currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry ||
                player == null || isMainMenuShowcaseActive || !DoorInteractable.PlayerHasSafeKey) return;
            if (day3DoorTrapCoroutine != null) StopCoroutine(day3DoorTrapCoroutine);
            day3DoorTrapCoroutine = StartCoroutine(RunMargaretDoorTrapSequenceRoutine());
        }

        public static Vector3 ComputeSafeMargaretClimaxPosition(Vector3 playerFloorPos, Vector3 camForwardXZ)
        {
            const float minX = 3.08f;
            const float maxX = 4.78f;
            const float minZ = 2.15f;
            // Cama_Filha_1 footboard corner reaches (X >= 4.466, Z >= 4.776); keep >= 0.29m radius clearance
            const float maxZ = 4.48f;

            Vector3 fwd = new Vector3(camForwardXZ.x, 0f, camForwardXZ.z);
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.right;
            fwd.Normalize();

            Vector3 pFloor = new Vector3(playerFloorPos.x, 0f, playerFloorPos.z);

            // Preferred: directly behind the player at ~1.28m inside the obstacle-free rug/interior zone
            Vector3 behindRaw = pFloor - fwd * 1.28f;
            Vector3 behindClamped = new Vector3(
                Mathf.Clamp(behindRaw.x, minX, maxX),
                0f,
                Mathf.Clamp(behindRaw.z, minZ, maxZ));

            float behindDist = Vector2.Distance(new Vector2(pFloor.x, pFloor.z), new Vector2(behindClamped.x, behindClamped.z));
            if (behindDist >= 1.05f)
            {
                return behindClamped;
            }

            // Fallback when player is pressed near a wall/doorway: pick the best open room candidate
            // at least 1.08m away and furthest out of the player's current forward view cone.
            Vector3[] candidates =
            {
                new Vector3(4.52f, 0f, 3.29f),
                new Vector3(4.52f, 0f, 4.35f),
                new Vector3(4.42f, 0f, 2.38f),
                new Vector3(3.26f, 0f, 2.48f),
                new Vector3(3.26f, 0f, 4.38f)
            };

            Vector3 bestPos = candidates[0];
            float bestScore = float.PositiveInfinity;
            for (int i = 0; i < candidates.Length; i++)
            {
                Vector3 c = candidates[i];
                Vector3 toC = c - pFloor;
                toC.y = 0f;
                float dist = toC.magnitude;
                if (dist < 1.05f) continue;

                float dot = Vector3.Dot(fwd, toC / dist);
                float distPenalty = Mathf.Abs(dist - 1.38f) * 0.45f;
                float score = dot + distPenalty;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestPos = c;
                }
            }

            return new Vector3(
                Mathf.Clamp(bestPos.x, minX, maxX),
                0f,
                Mathf.Clamp(bestPos.z, minZ, maxZ));
        }

        private IEnumerator RunMargaretDoorTrapSequenceRoutine()
        {
            // =================================================================================
            // PHASE 1: ENTRADA TENSA NO QUARTO DAS FILHAS
            // Door unlocks and opens quietly into the dark room so Cian's flashlight beam cuts
            // across the empty child beds and boarded window in near-total silence.
            // =================================================================================
            day3DoorTrapWaitingForEntry = true;
            if (pendingDay3Clues.Contains("arquivo_metalico_opc"))
                day3BaseStimulantActive = false;
            StopAndResetStimulantEffectsImmediate(clearPlayerDrugState: !day3BaseStimulantActive);
            if (horrorDirector != null)
            {
                horrorDirector.NotifyDay3DoorTrapOpened();
            }
            DisarmUntriggeredWatchersForDay(GameDay.Day3);

            CancelDay3ClueReactions();
            if (day3SiegeCoroutine != null)
            {
                StopCoroutine(day3SiegeCoroutine);
                day3SiegeCoroutine = null;
                if (officeDoor != null && officeDoor.IsOpen)
                {
                    officeDoor.SetDoorOpen(false, playSound: false);
                }
                ApplyAtmosphericLightingForDay(GameDay.Day3);
            }

            // Faint penumbra (~0.16x) so the player's flashlight dominates the empty twin beds and boarded window
            EnsureFlashlightController();
            bool hasEquippedFlashlight = flashlightController != null && flashlightController.HasFlashlight;
            PrepareDaughtersRoomForDay3Trap(lampIntensityScale: hasEquippedFlashlight ? 0.16f : 0.65f);
            if (margaretJumpscareObject != null)
            {
                margaretJumpscareObject.SetActive(false);
            }
            SetMargaretChiaroscuroLightsActive(false, 0f);

            if (corridorLockedDoor != null)
            {
                corridorLockedDoor.SetInteractable(false);
                if (!corridorLockedDoor.IsOpen)
                {
                    corridorLockedDoor.OpenToPartialAngle(88f, 26f, playSound: false);
                }
            }

            if (audioManager != null)
            {
                audioManager.SetDreadProximityWeight(0.05f);
                audioManager.PulseSilenceDread(4.0f, 0.32f);
                audioManager.PlayFoley2D(FoleySoundId.DreadSubPulse, 0.42f, 0.72f);
            }

            Vector3 doorCenter = corridorLockedDoor != null
                ? corridorLockedDoor.GetClosedDoorCenterWorld()
                : new Vector3(2.60f, 0f, 4.60f);
            doorCenter.y = 0f;

            // =================================================================================
            // PHASE 2: PLAYER AGENCY — Interactive Quarto_Filhas exploration before the slam.
            // =================================================================================
            EnsureDaughtersRoomInteractables();
            SetDaughtersRoomInteractablesEnabled(true);
            daughtersRoomVisit = new DaughtersRoomVisit();

            bool thresholdCreakPlayed = false;
            bool hesitationThoughtPlayed = false;
            bool roomBeckonPlayed = false;
            bool retreatDeterrentPlayed = false;
            float totalOpenElapsed = 0f;
            while (currentDay == GameDay.Day3 && !isTransitioning && player != null)
            {
                if (ObjectiveHUD.IsGameplayInputSuppressed)
                {
                    yield return null;
                    continue;
                }
                totalOpenElapsed += Time.deltaTime;
                Vector3 p = player.transform.position;

                if (!hesitationThoughtPlayed && !thresholdCreakPlayed && totalOpenElapsed >= 5.0f)
                {
                    hesitationThoughtPlayed = true;
                    if (InteractionSystem.Instance != null)
                    {
                        InteractionSystem.Instance.ShowSubtitle("Não tem barulho nenhum lá dentro...", 3.6f);
                    }
                }

                if (!roomBeckonPlayed && !thresholdCreakPlayed && totalOpenElapsed >= 9.4f)
                {
                    roomBeckonPlayed = true;
                    if (audioManager != null)
                    {
                        audioManager.PlayFoley3DPanned(FoleySoundId.EerieLullabyHum, new Vector3(4.85f, 0.85f, 3.29f), 0.42f, 0.9f, 12f, 0.92f);
                        audioManager.PlayFoley3DPanned(FoleySoundId.DistantFloorCreak, new Vector3(4.24f, 0.04f, 3.29f), 0.48f, 0.8f, 10f, 0.84f);
                    }
                }

                if (!retreatDeterrentPlayed && p.z < 3.10f)
                {
                    retreatDeterrentPlayed = true;
                    float lampMult = GetUserLampMultiplier();
                    if (centerCorridorLight != null)
                    {
                        centerCorridorLight.enabled = true;
                        centerCorridorLight.intensity = 0.14f * lampMult;
                        SyncLampFixtureVisual(centerCorridorLight, true, centerCorridorLight.color, ComputeCeilingEmissionWeight(centerCorridorLight.intensity));
                    }
                    if (westCorridorLight != null)
                    {
                        westCorridorLight.enabled = true;
                        westCorridorLight.intensity = 0.12f * lampMult;
                        SyncLampFixtureVisual(westCorridorLight, true, westCorridorLight.color, ComputeCeilingEmissionWeight(westCorridorLight.intensity));
                    }
                    if (audioManager != null)
                    {
                        audioManager.PlayFoley3DPanned(FoleySoundId.LightSwitchClick, new Vector3(1.78f, 1.4f, 2.0f), 0.88f, 1.0f, 14f, 0.90f);
                        audioManager.PlayBehindPlayer(FoleySoundId.PhantomStepBehind, player.transform, 0.95f, 0.22f, 0.95f);
                    }
                    if (InteractionSystem.Instance != null)
                    {
                        InteractionSystem.Instance.ShowSubtitle("Não adianta tentar voltar agora.", 3.8f);
                    }
                }

                bool shouldSlam = daughtersRoomVisit.ShouldSlam(p.x, p.z, Time.deltaTime);
                bool isInsideRoomPastThreshold = daughtersRoomVisit.IsInside;

                if (flashlightController != null)
                {
                    float depth01 = isInsideRoomPastThreshold ? Mathf.Clamp01((p.x - 2.74f) / 1.80f) : 0f;
                    float propBoost = daughtersRoomVisit.MusicBoxPlayed ? 0.62f : (daughtersRoomVisit.HasInspectedProp ? 0.52f : 0f);
                    float targetAnomaly = flashlightController.IsLightOn
                        ? Mathf.Max(isInsideRoomPastThreshold ? Mathf.Lerp(0.28f, 0.65f, depth01) : 0.14f, propBoost)
                        : 0f;
                    flashlightController.SetAnomalyIntensity(targetAnomaly);
                }

                if (!thresholdCreakPlayed && isInsideRoomPastThreshold)
                {
                    thresholdCreakPlayed = true;
                    if (objectiveHUD != null)
                    {
                        objectiveHUD.MarkCompleted("entrar_quarto_dia3", silentCompletion: true);
                        objectiveHUD.SetHUDVisible(false);
                    }
                    if (audioManager != null)
                    {
                        audioManager.PlayFoley3DPanned(FoleySoundId.DistantFloorCreak, new Vector3(2.88f, 0.04f, 4.52f), 0.50f, 0.8f, 10f, 0.86f);
                    }
                    if (eastCorridorLight != null && eastCorridorLight.enabled)
                    {
                        eastCorridorBaseIntensity = 0.22f * GetUserLampMultiplier();
                        eastCorridorLight.intensity = eastCorridorBaseIntensity;
                    }
                }

                if (!roomBeckonPlayed && daughtersRoomVisit.InsideSeconds >= 6.5f)
                {
                    roomBeckonPlayed = true;
                    if (audioManager != null)
                    {
                        audioManager.PlayFoley3DPanned(FoleySoundId.EerieLullabyHum, new Vector3(4.85f, 0.85f, 3.29f), 0.42f, 0.9f, 12f, 0.92f);
                        audioManager.PlayFoley3DPanned(FoleySoundId.DistantFloorCreak, new Vector3(4.24f, 0.04f, 3.29f), 0.48f, 0.8f, 10f, 0.84f);
                    }
                }

                if (shouldSlam) break;
                yield return null;
            }

            SetDaughtersRoomInteractablesEnabled(false);
            if (flashlightController != null)
            {
                flashlightController.SetAnomalyIntensity(0f);
            }

            if (currentDay != GameDay.Day3 || isTransitioning || player == null)
            {
                day3DoorTrapWaitingForEntry = false;
                day3DoorTrapCoroutine = null;
                yield break;
            }

            // =================================================================================
            // PHASE 3: ARMADILHA FÍSICA — Door slams & locks behind Cian; flashlight flickers
            // twice and dies for 0.8s while the player RETAINS free mouse-look agency!
            // =================================================================================
            day3DoorTrapWaitingForEntry = false;
            isTransitioning = true;
            StopTransientDayCoroutines(keepDoorTrapRoutine: true);
            StopAndResetStimulantEffectsImmediate(clearPlayerDrugState: true);

            if (objectiveHUD != null)
            {
                objectiveHUD.MarkCompleted("entrar_quarto_dia3", silentCompletion: true);
                objectiveHUD.SetHUDVisible(false);
            }

            if (GameSettingsUI.Instance != null)
            {
                GameSettingsUI.Instance.CloseSettingsMenu(restorePlayerState: false);
            }
            ObjectiveHUD.IsBlockingModalOpen = false;
            SafeBoxPuzzle.CloseAnyOpenKeypad();
            DocumentJournalUI.Instance?.CloseJournal(restorePlayerControls: false);
            InventoryInspectorUI.Instance?.CloseInspector(restorePlayerControls: false);

            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.CloseDocument(restorePlayerControls: false);
                InteractionSystem.Instance.ClearOverridePrompt();
                InteractionSystem.Instance.ClearSubtitleImmediate();
            }

            // Hold position inside the room so Cian cannot clip through the slamming door,
            // while KEEPING free mouse-look (lookEnabled: true) so player agency stays intact!
            // Disable CharacterController BEFORE writing transform.position so PhysX CCT never snaps/drifts trapStandPos.
            Vector3 trapStandPos = new Vector3(3.56f, 0.02f, 4.30f);
            if (player != null)
            {
                player.SetCharacterControllerEnabledForCutscene(false);
                Vector3 curPos = player.transform.position;
                trapStandPos = new Vector3(
                    Mathf.Clamp(curPos.x, 3.36f, 4.32f),
                    curPos.y,
                    Mathf.Clamp(curPos.z, 2.70f, 4.54f));
                player.transform.position = trapStandPos;
                Physics.SyncTransforms();
                player.SetControlsEnabled(moveEnabled: false, lookEnabled: true, lockCursor: true);
            }

            // Heavy physical door slam + deadbolt lock behind Cian
            if (corridorLockedDoor != null)
            {
                corridorLockedDoor.SlamShutAndLock(760f, playSound: false);
            }
            if (audioManager != null)
            {
                audioManager.SetRoomAcousticProfile("QuartoFilhas");
            }

            Vector3 slamSoundPos = doorCenter + Vector3.up * 1.15f;
            if (audioManager != null)
            {
                audioManager.PlayFoley3DPanned(FoleySoundId.DoorClose, slamSoundPos, 0.76f, 1.0f, 14f, 1.08f);
            }
            yield return new WaitForSeconds(0.10f);

            ApplyJumpscareBlackoutLightingInternal(preserveFlashlight: true);
            PrepareDaughtersRoomForDay3Trap(lampIntensityScale: 0f);
            if (player != null)
            {
                player.TriggerCameraShake(2.40f, 0.26f);
            }
            if (audioManager != null)
            {
                audioManager.PlayFoley3DPanned(FoleySoundId.HeavyDoorSlamTrap, slamSoundPos, 1.0f, 1.4f, 18f, 0.92f);
                audioManager.PlayFoley3DPanned(FoleySoundId.DoorLocked, slamSoundPos, 0.96f, 1.0f, 14f, 0.85f);
                audioManager.PulseSilenceDread(2.40f, 0.40f);
            }

            // Flashlight sputters TWICE then cuts out completely for 0.80s into pitch darkness
            SetPitchBlackTrapDarkness();
            if (flashlightController != null && flashlightController.HasFlashlight)
            {
                yield return flashlightController.RunClimaxDoubleFlickerAndBlackoutRoutine(blackoutDuration: 0.80f);
            }
            else
            {
                yield return new WaitForSeconds(0.80f);
            }

            // =================================================================================
            // PHASE 4: SUSPENSE + VIRADA (Agência do jogador até virar ou 1.1s de retenção tensa)
            // =================================================================================
            Vector3 playerFloor = new Vector3(trapStandPos.x, 0f, trapStandPos.z);
            Vector3 camFwd = (player != null && player.CameraTransform != null)
                ? player.CameraTransform.forward
                : Vector3.right;
            Vector3 camRight = (player != null && player.CameraTransform != null)
                ? player.CameraTransform.right
                : Vector3.back;

            Vector3 margaretStandPos = ComputeSafeMargaretClimaxPosition(playerFloor, camFwd);
            Vector3 roomInteriorDir = margaretStandPos - playerFloor;
            roomInteriorDir.y = 0f;
            roomInteriorDir = roomInteriorDir.sqrMagnitude > 0.001f ? roomInteriorDir.normalized : Vector3.right;

            EnsureMargaretChiaroscuroLights();
            HumanoidSpasmAnimator margaretAnim = null;
            if (margaretJumpscareObject != null)
            {
                margaretJumpscareObject.transform.position = margaretStandPos;
                margaretJumpscareObject.transform.LookAt(playerFloor);
                margaretAnim = margaretJumpscareObject.GetComponent<HumanoidSpasmAnimator>();
                if (margaretAnim == null) margaretAnim = margaretJumpscareObject.AddComponent<HumanoidSpasmAnimator>();
                margaretJumpscareObject.SetActive(true);
                margaretAnim.SetMode(SpasmAnimMode.DeadStillBrokenNeck, immediate: true);
            }

            // Revive flashlight in a weak, nervous trembling beam + soft chiaroscuro rim
            RestoreJumpscareBlackoutAmbient();
            bool reviveFlashlight = flashlightController != null && flashlightController.HasFlashlight;
            if (reviveFlashlight)
            {
                flashlightController.StartClimaxWeakTremble(minMult: 0.26f, maxMult: 0.56f);
            }
            else
            {
                PrepareDaughtersRoomForDay3Trap(lampIntensityScale: 0.24f);
            }
            SetMargaretChiaroscuroLightsActive(true, 0.72f);

            // Dry close breathing & floorboard creak right from Margaret's direction
            float initialPan = -0.52f;
            if (audioManager != null)
            {
                Vector3 camRightXZ = new Vector3(camRight.x, 0f, camRight.z).normalized;
                initialPan = Vector3.Dot(camRightXZ, roomInteriorDir);
                if (Mathf.Abs(initialPan) < 0.25f) initialPan = -0.52f;
                initialPan = Mathf.Clamp(initialPan, -0.82f, 0.82f);
                audioManager.PlayBinauralCue(FoleySoundId.NeckBreath, initialPan, 0.72f, 0.84f);
                audioManager.PlayFoley3DPanned(FoleySoundId.DistantFloorCreak, margaretStandPos + Vector3.up * 0.06f, 0.56f, 0.7f, 10f, 0.84f);
            }

            // Player retains full mouse-look agency: reveal triggers the instant they turn toward Margaret,
            // or automatically after 3.20s of escalating tense suspension.
            Vector3 margaretEyeFocus = margaretStandPos + Vector3.up * 1.54f;
            bool playerTurnedToSeeMargaret = false;
            bool breathBeat2Played = false;
            bool breathBeat3Played = false;
            float tenseHoldElapsed = 0f;
            const float maxTenseHoldDuration = 3.20f;
            while (tenseHoldElapsed < maxTenseHoldDuration && player != null)
            {
                tenseHoldElapsed += Time.deltaTime;
                Transform camTr = player.CameraTransform;

                if (!breathBeat2Played && tenseHoldElapsed >= 1.10f)
                {
                    breathBeat2Played = true;
                    if (reviveFlashlight && flashlightController != null)
                    {
                        flashlightController.StartClimaxWeakTremble(minMult: 0.18f, maxMult: 0.46f);
                    }
                    HorrorScreenOverlay.Instance?.SetPanicWeight(0.55f);
                    if (audioManager != null)
                    {
                        Vector3 liveRight = camTr != null ? camTr.right : camRight;
                        Vector3 liveRightXZ = new Vector3(liveRight.x, 0f, liveRight.z).normalized;
                        float pan2 = Vector3.Dot(liveRightXZ, roomInteriorDir);
                        if (Mathf.Abs(pan2) < 0.25f) pan2 = initialPan;
                        audioManager.PlayBinauralCue(FoleySoundId.NeckBreath, Mathf.Clamp(pan2, -0.82f, 0.82f), 0.88f, 0.88f);
                    }
                }

                if (!breathBeat3Played && tenseHoldElapsed >= 2.25f)
                {
                    breathBeat3Played = true;
                    if (reviveFlashlight && flashlightController != null)
                    {
                        flashlightController.StartClimaxWeakTremble(minMult: 0.10f, maxMult: 0.34f);
                    }
                    HorrorScreenOverlay.Instance?.SetPanicWeight(0.88f);
                    player.TriggerCameraShake(0.45f, 0.30f);
                    if (audioManager != null)
                    {
                        Vector3 liveRight = camTr != null ? camTr.right : camRight;
                        Vector3 liveRightXZ = new Vector3(liveRight.x, 0f, liveRight.z).normalized;
                        float pan3 = Vector3.Dot(liveRightXZ, roomInteriorDir);
                        if (Mathf.Abs(pan3) < 0.25f) pan3 = initialPan;
                        audioManager.PlayBinauralCue(FoleySoundId.NeckBreath, Mathf.Clamp(pan3, -0.82f, 0.82f), 1.00f, 0.94f);
                        audioManager.PlayFoley2D(FoleySoundId.HeavyHeartbeatThud, 0.62f, 0.98f);
                    }
                }

                if (camTr != null && tenseHoldElapsed >= 0.14f)
                {
                    Vector3 toFace = margaretEyeFocus - camTr.position;
                    if (toFace.sqrMagnitude > 0.0001f && Vector3.Dot(camTr.forward, toFace.normalized) >= 0.70f)
                    {
                        playerTurnedToSeeMargaret = true;
                        break;
                    }
                }
                yield return null;
            }

            // =================================================================================
            // PHASE 5: INVESTIDA ESQUELÉTICA VISCERAL DE MARGARET -> CORTE BRUSCO + TINNITUS -> DIA 4
            // =================================================================================
            if (player != null)
            {
                player.SetControlsEnabled(moveEnabled: false, lookEnabled: false, lockCursor: true);
                player.SetCharacterControllerEnabledForCutscene(false);
                float snapLookDur = playerTurnedToSeeMargaret ? 0.09f : 0.14f;
                activeCutsceneLookCoroutine = StartCoroutine(player.SmoothLookAtRoutine(margaretEyeFocus, snapLookDur, targetFovDelta: -10.5f));
                yield return activeCutsceneLookCoroutine;
                activeCutsceneLookCoroutine = null;
            }

            // Full chiaroscuro directional rim (1.35f) + face graze (0.035f) carving her sculpted face out of the dark
            PrepareDaughtersRoomForDay3Trap(lampIntensityScale: 0.22f);
            SetMargaretChiaroscuroLightsActive(true, 1.0f);

            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.ShowSubtitle("Margaret...", 1.25f);
            }

            if (audioManager != null)
            {
                audioManager.PlayFoley2D(FoleySoundId.VisceralSubShock, 1.0f, 0.94f);
                audioManager.PlayFoley2D(FoleySoundId.MargaretStinger, 0.92f, 0.90f);
            }

            if (margaretJumpscareAudio != null && margaretJumpscareAudio.clip != null)
            {
                margaretJumpscareAudio.Play();
            }

            // Brief petrifying stillness in chiaroscuro (0.30s) before the fluid skeletal attack lunge
            if (player != null)
            {
                player.TriggerCameraShake(1.85f, 0.24f);
            }
            yield return new WaitForSeconds(0.30f);

            // Explosive fluid skeletal attack lunge (Anim_Char_VisceralAttackLunge.anim) into the lens
            if (margaretAnim != null)
            {
                margaretAnim.SetMode(SpasmAnimMode.VisceralImpactSnap, immediate: true);
            }

            if (SanityEffects.Instance != null)
            {
                SanityEffects.Instance.TriggerHallucinationSpike(1.0f, 1.15f, allowSubliminalFlash: false);
            }

            if (player != null)
            {
                player.TriggerCameraShake(6.5f, 0.34f);
                player.SetPostureAndFovOffset(-4.8f, 6.8f, -18.5f, snapFov: true);
            }

            bool margaretFlashTriggered = false;
            if (margaretJumpscareObject != null)
            {
                Vector3 snapEndPos = playerFloor + roomInteriorDir * 0.45f;
                snapEndPos.y = 0f;
                float snapElapsed = 0f;
                const float snapDuration = 0.22f;
                while (snapElapsed < snapDuration)
                {
                    snapElapsed += Time.deltaTime;
                    if (!margaretFlashTriggered && snapElapsed >= 0.05f)
                    {
                        margaretFlashTriggered = true;
                        if (HorrorScreenOverlay.Instance != null)
                        {
                            HorrorScreenOverlay.Instance.TriggerSubliminalFlash(SubliminalType.MargaretImpact, 0.16f, 0.72f);
                        }
                        if (audioManager != null)
                        {
                            audioManager.PlaySubliminalCue(FoleySoundId.TVSubliminalBurst, 0.95f, 0f);
                        }
                    }
                    float t = Mathf.Clamp01(snapElapsed / snapDuration);
                    float lungeEase = t * t * (1.25f - 0.25f * t);
                    margaretJumpscareObject.transform.position = Vector3.Lerp(margaretStandPos, snapEndPos, lungeEase);
                    yield return null;
                }
            }
            else
            {
                if (HorrorScreenOverlay.Instance != null)
                {
                    HorrorScreenOverlay.Instance.TriggerSubliminalFlash(SubliminalType.MargaretImpact, 0.16f, 0.72f);
                }
                if (audioManager != null)
                {
                    audioManager.PlaySubliminalCue(FoleySoundId.TVSubliminalBurst, 0.95f, 0f);
                }
                yield return new WaitForSeconds(0.22f);
            }

            // Abrupt, heavy hard cut to black at the exact peak of impact -> unilateral tinnitus ring -> Day 4
            if (blackFadeGroup != null)
            {
                blackFadeGroup.alpha = 1f;
            }
            if (flashlightController != null)
            {
                flashlightController.StopClimaxEffectsAndBlackout();
            }
            if (margaretJumpscareAudio != null)
            {
                margaretJumpscareAudio.Stop();
            }
            if (audioManager != null)
            {
                audioManager.Stop2DFoleyImmediate(stop3DPool: true);
                audioManager.ResetTransientAudioForTransition();
                audioManager.PulseSilenceDread(2.20f, 0.35f);
                audioManager.PlayFoley2D(FoleySoundId.HeavyDoorSlamTrap, 0.78f, 0.66f);
                audioManager.PlayBinauralCue(FoleySoundId.TinnitusRing, -0.78f, 0.92f, 0.96f);
            }

            StopAndResetStimulantEffectsImmediate(clearPlayerDrugState: true);
            if (player != null)
            {
                player.ResetTransientCameraEffects();
                player.SetHorrorCameraInfluence(0f, 0f);
            }
            if (HorrorScreenOverlay.Instance != null)
            {
                HorrorScreenOverlay.Instance.ClearImmediate();
            }
            if (sanityEffects != null)
            {
                sanityEffects.ClearSpikesImmediate();
            }
            SetMargaretChiaroscuroLightsActive(false, 0f);
            PrepareDaughtersRoomForDay3Trap(lampIntensityScale: 0f);
            if (margaretAnim != null)
            {
                margaretAnim.ResetPose();
                margaretAnim.SetMode(SpasmAnimMode.Idle);
            }
            if (margaretJumpscareObject != null) margaretJumpscareObject.SetActive(false);

            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.ClearSubtitleImmediate();
            }

            yield return new WaitForSeconds(0.95f);

            day3DoorTrapCoroutine = null;
            activeTransitionCoroutine = StartCoroutine(TransitionRoutine(GameDay.Day4_Prelude, instantCutToBlack: true));
        }

        private void EnsureMargaretChiaroscuroLights()
        {
            if (margaretJumpscareObject == null) return;

            if (margaretFlashLight == null)
            {
                Transform existingRim = margaretJumpscareObject.transform.Find("Luz_Estrobo_Margaret");
                if (existingRim == null) existingRim = margaretJumpscareObject.transform.Find("Luz_Contraluz_Margaret");
                if (existingRim != null)
                {
                    margaretFlashLight = existingRim.GetComponent<Light>();
                }
                else
                {
                    GameObject rimGo = new GameObject("Luz_Contraluz_Margaret");
                    rimGo.transform.SetParent(margaretJumpscareObject.transform, false);
                    margaretFlashLight = rimGo.AddComponent<Light>();
                }
            }

            // Position behind her head/shoulders (-Z local) with real shadows so her silhouette blocks the backlight cleanly
            margaretFlashLight.transform.localPosition = new Vector3(0f, 1.58f, -0.44f);
            margaretFlashLight.type = LightType.Point;
            margaretFlashLight.color = new Color(0.50f, 0.60f, 0.76f);
            margaretFlashLight.range = 2.0f;
            margaretFlashLight.shadows = softShadowsEnabledByQuality ? LightShadows.Soft : LightShadows.Hard;
            margaretFlashLight.shadowNearPlane = 0.12f;
            margaretFlashLight.shadowBias = 0.015f;
            margaretFlashLight.shadowNormalBias = 0.14f;
            margaretFlashLight.enabled = false;

            if (margaretFaceGrazeLight == null)
            {
                Transform existingGraze = margaretJumpscareObject.transform.Find("Luz_Penumbra_Rosto_Margaret");
                if (existingGraze != null)
                {
                    margaretFaceGrazeLight = existingGraze.GetComponent<Light>();
                }
                else
                {
                    GameObject grazeGo = new GameObject("Luz_Penumbra_Rosto_Margaret");
                    grazeGo.transform.SetParent(margaretJumpscareObject.transform, false);
                    margaretFaceGrazeLight = grazeGo.AddComponent<Light>();
                }
            }

            // Subtle steep grazing light below the chin to catch only the hollow eye sockets and pinprick reflections
            margaretFaceGrazeLight.transform.localPosition = new Vector3(0f, 1.18f, 0.24f);
            margaretFaceGrazeLight.type = LightType.Point;
            margaretFaceGrazeLight.color = new Color(0.58f, 0.63f, 0.70f);
            margaretFaceGrazeLight.range = 0.78f;
            margaretFaceGrazeLight.shadows = LightShadows.None;
            margaretFaceGrazeLight.enabled = false;
        }

        private void SetMargaretChiaroscuroLightsActive(bool active, float intensityScale)
        {
            if (margaretFlashLight != null)
            {
                margaretFlashLight.enabled = active;
                margaretFlashLight.intensity = active ? 1.35f * intensityScale : 0f;
            }
            if (margaretFaceGrazeLight != null)
            {
                margaretFaceGrazeLight.enabled = active;
                margaretFaceGrazeLight.intensity = active ? 0.035f * intensityScale : 0f;
            }
        }

        private sealed class Day4GazeTarget
        {
            public string id;
            public string prompt;
            public Vector3 worldPos;
            public bool isMusicBox;
            public bool visited;
        }

        private void ShowDay4GazePrompt(string promptText)
        {
            if (day4GazePromptPillObj == null || day4GazePromptPillText == null)
                return;

            day4GazePromptPillText.text = $"[E] {promptText}";
            if (!day4GazePromptPillObj.activeSelf)
            {
                day4GazePromptPillObj.SetActive(true);
            }
        }

        private void HideDay4GazePrompt()
        {
            if (day4GazePromptPillObj != null && day4GazePromptPillObj.activeSelf)
            {
                day4GazePromptPillObj.SetActive(false);
            }
        }

        private List<Day4GazeTarget> BuildDay4GazeTargets()
        {
            var targets = new List<Day4GazeTarget>(4);
            Transform qRoot = quartoFilhas != null ? quartoFilhas.transform : null;

            Transform wallDrawingTr = daughtersWallDrawingInspectable != null
                ? daughtersWallDrawingInspectable.transform
                : FindDescendant(qRoot, "Desenho_Parede_2");
            targets.Add(new Day4GazeTarget
            {
                id = "desenho_parede_2",
                prompt = "Observar desenho na parede",
                worldPos = wallDrawingTr != null ? wallDrawingTr.position : new Vector3(3.48f, 1.46f, 0.548f),
                isMusicBox = false,
                visited = false
            });

            Transform musicBoxTr = daughtersMusicBoxInspectable != null
                ? daughtersMusicBoxInspectable.transform
                : FindDescendant(qRoot, "Caixinha_Musica_Infantil");
            targets.Add(new Day4GazeTarget
            {
                id = "caixinha_musica",
                prompt = "Ouvir caixinha de música",
                worldPos = musicBoxTr != null ? musicBoxTr.position + Vector3.up * 0.04f : new Vector3(3.54f, 0.80f, 0.82f),
                isMusicBox = true,
                visited = false
            });

            Vector3 doorWorldPos = corridorLockedDoor != null
                ? corridorLockedDoor.GetClosedDoorCenterWorld() + Vector3.up * 1.15f
                : new Vector3(2.60f, 1.15f, 4.60f);
            targets.Add(new Day4GazeTarget
            {
                id = "porta_quarto",
                prompt = "Olhar a porta trancada",
                worldPos = doorWorldPos,
                isMusicBox = false,
                visited = false
            });

            Transform winTr = daughtersBoardedWindowTarget != null
                ? daughtersBoardedWindowTarget
                : FindDescendant(qRoot, "Janela_Lacrada_Tabuas");
            targets.Add(new Day4GazeTarget
            {
                id = "janela_lacrada",
                prompt = "Olhar a janela lacrada",
                worldPos = winTr != null ? winTr.position : new Vector3(6.30f, 1.58f, 3.29f),
                isMusicBox = false,
                visited = false
            });

            return targets;
        }

        private IEnumerator WaitForDay4GazeBeatRoutine(List<Day4GazeTarget> targets, float timeoutSeconds, string preferredTargetId = null)
        {
            float elapsed = 0f;
            float dwellTimer = 0f;
            Day4GazeTarget currentFocus = null;
            bool musicBoxStartedInBeat = false;

            while (elapsed < timeoutSeconds && currentDay == GameDay.Day4_Prelude && !isTransitioning)
            {
                if (ObjectiveHUD.IsBlockingModalOpen || (InteractionSystem.Instance != null && InteractionSystem.Instance.IsDocumentOpen) || Time.timeScale <= 0.01f)
                {
                    HideDay4GazePrompt();
                    yield return null;
                    continue;
                }

                elapsed += Time.deltaTime;
                Transform camTr = player != null ? player.CameraTransform : null;
                Day4GazeTarget best = null;
                float bestDot = 0.82f;

                if (camTr != null && targets != null)
                {
                    Vector3 camPos = camTr.position;
                    Vector3 camFwd = camTr.forward;
                    for (int i = 0; i < targets.Count; i++)
                    {
                        Day4GazeTarget t = targets[i];
                        if (t.visited) continue;
                        Vector3 toTarget = t.worldPos - camPos;
                        if (toTarget.sqrMagnitude < 0.001f) continue;
                        float dot = Vector3.Dot(camFwd, toTarget.normalized);
                        float scoreBoost = (!string.IsNullOrEmpty(preferredTargetId) && t.id == preferredTargetId) ? 0.03f : 0f;
                        if (dot + scoreBoost > bestDot)
                        {
                            bestDot = dot + scoreBoost;
                            best = t;
                        }
                    }
                }

                if (best != currentFocus)
                {
                    currentFocus = best;
                    dwellTimer = 0f;
                }

                if (currentFocus != null)
                {
                    ShowDay4GazePrompt(currentFocus.prompt);
                    dwellTimer += Time.deltaTime;

                    if (currentFocus.isMusicBox && !musicBoxStartedInBeat && dwellTimer >= 0.25f)
                    {
                        musicBoxStartedInBeat = true;
                        if (audioManager != null)
                        {
                            audioManager.PlayMusicBoxLullaby(currentFocus.worldPos, 0.52f);
                        }
                    }

                    bool interactPressed = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                        || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                        || (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);

                    float rawDot = bestDot - ((!string.IsNullOrEmpty(preferredTargetId) && currentFocus.id == preferredTargetId) ? 0.03f : 0f);
                    if (interactPressed || (rawDot >= 0.88f && dwellTimer >= 0.95f))
                    {
                        if (currentFocus.isMusicBox && !musicBoxStartedInBeat && audioManager != null)
                        {
                            musicBoxStartedInBeat = true;
                            audioManager.PlayMusicBoxLullaby(currentFocus.worldPos, 0.52f);
                        }
                        else if (!currentFocus.isMusicBox && audioManager != null)
                        {
                            audioManager.PlayFoley2D(FoleySoundId.ClothInspect, 0.34f, 0.96f);
                        }
                        currentFocus.visited = true;
                        HideDay4GazePrompt();
                        yield break;
                    }
                }
                else
                {
                    HideDay4GazePrompt();
                }

                yield return null;
            }

            HideDay4GazePrompt();
        }

        private IEnumerator RunDay4PreludeEndingRoutine()
        {
            if (audioManager != null)
            {
                audioManager.SetDay4MelancholicBed(true);
            }

            List<Day4GazeTarget> gazeTargets = BuildDay4GazeTargets();

            float firstMonologueElapsed = 0f;
            while (firstMonologueElapsed < 9.5f)
            {
                if (firstMonologueElapsed >= 4.5f &&
                    (InteractionSystem.Instance == null || !InteractionSystem.Instance.IsShowingSubtitle))
                {
                    break;
                }
                firstMonologueElapsed += Time.deltaTime;
                yield return null;
            }

            float beat1Timeout = Mathf.Clamp(day4PreludeDuration * 0.65f, 9.5f, 11.5f);
            yield return WaitForDay4GazeBeatRoutine(gazeTargets, beat1Timeout);

            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.ShowSubtitle(
                    "Eu passei a chave por fora... tomei os remédios e deixei a TV alta até não ouvir mais nada.",
                    8.5f
                );
            }

            float confessionMinWait = Mathf.Clamp(day4PreludeDuration * 0.35f, 6.0f, 8.5f);
            float confessionElapsed = 0f;
            while (confessionElapsed < 11.5f)
            {
                if (confessionElapsed >= confessionMinWait &&
                    (InteractionSystem.Instance == null || !InteractionSystem.Instance.IsShowingSubtitle))
                {
                    break;
                }
                confessionElapsed += Time.deltaTime;
                yield return null;
            }

            yield return WaitForDay4GazeBeatRoutine(gazeTargets, 11.5f, preferredTargetId: "porta_quarto");

            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.ShowSubtitle(
                    "Nem sei mais que ano é hoje... acho que eu nunca saí daqui.",
                    7.2f
                );
            }

            float ambigElapsed = 0f;
            while (ambigElapsed < 9.5f)
            {
                if (ambigElapsed >= 5.5f &&
                    (InteractionSystem.Instance == null || !InteractionSystem.Instance.IsShowingSubtitle))
                {
                    break;
                }
                ambigElapsed += Time.deltaTime;
                yield return null;
            }

            bool windowVisited = false;
            for (int i = 0; i < gazeTargets.Count; i++)
            {
                if (gazeTargets[i].id == "janela_lacrada" && gazeTargets[i].visited)
                {
                    windowVisited = true;
                    break;
                }
            }

            if (!windowVisited)
            {
                yield return WaitForDay4GazeBeatRoutine(gazeTargets, 4.5f, preferredTargetId: "janela_lacrada");
            }
            else
            {
                yield return new WaitForSeconds(0.80f);
            }

            HideDay4GazePrompt();

            if (audioManager != null)
            {
                audioManager.SetDay4MelancholicBed(false);
            }

            float fadeDuration = 3.2f;
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                blackFadeGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }
            blackFadeGroup.alpha = 1f;

            if (player != null)
            {
                player.SetControlsEnabled(moveEnabled: false, lookEnabled: false, lockCursor: true);
            }

            yield return new WaitForSeconds(0.90f);

            demoEnded = true;
            day4EndingCoroutine = null;

            if (!MainMenuUI.SuppressAutoBootstrapForTests)
            {
                if (dayCardTitleText != null) dayCardTitleText.text = string.Empty;
                if (dayCardSubText != null) dayCardSubText.text = string.Empty;
                if (titleCanvasGroup != null) titleCanvasGroup.alpha = 0f;
                if (subCanvasGroup != null) subCanvasGroup.alpha = 0f;
                if (endDemoHintObj != null) endDemoHintObj.SetActive(false);

                MainMenuUI endMenu = MainMenuUI.Instance != null ? MainMenuUI.Instance : MainMenuUI.EnsureExists();
                if (endMenu != null)
                {
                    endMenu.ShowEndScreen("CANAL 420", "Fim da demonstração. Obrigado por jogar.");
                    yield break;
                }
            }

            dayCardTitleText.fontSize = 54;
            dayCardTitleText.text = "CANAL 420";
            dayCardSubText.text = "Fim da demonstração. Obrigado por jogar.";

            float endInElapsed = 0f;
            const float endInDuration = 1.45f;
            while (endInElapsed < endInDuration)
            {
                endInElapsed += Time.deltaTime;
                float u = Mathf.Clamp01(endInElapsed / endInDuration);
                titleCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.82f));
                subCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.18f) / 0.82f));
                yield return null;
            }
            titleCanvasGroup.alpha = 1f;
            subCanvasGroup.alpha = 1f;

            if (endDemoHintObj != null) endDemoHintObj.SetActive(true);
        }

        private void GetDayCardTexts(GameDay day, out string title, out string sub)
        {
            dayCardTitleText.fontSize = 48;
            switch (day)
            {
                case GameDay.Day1:
                    title = "DIA 1";
                    sub = "Domingo, 29 de outubro de 1995";
                    break;
                case GameDay.Day2:
                    title = "DIA 2";
                    sub = "Segunda-feira, 30 de outubro de 1995";
                    break;
                case GameDay.Day3:
                    title = "DIA 3";
                    sub = "Terça-feira, ?? de ?? de 19??";
                    break;
                default:
                    title = string.Empty;
                    sub = string.Empty;
                    break;
            }
        }

        private void ShowWakeupMonologue(GameDay day)
        {
            if (InteractionSystem.Instance == null) return;

            switch (day)
            {
                case GameDay.Day1:
                    InteractionSystem.Instance.ShowSubtitle(
                        "Já tá escuro... preciso lavar o rosto.",
                        6.0f
                    );
                    break;
                case GameDay.Day2:
                    InteractionSystem.Instance.ShowSubtitle(
                        "Que gosto ruim na boca... que horas são?",
                        6.2f
                    );
                    break;
                case GameDay.Day3:
                    InteractionSystem.Instance.ShowSubtitle(
                        "Que que aconteceu?... Acabou a luz. Preciso achar a lanterna.",
                        7.4f
                    );
                    break;
                case GameDay.Day4_Prelude:
                    InteractionSystem.Instance.ShowSubtitle(
                        "A coberta ainda tá dobrada no pé da cama, do jeito que ela deixou.",
                        6.4f
                    );
                    break;
            }
        }

        private void BuildTransitionOverlayUI()
        {
            if (transitionCanvasObject != null)
                return;

            Font builtinFont = RetroUIStyle.GetLegacyFont();

            transitionCanvasObject = new GameObject("HUD_TransicaoDias_Auto");
            RetroUIStyle.ConfigureOverlayCanvas(transitionCanvasObject, sortingOrder: 100, addRaycaster: false);

            GameObject panelObj = new GameObject("BlackScreen_Panel");
            panelObj.transform.SetParent(transitionCanvasObject.transform, false);
            Image blackImg = panelObj.AddComponent<Image>();
            blackImg.color = Color.black;
            blackImg.raycastTarget = false;

            blackFadeGroup = panelObj.AddComponent<CanvasGroup>();
            blackFadeGroup.alpha = showOpeningTitleOnStart ? 1f : 0f;
            blackFadeGroup.blocksRaycasts = false;

            RectTransform panelRect = blackImg.rectTransform;
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            GameObject titleObj = new GameObject("DayTitle_Text");
            titleObj.transform.SetParent(panelObj.transform, false);
            titleCanvasGroup = titleObj.AddComponent<CanvasGroup>();
            titleCanvasGroup.alpha = 0f;
            dayCardTitleText = titleObj.AddComponent<Text>();
            dayCardTitleText.font = builtinFont;
            dayCardTitleText.fontSize = 52;
            dayCardTitleText.fontStyle = FontStyle.Bold;
            dayCardTitleText.alignment = TextAnchor.MiddleCenter;
            dayCardTitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            dayCardTitleText.verticalOverflow = VerticalWrapMode.Overflow;
            dayCardTitleText.color = RetroUIStyle.OffWhiteText;
            dayCardTitleText.raycastTarget = false;

            RectTransform titleRect = dayCardTitleText.rectTransform;
            titleRect.anchorMin = new Vector2(0.5f, 0.5f);
            titleRect.anchorMax = new Vector2(0.5f, 0.5f);
            titleRect.anchoredPosition = new Vector2(0f, 34f);
            titleRect.sizeDelta = new Vector2(1200f, 76f);

            GameObject subObj = new GameObject("DaySubtitle_Text");
            subObj.transform.SetParent(panelObj.transform, false);
            subCanvasGroup = subObj.AddComponent<CanvasGroup>();
            subCanvasGroup.alpha = 0f;
            dayCardSubText = subObj.AddComponent<Text>();
            dayCardSubText.font = builtinFont;
            dayCardSubText.fontSize = 20;
            dayCardSubText.fontStyle = FontStyle.Normal;
            dayCardSubText.alignment = TextAnchor.MiddleCenter;
            dayCardSubText.horizontalOverflow = HorizontalWrapMode.Wrap;
            dayCardSubText.verticalOverflow = VerticalWrapMode.Overflow;
            dayCardSubText.color = RetroUIStyle.MutedSlateText;
            dayCardSubText.raycastTarget = false;

            RectTransform subRect = dayCardSubText.rectTransform;
            subRect.anchorMin = new Vector2(0.5f, 0.5f);
            subRect.anchorMax = new Vector2(0.5f, 0.5f);
            subRect.anchoredPosition = new Vector2(0f, -30f);
            subRect.sizeDelta = new Vector2(1100f, 64f);

            GameObject ruleObj = new GameObject("DayCard_Hairline");
            ruleObj.transform.SetParent(subObj.transform, false);
            Image ruleImg = ruleObj.AddComponent<Image>();
            ruleImg.color = new Color(0.820f, 0.659f, 0.416f, 0.42f);
            ruleImg.raycastTarget = false;
            RectTransform ruleRt = ruleImg.rectTransform;
            ruleRt.anchorMin = new Vector2(0.5f, 1f);
            ruleRt.anchorMax = new Vector2(0.5f, 1f);
            ruleRt.pivot = new Vector2(0.5f, 0.5f);
            ruleRt.anchoredPosition = new Vector2(0f, 8f);
            ruleRt.sizeDelta = new Vector2(48f, 1f);

            endDemoHintObj = new GameObject("RestartHint_Text");
            endDemoHintObj.transform.SetParent(panelObj.transform, false);
            Text restartText = endDemoHintObj.AddComponent<Text>();
            restartText.font = builtinFont;
            restartText.fontSize = RetroUIStyle.TypeCaption;
            restartText.alignment = TextAnchor.MiddleCenter;
            restartText.color = RetroUIStyle.MutedSlateText;
            restartText.text = "R  Reiniciar     ESC  Sair";
            restartText.raycastTarget = false;

            RectTransform hintRect = restartText.rectTransform;
            hintRect.anchorMin = new Vector2(0.5f, 0.10f);
            hintRect.anchorMax = new Vector2(0.5f, 0.10f);
            hintRect.anchoredPosition = Vector2.zero;
            hintRect.sizeDelta = new Vector2(900f, 44f);
            endDemoHintObj.SetActive(false);

            day4GazePromptPillObj = new GameObject("Day4GazePrompt_Pill");
            day4GazePromptPillObj.transform.SetParent(transitionCanvasObject.transform, false);
            Image pillBg = day4GazePromptPillObj.AddComponent<Image>();
            pillBg.color = RetroUIStyle.HudBackdrop;
            pillBg.raycastTarget = false;

            RectTransform pillRect = pillBg.rectTransform;
            pillRect.anchorMin = new Vector2(0.5f, 0.18f);
            pillRect.anchorMax = new Vector2(0.5f, 0.18f);
            pillRect.anchoredPosition = Vector2.zero;
            pillRect.sizeDelta = new Vector2(460f, 40f);

            GameObject pillTextObj = new GameObject("Day4GazePrompt_Text");
            pillTextObj.transform.SetParent(day4GazePromptPillObj.transform, false);
            day4GazePromptPillText = pillTextObj.AddComponent<Text>();
            day4GazePromptPillText.font = builtinFont;
            day4GazePromptPillText.fontSize = RetroUIStyle.TypeBody;
            day4GazePromptPillText.alignment = TextAnchor.MiddleCenter;
            day4GazePromptPillText.color = RetroUIStyle.OffWhiteText;
            day4GazePromptPillText.raycastTarget = false;

            Shadow pillShadow = pillTextObj.AddComponent<Shadow>();
            pillShadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
            pillShadow.effectDistance = new Vector2(0f, -1f);

            RectTransform pillTextRect = day4GazePromptPillText.rectTransform;
            pillTextRect.anchorMin = Vector2.zero;
            pillTextRect.anchorMax = Vector2.one;
            pillTextRect.offsetMin = new Vector2(16f, 2f);
            pillTextRect.offsetMax = new Vector2(-16f, -2f);
            day4GazePromptPillObj.SetActive(false);
        }

        private IEnumerator PlayStudioLogoIntroRoutine()
        {
            EnsureStudioLogoUIReady();
            if (studioLogoRoot == null || studioLogoGroup == null)
            {
                yield return new WaitForSeconds(0.35f);
                yield break;
            }

            studioLogoRoot.SetActive(true);
            studioLogoGroup.alpha = 0f;

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(studioLogoRoot.GetComponent<RectTransform>());

            float fadeInDur = Mathf.Max(0.15f, studioLogoFadeInDuration);
            float holdDur = Mathf.Max(0f, studioLogoHoldDuration);
            float fadeOutDur = Mathf.Max(0.15f, studioLogoFadeOutDuration);
            float postPause = Mathf.Max(0f, studioLogoPostBlackPause);

            if (audioManager != null)
            {
                audioManager.PulseSilenceDread(0.25f + fadeInDur + holdDur + fadeOutDur, 0.35f);
            }

            // Let frame-0 init settle before starting the fade-in timer.
            yield return null;

            float settle = 0f;
            while (settle < 0.20f)
            {
                settle += Mathf.Min(Time.deltaTime, 0.05f);
                yield return null;
            }

            float elapsed = 0f;
            while (elapsed < fadeInDur)
            {
                elapsed += Mathf.Min(Time.deltaTime, 0.05f);
                studioLogoGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeInDur));
                yield return null;
            }
            studioLogoGroup.alpha = 1f;

            float holdElapsed = 0f;
            while (holdElapsed < holdDur)
            {
                holdElapsed += Mathf.Min(Time.deltaTime, 0.05f);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < fadeOutDur)
            {
                elapsed += Mathf.Min(Time.deltaTime, 0.05f);
                studioLogoGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeOutDur));
                yield return null;
            }
            studioLogoGroup.alpha = 0f;
            studioLogoRoot.SetActive(false);

            float pauseElapsed = 0f;
            while (pauseElapsed < postPause)
            {
                pauseElapsed += Mathf.Min(Time.deltaTime, 0.05f);
                yield return null;
            }
        }

        private void EnsureStudioLogoUIReady()
        {
            if (studioLogoRoot != null)
                return;

            BuildTransitionOverlayUI();
            if (blackFadeGroup == null)
                return;

            Texture2D logoTex = studioLogoTexture != null
                ? studioLogoTexture
                : Resources.Load<Texture2D>("UI/KENOMA");

            if (logoTex == null)
            {
                Debug.LogWarning("[DayManager] Texture2D da logo do estúdio não encontrada em Resources/UI/KENOMA.");
                return;
            }

            studioLogoRoot = new GameObject("StudioLogo_Container");
            studioLogoRoot.transform.SetParent(blackFadeGroup.transform, false);
            RectTransform rootRect = studioLogoRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            studioLogoGroup = studioLogoRoot.AddComponent<CanvasGroup>();
            studioLogoGroup.alpha = 0f;
            studioLogoGroup.blocksRaycasts = false;
            studioLogoGroup.interactable = false;

            // 56% vertical band (80% reduced by 30%: 22% black top, 22% black bottom)
            const float logoHeightFraction = 0.80f * 0.70f;
            float verticalMargin = (1f - logoHeightFraction) * 0.5f;

            GameObject bandObj = new GameObject("StudioLogo_VerticalBand");
            bandObj.transform.SetParent(studioLogoRoot.transform, false);
            RectTransform bandRect = bandObj.AddComponent<RectTransform>();
            bandRect.anchorMin = new Vector2(0f, verticalMargin);
            bandRect.anchorMax = new Vector2(1f, 1f - verticalMargin);
            bandRect.pivot = new Vector2(0.5f, 0.5f);
            bandRect.offsetMin = Vector2.zero;
            bandRect.offsetMax = Vector2.zero;

            // Centered 1:1 square inside the 56% vertical band (proportional black margins on left/right)
            GameObject logoObj = new GameObject("StudioLogo_Image");
            logoObj.transform.SetParent(bandObj.transform, false);
            RawImage logoImg = logoObj.AddComponent<RawImage>();
            logoImg.texture = logoTex;
            logoImg.color = Color.white;
            logoImg.raycastTarget = false;

            RectTransform logoRect = logoImg.rectTransform;
            logoRect.anchorMin = Vector2.zero;
            logoRect.anchorMax = Vector2.one;
            logoRect.pivot = new Vector2(0.5f, 0.5f);
            logoRect.offsetMin = Vector2.zero;
            logoRect.offsetMax = Vector2.zero;

            AspectRatioFitter fitter = logoObj.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = logoTex.height > 0 ? (float)logoTex.width / logoTex.height : 1f;

            studioLogoRoot.SetActive(false);
        }

        public void ConfigureStudioLogoTexture(Texture2D logoTexture)
        {
            studioLogoTexture = logoTexture;
        }

        public void ConfigureManagerReferences(
            GameObject casa,
            GameObject p1,
            GameObject p2,
            GameObject p3,
            GameObject qFilhas,
            Transform sp1,
            Transform spSofaSit,
            Transform sp2Sofa,
            Transform sp3,
            Transform sp4Filhas,
            PlayerController pl,
            SanityEffects sanity,
            TVController tv,
            ObjectiveHUD hud,
            Canal420AudioManager audioMgr,
            DoorInteractable offDoor,
            DoorInteractable lockedDoor,
            Light mainLight,
            Light[] roomLights,
            Light day3CircuitLight,
            GameObject margaretObj)
        {
            UnsubscribeDoorEvents();

            casaBase = casa;
            propsDia1 = p1;
            propsDia2 = p2;
            propsDia3 = p3;
            quartoFilhas = qFilhas;

            spawnDia1 = sp1;
            spawnSofaSentado = spSofaSit;
            spawnDia2Sofa = sp2Sofa;
            spawnDia3 = sp3;
            spawnDia4QuartoFilhas = sp4Filhas;

            player = pl;
            sanityEffects = sanity;
            tvController = tv;
            objectiveHUD = hud;
            audioManager = audioMgr;
            officeDoor = offDoor;
            corridorLockedDoor = lockedDoor;
            houseMainLight = mainLight;
            houseInteriorLights = roomLights;
            day3RestoredCircuitLight = day3CircuitLight;
            margaretJumpscareObject = margaretObj;

            day1RequiredTaskIds = new List<string>
            {
                "lavar_rosto",
                "checar_secretaria",
                "olhar_papeis",
                "checar_calendario"
            };
            requireDay1TasksBeforeTV = true;
            day2EventsNeededForTV = 5;

            if (Application.isPlaying && isActiveAndEnabled)
            {
                SubscribeDoorEvents();
            }
        }

        public void ConfigureExtendedLightingReferences(
            Light[] secondaryLights,
            Light[] architecturalFills,
            ReflectionProbe[] reflectionProbes)
        {
            secondaryMotivatedLights = secondaryLights;
            architecturalFillLights = architecturalFills;
            interiorReflectionProbes = reflectionProbes;
        }

        public void ConfigureSofaReferences(Transform sofaRoot, Transform standUpPoint)
        {
            sofaRootTransform = sofaRoot;
            spawnSofaLevantar = standUpPoint;
            cachedSofaColliders = null;
        }

        public void ConfigureEnvironmentalLoreReferences(
            InspectableObject stoveTop,
            InspectableObject ovenPlate,
            InspectableObject vcr,
            InspectableObject vhsNatal93,
            InspectableObject vhsAniv94,
            InspectableObject vhsNaoApagar94,
            InspectableObject fridgeNotes,
            InspectableObject mantleClock)
        {
            stoveTopInspectable = stoveTop;
            ovenPlateInspectable = ovenPlate;
            vcrInspectable = vcr;
            vhsNatal93Inspectable = vhsNatal93;
            vhsAniv94Inspectable = vhsAniv94;
            vhsNaoApagar94Inspectable = vhsNaoApagar94;
            fridgeNotesInspectable = fridgeNotes;
            mantleClockInspectable = mantleClock;
        }

        public void ConfigureDaughtersRoomReferences(
            InspectableObject bed1,
            InspectableObject bed2,
            InspectableObject doll,
            InspectableObject wallDrawing,
            InspectableObject musicBox,
            Transform boardedWindow)
        {
            daughtersBed1Inspectable = bed1;
            daughtersBed2Inspectable = bed2;
            daughtersDollInspectable = doll;
            daughtersWallDrawingInspectable = wallDrawing;
            daughtersMusicBoxInspectable = musicBox;
            daughtersBoardedWindowTarget = boardedWindow;
        }

        private static InspectableObject EnsureRuntimeSpot(
            Transform parent,
            string spotName,
            Vector3 localPos,
            Vector3 boxSize)
        {
            if (parent == null) return null;
            Transform existing = parent.Find(spotName);
            if (existing != null && existing.TryGetComponent<InspectableObject>(out InspectableObject existingInsp))
            {
                return existingInsp;
            }

            GameObject spotObj = new GameObject(spotName);
            spotObj.transform.SetParent(parent, false);
            spotObj.transform.localPosition = localPos;
            spotObj.transform.localRotation = Quaternion.identity;
            spotObj.transform.localScale = Vector3.one;

            BoxCollider col = spotObj.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = boxSize;
            col.isTrigger = false;

            return spotObj.AddComponent<InspectableObject>();
        }

        private void EnsureEnvironmentalLoreInspectables()
        {
            if (casaBase == null) return;
            Transform baseRoot = casaBase.transform;

            if (stoveTopInspectable == null)
            {
                Transform t = FindDescendant(baseRoot, "Fogao_Interagir");
                if (t != null) stoveTopInspectable = t.GetComponent<InspectableObject>();
            }
            if (ovenPlateInspectable == null)
            {
                Transform t = FindDescendant(baseRoot, "Prato_Tampado_Forno");
                if (t != null) ovenPlateInspectable = t.GetComponent<InspectableObject>();
            }
            if (fridgeNotesInspectable == null)
            {
                Transform t = FindDescendant(baseRoot, "Geladeira_Bilhetes_Interagir");
                if (t != null) fridgeNotesInspectable = t.GetComponent<InspectableObject>();
            }

            Transform rackTr = FindDescendant(baseRoot, "Rack_TV");
            if (rackTr != null)
            {
                if (vcrInspectable == null)
                {
                    Transform t = rackTr.Find("VCR_Interagir") ?? rackTr.Find("VCR_Interagir_Runtime");
                    if (t != null) vcrInspectable = t.GetComponent<InspectableObject>();
                    else if (Application.isPlaying)
                    {
                        vcrInspectable = EnsureRuntimeSpot(rackTr, "VCR_Interagir_Runtime", new Vector3(-0.07f, 0.36f, 0.05f), new Vector3(0.44f, 0.11f, 0.34f));
                    }
                }
                if (vhsNatal93Inspectable == null)
                {
                    Transform t = rackTr.Find("VHS_Natal93_Interagir") ?? rackTr.Find("VHS_Natal93_Interagir_Runtime");
                    if (t != null) vhsNatal93Inspectable = t.GetComponent<InspectableObject>();
                    else if (Application.isPlaying)
                    {
                        Transform fita0 = rackTr.Find("Fita_VHS_0");
                        Vector3 p = fita0 != null ? fita0.localPosition : new Vector3(-0.16f, 0.0925f, 0.05f);
                        vhsNatal93Inspectable = EnsureRuntimeSpot(rackTr, "VHS_Natal93_Interagir_Runtime", p, new Vector3(0.20f, 0.022f, 0.13f));
                    }
                }
                if (vhsAniv94Inspectable == null)
                {
                    Transform t = rackTr.Find("VHS_AnivMeninas94_Interagir") ?? rackTr.Find("VHS_AnivMeninas94_Interagir_Runtime");
                    if (t != null) vhsAniv94Inspectable = t.GetComponent<InspectableObject>();
                    else if (Application.isPlaying)
                    {
                        Transform fita1 = rackTr.Find("Fita_VHS_1");
                        Vector3 p = fita1 != null ? fita1.localPosition : new Vector3(-0.15f, 0.1175f, 0.05f);
                        vhsAniv94Inspectable = EnsureRuntimeSpot(rackTr, "VHS_AnivMeninas94_Interagir_Runtime", p, new Vector3(0.20f, 0.022f, 0.13f));
                    }
                }
                if (vhsNaoApagar94Inspectable == null)
                {
                    Transform t = rackTr.Find("VHS_NaoApagar94_Interagir") ?? rackTr.Find("VHS_NaoApagar94_Interagir_Runtime");
                    if (t != null) vhsNaoApagar94Inspectable = t.GetComponent<InspectableObject>();
                    else if (Application.isPlaying)
                    {
                        Transform fita2 = rackTr.Find("Fita_VHS_2");
                        Vector3 p = fita2 != null ? fita2.localPosition : new Vector3(-0.14f, 0.1425f, 0.05f);
                        vhsNaoApagar94Inspectable = EnsureRuntimeSpot(rackTr, "VHS_NaoApagar94_Interagir_Runtime", p, new Vector3(0.20f, 0.024f, 0.13f));
                    }
                }
            }

            if (mantleClockInspectable == null)
            {
                Transform clockSpot = FindDescendant(baseRoot, "Relogio_Estante_Interagir");
                if (clockSpot != null)
                {
                    mantleClockInspectable = clockSpot.GetComponent<InspectableObject>();
                }
                else
                {
                    Transform clockTr = FindDescendantChild(baseRoot, "Estante_Sala", "Relogio_Estante_Parado");
                    if (clockTr != null)
                    {
                        mantleClockInspectable = clockTr.GetComponent<InspectableObject>();
                        if (mantleClockInspectable == null && Application.isPlaying)
                        {
                            if (!clockTr.TryGetComponent<BoxCollider>(out _))
                            {
                                BoxCollider clockCol = clockTr.gameObject.AddComponent<BoxCollider>();
                                clockCol.center = new Vector3(0f, 0.085f, 0f);
                                clockCol.size = new Vector3(0.18f, 0.17f, 0.11f);
                                clockCol.isTrigger = false;
                            }
                            mantleClockInspectable = clockTr.gameObject.AddComponent<InspectableObject>();
                        }
                    }
                }
            }

            if (Application.isPlaying && mantleClockInspectable != null)
            {
                Transform shelfSpot = FindDescendant(baseRoot, "Estante_Sala_Interagir");
                if (shelfSpot != null && shelfSpot.TryGetComponent<BoxCollider>(out BoxCollider shelfCol) && shelfCol.size.y > 1.70f)
                {
                    shelfSpot.localPosition = new Vector3(shelfSpot.localPosition.x, 0.83f, shelfSpot.localPosition.z);
                    shelfCol.size = new Vector3(shelfCol.size.x, 1.66f, shelfCol.size.z);
                }
            }
        }

        private void CacheVhsNaoApagarVisuals()
        {
            cachedVhsNaoApagarVisualRoot = null;
            cachedVhsNaoApagarExtraVisuals.Clear();
            if (casaBase == null) return;

            Transform rackTr = FindDescendant(casaBase.transform, "Rack_TV");
            if (rackTr == null) return;

            Transform grp = rackTr.Find("Fita_VHS_2_Grp");
            if (grp != null)
            {
                cachedVhsNaoApagarVisualRoot = grp.gameObject;
                return;
            }

            string[] partNames = { "Fita_VHS_2", "Janela_Rolos_VHS_2", "Lombada_VHS_2", "Impressao_Lombada_VHS_2" };
            for (int i = 0; i < partNames.Length; i++)
            {
                Transform pt = rackTr.Find(partNames[i]);
                if (pt != null) cachedVhsNaoApagarExtraVisuals.Add(pt.gameObject);
            }
        }

        private void SetVhsNaoApagarVisualsVisible(bool visible)
        {
            if (cachedVhsNaoApagarVisualRoot == null && cachedVhsNaoApagarExtraVisuals.Count == 0)
            {
                CacheVhsNaoApagarVisuals();
            }

            if (cachedVhsNaoApagarVisualRoot != null)
            {
                cachedVhsNaoApagarVisualRoot.SetActive(visible);
            }
            for (int i = 0; i < cachedVhsNaoApagarExtraVisuals.Count; i++)
            {
                if (cachedVhsNaoApagarExtraVisuals[i] != null)
                {
                    cachedVhsNaoApagarExtraVisuals[i].SetActive(visible);
                }
            }
        }

        private void RestoreVhsNaoApagarVisualsIfNeeded()
        {
            SetVhsNaoApagarVisualsVisible(true);
        }

        private void SyncKitchenOvenForDay(GameDay day)
        {
            EnsureEnvironmentalLoreInspectables();
            bool readMargaretNote = day == GameDay.Day3 && completedDay3Clues.Contains("bilhete_margaret_dia3_opc");

            if (ovenPlateInspectable != null)
            {
                if (readMargaretNote)
                {
                    ovenPlateInspectable.ConfigureTask(
                        id: "prato_forno_opc",
                        prompt: "Olhar o prato guardado no forno",
                        subtitle: "Ela realmente deixou o jantar... tá intocado desde setembro.",
                        repeatSubtitle: "Secou no prato faz mais de um ano.",
                        linear: false,
                        sound: FoleySoundId.GlassInspect
                    );
                }
                else if (day == GameDay.Day3)
                {
                    ovenPlateInspectable.ConfigureTask(
                        id: "prato_forno_opc",
                        prompt: "Olhar o prato no forno",
                        subtitle: "Comida tampada no forno desligado... faz tempo que tá aqui.",
                        repeatSubtitle: "Tá frio.",
                        linear: false,
                        sound: FoleySoundId.GlassInspect
                    );
                }
                else
                {
                    ovenPlateInspectable.ConfigureTask(
                        id: "prato_forno_opc",
                        prompt: "Olhar o prato no forno",
                        subtitle: "Um prato fundo tampado... nem lembro quando guardei comida aqui.",
                        repeatSubtitle: "Tá gelado.",
                        linear: false,
                        sound: FoleySoundId.GlassInspect
                    );
                }
                ovenPlateInspectable.SetInteractableState(day != GameDay.Day4_Prelude, resetUsedState: true);
            }

            if (stoveTopInspectable != null)
            {
                if (ovenPlateInspectable == null && readMargaretNote)
                {
                    stoveTopInspectable.ConfigureTask(
                        id: "fogao_opc",
                        prompt: "Olhar o prato guardado no forno",
                        subtitle: "Ela realmente deixou o jantar... tá intocado desde setembro.",
                        repeatSubtitle: "Secou no prato faz mais de um ano.",
                        linear: false,
                        sound: FoleySoundId.GlassInspect
                    );
                }
                else
                {
                    stoveTopInspectable.ConfigureTask(
                        id: "fogao_opc",
                        prompt: "Olhar o fogão",
                        subtitle: "Só tenho usado uma boca pra esquentar água do café.",
                        repeatSubtitle: "Tá frio.",
                        linear: false,
                        sound: FoleySoundId.MetalInspect
                    );
                }
                stoveTopInspectable.SetInteractableState(day != GameDay.Day4_Prelude, resetUsedState: readMargaretNote);
            }
        }

        private void SyncRackVcrAndTapesForDay(GameDay day)
        {
            EnsureEnvironmentalLoreInspectables();
            bool activeDays = day != GameDay.Day4_Prelude;

            if (vhsNatal93Inspectable != null)
            {
                vhsNatal93Inspectable.ConfigureTask(
                    id: "vhs_natal_93_opc",
                    prompt: "Olhar VHS: Natal 93 - Praia",
                    subtitle: "Dezembro de noventa e três... a gente passou o dia inteiro na Praia Grande.",
                    repeatSubtitle: "A caixa ainda tem areia seca.",
                    linear: false,
                    sound: FoleySoundId.GenericTouch
                );
                vhsNatal93Inspectable.SetInteractableState(activeDays, resetUsedState: true);
            }

            if (vhsAniv94Inspectable != null)
            {
                vhsAniv94Inspectable.ConfigureTask(
                    id: "vhs_aniv_94_opc",
                    prompt: "Olhar VHS: Aniv. Meninas 94",
                    subtitle: "Festa de seis e oito anos... a fita tá sem a tampa protetora.",
                    repeatSubtitle: "Não vou assistir isso agora.",
                    linear: false,
                    sound: FoleySoundId.GenericTouch
                );
                vhsAniv94Inspectable.SetInteractableState(activeDays, resetUsedState: true);
            }

            if (vhsNaoApagar94Inspectable != null)
            {
                if (day == GameDay.Day2 && !hasPickedNaoApagarVhsDay2)
                {
                    vhsNaoApagar94Inspectable.ConfigurePickup(
                        id: "vhs_nao_apagar_94_opc",
                        itemToGrant: "",
                        prompt: "Pegar VHS: Não Apagar / 94",
                        subtitle: "Tá rabiscada de caneta: 'NÃO APAGAR / 94'. O vídeo ali em cima ainda tá ligado...",
                        meshToHide: cachedVhsNaoApagarVisualRoot,
                        sound: FoleySoundId.GenericTouch,
                        linear: false
                    );
                    vhsNaoApagar94Inspectable.SetInteractableState(true, resetUsedState: true);
                }
                else
                {
                    vhsNaoApagar94Inspectable.ConfigureTask(
                        id: "vhs_nao_apagar_94_opc",
                        prompt: "Olhar VHS: Não Apagar / 94",
                        subtitle: "Tem uma etiqueta rabiscada: 'NÃO APAGAR / 94'. Nem lembro o que gravei aqui.",
                        repeatSubtitle: "Melhor deixar aí.",
                        linear: false,
                        sound: FoleySoundId.GenericTouch
                    );
                    vhsNaoApagar94Inspectable.SetInteractableState(activeDays && !(day == GameDay.Day2 && hasPickedNaoApagarVhsDay2), resetUsedState: true);
                }
            }

            RefreshRackVcrInspectableState(day);
        }

        private void RefreshRackVcrInspectableState(GameDay day)
        {
            if (vcrInspectable == null) return;
            bool activeDays = day != GameDay.Day4_Prelude;

            if (day == GameDay.Day3)
            {
                vcrInspectable.ConfigureTask(
                    id: "vcr_visor_opc",
                    prompt: "Olhar o videocassete",
                    subtitle: "Sem luz. O visor do videocassete tá apagado.",
                    repeatSubtitle: "Nada no visor.",
                    linear: false,
                    sound: FoleySoundId.GenericTouch
                );
            }
            else if (day == GameDay.Day2 && hasTriggeredVcrTapeTearDay2)
            {
                vcrInspectable.ConfigureTask(
                    id: "vcr_visor_opc",
                    prompt: "Olhar o videocassete",
                    subtitle: "A fita enroscou na cabeça do vídeo... não entra mais.",
                    repeatSubtitle: "A tampa da boca tá emperrada.",
                    linear: false,
                    sound: FoleySoundId.DrawerLocked
                );
            }
            else if (day == GameDay.Day2 && hasPickedNaoApagarVhsDay2)
            {
                vcrInspectable.ConfigureTask(
                    id: "vcr_visor_opc",
                    prompt: "Colocar fita 'NÃO APAGAR / 94' no VCR",
                    subtitle: "",
                    repeatSubtitle: "A fita não entra mais.",
                    linear: false,
                    sound: FoleySoundId.TVChannelClick
                );
            }
            else if (day == GameDay.Day2)
            {
                vcrInspectable.ConfigureTask(
                    id: "vcr_visor_opc",
                    prompt: "Olhar o videocassete",
                    subtitle: "O visor do vídeo tá aceso... tem umas fitas ali embaixo no rack.",
                    repeatSubtitle: "O relógio do vídeo fica só piscando.",
                    linear: false,
                    sound: FoleySoundId.GenericTouch
                );
            }
            else
            {
                vcrInspectable.ConfigureTask(
                    id: "vcr_visor_opc",
                    prompt: "Olhar o videocassete",
                    subtitle: "O videocassete tá em standby. Faz tempo que não gravo nada.",
                    repeatSubtitle: "Só o visor verde em espera.",
                    linear: false,
                    sound: FoleySoundId.GenericTouch
                );
            }

            vcrInspectable.SetInteractableState(activeDays, resetUsedState: true);
        }

        private IEnumerator RunDay2VcrMangledTapeTearRoutine()
        {
            if (audioManager != null)
            {
                Vector3 vcrPos = vcrInspectable != null ? vcrInspectable.transform.position : new Vector3(-0.91f, 0.36f, -5.45f);
                audioManager.PlayFoley3DPanned(FoleySoundId.TVChannelClick, vcrPos, 0.85f, 0.8f, 10f, 0.94f);
                audioManager.PlayFoley3DPanned(FoleySoundId.CassetteTapeHauntD2, vcrPos, 0.65f, 0.8f, 10f, 1.24f);
                audioManager.PlayFoley3DPanned(FoleySoundId.FuseClackSpark, vcrPos, 0.78f, 0.8f, 10f, 0.88f);
                audioManager.PlaySubliminalCue(FoleySoundId.TVSubliminalBurst, 0.72f, 0f);
            }

            HorrorScreenOverlay.EnsureExists()?.TriggerSubliminalFlash(SubliminalType.Date1009, 0.115f, 0.42f);
            if (sanityEffects != null)
            {
                sanityEffects.TriggerHallucinationSpike(0.56f, 0.75f, allowSubliminalFlash: false);
            }

            Renderer screenRenderer = null;
            ProceduralCRTFeed crtFeed = null;
            Light tvGlow = null;
            Material screenMat = null;

            if (tvController != null)
            {
                Transform telaTr = tvController.transform.Find("Tela_TV");
                if (telaTr != null)
                {
                    screenRenderer = telaTr.GetComponent<Renderer>();
                    crtFeed = telaTr.GetComponent<ProceduralCRTFeed>();
                }
                if (crtFeed == null) crtFeed = tvController.GetComponentInChildren<ProceduralCRTFeed>(true);
                Transform lightTr = tvController.transform.Find("Spot_Light_TV");
                if (lightTr != null) tvGlow = lightTr.GetComponent<Light>();
                if (tvGlow == null) tvGlow = tvController.GetComponentInChildren<Light>(true);
                if (screenRenderer != null) screenMat = screenRenderer.material;
            }

            try
            {
                if (crtFeed != null)
                {
                    crtFeed.TriggerShockFrame(0.36f, residualOnly: false);
                }
                if (screenMat != null && (tvController == null || !tvController.IsCutsceneActive))
                {
                    screenMat.EnableKeyword("_EMISSION");
                    if (screenMat.HasProperty(PropEmissionColor))
                    {
                        screenMat.SetColor(PropEmissionColor, new Color(0.78f, 0.84f, 0.92f));
                    }
                }
                if (tvGlow != null && (tvController == null || !tvController.IsCutsceneActive))
                {
                    tvGlow.enabled = true;
                    tvGlow.color = new Color(0.78f, 0.84f, 0.92f);
                    tvGlow.intensity = 1.65f;
                }

                yield return new WaitForSeconds(0.36f);
            }
            finally
            {
                if (tvController == null || (!tvController.IsCutsceneActive && !tvController.IsDay2NewsActive))
                {
                    if (screenMat != null && screenMat.HasProperty(PropEmissionColor))
                    {
                        screenMat.SetColor(PropEmissionColor, Color.black);
                    }
                    if (tvGlow != null)
                    {
                        tvGlow.intensity = 0f;
                        tvGlow.enabled = false;
                    }
                }
                vcrStaticTearCoroutine = null;
            }

            if (currentDay == GameDay.Day2 && !isTransitioning)
            {
                if (InteractionSystem.Instance != null)
                {
                    InteractionSystem.Instance.ShowSubtitle(
                        "A fita tá toda mascada... só deu um flash de estática com '10/09/94' antes de cuspir pra fora.",
                        5.8f);
                }
                DocumentJournalUI.Instance?.RecordClue(
                    "vhs_nao_apagar_94",
                    "Fita VHS (NÃO APAGAR / 94) — 10/09/94",
                    "Fita mascada ejetada pelo videocassete após flash de estática com '10/09/94'.");
            }
        }

        private void SyncFridgeNotesDocument()
        {
            EnsureEnvironmentalLoreInspectables();
            if (fridgeNotesInspectable == null) return;

            fridgeNotesInspectable.ConfigureDocument(
                id: "geladeira_bilhetes_opc",
                prompt: "Ler os papéis na geladeira",
                docTitle: "PAPÉIS NA PORTA DA GELADEIRA",
                docBody:
                    "LISTA DA SEMANA\n" +
                    "- Leite\n" +
                    "- Maçã\n" +
                    "- Sabonete inf.\n" +
                    "- Pão de forma\n" +
                    "- Café\n\n" +
                    "------------------------------\n" +
                    "AVISO DE DÉBITO — CONTA LUZ / ÁGUA\n" +
                    "SITUAÇÃO: VENCIDA\n" +
                    "Rua das Acácias, 420 — Santos/SP",
                afterReadThought: "Um monte de conta vencida... e a lista de mercado dela no ímã. Nunca tirei.",
                repeatThought: "A tinta já tá quase apagando.",
                linear: false,
                style: DocumentStyle.HandwrittenNote,
                extraSound: FoleySoundId.PaperRustle
            );
            fridgeNotesInspectable.SetInteractableState(currentDay != GameDay.Day4_Prelude, resetUsedState: true);
        }

        private void SyncMantleClockInspectable(GameDay day)
        {
            EnsureEnvironmentalLoreInspectables();
            if (mantleClockInspectable == null) return;

            if (day == GameDay.Day3)
            {
                mantleClockInspectable.ConfigureTask(
                    id: "relogio_estante_parado_opc",
                    prompt: "Olhar o relógio parado",
                    subtitle: "Parado em vinte e três e quarenta... dezoito segundos. Dois minutos antes daquele plantão.",
                    repeatSubtitle: "Onze e quarenta. Dois minutos antes das onze e quarenta e dois.",
                    linear: false,
                    sound: FoleySoundId.MetalInspect
                );
            }
            else if (day == GameDay.Day2)
            {
                mantleClockInspectable.ConfigureTask(
                    id: "relogio_estante_parado_opc",
                    prompt: "Olhar o relógio parado",
                    subtitle: "Parado em onze e quarenta e dezoito segundos. A pilha deve ter acabado faz tempo.",
                    repeatSubtitle: "Os ponteiros não saem das onze e quarenta.",
                    linear: false,
                    sound: FoleySoundId.MetalInspect
                );
            }
            else
            {
                mantleClockInspectable.ConfigureTask(
                    id: "relogio_estante_parado_opc",
                    prompt: "Olhar o relógio parado",
                    subtitle: "Parado em vinte e três e quarenta... faz tempo que eu não dou corda nisso.",
                    repeatSubtitle: "Os ponteiros não saem das onze e quarenta.",
                    linear: false,
                    sound: FoleySoundId.MetalInspect
                );
            }
            mantleClockInspectable.SetInteractableState(day != GameDay.Day4_Prelude, resetUsedState: true);
        }

        private void EnsureDaughtersRoomInteractables()
        {
            if (quartoFilhas == null) return;
            Transform qRoot = quartoFilhas.transform;

            if (daughtersBed1Inspectable == null)
            {
                Transform tr = FindDescendant(qRoot, "Cama_Filha_1");
                if (tr != null) daughtersBed1Inspectable = tr.GetComponent<InspectableObject>() ?? (Application.isPlaying ? tr.gameObject.AddComponent<InspectableObject>() : null);
            }
            if (daughtersBed2Inspectable == null)
            {
                Transform tr = FindDescendant(qRoot, "Cama_Filha_2");
                if (tr != null) daughtersBed2Inspectable = tr.GetComponent<InspectableObject>() ?? (Application.isPlaying ? tr.gameObject.AddComponent<InspectableObject>() : null);
            }
            if (daughtersDollInspectable == null)
            {
                Transform tr = FindDescendant(qRoot, "Boneca_Greybox");
                if (tr != null)
                {
                    if (Application.isPlaying && tr.GetComponentInChildren<Collider>(true) == null)
                    {
                        BoxCollider col = tr.gameObject.AddComponent<BoxCollider>();
                        col.center = new Vector3(0f, 0.07f, 0f);
                        col.size = new Vector3(0.18f, 0.16f, 0.18f);
                        col.isTrigger = false;
                    }
                    daughtersDollInspectable = tr.GetComponent<InspectableObject>() ?? (Application.isPlaying ? tr.gameObject.AddComponent<InspectableObject>() : null);
                }
            }
            if (daughtersWallDrawingInspectable == null)
            {
                Transform tr = FindDescendant(qRoot, "Desenho_Parede_2");
                if (tr != null)
                {
                    if (Application.isPlaying && tr.GetComponentInChildren<Collider>(true) == null)
                    {
                        BoxCollider col = tr.gameObject.AddComponent<BoxCollider>();
                        col.center = new Vector3(0f, 0f, -0.005f);
                        col.size = new Vector3(0.30f, 0.24f, 0.06f);
                        col.isTrigger = false;
                    }
                    daughtersWallDrawingInspectable = tr.GetComponent<InspectableObject>() ?? (Application.isPlaying ? tr.gameObject.AddComponent<InspectableObject>() : null);
                }
            }
            if (daughtersMusicBoxInspectable == null)
            {
                Transform tr = FindDescendant(qRoot, "Caixinha_Musica_Infantil");
                if (tr != null)
                {
                    if (Application.isPlaying && tr.GetComponentInChildren<Collider>(true) == null)
                    {
                        BoxCollider col = tr.gameObject.AddComponent<BoxCollider>();
                        col.center = new Vector3(0f, 0.04f, 0f);
                        col.size = new Vector3(0.20f, 0.12f, 0.16f);
                        col.isTrigger = false;
                    }
                    daughtersMusicBoxInspectable = tr.GetComponent<InspectableObject>() ?? (Application.isPlaying ? tr.gameObject.AddComponent<InspectableObject>() : null);
                }
            }
            if (daughtersBoardedWindowTarget == null)
            {
                daughtersBoardedWindowTarget = FindDescendant(qRoot, "Janela_Lacrada_Tabuas");
            }

            daughtersBed1Inspectable?.ConfigureTask(
                id: "qf_cama_filha_1",
                prompt: "Olhar a cama de cima",
                subtitle: "A coberta ainda tá dobrada no pé da cama...",
                repeatSubtitle: "Fria.",
                linear: false,
                sound: FoleySoundId.ClothInspect
            );
            daughtersBed2Inspectable?.ConfigureTask(
                id: "qf_cama_filha_2",
                prompt: "Olhar a outra cama",
                subtitle: "Os dois travesseiros ainda têm a marca da cabeça.",
                repeatSubtitle: "Ninguém desfez essas camas.",
                linear: false,
                sound: FoleySoundId.ClothInspect
            );
            daughtersDollInspectable?.ConfigureTask(
                id: "qf_boneca_mesa",
                prompt: "Olhar a boneca de pano",
                subtitle: "Ela largou aqui na mesinha...",
                repeatSubtitle: "Os olhos de costura.",
                linear: false,
                sound: FoleySoundId.ClothInspect
            );
            daughtersWallDrawingInspectable?.ConfigureTask(
                id: "qf_desenho_parede_2",
                prompt: "Olhar o desenho na parede",
                subtitle: "Quatro bonecos de palito... e uma porta fechada no canto.",
                repeatSubtitle: "Giz de cera na parede.",
                linear: false,
                sound: FoleySoundId.PaperRustle
            );
            daughtersMusicBoxInspectable?.ConfigureTask(
                id: "qf_caixinha_musica",
                prompt: "Dar corda na caixinha de música",
                subtitle: "A corda ainda tá presa no meio...",
                repeatSubtitle: "Continua girando devagar.",
                linear: false,
                sound: FoleySoundId.None
            );
        }

        private void SetDaughtersRoomInteractablesEnabled(bool enabledState)
        {
            InspectableObject[] props =
            {
                daughtersBed1Inspectable,
                daughtersBed2Inspectable,
                daughtersDollInspectable,
                daughtersWallDrawingInspectable,
                daughtersMusicBoxInspectable
            };

            for (int i = 0; i < props.Length; i++)
            {
                if (props[i] != null)
                {
                    props[i].SetInteractableState(enabledState, resetUsedState: enabledState);
                }
            }
        }

        private void HandleDaughtersRoomClimaxPropInspected(string normalizedId)
        {
            bool alreadyPlayed = daughtersRoomVisit.MusicBoxPlayed;
            daughtersRoomVisit.Inspect(normalizedId);
            if (!alreadyPlayed && daughtersRoomVisit.MusicBoxPlayed && audioManager != null)
            {
                Vector3 musicBoxPos = daughtersMusicBoxInspectable != null
                    ? daughtersMusicBoxInspectable.transform.position
                    : new Vector3(3.54f, 0.77f, 0.82f);
                audioManager.PlayMusicBoxLullaby(musicBoxPos, 0.95f);
            }
        }

        public void SetSofaCollisionEnabled(bool enabledState)
        {
            if (sofaRootTransform == null)
            {
                SofaTVProxy proxy = FindAnyObjectByType<SofaTVProxy>(FindObjectsInactive.Include);
                if (proxy != null) sofaRootTransform = proxy.transform;
            }

            if (sofaRootTransform == null)
                return;

            if (cachedSofaColliders == null || cachedSofaColliders.Length == 0)
            {
                cachedSofaColliders = sofaRootTransform.GetComponentsInChildren<Collider>(true);
            }

            for (int i = 0; i < cachedSofaColliders.Length; i++)
            {
                if (cachedSofaColliders[i] != null)
                {
                    cachedSofaColliders[i].enabled = enabledState;
                }
            }
        }

        public Vector3 GetSofaStandUpWorldPosition()
        {
            if (spawnSofaLevantar != null)
                return spawnSofaLevantar.position;

            if (spawnSofaSentado != null)
                return spawnSofaSentado.position + spawnSofaSentado.forward * 0.78f;

            return new Vector3(-0.84f, 0.02f, -2.92f);
        }

        [ContextMenu("Debug: Pular para Dia 1 (Burnout)")]
        private void DebugGoDay1() => TransitionToDay(GameDay.Day1, forceImmediateOverride: true, instantCut: false);

        [ContextMenu("Debug: Pular para Dia 2 (Depressoras + Notícia 94)")]
        private void DebugGoDay2() => TransitionToDay(GameDay.Day2, forceImmediateOverride: true, instantCut: false);

        [ContextMenu("Debug: Pular para Dia 3 (Perturbadoras + Cofre 1009)")]
        private void DebugGoDay3() => TransitionToDay(GameDay.Day3, forceImmediateOverride: true, instantCut: false);

        [ContextMenu("Debug: Pular para Dia 4 (Prelúdio Quarto das Filhas)")]
        private void DebugGoDay4() => TransitionToDay(GameDay.Day4_Prelude, forceImmediateOverride: true, instantCut: true);
    }
}
