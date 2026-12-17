# Canal 420 — Software & Technical Architecture (`ARCHITECTURE.md`)

> **Canonical Reference — Baseline ID:** `C420-AUDIT-20261216-5c74d55`
> **Repository Revision:** Branch `experimental/nova-versao`, Commit `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`main` untouched at `a585949`)
> **Engine & Packages:** Unity 6 (`6000.5.0f1`) · URP `17.5.0` Forward+ (`PC_RPAsset` / `PC_Renderer`) · New Input System (`1.19.0`) · UGUI (`2.5.0`) · Unity Test Framework (`1.7.0`)
> **Single Scene:** `Assets/Scenes/SampleScene.unity` (`Greybox_Arquitetura_v53`) · **Script Catalog (PT-BR):** `roteiro_completo_canal_420.md`
> **Operational Companion:** [MAPA_MENTAL_OPERACIONAL.md](MAPA_MENTAL_OPERACIONAL.md) · **Stage 1 Evidence:** [WAVE1_SYSTEMS_D01_D09.md](Docs/Audit/Evidence/WAVE1_SYSTEMS_D01_D09.md)

> [!IMPORTANT]
> **Strict Architectural Separation:**
> - **Part I (Sections 1–9)** documents **only the verified baseline architecture implemented in source at commit `5c74d55`** (with Stage 2 `B2-01` & `B2-02` implementation status explicitly annotated in Section 10). Every baseline class, count, invariant, and defect is verified against C# files, Unity assets, and isolated batchmode telemetry.
> - **Part II (Section 10)** documents the **Stage 2 target architecture** (modular extractions, `.asmdef` split, 12-day data-driven scaling, JSON persistence, accessibility/input/localization, and folder reorganization). **Implemented through Phase 2 (`B2-01`..`B2-05`):** `InteriorLightingController` (`2,172` LOC, cached `RoomLightRole`/`SecondaryLightRole` lookup), `ModalCoordinator` (`355` LOC stack service), `Day3ConditionController` (`519` LOC), `DayTransitionOverlay` (`797` LOC, zero `UnityEngine.UI` left in `DayManager.cs`), `DayEnvironmentalLoreAndSaveBridge`, `SettingsStore` + `RuntimeBootstrap` + `PlayerController.Instance` + `SubsystemRegistration` resets, reducing `DayManager.cs` `6,659 -> 3,926` LOC; the **4-assembly `.asmdef` layout** (`Canal420.Runtime`, `Canal420.Editor`, `Canal420.Tests.EditMode`, `Canal420.Tests.PlayMode`) with `AssemblyInfo.cs`/`EditorAssemblyInfo.cs` (`BindingFlags.NonPublic` `149 -> 9`), 6-domain EditMode fixtures (**45** `[Test]`), and native `-testPlatform PlayMode` (**12** `[UnityTest]`); atomic JSON `SaveStorageService` + 5-SO 12-day campaign schema (`CampaignCatalogSO` + `CampaignSkuRules` `CANAL420_DEMO`); and **Phase 2 Accessibility/Input/Localization (`B2-05`)**: `InputFacade` (`Assets/InputSystem_Actions.inputactions` + interactive rebinding/reset), `LocalizationService` (`pt-BR`/`en-US` JSON preserving PT-BR 3D art & `roteiro_completo_canal_420.md`), `Reduced Flashing` strobe clamps, 4 grouped `AudioBus` sliders, and Hold/Toggle verbs. Physical `Assets/_Project/` folder moves remain deferred per `PDR-P08`.

---

# PART I — VERIFIED CURRENT ARCHITECTURE (COMMIT `5c74d55`)

## 1. System Overview & Single-Scene Residence Model

**Canal 420** is a first-person psychological horror game set in a coastal Brazilian residence (Santos/SP, mid-1990s). The current vertical slice / demo spans **4 playable phases** (`GameDay.Day1`, `Day2`, `Day3`, `Day4_Prelude`), all hosted inside a **single Unity scene** (`Assets/Scenes/SampleScene.unity`).

- **Single-Scene Day Switching:** There are no per-day scene files. `DayManager` keeps the persistent structural shell (`Casa_Base`) active and toggles day-specific prop containers (`Props_Dia1`, `Props_Dia2`, `Props_Dia3`, `Quarto_Filhas`), interior lighting presets, 8 real-time reflection probes, URP post-processing (`SanityEffects`), 8-bus audio moods (`Canal420AudioManager`), dynamic horror beats (`PsychologicalHorrorDirector`), and player chemical/locomotion profiles (`PlayerController`).
- **Architectural Shell & Coordinates:** Exact interior footprint `13.20 m × 12.20 m` (`X: [-6.70, +6.50]`, `Z: [-6.00, +6.20]`, ceiling height `H = 2.74 m`), partitioned into 8 rooms (`DayManager.RoomBounds`), completely enclosed with zero skybox or directional sunlight.
- **Editability vs. Runtime Batching Split:** The saved `SampleScene.unity` (`Greybox_Arquitetura_v53`) contains **5,414 GameObjects**, **273 `PropSelectionRoot`** editable prop assemblies, and **0 `Lote_*`** baked mesh batches. At Play Mode entry or standalone build time, `Canal420ProcessGameScene` (`IProcessSceneWithReport`) strips selection markers and combines static geometry on the playable copy (`4,732 → 2,942` enabled `MeshRenderer`s, `-37.8%`, across `126` `Lote_*` batches, preserving `139,690` triangles / `213,460` vertices).

---

## 2. Codebase Topology, Namespace Map & Dependency Graph

### 2.1 Verified Script Inventory (42 C# Scripts, 10 Namespaces, 63,761 LOC)

All scripts compile into Unity's **predefined assemblies** (`Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`, `netstandard2.1`, C# `LangVersion 9.0`, **0 `.asmdef` files**).

| Namespace | Files | LOC | Scripts & Primary Responsibilities |
|---|---:|---:|---|
| `Canal420.Audio` | 1 | 4,267 | `Canal420AudioManager.cs` — 8-bus mixer, ducking, zero-GC `Canal420MasterLimiter`, 21 real-time occlusion slots, 7 reverb profiles, rain desync, procedural DSP fallbacks, `#if UNITY_EDITOR` clip auto-loader. |
| `Canal420.Core` | 5 | 7,060 | `DayManager.cs` (6,685 LOC — central orchestrator), `InventoryState.cs` (259 — 8-item static catalog), `DayProgressionRules.cs` (85 — pure static rules + `DaughtersRoomVisit`), `NarrativeTime.cs` (22 — modal-aware coroutine wait), `PropSelectionRoot.cs` (9 — `[SelectionBase]` marker). |
| `Canal420.Effects` | 6 | 5,873 | `ProceduralCRTFeed.cs` (1,762), `SanityEffects.cs` (944), `AtmosphericParticlesController.cs` (934), `MirrorHauntController.cs` (852), `FaucetWaterController.cs` (708), `HorrorScreenOverlay.cs` (673). |
| `Canal420.Events` | 4 | 2,884 | `HallucinationTrigger.cs` (999), `PsychologicalHorrorDirector.cs` (990), `HumanoidSpasmAnimator.cs` (502), `WatcherHallucination.cs` (393). |
| `Canal420.Interaction` | 8 | 5,707 | `InteractionSystem.cs` (2,150), `TVController.cs` (1,230), `InspectableObject.cs` (806), `AnimatedContainerInteractable.cs` (693), `DoorInteractable.cs` (600), `AnalogClockController.cs` (179), `SofaTVProxy.cs` (36), `IInteractable.cs` (13). |
| `Canal420.Player` | 2 | 2,569 | `PlayerController.cs` (1,507), `FlashlightController.cs` (1,062). |
| `Canal420.Puzzles` | 2 | 1,425 | `SafeBoxPuzzle.cs` (1,091), `FallingPictureFrame.cs` (334). |
| `Canal420.UI` | 5 | 6,926 | `GameSettingsUI.cs` (2,579), `MainMenuUI.cs` (1,409), `InventoryInspectorUI.cs` (1,163), `DocumentJournalUI.cs` (1,077), `ObjectiveHUD.cs` (698). |
| `Canal420.Editor` | 1 | 259 | `Canal420BuildHelper.cs` — standalone Windows64 (`.exe`) & macOS ARM64 (`.app`) build automation. |
| `Canal420.EditorTools` | 8 | 26,791 | `Canal420GreyboxBuilder.cs` (7,524), `Canal420PropDetailBuilders.cs` (6,384), `Canal420LightingTests.cs` (4,217), `Canal420PrintDetailsGenerator.cs` (3,104), `Canal420SceneValidator.cs` (2,297), `Canal420CharacterModelBuilder.cs` (1,705), `Canal420RetroSurfaceGenerator.cs` (787), `Canal420PlayModeTests.cs` (773). |
| **Total** | **42** | **63,761** | **33 Runtime (36,711 LOC) · 9 Editor/Tests (27,050 LOC)** |

