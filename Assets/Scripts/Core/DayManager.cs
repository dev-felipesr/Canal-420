using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Canal420.Audio;
using Canal420.Core.Campaign;
using Canal420.Core.Persistence;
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
        public static DayManager Instance { get; internal set; }

        [Header("Estado Inicial")]
        [SerializeField] private GameDay startingDay = GameDay.Day1;
        [SerializeField] private bool showOpeningTitleOnStart = true;

        [Header("Logo do Estúdio (Introdução)")]
        [SerializeField] private bool showStudioLogoOnStart = true;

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
        [SerializeField] private InteriorLightingController lightingController;
        [SerializeField] private Day3ConditionController conditionController;
        [SerializeField] private DayTransitionOverlay transitionOverlay;
        [SerializeField] private CampaignCatalogSO campaignCatalog;
        [SerializeField] private InputActionAsset inputActions;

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
        private int activeCampaignDayNumber = 1;
        private GameObject activeDynamicDayPropsInstance;
        private SaveSlotData pendingContinueSlot;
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

        private float daughtersRoomTrapScale = 0f;
        public const float DayOneProbeIntensity = InteriorLightingController.DayOneProbeIntensity;
        public static readonly Color DayOneSky = InteriorLightingController.DayOneSky;
        public static readonly Color DayOneEquator = InteriorLightingController.DayOneEquator;
        public static readonly Color DayOneGround = InteriorLightingController.DayOneGround;
        public static readonly Color DayOneFog = InteriorLightingController.DayOneFog;
        public const float DayOneFogDensity = InteriorLightingController.DayOneFogDensity;
        public const float DayOneSpill = InteriorLightingController.DayOneSpill;

        private PsychologicalHorrorDirector horrorDirector;
        private MirrorHauntController mirrorHaunt;
        private FaucetWaterController cachedBathroomFaucet;
        private SofaTVProxy cachedSofaProxy;
        private FlashlightController flashlightController;
        private InspectableObject cachedFrontDoorInspectable;
        private GameObject cachedKitchenDrawerFlashlightVisual;
        private readonly List<WatcherHallucination> cachedWatchers = new List<WatcherHallucination>();
        private bool watchersCached = false;
        private SafeBoxPuzzle[] cachedDay3Safes;
        private FallingPictureFrame[] cachedDay3Frames;
        private bool day3PropsCached = false;
        private Collider[] cachedSofaColliders;

        private bool hasRecordedDay2EndPose = false;
        private Vector3 recordedDay2EndPos = new Vector3(-0.84f, 0.02f, -4.55f);
        private float recordedDay2EndYaw = 180f;

        private readonly Queue<string> pendingDay3Clues = new Queue<string>();
        private bool skipStudioLogoOnThisLoad = false;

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

        public GameDay CurrentDay => currentDay;
        public int ActiveCampaignDayNumber => activeCampaignDayNumber;
        public CampaignCatalogSO CampaignCatalog => campaignCatalog != null ? campaignCatalog : (campaignCatalog = CampaignCatalogSO.LoadDefault());
        public void SetCampaignCatalog(CampaignCatalogSO catalog) => campaignCatalog = catalog;
        public void SetInputActionsAsset(InputActionAsset asset) => inputActions = asset;
        public DayDefinitionSO GetActiveDayDefinition() => CampaignCatalog != null ? CampaignCatalog.GetDayDefinition(activeCampaignDayNumber) : null;

        public void QueueContinueSlotForNextSetup(SaveSlotData slot)
        {
            pendingContinueSlot = slot;
        }

        public List<string> ExportCompletedFlags() =>
            DayEnvironmentalLoreAndSaveBridge.ExportCompletedFlags(completedDay1Tasks, completedDay2LinearEvents, completedDay3Clues);

        public void RestoreFromSaveSlot(SaveSlotData slot) =>
            DayEnvironmentalLoreAndSaveBridge.RestoreFromSaveSlot(this, slot);

        #region Internal Test Seams
        internal GameObject PropsDia1Ref => propsDia1;
        internal GameObject PropsDia2Ref => propsDia2;
        internal GameObject PropsDia3Ref => propsDia3;
        internal GameObject QuartoFilhasRef => quartoFilhas;
        internal Transform SpawnDia3Ref => spawnDia3;
        internal TVController TvControllerRef => tvController;
        internal ObjectiveHUD ObjectiveHudRef { get => objectiveHUD; set => objectiveHUD = value; }
        internal DoorInteractable OfficeDoorRef => officeDoor;
        internal DoorInteractable CorridorLockedDoorRef => corridorLockedDoor;
        internal InteriorLightingController LightingControllerRef => lightingController;
        internal Day3ConditionController ConditionControllerRef => conditionController;
        internal DayTransitionOverlay TransitionOverlayRef => transitionOverlay;
        internal GameObject MargaretJumpscareObjectRef => margaretJumpscareObject;
        internal HashSet<string> CompletedDay1TasksRef => completedDay1Tasks;
        internal HashSet<string> CompletedDay2LinearEventsRef => completedDay2LinearEvents;
        internal HashSet<string> CompletedDay3CluesRef => completedDay3Clues;
        internal InspectableObject StoveTopInspectableRef => stoveTopInspectable;
        internal InspectableObject OvenPlateInspectableRef => ovenPlateInspectable;
        internal InspectableObject FridgeNotesInspectableRef => fridgeNotesInspectable;
        internal InspectableObject MantleClockInspectableRef => mantleClockInspectable;
        internal FlashlightController FlashlightControllerRef => flashlightController;
        internal void EnsureFlashlightControllerInternal() => EnsureFlashlightController();
        internal void SetKitchenDrawerFlashlightVisualVisibleInternal(bool visible) => SetKitchenDrawerFlashlightVisualVisible(visible);
        internal void EnsureEnvironmentalLoreInspectablesInternal() => EnsureEnvironmentalLoreInspectables();
        internal Queue<string> PendingDay3CluesRef => pendingDay3Clues;
        internal PsychologicalHorrorDirector HorrorDirectorRef { get => horrorDirector; set => horrorDirector = value; }
        internal bool Day3SafeUnlockedForTests { get => day3SafeUnlocked; set => day3SafeUnlocked = value; }
        internal bool Day3DoorTrapWaitingForEntryForTests { get => day3DoorTrapWaitingForEntry; set => day3DoorTrapWaitingForEntry = value; }
        internal bool HasRecordedDay2EndPoseForTests => hasRecordedDay2EndPose;
        internal bool HasPickedNaoApagarVhsDay2ForTests { get => hasPickedNaoApagarVhsDay2; set => hasPickedNaoApagarVhsDay2 = value; }
        internal Coroutine Day2BeckonCoroutineRef => day2BeckonCoroutine;

        internal void SetCurrentDayForTests(GameDay day) => currentDay = day;
        internal void ClearTransitionStateForTests()
        {
            isTransitioning = false;
            activeTransitionCoroutine = null;
            openingPendingMainMenu = false;
        }
        internal Day3ConditionController EnsureConditionControllerForTests() => EnsureConditionController();
        internal void HandleTaskCompletedForTests(string taskId) => HandleTaskCompleted(taskId);
        internal void SetDay3CircuitLightsStateForTests(bool enabledState, float intensityScale) => SetDay3CircuitLightsState(enabledState, intensityScale);
        internal void HandleDay3SafeUnlockedForTests() => HandleDay3SafeUnlocked();
        internal void PopulateObjectivesForDayForTests(GameDay day) => PopulateObjectivesForDay(day);
        internal void ApplyDaySetupImmediateForTests(GameDay day, bool enablePlayerControlsNow = true) => ApplyDaySetupImmediate(day, enablePlayerControlsNow);
        internal void ApplyAtmosphericLightingForDayForTests(GameDay day) => ApplyAtmosphericLightingForDay(day);
        internal void ApplyMainMenuShowcaseLightingOverlayForTests(float lampMult) => ApplyMainMenuShowcaseLightingOverlay(lampMult);
        internal void SyncFrontDoorForDayForTests(GameDay day) => SyncFrontDoorForDay(day);
        internal void SetJumpscareBlackoutLightingForTests() => SetJumpscareBlackoutLighting();
        internal void SetPitchBlackTrapDarknessForTests() => SetPitchBlackTrapDarkness();
        internal void RestoreJumpscareBlackoutAmbientForTests() => RestoreJumpscareBlackoutAmbient();
        internal void EnsureMargaretChiaroscuroLightsForTests() => EnsureMargaretChiaroscuroLights();
        internal void SetMargaretChiaroscuroLightsActiveForTests(bool active, float intensityScale) => SetMargaretChiaroscuroLightsActive(active, intensityScale);
        internal void RestoreVhsNaoApagarVisualsIfNeededForTests() => RestoreVhsNaoApagarVisualsIfNeeded();
        internal void RefreshRackVcrInspectableStateForTests(GameDay day) => RefreshRackVcrInspectableState(day);
        internal void SyncMantleClockInspectableForTests(GameDay day) => SyncMantleClockInspectable(day);
        #endregion
        public Transform SofaSitPoint => spawnSofaSentado;
        public bool IsTransitioning => isTransitioning;
        public bool IsDemoEnded => demoEnded;
        public bool IsStimulantBoostOrReboundActive => conditionController != null && conditionController.IsStimulantBoostOrReboundActive;
        public bool IsRefreshingReflectionProbes => lightingController != null && lightingController.IsRefreshingReflectionProbes;

        private static readonly WaitForSeconds WaitTrapSlamPreImpact = new WaitForSeconds(0.10f);
        private static readonly WaitForSeconds WaitTrapBlackoutFallback = new WaitForSeconds(0.80f);
        private static readonly WaitForSeconds WaitTrapMargaretStillness = new WaitForSeconds(0.30f);
        private static readonly WaitForSeconds WaitTrapLungeFallback = new WaitForSeconds(0.22f);
        private static readonly WaitForSeconds WaitTrapToDay4Hold = new WaitForSeconds(0.95f);
        private static readonly WaitForSeconds WaitDay4WindowSkipHold = new WaitForSeconds(0.80f);
        private static readonly WaitForSeconds WaitDay4EndingHold = new WaitForSeconds(0.90f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        private InteriorLightingController EnsureLightingController()
        {
            if (lightingController == null)
                lightingController = GetComponent<InteriorLightingController>() ?? FindAnyObjectByType<InteriorLightingController>() ?? gameObject.AddComponent<InteriorLightingController>();
            return lightingController;
        }

        private Day3ConditionController EnsureConditionController()
        {
            if (conditionController == null)
                conditionController = GetComponent<Day3ConditionController>() ?? FindAnyObjectByType<Day3ConditionController>() ?? gameObject.AddComponent<Day3ConditionController>();
            return conditionController;
        }

        private DayTransitionOverlay EnsureTransitionOverlay()
        {
            if (transitionOverlay == null)
                transitionOverlay = GetComponent<DayTransitionOverlay>() ?? FindAnyObjectByType<DayTransitionOverlay>() ?? gameObject.AddComponent<DayTransitionOverlay>();
            return transitionOverlay;
        }

        private void SyncLightingDependencies()
        {
            lightingController?.BindRuntimeDependencies(casaBase, propsDia3, player, tvController, audioManager, flashlightController, margaretJumpscareObject);
            conditionController?.BindDependencies(player, sanityEffects, audioManager, objectiveHUD);
        }

        private LightingEvaluationContext BuildLightingContext() => new LightingEvaluationContext(
            currentDay, lightingController != null ? lightingController.LastAppliedLightingDay : currentDay,
            startingDay, isMainMenuShowcaseActive, isTransitioning, day3SafeUnlocked,
            day3DoorTrapWaitingForEntry, day3DoorTrapCoroutine != null, daughtersRoomTrapScale);

        public bool HasCompletedDay3Clue(string taskId)
        {
            if (string.IsNullOrWhiteSpace(taskId)) return false;
            return completedDay3Clues.Contains(DayProgressionRules.CanonicalClueId(NormalizeKey(taskId)));
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            InputFacade.ConfigureAsset(inputActions);
            LocalizationService.ReloadFromSettings();

            if (player == null) player = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                flashlightController = player.GetComponent<FlashlightController>();
                if (flashlightController == null) flashlightController = player.gameObject.AddComponent<FlashlightController>();
            }
            if (sanityEffects == null) sanityEffects = SanityEffects.Instance ?? FindAnyObjectByType<SanityEffects>();
            if (tvController == null) tvController = FindAnyObjectByType<TVController>();
            if (objectiveHUD == null) objectiveHUD = GetComponent<ObjectiveHUD>();
            if (objectiveHUD == null) objectiveHUD = ObjectiveHUD.Instance ?? FindAnyObjectByType<ObjectiveHUD>();
            if (objectiveHUD == null) objectiveHUD = gameObject.AddComponent<ObjectiveHUD>();

            if (audioManager == null) audioManager = GetComponent<Canal420AudioManager>();
            if (audioManager == null) audioManager = Canal420AudioManager.Instance ?? FindAnyObjectByType<Canal420AudioManager>();
            if (audioManager == null) audioManager = gameObject.AddComponent<Canal420AudioManager>();

            horrorDirector = GetComponent<PsychologicalHorrorDirector>();
            if (horrorDirector == null) horrorDirector = FindAnyObjectByType<PsychologicalHorrorDirector>();
            if (horrorDirector == null) horrorDirector = gameObject.AddComponent<PsychologicalHorrorDirector>();

            HorrorScreenOverlay.EnsureExists();

            if (GetComponent<GameSettingsUI>() == null && GameSettingsUI.Instance == null && FindAnyObjectByType<GameSettingsUI>() == null)
            {
                gameObject.AddComponent<GameSettingsUI>();
            }

            if (margaretJumpscareObject != null)
            {
                margaretJumpscareObject.SetActive(false);
            }

            InteriorLightingController lighting = EnsureLightingController();
            EnsureConditionController();
            DayTransitionOverlay overlay = EnsureTransitionOverlay();
            SyncLightingDependencies();
            lighting.InitializePreferencesFromStore();
            lighting.CacheRoomLights();
            lighting.DisableLegacyHeadlightAndMainLight(player);
            ValidateSpawnReferences();
            overlay.EnsureBuilt(showOpeningTitleOnStart);

            skipStudioLogoOnThisLoad = MainMenuUI.ConsumeSkipStudioLogoFlag();
            bool willOpenMainMenu = Application.isPlaying
                && !Application.isBatchMode
                && !MainMenuUI.SuppressAutoBootstrapForTests
                && !MainMenuUI.PeekSkipMainMenuFlag();

            if (willOpenMainMenu)
            {
                overlay.SetBlackFadeAlphaImmediate(0f);
            }

            bool willPlayStudioLogo = showOpeningTitleOnStart
                && showStudioLogoOnStart
                && startingDay == GameDay.Day1
                && !skipStudioLogoOnThisLoad
                && !willOpenMainMenu;
            if (willPlayStudioLogo)
            {
                overlay.EnsureStudioLogoUIReady(showOpeningTitleOnStart);
                if (player != null)
                {
                    player.SetControlsEnabled(moveEnabled: false, lookEnabled: false, lockCursor: true);
                }
                if (audioManager != null)
                {
                    audioManager.PulseSilenceDread(overlay.ComputeIntroSilenceSpan(), 0.35f);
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
            InspectableObject.OnTaskCompleted -= HandleTaskCompleted;
            InspectableObject.OnLockedRequirementAttempted -= HandleLockedRequirementAttempted;
            TVController.OnMissingRemoteBatteriesAttempted -= HandleDay1MissingRemoteBatteries;
            HallucinationTrigger.OnHallucinationCompleted -= HandleHallucinationCompleted;
            FallingPictureFrame.OnPictureFrameFell -= HandleDay3PictureFrameFell;
            SafeBoxPuzzle.OnSafeNoPowerExamined -= HandleDay3SafeNoPowerExamined;
            SafeBoxPuzzle.OnSafeUnlockedGlobal -= HandleDay3SafeUnlocked;
            UnsubscribeDoorEvents();
            CancelRuntimeProbeRefresh();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetCorridorAutoSputterSuppressed(bool suppressed) => lightingController?.SetCorridorAutoSputterSuppressed(suppressed);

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
            transitionOverlay?.SetBlackFadeAlphaImmediate(alpha);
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
            lightingController?.ResetFrameAndSuppressionState();
            transitionOverlay?.ResetVisualsForMenuShowcase();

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

            StopAndResetStimulantEffectsImmediate(clearPlayerDrugState: true);

            if (player != null)
            {
                player.DisableRestrictedLook();
                player.SetControlsEnabled(moveEnabled: false, lookEnabled: false, lockCursor: false);
                player.SetDepressantEffect(false);
                player.SetActivatingDrugEffect(false);
                player.ResetChemicalEffectsImmediate();
                player.ResetTransientCameraEffects();
                player.ResetCrouchImmediate();
                player.SetHorrorCameraInfluence(0f, 0f);
            }
            SetSofaCollisionEnabled(true);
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
                horrorDirector.ConfigureForDay(GameDay.Day1, player, audioManager, corridorLockedDoor);
            }
            if (margaretJumpscareObject != null) margaretJumpscareObject.SetActive(false);
            SetMargaretChiaroscuroLightsActive(false, 0f);

            if (cachedBathroomFaucet == null)
                cachedBathroomFaucet = FindAnyObjectByType<FaucetWaterController>(FindObjectsInactive.Include);
            if (cachedBathroomFaucet != null) cachedBathroomFaucet.ResetImmediate();
            RefreshWatchersCacheAndDisarmAll();

            // Clean, spoiler-free Sala de Estar for the live 3D title showcase
            if (casaBase != null)
            {
                casaBase.SetActive(true);
                ResetFreeInteriorDoors();
                ResetAllContainersInGroup(casaBase, GameDay.Day1);
            }
            if (officeDoor != null)
            {
                officeDoor.ConfigureLockState(locked: true, allowSafeKey: false, forceCloseImmediately: true, keyItemId: "chave_escritorio");
            }
            if (corridorLockedDoor != null)
            {
                corridorLockedDoor.ConfigureLockState(locked: true, allowSafeKey: false, forceCloseImmediately: true);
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

            if (lightingController != null)
            {
                lightingController.UpdateEastCorridorSputter(currentDay, day3SafeUnlocked, completedDay3Clues.Count, audioManager);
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
                        flashlightController.SetShadowQuality(EnsureLightingController().SoftShadowsEnabledByQuality);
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
                    Day3ConditionController cond = EnsureConditionController();
                    SyncLightingDependencies();
                    cond.RegisterStimulantCapsuleConsumed();

                    if (!cond.Day3MandatoryPillTaken)
                    {
                        cond.RegisterMandatoryPillTaken();
                        bool alreadyCrashedFromNewspaper = completedDay3Clues.Contains("arquivo_metalico_opc");
                        if (!alreadyCrashedFromNewspaper && player != null)
                        {
                            player.SetActivatingDrugEffect(true);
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
            if (player == null) player = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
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
            EnsureConditionController()?.UpdateSystemicVertigo(
                currentDay,
                isTransitioning,
                day3DoorTrapWaitingForEntry,
                completedDay3Clues.Count);
        }

        public bool CanConsumeStimulantCapsule(out string blockedReason)
        {
            return EnsureConditionController().CanConsumeStimulantCapsule(
                currentDay,
                isTransitioning,
                day3DoorTrapWaitingForEntry,
                pendingDay3Clues.Contains("arquivo_metalico_opc"),
                out blockedReason,
                RefreshDay3Objective);
        }

        public void TriggerStimulantDrySwallowBoost()
        {
            EnsureConditionController();
            SyncLightingDependencies();
            conditionController.TriggerDrySwallowBoost(
                currentDay,
                isTransitioning,
                day3DoorTrapWaitingForEntry,
                () => currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry);
        }

        private void BeginDay3NewspaperChemicalCrash()
        {
            EnsureConditionController();
            SyncLightingDependencies();
            conditionController.BeginNewspaperChemicalCrash(
                currentDay,
                isTransitioning,
                day3DoorTrapWaitingForEntry,
                () => currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry);
        }

        private void StopAndResetStimulantEffectsImmediate(bool clearPlayerDrugState)
        {
            conditionController?.StopAndResetImmediate(clearPlayerDrugState);
        }

        private IEnumerator PlayEastCorridorBeckonCueRoutine()
        {
            try
            {
                // Defer until the Day 2 6.2s cassette playback finishes (GAMEPLAY-004).
                yield return NarrativeTime.Wait(6.35f);
                if (currentDay != GameDay.Day2 || isTransitioning) yield break;

                if (audioManager != null)
                {
                    Light eastLight = lightingController != null ? lightingController.EastCorridorLight : null;
                    Vector3 eastPos = eastLight != null
                        ? eastLight.transform.position
                        : new Vector3(1.78f, 2.55f, 4.03f);
                    audioManager.PlayFoley3D(FoleySoundId.BulbFlickerBuzz, eastPos, 0.78f);
                    audioManager.PlayFoley3D(FoleySoundId.DistantFloorCreak, new Vector3(eastPos.x, 0.1f, Mathf.Max(2.2f, eastPos.z - 0.8f)), 0.85f);
                }
            }
            finally
            {
                day2BeckonCoroutine = null;
            }
        }

        private IEnumerator RestoreDay3CorridorCircuitLightsRoutine()
        {
            EnsureLightingController();
            SyncLightingDependencies();
            return lightingController.RunDay3CorridorCircuitRestoreRoutine(
                () => currentDay != GameDay.Day3 || isTransitioning,
                () => day3SafeUnlocked,
                () => isMainMenuShowcaseActive,
                () => ArmWatchersForDay(GameDay.Day3, "dia3_energia"),
                () => day3CircuitRestoreCoroutine = null);
        }

        private void SetDay3CircuitLightsState(bool enabledState, float intensityScale) =>
            lightingController?.SetDay3CircuitLightsState(enabledState, intensityScale, day3SafeUnlocked, isMainMenuShowcaseActive);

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
                InventoryState.HasDay3CorridorPower, day3PictureFrameFell,
                hasFuse, day3PanelChecked, conditionController != null && conditionController.Day3MandatoryPillTaken, InventoryState.HasItem("lanterna_dia3"));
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
            EnsureLightingController();
            SyncLightingDependencies();
            return lightingController.RunDay3SafeUnlockedSiegeRoutine(
                () => currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry,
                officeDoor,
                isMainMenuShowcaseActive,
                () => day3SiegeCoroutine = null);
        }

        private void PrepareDaughtersRoomForDay3Trap(float lampIntensityScale)
        {
            daughtersRoomTrapScale = Mathf.Max(0f, lampIntensityScale);
            if (quartoFilhas == null) return;
            if (!quartoFilhas.activeSelf) quartoFilhas.SetActive(true);
            EnsureDaughtersRoomInteractables();
            SetDaughtersRoomInteractablesEnabled(false);
            RefreshDaughtersRoomTrapLight();
        }

        private void RefreshDaughtersRoomTrapLight() => lightingController?.RefreshDaughtersRoomTrapLight(daughtersRoomTrapScale);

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
            return lightingController != null ? lightingController.BuildCorridorFlickerLightArray() : System.Array.Empty<Light>();
        }

        private void PopulateObjectivesForDay(GameDay day)
        {
            if (objectiveHUD == null) return;

            switch (day)
            {
                case GameDay.Day1:
                    objectiveHUD.ConfigureDayHeader(LocalizationService.Format("hud.day_prefix", "DIA {0}", 1), new Color(0.86f, 0.86f, 0.86f, 0.92f));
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
                    objectiveHUD.ConfigureDayHeader(LocalizationService.Format("hud.day_prefix", "DIA {0}", 2), new Color(0.86f, 0.86f, 0.86f, 0.92f));
                    objectiveHUD.AddOrUpdateObjective("frascos_calmantes_dia2", "Ver os frascos na mesa da sala", false, true);
                    objectiveHUD.AddOrUpdateObjective("pegar_fita_banheiro_dia2", "Achar a fita da secretária", false, false);
                    objectiveHUD.AddOrUpdateObjective("secretaria_fita_dia2", "Checar a secretária apitando no corredor", false, true);
                    objectiveHUD.AddOrUpdateObjective("vulto_corredor", "Ir até o corredor", false, false);
                    objectiveHUD.AddOrUpdateObjective("quadros_familia_alterados", "Seguir pelo corredor leste", false, false);
                    objectiveHUD.AddOrUpdateObjective("sussurros_porta_trancada", "Verificar o barulho no fim do corredor", false, false);
                    break;

                case GameDay.Day3:
                    objectiveHUD.ConfigureDayHeader(LocalizationService.Format("hud.day_prefix", "DIA {0}", 3), new Color(0.86f, 0.86f, 0.86f, 0.92f));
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
            CancelRuntimeProbeRefresh();
            conditionController?.ClearStimulantCoroutineOnly();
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
            ModalCoordinator.ClearAllModals(restoreControls: false);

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

            DayTransitionOverlay overlay = EnsureTransitionOverlay();
            overlay.EnsureBuilt(showOpeningTitleOnStart);
            overlay.PrepareForTransitionStart();

            if (instantCutToBlack)
            {
                overlay.SetBlackFadeAlphaImmediate(1f);
            }
            else
            {
                bool drowsyDay1SleepFade = targetDay == GameDay.Day2;
                float fadeOutDuration = drowsyDay1SleepFade ? 2.05f : 1.85f;
                if (audioManager != null)
                {
                    audioManager.FadeOutAndStopTVLoop(fadeOutDuration);
                }

                yield return overlay.FadeToBlackRoutine(fadeOutDuration, t =>
                {
                    if (drowsyDay1SleepFade && player != null)
                    {
                        player.SetPostureAndFovOffset(
                            Mathf.Lerp(14.0f, 19.5f, t),
                            Mathf.Lerp(-3.2f, -5.2f, t),
                            Mathf.Lerp(-10.5f, -12.0f, t));
                    }
                });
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
                yield return overlay.PlayStudioLogoIntroRoutine(audioManager);
            }
            else
            {
                float blackHold = (instantCutToBlack && targetDay == GameDay.Day4_Prelude) ? 0.20f : 0.35f;
                yield return new WaitForSeconds(blackHold);
            }

            ApplyDaySetupImmediate(targetDay, enablePlayerControlsNow: false);

            yield return overlay.ShowDayCardRoutine(targetDay, audioManager);

            float startWakePitch = targetDay == GameDay.Day2 ? 11f : (targetDay == GameDay.Day3 ? -8.0f : 6.5f);
            float startWakeRoll = targetDay == GameDay.Day2 ? -4.5f : (targetDay == GameDay.Day3 ? 26.0f : -2.0f);
            float startWakeFov = targetDay == GameDay.Day3 ? -7.0f : -5.5f;
            if (player != null)
            {
                player.SetPostureAndFovOffset(startWakePitch, startWakeRoll, startWakeFov, snapFov: true);
            }

            float openEyesDuration = targetDay == GameDay.Day4_Prelude ? 2.15f : (targetDay == GameDay.Day3 ? 1.60f : 1.85f);
            bool lookUnlockedEarly = false;

            yield return overlay.FadeFromBlackRoutine(openEyesDuration, (u, easedClear) =>
            {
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
            });

            overlay.ShowWakeupMonologue(targetDay);

            if (targetDay == GameDay.Day2 && player != null && spawnSofaSentado != null)
            {
                yield return overlay.RunDay2SofaStandUpRoutine(player, spawnSofaSentado.position, GetSofaStandUpWorldPosition(), () => SetSofaCollisionEnabled(true));
            }
            else if (targetDay == GameDay.Day3 && player != null)
            {
                yield return overlay.RunDay3FloorStandUpRoutine(player, audioManager);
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
            activeCampaignDayNumber = Mathf.Max(1, (int)day);
            if (day != GameDay.Day3) hasRecordedDay2EndPose = false;
            demoEnded = false;
            transitionOverlay?.ClearDayCardAndEndHintImmediate();
            HideDay4GazePrompt();

            if (activeDynamicDayPropsInstance != null)
            {
                Destroy(activeDynamicDayPropsInstance);
                activeDynamicDayPropsInstance = null;
            }

            InventoryState.ClearAll();
            DoorInteractable.PlayerHasSafeKey = false;
            if (objectiveHUD != null) objectiveHUD.ClearEventHides();
            EnsureLightingController();
            SyncLightingDependencies();
            lightingController.CacheRoomLights();
            lightingController.DisableLegacyHeadlightAndMainLight(player);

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

            DayDefinitionSO activeDayDef = GetActiveDayDefinition();
            if (activeDayDef != null && activeDayDef.dayPropsPrefab != null && activeCampaignDayNumber > 4)
            {
                activeDynamicDayPropsInstance = Instantiate(activeDayDef.dayPropsPrefab);
            }

            EnsureLightingController();
            SyncLightingDependencies();
            if (margaretJumpscareObject != null) margaretJumpscareObject.SetActive(false);
            SetMargaretChiaroscuroLightsActive(false, 0f);
            daughtersRoomTrapScale = 0f;
            if (lightingController != null && lightingController.Day3RestoredCircuitLight != null)
            {
                lightingController.Day3RestoredCircuitLight.enabled = false;
            }
            completedDay3Clues.Clear();
            day3SafeUnlocked = false;
            day3DoorTrapWaitingForEntry = false;
            day3PictureFrameFell = false;
            day3PanelChecked = false;
            CancelDay3ClueReactions();
            day2OpenDoorwayFlashPlayed = false;
            hasPickedNaoApagarVhsDay2 = false;
            hasTriggeredVcrTapeTearDay2 = false;
            daughtersRoomVisit = null;
            EnsureConditionController().ResetForDay(day);
            SetKitchenDrawerFlashlightVisualVisible(true);
            EnsureFlashlightController();
            if (flashlightController != null)
            {
                flashlightController.SetEquipped(false, turnOnImmediately: false, playSound: false);
            }

            if (mirrorHaunt == null) mirrorHaunt = FindAnyObjectByType<MirrorHauntController>(FindObjectsInactive.Include);
            if (mirrorHaunt != null) mirrorHaunt.ConfigureForDay(day);
            if (cachedBathroomFaucet == null)
                cachedBathroomFaucet = FindAnyObjectByType<FaucetWaterController>(FindObjectsInactive.Include);
            if (cachedBathroomFaucet != null) cachedBathroomFaucet.ResetImmediate();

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
                        officeDoor.ConfigureLockState(locked: false, allowSafeKey: false, forceCloseImmediately: true);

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
                        if (!day3PropsCached)
                        {
                            cachedDay3Safes = propsDia3.GetComponentsInChildren<SafeBoxPuzzle>(true);
                            cachedDay3Frames = propsDia3.GetComponentsInChildren<FallingPictureFrame>(true);
                            day3PropsCached = true;
                        }
                        if (cachedDay3Safes != null)
                        {
                            for (int i = 0; i < cachedDay3Safes.Length; i++)
                                if (cachedDay3Safes[i] != null) cachedDay3Safes[i].ResetSafeState();
                        }
                        if (cachedDay3Frames != null)
                        {
                            for (int i = 0; i < cachedDay3Frames.Length; i++)
                                if (cachedDay3Frames[i] != null) cachedDay3Frames[i].ResetFrameState();
                        }
                    }

                    if (officeDoor != null)
                        officeDoor.ConfigureLockState(locked: false, allowSafeKey: false, forceCloseImmediately: true);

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
            horrorDirector.ConfigureForDay(day, player, audioManager, corridorLockedDoor);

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

            bool isResumingFromContinue = pendingContinueSlot != null;
            if (isResumingFromContinue)
            {
                SaveSlotData slotToApply = pendingContinueSlot;
                pendingContinueSlot = null;
                RestoreFromSaveSlot(slotToApply);
            }

            if (Application.isPlaying &&
                !isResumingFromContinue &&
                (SaveStorageService.IsUsingTestSaveRoot || (!Application.isBatchMode && !MainMenuUI.SuppressAutoBootstrapForTests)) &&
                (day == GameDay.Day1 || day == GameDay.Day2 || day == GameDay.Day3))
            {
                MainMenuUI.SaveDayCheckpoint(day);
            }
        }

        private void RefreshWatchersCacheAndDisarmAll()
        {
            lightingController?.ResetCorridorAutoSputterSuppression();
            if (!watchersCached)
            {
                cachedWatchers.Clear();
                WatcherHallucination[] found = FindObjectsByType<WatcherHallucination>(FindObjectsInactive.Include);
                for (int i = 0; i < found.Length; i++)
                {
                    if (found[i] != null) cachedWatchers.Add(found[i]);
                }
                watchersCached = true;
            }
            for (int i = 0; i < cachedWatchers.Count; i++)
            {
                if (cachedWatchers[i] != null)
                {
                    cachedWatchers[i].ResetForDay();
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
            if (!watchersCached)
            {
                cachedWatchers.Clear();
                WatcherHallucination[] found = FindObjectsByType<WatcherHallucination>(FindObjectsInactive.Include);
                cachedWatchers.AddRange(found);
                watchersCached = true;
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

        public void SetUserBrightnessNormalized(float normalized01) => EnsureLightingController().SetUserBrightnessNormalized(normalized01, BuildLightingContext());
        public void SetUserBrightnessNormalizedDeferredProbes(float normalized01) => EnsureLightingController().SetUserBrightnessNormalizedDeferredProbes(normalized01, BuildLightingContext());
        public void SetBrightShadowsEnabled(bool enabled) => EnsureLightingController().SetBrightShadowsEnabled(enabled, BuildLightingContext());
        public void ApplyShadowQualityToInteriorLights(bool enableSoftShadows, int qualityTier = -1) => EnsureLightingController().ApplyShadowQualityToInteriorLights(enableSoftShadows, qualityTier);

        private void ApplyAtmosphericLightingForDay(GameDay day)
        {
            EnsureLightingController();
            SyncLightingDependencies();
            lightingController.ApplyAtmosphericLightingForDay(day, BuildLightingContext());
        }

        private void ApplyMainMenuShowcaseLightingOverlay(float lampMult) =>
            lightingController?.ApplyMainMenuShowcaseLightingOverlay(lampMult);

        public void SetBroadcastCeilingDip(float progress) => lightingController?.SetBroadcastCeilingDip(currentDay, isTransitioning, progress);

        public static string InteriorRoom(Vector3 p) => InteriorLightingController.InteriorRoom(p);
        public static uint CeilingReturnMask(Vector3 p) => InteriorLightingController.CeilingReturnMask(p);
        public static uint CeilingSourceMask(Vector3 p) => InteriorLightingController.CeilingSourceMask(p);

        public const float CeilingReturn = InteriorLightingController.CeilingReturn;
        public const float DeskPower = InteriorLightingController.DeskPower;
        public const float ProbeShadowDistance = InteriorLightingController.ProbeShadowDistance;
        public const float ProbeWallPaddingXZ = InteriorLightingController.ProbeWallPaddingXZ;
        public const float ProbeVerticalPaddingY = InteriorLightingController.ProbeVerticalPaddingY;
        public const float ProbeWallBlendDistance = InteriorLightingController.ProbeWallBlendDistance;

        public float CurrentReflectionProbeBaseIntensity =>
            lightingController != null ? lightingController.CurrentReflectionProbeBaseIntensity : DayOneProbeIntensity;

        public static float ComputeCeilingEmissionWeight(float lightIntensity) => InteriorLightingController.ComputeCeilingEmissionWeight(lightIntensity);
        public static void SyncBankerLampVisual(Light deskLight, bool isLit, float emissionWeight) => InteriorLightingController.SyncBankerLampVisual(deskLight, isLit, emissionWeight);
        public static void SyncSecondaryFixtureVisual(Light sec, bool isLit, Color glowTint, float emissionWeight) => InteriorLightingController.SyncSecondaryFixtureVisual(sec, isLit, glowTint, emissionWeight);
        internal static void SetFixtureColors(Renderer fixture, Color surface, Color emission) => InteriorLightingController.SetFixtureColors(fixture, surface, emission);
        public static void SyncFixtureEmissive(Light l, float normalizedIntensity) => InteriorLightingController.SyncFixtureEmissive(l, normalizedIntensity);
        public static void SyncLampFixtureVisual(Light l, bool isLit, Color glowTint, float emissionWeight) => InteriorLightingController.SyncLampFixtureVisual(l, isLit, glowTint, emissionWeight);

        private static Transform FindDescendant(Transform root, string exactName) => InteriorLightingController.FindDescendant(root, exactName);
        private static Transform FindDescendantChild(Transform root, string parentName, string childName) => InteriorLightingController.FindDescendantChild(root, parentName, childName);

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

        public void RefreshInteriorReflectionProbes() => lightingController?.RefreshInteriorReflectionProbes();
        private void CancelRuntimeProbeRefresh() => lightingController?.CancelRuntimeProbeRefresh();
        public void NotifyInteriorDoorSettled(Vector3 doorWorldPos) =>
            lightingController?.NotifyInteriorDoorSettled(doorWorldPos, isTransitioning, currentDay == GameDay.Day4_Prelude, day3DoorTrapCoroutine != null);

        private void SetJumpscareBlackoutLighting()
        {
            EnsureLightingController();
            SyncLightingDependencies();
            lightingController.SetJumpscareBlackoutLighting(currentDay, day3SafeUnlocked, isMainMenuShowcaseActive, preserveFlashlight: false);
        }

        private void SetPitchBlackTrapDarkness() => EnsureLightingController().SetPitchBlackTrapDarkness();
        private void RestoreJumpscareBlackoutAmbient() => EnsureLightingController().RestoreJumpscareBlackoutAmbient(currentDay, isMainMenuShowcaseActive);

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
            if (conditionController != null)
            {
                conditionController.ClearBaseStimulantIfPendingNewspaperCrash(pendingDay3Clues.Contains("arquivo_metalico_opc"));
                conditionController.StopAndResetImmediate(clearPlayerDrugState: !conditionController.Day3BaseStimulantActive);
            }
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
                    lightingController?.ApplyDay3DoorTrapRetreatDim();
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
                    lightingController?.DimEastCorridorForDoorTrap();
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
            yield return WaitTrapSlamPreImpact;

            EnsureLightingController();
            SyncLightingDependencies();
            lightingController.SetJumpscareBlackoutLighting(currentDay, day3SafeUnlocked, isMainMenuShowcaseActive, preserveFlashlight: true);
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
                yield return WaitTrapBlackoutFallback;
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
            yield return WaitTrapMargaretStillness;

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
                yield return WaitTrapLungeFallback;
            }

            // Abrupt, heavy hard cut to black at the exact peak of impact -> unilateral tinnitus ring -> Day 4
            transitionOverlay?.SetBlackFadeAlphaImmediate(1f);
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

            yield return WaitTrapToDay4Hold;

            day3DoorTrapCoroutine = null;
            activeTransitionCoroutine = StartCoroutine(TransitionRoutine(GameDay.Day4_Prelude, instantCutToBlack: true));
        }

        private void EnsureMargaretChiaroscuroLights()
        {
            EnsureLightingController();
            SyncLightingDependencies();
            lightingController.EnsureMargaretChiaroscuroLights();
        }

        private void SetMargaretChiaroscuroLightsActive(bool active, float intensityScale) =>
            lightingController?.SetMargaretChiaroscuroLightsActive(active, intensityScale);

        private void HideDay4GazePrompt() => transitionOverlay?.HideDay4GazePrompt();

        private IEnumerator RunDay4PreludeEndingRoutine()
        {
            if (audioManager != null)
            {
                audioManager.SetDay4MelancholicBed(true);
            }

            DayTransitionOverlay overlay = EnsureTransitionOverlay();
            Transform qRoot = quartoFilhas != null ? quartoFilhas.transform : null;
            Transform wallDrawingTr = daughtersWallDrawingInspectable != null ? daughtersWallDrawingInspectable.transform : FindDescendant(qRoot, "Desenho_Parede_2");
            Transform musicBoxTr = daughtersMusicBoxInspectable != null ? daughtersMusicBoxInspectable.transform : FindDescendant(qRoot, "Caixinha_Musica_Infantil");
            Vector3 doorWorldPos = corridorLockedDoor != null ? corridorLockedDoor.GetClosedDoorCenterWorld() + Vector3.up * 1.15f : new Vector3(2.60f, 1.15f, 4.60f);
            Transform winTr = daughtersBoardedWindowTarget != null ? daughtersBoardedWindowTarget : FindDescendant(qRoot, "Janela_Lacrada_Tabuas");
            List<DayTransitionOverlay.Day4GazeTarget> gazeTargets = overlay.BuildDay4GazeTargets(wallDrawingTr, musicBoxTr, doorWorldPos, winTr);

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
            yield return overlay.WaitForDay4GazeBeatRoutine(
                gazeTargets, beat1Timeout, player, audioManager,
                () => currentDay == GameDay.Day4_Prelude && !isTransitioning);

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

            yield return overlay.WaitForDay4GazeBeatRoutine(
                gazeTargets, 11.5f, player, audioManager,
                () => currentDay == GameDay.Day4_Prelude && !isTransitioning,
                preferredTargetId: "porta_quarto");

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
                yield return overlay.WaitForDay4GazeBeatRoutine(
                    gazeTargets, 4.5f, player, audioManager,
                    () => currentDay == GameDay.Day4_Prelude && !isTransitioning,
                    preferredTargetId: "janela_lacrada");
            }
            else
            {
                yield return WaitDay4WindowSkipHold;
            }

            HideDay4GazePrompt();

            if (audioManager != null)
            {
                audioManager.SetDay4MelancholicBed(false);
            }

            yield return overlay.FadeToBlackRoutine(3.2f);

            if (player != null)
            {
                player.SetControlsEnabled(moveEnabled: false, lookEnabled: false, lockCursor: true);
            }

            yield return WaitDay4EndingHold;

            demoEnded = true;
            day4EndingCoroutine = null;

            int catalogMax = CampaignCatalog != null ? CampaignCatalog.GetMaxAvailableDay(respectSku: false) : CampaignSkuRules.DemoMaxPlayableDay;
            if (!CampaignSkuRules.ShouldShowDemoEndScreenAfterDay(4, catalogMax) && catalogMax > 4)
            {
                activeCampaignDayNumber = 5;
                MainMenuUI.SaveDayCheckpoint(activeCampaignDayNumber);
            }

            if (!MainMenuUI.SuppressAutoBootstrapForTests)
            {
                overlay.ClearDayCardAndEndHintImmediate();

                MainMenuUI endMenu = MainMenuUI.Instance != null ? MainMenuUI.Instance : MainMenuUI.EnsureExists();
                if (endMenu != null)
                {
                    endMenu.ShowEndScreen("CANAL 420", "Fim da demonstração. Obrigado por jogar.");
                    yield break;
                }
            }

            yield return overlay.ShowFallbackEndDemoCardRoutine("CANAL 420", "Fim da demonstração. Obrigado por jogar.");
        }

        public void ConfigureStudioLogoTexture(Texture2D logoTexture)
        {
            EnsureTransitionOverlay().ConfigureStudioLogoTexture(logoTexture);
        }

        public void ConfigureConditionController(Day3ConditionController controller)
        {
            conditionController = controller;
            SyncLightingDependencies();
        }

        public void ConfigureTransitionOverlay(DayTransitionOverlay overlay)
        {
            transitionOverlay = overlay;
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
            margaretJumpscareObject = margaretObj;

            InteriorLightingController lighting = EnsureLightingController();
            SyncLightingDependencies();
            lighting.ConfigureLightingReferences(
                mainLight,
                roomLights,
                day3CircuitLight,
                lighting.SecondaryMotivatedLights,
                lighting.ArchitecturalFillLights,
                lighting.InteriorReflectionProbes);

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

        public void ConfigureLightingController(InteriorLightingController controller)
        {
            lightingController = controller;
            SyncLightingDependencies();
        }

        public void ConfigureExtendedLightingReferences(
            Light[] secondaryLights,
            Light[] architecturalFills,
            ReflectionProbe[] reflectionProbes)
        {
            InteriorLightingController lighting = EnsureLightingController();
            SyncLightingDependencies();
            lighting.ConfigureLightingReferences(
                lighting.HouseMainLight,
                lighting.HouseInteriorLights,
                lighting.Day3RestoredCircuitLight,
                secondaryLights,
                architecturalFills,
                reflectionProbes);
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

        private void SyncKitchenOvenForDay(GameDay day) =>
            DayEnvironmentalLoreAndSaveBridge.SyncKitchenOvenForDay(this, day);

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

            try
            {
                if (tvController != null)
                {
                    tvController.SetVcrStaticTearVisual(true);
                }

                yield return NarrativeTime.Wait(0.36f);
            }
            finally
            {
                if (tvController != null)
                {
                    tvController.SetVcrStaticTearVisual(false);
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

        private void SyncFridgeNotesDocument() =>
            DayEnvironmentalLoreAndSaveBridge.SyncFridgeNotesDocument(this);

        private void SyncMantleClockInspectable(GameDay day) =>
            DayEnvironmentalLoreAndSaveBridge.SyncMantleClockInspectable(this, day);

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
                if (cachedSofaProxy == null)
                    cachedSofaProxy = FindAnyObjectByType<SofaTVProxy>(FindObjectsInactive.Include);
                if (cachedSofaProxy != null) sofaRootTransform = cachedSofaProxy.transform;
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