### 2.2 Runtime Dependency Topology (Verified Single Circular SCC)

Exact token-level type-dependency analysis (ignoring unused `using` directives) proves that **all 8 runtime namespaces collapse into 1 single Strongly Connected Component (SCC)** with **44 directed cross-namespace edges** out of 56 possible pairs (**78.6% graph density**; `ARCH-001`). Only `IInteractable` (`13 LOC`) exists as an interface across the entire codebase; all inter-subsystem communication relies on concrete static singletons or direct component references.

```mermaid
flowchart TB
    subgraph Editor["Assembly-CSharp-Editor (9 scripts / 27,050 LOC)"]
        ED_BUILD["Canal420.Editor\nCanal420BuildHelper"]
        ED_TOOLS["Canal420.EditorTools\nGreyboxBuilder / PropDetail / CharacterModel\nPrintDetails / RetroSurface / SceneValidator\nLightingTests (26) / PlayModeTests (7)"]
    end

    subgraph Runtime["Assembly-CSharp — Single 8-Namespace Circular SCC (33 scripts / 36,711 LOC)"]
        CORE["Canal420.Core\nDayManager (6,685 LOC)\nInventoryState / DayProgressionRules\nNarrativeTime / PropSelectionRoot"]
        AUDIO["Canal420.Audio\nCanal420AudioManager (4,267 LOC)\nCanal420MasterLimiter"]
        PLAYER["Canal420.Player\nPlayerController\nFlashlightController"]
        INTER["Canal420.Interaction\nInteractionSystem / TVController\nInspectableObject / DoorInteractable\nAnimatedContainer / AnalogClock\nSofaTVProxy / IInteractable"]
        PUZZ["Canal420.Puzzles\nSafeBoxPuzzle\nFallingPictureFrame"]
        UI["Canal420.UI\nGameSettingsUI / MainMenuUI\nInventoryInspectorUI\nDocumentJournalUI / ObjectiveHUD"]
        FX["Canal420.Effects\nProceduralCRTFeed / SanityEffects\nAtmosphericParticles / MirrorHaunt\nFaucetWater / HorrorScreenOverlay"]
        EV["Canal420.Events\nPsychologicalHorrorDirector\nHallucinationTrigger / Watcher\nHumanoidSpasmAnimator"]

        CORE <--> AUDIO
        CORE <--> PLAYER
        CORE <--> INTER
        CORE <--> PUZZ
        CORE <--> UI
        CORE <--> FX
        CORE <--> EV
        AUDIO --> INTER
        AUDIO --> PLAYER
        INTER <--> UI
        INTER <--> PUZZ
        INTER <--> FX
        UI <--> PLAYER
        EV <--> FX
        EV --> INTER
        EV --> PLAYER
        EV --> PUZZ
        FX --> INTER
        FX --> PLAYER
        FX --> UI
    end

    ED_TOOLS --> Runtime
```

---

## 3. Core Runtime Lifecycle, Singletons, Events & Lookups

### 3.1 Initialization Order & Lifecycle Hooks

All scene scripts use Unity's default execution order (`0`). Order-sensitive dependencies rely on lazy fallbacks (`FindAnyObjectByType`), `EnsureExists()`, and static defer checks (`ARCH-005`).

| Phase | Hook / Trigger | Executing Components | Exact Behavior & Side Effects |
|---|---|---|---|
| **1. Editor Load** | `[InitializeOnLoad]` + `EditorApplication.delayCall` + `playModeStateChanged` | `Canal420GreyboxBuilder` (`L31`), `Canal420LightingTests` (`L26`) | **High-impact Editor hooks:** `TryAutoBuildOnceOnLoad()` checks ~25 scene sentinels and can silently rebuild + save `SampleScene.unity` (`GRAYBOX-001`/`GRAYBOX-002`); `TryRunDeferredEditorCheck()` runs all 26 lighting tests + scene validators once per session (`SessionKey = "Canal420_LightingTests_Verified_v71"`, `BUILD-008`). |
| **2. Pre-Scene** | `[InitializeOnLoadMethod]` + `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` | `DayManager.UploadRoomBounds()` (`L3648-3656`) | Uploads global `_CanalRoomBounds` shader array (`RoomBounds`) and zeros `_Canal420DawnFactor`. |
| **3. Scene `Awake`** | MonoBehaviour `Awake()` (arbitrary order) | `DayManager`, `Canal420AudioManager`, `PlayerController`, `InteractionSystem`, `SanityEffects`, `HorrorScreenOverlay`, `ObjectiveHUD`, `GameSettingsUI`, `ProceduralCRTFeed`, `AtmosphericParticlesController`, `FaucetWaterController` | Binds static `Instance` singletons (4 of 10 lack duplicate-instance guards: `DayManager`, `SanityEffects`, `InteractionSystem`, `ObjectiveHUD`), reads scattered `PlayerPrefs` keys across 6 files (`ARCH-007`), builds UGUI canvases; in Editor only, `Canal420AudioManager.Awake()` calls `AutoAssignImportedClips()`. |
| **4. Scene `OnEnable`** | MonoBehaviour `OnEnable()` | `DayManager` (`L329-339`), `SafeBoxPuzzle` (`L122-126`) | `DayManager` subscribes to 7 static C# events + 2 instance door events (`SubscribeDoorEvents()`); `SafeBoxPuzzle` subscribes to `InventoryState.OnItemAdded`. |
| **5. Scene `Start`** | MonoBehaviour `Start()` | `DayManager` (`L304-327`), `PlayerController`, `GameSettingsUI`, `TVController`, `ProceduralCRTFeed`, `AtmosphericParticlesController` | `DayManager.Start()` checks `MainMenuUI.ShouldDeferDayStartToMainMenu()` to wait for `AfterSceneLoad` menu bootstrap instead of booting Day 1 gameplay immediately. |
| **6. Post-Scene** | `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` | `DocumentJournalUI` (`L84`), `InventoryInspectorUI` (`L80`), `MainMenuUI` (`L124`) | Spawns runtime UI singletons (unordered), attaches persistent `SceneManager.sceneLoaded` handlers guarded by static booleans, and enters `MainMenuUI.ShowMainMenu()` → `DayManager.EnterMainMenuShowcase()`. |

### 3.2 Singleton, Static State & Domain-Reload Profile
- **10 `static Instance` Singletons:** `Canal420AudioManager`, `DayManager`, `HorrorScreenOverlay`, `SanityEffects`, `InteractionSystem`, `DocumentJournalUI`, `GameSettingsUI`, `InventoryInspectorUI`, `MainMenuUI`, `ObjectiveHUD`. None use `DontDestroyOnLoad`; all 10 clear `Instance = null` in `OnDestroy()`.
- **Domain Reload Safety (`ARCH-006`):** `EditorSettings.asset` keeps full Domain & Scene Reload enabled (`m_EnterPlayModeOptions: 0`). Disabling Domain Reload breaks `MainMenuUI`, `DocumentJournalUI`, `InventoryInspectorUI`, and `InventoryState` because their static bootstrap flags (`sceneLoadedSubscribed`, `hasBootstrappedSceneHandle`, `pendingSkip*`) and `heldItems` lack `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` resets.

### 3.3 Event Bus & Service Lookup Profile
- **12 C# Events (10 static + 2 instance):** 10 are cleanly paired (`+=` in `OnEnable`/`Awake`, `-=` in `OnDisable`/`OnDestroy`): `InventoryState.OnItemAdded`, `InspectableObject.OnTaskCompleted`, `InspectableObject.OnLockedRequirementAttempted`, `TVController.OnMissingRemoteBatteriesAttempted`, `HallucinationTrigger.OnHallucinationCompleted`, `FallingPictureFrame.OnPictureFrameFell`, `SafeBoxPuzzle.OnSafeNoPowerExamined`, `SafeBoxPuzzle.OnSafeUnlockedGlobal`, `DoorInteractable.OnLockedAttemptEvent`, `DoorInteractable.OnUnlockedAndOpenedEvent`.
- **2 Dead Static Events (`ARCH-008`):** `AnimatedContainerInteractable.OnContainerFirstOpened` (`L18`) and `OnLockedContainerAttempted` (`L19`) have **0 subscribers**. All **8 serialized `UnityEvent` fields** across 4 runtime classes have 0 persistent listeners in `SampleScene.unity`.
- **Service Lookup Sprawl (`ARCH-004`):** Runtime scripts execute **76 `Find*` calls** across 18 files, including `Resources.FindObjectsOfTypeAll<Transform>()` (`InventoryInspectorUI.cs:642`), 5,414-Transform `FindObjectsByType<Transform>(Include)` scans (`PsychologicalHorrorDirector.cs:886`, `MirrorHauntController.cs:841`), and 21 `FindAnyObjectByType<PlayerController>()` lookups (no `PlayerController.Instance`).

---

## 4. `DayManager` & Gameplay Systems Architecture

### 4.1 `DayManager` (6,685 LOC) Structural Profile
`DayManager.cs` represents **18.2%** of all runtime C# code: **53 `[SerializeField]` fields** (`L31-109`, wired by 6 `Configure*` methods from `Canal420GreyboxBuilder.cs:595-643`), **136 private/static fields**, **14 properties**, **156 methods**, **19 `IEnumerator` coroutines**, and **25 direct external script consumers**. It mixes 10 responsibility clusters:
1. Session lifecycle, live showcase & day transitions (~1,000 LOC)
2. Days 1–3 progression & event routing (~920 LOC, partially delegating to pure static `DayProgressionRules.cs`)
3. Day 3 systemic vertigo & stimulant chemical state machine (~398 LOC)
4. Interior lighting, emissives, `RoomBounds`, shadow/brightness curves & coalesced `ReflectionProbe` engine (**~1,830 LOC**, 27% of file!)
5. Day 3 Daughters' Room door-trap & Margaret climax (`RunMargaretDoorTrapSequenceRoutine`, ~700 LOC)
6. Day 4 interactive gaze epilogue (~327 LOC)
7. Procedural UGUI transition fade, day cards, `KENOMA.png` studio logo & Day 4 gaze pill (~321 LOC)
8. Environmental lore prop sync (clocks, front door, oven, VCR/VHS, fridge notes, ~719 LOC)
9. Watchers/sofa/scene-group resets (~120 LOC)
10. Builder wiring surface (`Configure*`, ~123 LOC)

### 4.2 Days 1–4 State Machine, Pure Progression Rules & Inventory

```mermaid
stateDiagram-v2
    [*] --> MainMenuShowcase: AfterSceneLoad (MainMenuUI)
    MainMenuShowcase --> Day1: Play / New Game
    MainMenuShowcase --> Day2: Continue (Canal420_SavedDay == 2)
    MainMenuShowcase --> Day3: Continue (Canal420_SavedDay == 3)

    Day1 --> Day2: 4 required tasks + pilhas_controle + TV tune CH 04->09->17->420
    Day2 --> Day3: frascos_calmantes_dia2 + secretaria_fita_dia2 + (door check OR 5 events) + News Bulletin
    Day3 --> Day4_Prelude: lanterna -> fusivel -> breaker -> portrait -> safe 1009 -> key -> Quarto_Filhas trap
    Day4_Prelude --> EndScreen: 3 gaze/[E] confession beats -> MainMenuUI.ShowEndScreen()
    EndScreen --> MainMenuShowcase: Menu principal (scene reload)
    EndScreen --> Day1: Jogar novamente (scene reload)
```

- **Pure Progression Island (`DayProgressionRules.cs`, 85 LOC):** Isolates Day 2 TV activation (`CanStartDay2News`), Day 3 dynamic next-objective routing (`NextDay3Objective`, `CanonicalClueId`), and Daughters' Room climax triggers (`DaughtersRoomVisit` — depth `X >= 4.45m` for `0.20s`, `18s` non-suppressed time inside, or beds/doll/music-box inspection).
- **Modal-Aware Timers (`NarrativeTime.cs`, 22 LOC):** `NarrativeTime.Wait(float)` pauses whenever `ObjectiveHUD.IsGameplayInputSuppressed` is true, even while `Time.timeScale == 1f`.
- **Global 8-Item Inventory (`InventoryState.cs`):** Strict catalog validation (`Trim().ToLowerInvariant()`) accepting only 8 IDs: `chave_escritorio`, `pilhas_controle` (Day 1), `fita_secretaria` (Day 2), `lanterna_dia3`, `fusivel_reserva`, `energia_corredor_ativa` (hidden state flag), `chave_arquivo_pessoal`, and `chave_porta_corredor` (`DoorInteractable.PlayerHasSafeKey` delegates directly to `InventoryState.SafeCorridorKeyId`). Cleared at every day transition.
- **Persistence Reality (`BUILD-002`, `GAMEPLAY-003`):** Only `PlayerPrefs("Canal420_SavedDay")` (clamped `1..3`) plus 16 settings keys are persisted. `DocumentJournalUI` (9 documents + 17 automatic clues) exists only in RAM and is wiped on `Continue` (`MainMenuUI.cs:642`).

### 4.3 Interaction, Modals & Camera Ownership
- **Interaction (`InteractionSystem.cs`):** Zero-GC 2-stage detection (`RaycastNonAlloc` + `SphereCastNonAlloc` `r=0.24m`, `3.25m` range, `14°` aim-assist cone), procedural 5-state reticle, 12-entry speaker-tagged subtitle queue, VHS pickup toast, and 4-style modal document reader (`HandwrittenNote`, `CorporateMemo`, `MedicalPrescription`, `NewspaperClipping`).
- **Modal Concurrency (`ObjectiveHUD.cs`):** All 6 modal entry points (`DocumentJournalUI`, `InventoryInspectorUI`, `GameSettingsUI`, `SafeBoxPuzzle`, `InspectableObject`, `InteractionSystem`) gate on `ObjectiveHUD.CanOpenGameplayModal(...)` and coordinate via static `ObjectiveHUD.IsBlockingModalOpen` + `WasModalClosedRecently(2)`. `[TAB]` never closes active modals. Only `GameSettingsUI` sets `Time.timeScale = 0` and `AudioListener.pause = true` (in gameplay only; over Main Menu it keeps `timeScale = 1` for live preview). *Active gaps:* scattered per-class restore logic (`ARCH-003`) and `ESC` blocked across Day 4 epilogue & Day 2 News (`GAMEPLAY-002`).
- **Camera Ownership:** Shared imperatively across `PlayerController` (base FPS + M3 crouch/zoom/sprint + `EnableRestrictedLook`), `MainMenuUI` (showcase pose), `TVController` (sofa seating), `SafeBoxPuzzle` (`SmoothLookAtRoutine`), `HallucinationTrigger` (dormant `scriptCameraLook` lacking `finally` cleanup — `GAMEPLAY-005`), and `DayManager` (Margaret climax & Day 4).

---

## 5. Rendering, Lighting, Shaders & Atmospheric Architecture

- **Pipeline:** URP `17.5.0` Forward+ (`Assets/Settings/PC_RPAsset.asset`, `PC_Renderer.asset` with depth-based SSAO radius `0.21` / intensity `0.54`, HDR 32-bit, Neutral tonemapping, SoftShadows, LightCookies, Rendering Layers enabled). Color Space: **Linear**.
- **Interior Darkness & Light Budget Invariants:** `RenderSettings.skybox == null`, `RenderSettings.sun == null`, `Directional Light` / `houseMainLight` disabled and zeroed. Exactly **9** `houseInteriorLights`, **3** `secondaryMotivatedLights`, **1** `architecturalFillLights`, and **8** `interiorReflectionProbes` (`Realtime`, `SolidColor`, `boxProjection = true`, `ViaScripting`, `IndividualFaces`, excluding Layers 30 & 31). All lights enforce HSV saturation `<= 0.45f`.
- **Empirical Shadow Atlas Telemetry (`#17`):** Isolated Metal 4 rendering captured a live URP warning: `Reduced additional punctual light shadows resolution by 2 to make 23 shadow maps fit in the 4096x4096 shadow atlas` (16 shadow-casting lights including 2 omnidirectional Point lights = 23 shadow maps; `QA-010`). Total loaded runtime project assets measure **`98.30 MB`** (`Texture2D` 73.49 MB, `Mesh` 11.79 MB, `AudioClip` 10.83 MB, `Shader` 1.60 MB, `Cubemap` 0.51 MB, `Material` 0.08 MB).
- **Custom Shaders (`Assets/Shaders/` — 6 files):**
  1. `Canal420/CRTPhosphorDisplay` — Curved CRT phosphor mask, scanlines, chroma shift, hum bars; driven at 20 FPS by `ProceduralCRTFeed` with coalesced `Probe_Sala` bounce.
  2. `Canal420/LowPolyDirtyLit` — Triplanar surface detail/roughness, vertex AO, `OpalReturn` confined by `_CanalRoomBounds`, floor shadow sampling (`floorReturn`), rendering-layer separation between direct spots and opal diffuser return.
  3. `Canal420/NightWindowBackdrop` — Parallax coastal sodium night exterior; modulated by global `_Canal420TrapBlackout` (climax blackout) and `_Canal420DawnFactor` (Day 4 sodium-free dawn).
  4. `Canal420/RainyWindowGlass` — Premultiplied-alpha glass (`Blend One OneMinusSrcAlpha`) with rain droplets and night reflections.
  5. `Canal420/PlanarMirror` — Driven by `MirrorHauntController` (`352×380` HDR RenderTexture, 20 Hz stationary update, instant refresh on camera motion/apparitions; exclusive `M_Mirror_Glass` on bathroom mirror).
  6. `Canal420/VolumetricLightCone` — Depth-clipped Mie scattering volumes on Layer 30 (`AtmosphericParticlesController`), sharing textile shade transmission constants with light cookies.
- **Runtime Shader Stripping Risk (`BUILD-001`):** `AtmosphericParticlesController`, `FaucetWaterController`, and `HallucinationTrigger` call `Shader.Find(...)` for URP particles/unlit/legacy shaders without serialized `.mat` references or `m_AlwaysIncludedShaders` entries while `m_StripUnusedVariants: 1` is enabled.

---

## 6. Audio Architecture (`Canal420AudioManager`)

- **Bus & Limiter Topology:** 8 `AudioBus` channels (`Master`, `Ambience`, `Diegetic3D`, `Footsteps`, `TV`, `HorrorStingers`, `UI`, `Voice`) with per-bus envelope ducking, routed through a zero-GC soft-clipping `Canal420MasterLimiter` (`OnAudioFilterRead`, non-finite sample sanitization). *(Only Master volume is exposed in `GameSettingsUI`; `BUILD-005`.)*
- **Spatial Occlusion & Acoustics:** 21 real-time zero-GC occlusion slots (`RaycastNonAlloc` buffer of 48 hits), reading `DoorInteractable` angles (`< 8°` full occlusion, `< 35°` partial occlusion), plus 7 room `AudioReverbZone` profiles. Four window rain sources run at desynchronized phase offsets (`0.00 / 0.27 / 0.53 / 0.79`) backed by a 2D exterior bed low-passed at `580 Hz`.
- **Asset & Narrative Invariants:** **76/76** clips under `Assets/Audio/` have `preloadAudioData: 1` and are scene-referenced. `ObjectiveStepTick` uses procedural DSP synthesis; `EerieLullabyHum` maps to `Foley/eerie_lullaby_vocals`; `CassetteTapeHauntD2` maps to `Foley/cassette_tape_haunt_d2`; `PhoneHalfRingAborted` has **0** runtime playback triggers (Day 3 Event 5 uses only `LED_Mensagens` + `LightSwitchClick`).
- **Audio/Editor Coupling Caveat (`ARCH-007`, `BUILD-007`):** `Canal420AudioManager.Awake()` runs `#if UNITY_EDITOR AutoAssignImportedClips()`, which uses `AssetDatabase` and `EditorUtility.SetDirty(this)` at Play Mode start and can mask missing serialized clip references until a standalone build is tested.

---

## 7. Procedural Graybox Pipeline, Batching & Persistence Reality

### 7.1 Procedural Generation & Runtime Batching Pipeline
`SampleScene.unity` is deterministically derived from 5 Editor generator scripts (`19,504 LOC` combined: `7,524 + 6,384 + 1,705 + 3,104 + 787`):
- `Canal420GreyboxBuilder.cs` (architecture, lighting, probes, triggers, `DayManager` wiring, `VersionMarkerName = "Greybox_Arquitetura_v53"`), partial `Canal420PropDetailBuilders.cs` (detailed furniture/props), partial `Canal420CharacterModelBuilder.cs` (5 rigged 17-bone silhouettes + `AnimatorController` + 6 clips), `Canal420PrintDetailsGenerator.cs` (printed retro labels/documents), and `Canal420RetroSurfaceGenerator.cs` (packed surface maps + 7 light cookies).
- **Edit Mode (`PropSelectionRoot`):** 273 multi-part assemblies carry `PropSelectionRoot` (`[SelectionBase]`) with zero `Lote_*` objects in `SampleScene.unity`, allowing scene-view assembly selection and individual sub-piece manipulation (verified on `Cabideiro_Entrada/Guarda_Chuva/Cabo_J_Curvo`). All 43 moving/animated pivots/subtrees preserve `BatchingStatic = false`.
- **Playable Copy (`Canal420ProcessGameScene : IProcessSceneWithReport`):** On Play Mode entry and build export, `PrepareGameGeometry()` strips `PropSelectionRoot` inside `Greybox_Arquitetura_v53` and `Ambiente_QuartoFilhas_Greybox` and invokes `BatchRoomDetails()` to combine static renderers by room, material, and shadow flags (`4,732 → 2,942` enabled renderers, `126` `Lote_*` batches).

### 7.2 Empirically Verified Manual-Edit Persistence Reality (`#17` Check B3, `#18` `GRAYBOX-001`)
Isolated Unity batchmode experiments (`Docs/Audit/Evidence/GRAYBOX_PERSISTENCE_EXPERIMENT.json`) proved:
1. **Save/Reopen:** Manual edits under `Greybox_Arquitetura_v53` (transforms, materials, mesh swaps, new children, deletions) survive normal Save/Reopen and propagate into runtime `Lote_*` batches.
2. **Silent Wipe on Regeneration (`GRAYBOX-001` — P0):** Calling `MenuBuildResidence()` — OR triggering `Canal420GreyboxBuilder`'s `[InitializeOnLoad]` `TryAutoBuildOnceOnLoad()` sentinel auto-rebuild — destroys `Greybox_Arquitetura_v53`, `Props_Dia1..3`, `Ambiente_QuartoFilhas_Greybox`, `TV_Sala`, and `Porta_Quarto_Pivot`, overwrites generated `.mat`/`.png`/`.asset` files, and silently saves `SampleScene.unity`, **permanently wiping 100% of uncaptured manual edits**.
3. **Reparenting Hazards (`QA-005`):** Reparenting a prop out of `Greybox_Arquitetura_v53` into `Casa_Base` causes **silent duplication** on rebuild (exists in both roots) and leaves **leaked `PropSelectionRoot` markers** untouched by `Canal420ProcessGameScene`.

---

## 8. Editor Tooling, Validation, Project Settings & Build Process

### 8.1 Unity MenuItems & Automated Validation Suite

| Exact MenuItem Path (Literal PT-BR) | C# Entry Point | Purpose & Verified Baseline Result (`#17`) |
|---|---|---|
| `Canal 420/Construir e Corrigir Residência Greybox Completa` | `Canal420GreyboxBuilder.MenuBuildResidence()` | Full idempotent v53 rebuild + scene save (**destructive to manual edits**). |
| `Canal 420/Validar Referências da Cena Aberta` | `Canal420SceneValidator.ValidateOpenScene()` | Structural, inventory ID, lighting, static-flag & reference validation (**0E/0W**). |
| `Canal 420/Auditoria Espacial (Z-Fighting, Frestas e Ancoragem)` | `Canal420SceneValidator.AuditSceneGeometry()` | Z-fighting, watertight meshes, grounding, climax clear-zone audit (**0E/0W**). |
| `Canal 420/Executar Auditoria e Testes de Iluminação` | `Canal420LightingTests.MenuRunAllSuite()` | Runs 26 EditMode tests + both scene validators. |
| `Canal 420/Assar Occlusion Culling (Umbra)` | `Canal420GreyboxBuilder.MenuBakeOcclusionCulling()` | Re-bakes Umbra occlusion (`OcclusionCullingData.asset`: `365,142 B`). |
| `Canal 420/Exportar Jogo para Windows (.exe)` | `Canal420BuildHelper.BuildWindowsStandalone()` | Windows64 (`Mono2x` override), `Builds/Windows/Canal420.exe` (no batch entry). |
| `Canal 420/Exportar Jogo para macOS (.app)` | `Canal420BuildHelper.BuildMacOSStandalone()` | macOS ARM64 (`IL2CPP`), `Builds/macOS/Canal 420.app` (+ `BuildMacOSStandaloneBatch()`). |

- **Serialized Compilation (Verified PASS — 0E / 0W, 4.41s):**
  ```bash
  while ! mkdir "${TMPDIR:-/tmp}/canal420_build.lock" 2>/dev/null; do sleep 1; done
  trap 'rmdir "${TMPDIR:-/tmp}/canal420_build.lock" 2>/dev/null' EXIT
  dotnet build "Assembly-CSharp.csproj" && dotnet build "Assembly-CSharp-Editor.csproj"
  ```
- **Test Suite Reality (`#17`, `QA-001`..`QA-006`):** 26 EditMode `[Test]` + 7 `[UnityTest]` (33 total). In isolated batchmode (`-testPlatform EditMode`), 24/25 non-`PlayerPrefs` tests pass and 1 (`M1VisualShadersCookiesWindowsAndParticlesInvariants`) fails deterministically on cold batchmode due to lazy `ShaderUtil.GetSRPBatcherCompatibilityCode` evaluation (`QA-003`; flips to compatible after first Metal render). All 7 PlayMode tests currently reside in `Assets/Scripts/Editor/`, so `-testPlatform PlayMode` discovers `0` tests (`QA-006`).

### 8.2 Critical Project Settings Snapshot (`ProjectSettings/`)

| Setting Area | Current Verified Value | Architectural Significance |
|---|---|---|
| Color Space / RP | `Linear` · URP Forward+ (`PC_RPAsset`) | Mandatory for HDR lighting, cookies, SSAO, Neutral tonemapping. |
| Input System | `activeInputHandler: 1` (New Input System Only) | Scripts poll `Keyboard.current`/`Gamepad.current` directly; preloaded `Assets/InputSystem_Actions.inputactions` has **0** C# refs (`BUILD-005`). |
| GC & Compilation | `gcIncremental: 1`, `useDeterministicCompilation: 1`, `allowUnsafeCode: 0` | Healthy frame-pacing & reproducibility defaults. |
| Scripting Backend | `Standalone: IL2CPP` (`Canal420BuildHelper` temporarily flips Win to `Mono2x`) | Asymmetric Windows/macOS backends (`BUILD-003`); 0 runtime reflection favors IL2CPP. |
| Editor Reload / VCS | `Force Text`, `Visible Meta Files`, `EnterPlayModeOptions: 0` (Domain+Scene reload ON) | Full reload currently masks `ARCH-006` static-state leaks. |
| Layers 30 & 31 | Unnamed (`""`) in `TagManager.asset` | Hardcoded in runtime code (`30` = scattering excluded from probes/mirror; `31` = `InventoryInspectorUI` 3D stage). |
| Build Profiles / Version | `bundleVersion: 0.1.0`; `Build Profiles/{Windows,macOS}.asset` have `m_Scenes: []` | Manual builds via Build Profiles window fail unless using `Canal420BuildHelper` (`BUILD-003`). |

---

## 9. Summary of Verified Technical Debt & Active Defects

| Priority | IDs | Core Architectural / Runtime Summary |
|---|---|---|
| **P0** | `GRAYBOX-001`, `BUILD-002` *(commercial)* | Auto-rebuild/manual regeneration silently wipes manual scene edits; `PlayerPrefs`-only persistence blocks Steam Auto-Cloud & 12-day saves. |
| **P1** | `ARCH-001`, `ARCH-002`, `ARCH-003`, `GAMEPLAY-006`, `HYGIENE-001`, `HYGIENE-006`, `LIGHT-001`, `LIGHT-002`, `PERF-GPU-001..004`, `BUILD-001/003/004/005/006`, `QA-001..005` | 8-namespace circular SCC & 6,685-LOC `DayManager`; 0 `.asmdef` & misplaced PlayMode tests; fragmented modal state; hardcoded 4-day architecture; hardcoded path sites across `11` scripts (`141` unique per-asset triples / `162` non-comment sites, reconciling draft's `153`/`146`) blocking folder migration; missing scripts in `DefaultVolumeProfile.asset`; `BatchingStatic` window frost/backdrop distortion (`LIGHT-001`); URP `m_UsePipelineSettings: 1` ignoring per-light shadow bias (`LIGHT-002`); 23-shadow-map atlas downgrade & MSAA+SMAA+SSAO stacking (`PERF-GPU-001..004`); unreferenced `Shader.Find` stripping risk; localization/remapping/photosensitivity/Steamworks gaps; heavy test reflection coupling (`125` `NonPublic`). |
| **P2** | `ARCH-004..007`, `GAMEPLAY-001..005`, `GAMEPLAY-007`, `HYGIENE-002`, `QA-006..010` | 76 `Find*` lookups (`Resources.FindObjectsOfTypeAll<Transform>`); unordered `AfterSceneLoad` bootstrap; Domain Reload unsafety; runtime `#if UNITY_EDITOR` leakage; Beat D cross-wall alarm clock click; unpausable Day 4 & Day 2 News; non-reload menu door/restricted-look leaks & Journal wipe on `Continue`; Day 2 cassette audio overlap at `1.35s`; latent `HallucinationTrigger` camera-lock leak; 131 orphaned v51 `Mesh_Lote_*.asset` (`6.68 MiB` / `7.00 MB` decimal); 23-shadow-map atlas downgrade. |
| **P3** | `ARCH-008`, `ARCH-009`, `GAMEPLAY-008` | Dead container events (`OnContainerFirstOpened`/`OnLockedContainerAttempted`), dead horror director fields, `GetLampIdentifier` string allocations, orphan `M_Print_Envelope`, sRGB VCR tear `_EmissionColor`, unpaused `WaitForSeconds`, unreachable `SafeBoxPuzzle:537` check. |

---

# PART II — PROPOSED FUTURE ARCHITECTURE (STAGE 2 TARGET — NOT YET IMPLEMENTED)

> [!NOTE]
> Everything in Section 10 is an **engineering proposal** tailored for a solo indie developer scaling Canal 420 from a 4-day demo to a 12-day (~3h) commercial release. It avoids premature over-engineering (no 11-singleton explosion, no generic cinematic DSL) and invents zero future story content.

## 10. Lean Target Architecture for Stage 2 & 12-Day Campaign

### 10.1 Phased `DayManager` Decomposition (Retain Lean Orchestrator)
Instead of splitting `DayManager` into `partial` files (which keeps coupling intact) or spawning 11 new singletons, extract **4 cohesive subsystems** behind delegating facades on `DayManager` while expanding pure C# rules:

```mermaid
flowchart LR
    DM["DayManager\n(3,926 LOC post-B2-04; 0 UnityEngine.UI)\nDay lifecycle & event dispatch"]
    LIGHT["InteriorLightingController\n(2,172 LOC extracted in B2-01)\nRoom lights, emissives, RoomBounds,\ncached RoomLightRole, probe refresh queue"]
    MODAL["ModalCoordinator\n(355 LOC stack service in B2-01)\nPush/Pop tokens, atomic control,\ncursor, timeScale & audio restore"]
    COND["Day3ConditionController\n(519 LOC extracted in B2-02)\nChemical state, vertigo, crash"]
    TRANS["DayTransitionOverlay\n(797 LOC extracted in B2-02)\nFade, day cards, KENOMA logo, gaze pill"]
    BOOT["RuntimeBootstrap + SettingsStore\n(B2-02)\nDeterministic AfterSceneLoad + 16 keys"]
    RULES["DayProgressionRules\n(Pure static C#)\nDeterministic day/gate rules"]
    DATA["CampaignCatalogSO + 4 SOs\n(Implemented B2-04; Days 1-4 assets)\n+ CampaignSkuRules (CANAL420_DEMO)"]
    SAVE["SaveStorageService (B2-04)\n(Atomic JSON SaveSlotData + .bak)\nDay + Journal + Clues + Flags"]
    INPUT["InputFacade (B2-05)\n(InputSystem_Actions + Rebinds)"]
    LOC["LocalizationService (B2-05)\n(pt-BR / en-US JSON)"]

    DM --> LIGHT
    DM --> MODAL
    DM --> COND
    DM --> TRANS
    DM --> RULES
    DM --> DATA
    DM --> SAVE
    DM --> INPUT
    DM --> LOC
```

- **Explicitly Rejected Candidates (Solo-Dev Pragmatism):** `GameStateManager` (redundant over `MainMenuUI` + `DayManager`), generic `CinematicController` (replace with small `CameraControlLease` token inside `PlayerController`), merging `PsychologicalHorrorDirector` into a `NarrativeDirector` God Object.
- **Serialization Safety Rule (`B2-01`, `B2-02`, `B2-04` & `B2-05` Complete):** Moving `DayManager`'s interior lighting/probe/emissive refs onto `InteriorLightingController` (`B2-01`), `Day3ConditionController` + `DayTransitionOverlay` (`studioLogoTexture`) + `InventoryInspectorUI` (`7` `serializedPreviewTargets`) (`B2-02`), `DayManager.campaignCatalog` (`CampaignCatalog_Main.asset`) (`B2-04`, alongside `DayEnvironmentalLoreAndSaveBridge` keeping `DayManager` at `3,926` LOC), and `DayManager.inputActions` (`Assets/InputSystem_Actions.inputactions`, `B2-05`) was completed alongside `Canal420GreyboxBuilder.cs` + `Canal420SceneValidator.cs` updates and isolated-rehearsal-verified `SampleScene.unity` rebuilds (`0` lost bindings, `0` duplicates). Any future serialized moves follow the same atomic rebuild rule.
- **Persistence, 12-Day Campaign & Accessibility/Input/Localization (`B2-04`–`B2-05` Complete):**
  - `Assets/Scripts/Core/Persistence/{SaveSlotData,SaveStorageService}.cs`: Atomic `.tmp` write + flush + `File.Replace` to `Application.persistentDataPath/saves/slot_0.json` + `.bak` corruption fallback, one-time legacy `Canal420_SavedDay` migration from `PreferenceStore`, test-root isolation (`OverrideSaveRootForTests` + `SessionState` + `SubsystemRegistration`), and full `[J]` Journal + `completedFlags` + `carryOverItemIds` hydration on `MainMenuUI.Continue` (`QA-SYS-04`).
  - `Assets/Scripts/Core/Campaign/{CampaignCatalogSO,DayDefinitionSO,DocumentDefinitionSO,ItemDefinitionSO,LightingMoodPresetSO}.cs`: Lean 5-`ScriptableObject` schema with Days 1–4 generated under `Assets/Resources/Campaign/` via `Canal420CampaignAssetGenerator` and `CampaignSkuRules` (`CANAL420_DEMO` `4`-day cap vs `12`-day full campaign ceiling).
  - `Assets/Scripts/Core/InputFacade.cs` + `Assets/InputSystem_Actions.inputactions`: Action-based New Input System wrapper for all 12 gameplay/UI verbs (`Move`, `Look`, `Interact`, `Crouch`, `Sprint`, `Zoom`, `Flashlight`, `FocusFlashlight`, `ObjectiveHUD`, `Journal`, `Inventory`, `Pause`) with interactive rebinding, persisted overrides via `SettingsStore`, Reset-to-Defaults, and per-verb Hold/Toggle modes.
  - `Assets/Scripts/Core/LocalizationService.cs` + `Assets/Resources/Localization/{pt-BR,en-US}.json`: Key-based UI/prompt/document/menu localization (`pt-BR` verbatim with `roteiro_completo_canal_420.md` per `ADR-007`; 3D Santos textures untouched PT-BR per `ADR-006`) + `MainMenuUI` Photosensitivity Notice, `Reduced Flashing` strobe/flicker clamping, and 4 grouped `AudioBus` sliders.

### 10.2 4-Assembly (4 `.asmdef`) Split (**Implemented In Place in `B2-03`**, `PDR-P08` Physical Moves Deferred)
Fine-grained per-namespace `.asmdef` (8 runtime assemblies) is unnecessary at solo-indie scale. The 4 `.asmdef` layout is now **active in place under `Assets/Scripts/` and `Assets/Tests/`** (keeping `Assets/_Project/` folder moves deferred per `PDR-P08`):
1. `Assets/Scripts/Canal420.Runtime.asmdef` (`Canal420.Runtime`) — References `Unity.InputSystem`, `Unity.RenderPipelines.Universal.Runtime`, `Unity.RenderPipelines.Core.Runtime`, `UnityEngine.UI`; `Assets/Scripts/Core/AssemblyInfo.cs` exposes `InternalsVisibleTo` for `Canal420.Editor`, `Canal420.Tests.EditMode`, and `Canal420.Tests.PlayMode`.
2. `Assets/Scripts/Editor/Canal420.Editor.asmdef` (`Canal420.Editor`, `includePlatforms: ["Editor"]`) — References `Canal420.Runtime`, URP Editor/Runtime, InputSystem, UGUI; `EditorAssemblyInfo.cs` exposes `InternalsVisibleTo("Canal420.Tests.EditMode")`.
3. `Assets/Tests/EditMode/Canal420.Tests.EditMode.asmdef` (`Canal420.Tests.EditMode`, `Editor`, `UNITY_INCLUDE_TESTS`, `nunit.framework.dll`) — Houses the 6 domain EditMode fixtures (`LightingInvariantTests`, `GeometryAnchorTests`, `ShaderBatchingTests`, `AudioInvariantTests`, `UIModalInvariantTests`, `NarrativeProgressionTests`), `Canal420TestHelpers`, and the thin `Canal420LightingTests` runner (`45` `[Test]` total).
4. `Assets/Tests/PlayMode/Canal420.Tests.PlayMode.asmdef` (`Canal420.Tests.PlayMode`, All platforms, `UNITY_INCLUDE_TESTS`, `nunit.framework.dll`) — Houses `Canal420PlayModeTests` (`12` `[UnityTest]` cases migrated to `SceneManager.LoadSceneAsync`, executing natively under `-testPlatform PlayMode`).

*(Scene serialization impact: **Zero loss** — `.meta` GUIDs for relocated test files preserved via `AssetDatabase.MoveAsset` and `SampleScene.unity` was verified with `0` missing scripts across all 4 assemblies. Serialized build command: `dotnet build Canal420.Runtime.csproj && dotnet build Canal420.Editor.csproj && dotnet build Canal420.Tests.EditMode.csproj && dotnet build Canal420.Tests.PlayMode.csproj`.)*

### 10.3 Data-Driven 12-Day Campaign & Atomic JSON Save Architecture
- **5 `ScriptableObject` Data Schemas (`Assets/_Project/Data/`):** `CampaignCatalogSO` (ordered days `1..12` + `CANAL420_DEMO` cap), `DayDefinitionSO` (spawn, psychological/chemical mood, `LightingMoodPresetSO`, audio mood, objectives, unlock rules, door/container/clock states, horror schedule, and **`GameObject dayPropsPrefab`** instantiated/destroyed per day so `SampleScene.unity` stays flat at ~5,500 GOs instead of bloating to >15,000 GOs!), `DocumentDefinitionSO` (localization keys), `ItemDefinitionSO` (direct `inspectPreviewPrefab`, eliminating `Resources.FindObjectsOfTypeAll<Transform>()`), and `LightingMoodPresetSO`.
- **Atomic JSON `SaveSlotData` (`Application.persistentDataPath/saves/slot_0.json`):** Persists `schemaVersion`, `currentDayIndex`, `completedFlags`, `discoveredDocumentIds`, `discoveredClueIds`, and `carryOverItemIds` via `.tmp` write + atomic replace — enabling full `[J]` Journal continuity across `Continue`, 12-day scaling, and Steam Auto-Cloud compatibility.

### 10.4 Target Folder Layout & Graybox Persistence Prerequisites
- **Batch 0 Prerequisite (`HYGIENE-006` — Implemented & Verified in `B1-02`, Batches 1–7 Deferred per `PDR-P08`):** Hardcoded path sites across all **`11` scripts** (`141` unique per-asset triples / `162` Stage 1.5 non-comment sites / `205` post-`B1-01` `"Assets/..."` sites across `9` Editor + `2` Runtime scripts — reconciled in [RESTRUCTURING_PLAN.md](Docs/Production/RESTRUCTURING_PLAN.md) §3.1) are now centralized into Runtime-visible **`Assets/Scripts/Core/Canal420AssetPaths.cs`** (`#if UNITY_EDITOR` around `"Assets/..."` constants so `Canal420AudioManager.cs` and `DayManager.cs` compile across `.asmdef` boundaries; `0` raw `"Assets/"` literals remain outside it), with `[InitializeOnLoad]` auto-rebuild disarmed (`B0-01`). Folder moves into `Assets/_Project/` (`Batches 1–7`) remain **explicitly deferred per `PDR-P08`** until explicit owner Go after room/asset passes stabilize.
- **3-Phase Graybox Manual-Edit Persistence (`GRAYBOX-001`):** (1) Disarm automatic rebuild/auto-save + pre-rebuild diff detector & backup; (2) `stableId` + `Canal420SceneOverrides.asset` ScriptableObject override ledger + Capture Diff tool; (3) incremental Prefab/FBX graduation for hero/organic assets while retaining procedural architecture.
