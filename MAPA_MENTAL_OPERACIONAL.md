# Operational Mental Map — Canal 420

> **Mandatory Operational Reference & Maintenance Policy**
> Read this map, [ARCHITECTURE.md](ARCHITECTURE.md), and [AGENTS.md](AGENTS.md) before making code or scene changes. After every modification, review this map and update every affected section in the same delivery (dependencies, initialization hooks, day flows, modals/controls, impact matrix, invariants, and tests). Whenever a defect or divergence is resolved, record the fix and its verification method.
>
> **Audit Baseline:** `C420-AUDIT-20261216-5c74d55` · **Branch:** `experimental/nova-versao` (`5c74d55`) · **Protected Reference:** `main` (`a585949`)
> **Engine & Stack:** Unity 6 (`6000.5.0f1`) · URP `17.5.0` Forward+ (`PC_RPAsset` / `PC_Renderer`) · New Input System (`1.19.0`) · UGUI (`2.5.0`) · Test Framework (`1.7.0`)
> **Single Scene:** `Assets/Scenes/SampleScene.unity` (`Greybox_Arquitetura_v54` — editable scene; runtime batches generated on the playable copy) · **Official Script (PT-BR):** [roteiro_completo_canal_420.md](roteiro_completo_canal_420.md)
> **Canonical Audit Evidence:** [PREFLIGHT_MANIFEST.json](Docs/Audit/Evidence/PREFLIGHT_MANIFEST.json) · [WAVE1_SYSTEMS_D01_D09.md](Docs/Audit/Evidence/WAVE1_SYSTEMS_D01_D09.md) · [DECISIONS.md](Docs/Production/DECISIONS.md)

---

## Verified Baseline & Historical Provenance (`v50`–`v53`)

**2026-12-16 — Stage 1 Technical Audit (`C420-AUDIT-20261216-5c74d55`, `v53` Verified State):**
- **Codebase & Integrity:** 42 C# scripts (63,761 LOC across 10 namespaces; 0 `.asmdef`; 8 runtime namespaces form 1 circular SCC), 6 custom URP shaders, 853 assets / 888 `.meta` files (0 missing/orphaned `.meta`, 0 duplicate GUIDs, 76/76 audio clips scene-referenced with `preloadAudioData: 1`).
- **Editable Scene vs. Playable Copy (`v53`):** `SampleScene.unity` contains **5,414 GameObjects**, **273 `PropSelectionRoot`** assemblies, **0 `Lote_*`** objects, and `Assets/Scenes/SampleScene/OcclusionCullingData.asset` (**365,142 bytes**). On Play Mode / build (`Canal420ProcessGameScene`), static batching reduces enabled `MeshRenderer`s from **4,732 → 2,942 (`-37.8%`)** into **126 `Lote_*`** batches while preserving **139,690 triangles / 213,460 vertices**. Loaded runtime project assets total **98.30 MB**.
- **Isolated Verification Results (macOS Apple M5, Unity `6000.5.0f1`):** Serialized `dotnet build` **PASS (0E/0W)**; `Canal420SceneValidator.ValidateAllBatch()` **PASS (0E/0W)**; EditMode suite **24/25 PASS, 1 deterministic cold-batchmode FAIL** (`M1VisualShadersCookiesWindowsAndParticlesInvariants` due to lazy `ShaderUtil.GetSRPBatcherCompatibilityCode` prior to Metal render — flips to compatible after first render; `QA-003`), with 8 `PlayerPrefs`-touching tests skipped in Stage 1 for host isolation. Live Metal 4 telemetry captured a URP warning: `23` additional punctual light shadow maps downgraded in the `4096×4096` shadow atlas (`QA-010`).
- **Missing Historical Files (Broken Links Removed):** Seven legacy documents referenced by earlier versions of this map (`Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md`, `Docs/RoomOverhaul/Revisao-manual-v53.md`, `Docs/RoomOverhaul/Canal420-Manual-v52.zip`, `Docs/Difusao-v49/Canal420-difusao.html`, `Docs/Luz-v49/Canal420-luz.html`, `Docs/Visual-v49/Canal420-v49.html`, `Docs/Visual-v49/amostras.csv`) do **not exist on disk or in Git history** (verified in [PREFLIGHT_MANIFEST.json](Docs/Audit/Evidence/PREFLIGHT_MANIFEST.json); `BUILD-009` / `HYGIENE-008`). Their preserved numerical invariants remain tracked below where confirmed in C# source.

**Preserved Historical Overhaul Milestones (Implemented in Builder `v50`–`v53`):**
- **`v53` (Manual Composition Sync):** 5,414 objects, 273 selectable assemblies (`PropSelectionRoot`), `0` `Lote_*` in editable scene; clear rug centers, kickplate-free doors, single umbrella on `Cabideiro_Entrada`, bookshelf photo frame turned toward wall, 2× `Mesh_Travesseiro_Macio` in Master Bedroom, 3 hinges per wardrobe leaf, printed calculator tape in Office.
- **`v52` (Selection & Pivots):** Introduced `PropSelectionRoot` (`[SelectionBase]`) and `Canal420ProcessGameScene` (`IProcessSceneWithReport`) separation; verified `Cabideiro_Entrada/Guarda_Chuva/Cabo_J_Curvo` local pivot editing propagates into runtime batches.
- **`v51` (Room 3 Overhaul — `Corredor_AlaLeste`):** Upgraded mitered picture frames (`CreateFramedPicture`), beveled mail bundles (`BuildUnopenedMailBundle`), Yale/Papaiz keys (`BuildDetailedKeyWithTag`), `Porta_Rua_Folha` hardware/12-link chain, `Capacho_Entrada`, `Cabideiro_Entrada`, `Passadeira_Corredor` (`X <= 2.003 m`), `Aparador_Telefone_Corredor`, `Secretaria_Eletronica_D1/D2/D3` (`Plugue_DC_Desconectado` on Day 3, zero phone ringing), recessed `Cofre_Parede_1009` (`X >= 2.5215 m`), `Lascas_Gesso_Quadro_1/2`, and 3 L-corridor spots (`Luz_Corredor_Oeste/Centro/Leste`).
- **`v50` (Room 1 Overhaul — `Quarto_Casal`):** Upgraded shared architectural hardware/moldings/windows/switches, Master Bedroom chiaroscuro (`Luz_Quarto_Cian` + `Luz_Abajur_Margaret`), and post-review removals (`Espelho_Penteadeira_Comoda`, `Quadro_Parede_Leste_Quarto`, `Lixeira_Quarto`, `Cesto_Roupas_Quarto`, `Quadro_Virado_Quarto`, `Caixa_Guardada_1`, `Caixa_Topo_GuardaRoupa`), keeping `M_Mirror_Glass` exclusive to the Bathroom.

---

## 1. Architecture and Real Flow Bus

### 1.1. Initialization & Hidden Editor Hooks

All scene scripts run at Unity's default execution order (`0`). Never assume relative `Awake()` ordering across components; fallback lookups and `EnsureExists()` helpers are part of the current contract.

| Phase | Hook / Attribute | Owner | Operation & Critical Side Effects |
|---|---|---|---|
| **Editor Load** | `[InitializeOnLoad]` + `delayCall` + `playModeStateChanged` | `Canal420GreyboxBuilder` (`L31`) | `TryAutoBuildOnceOnLoad()` checks ~25 scene sentinels (version marker, materials, meshes, characters, audio, colliders). **WARNING (`GRAYBOX-001` / `GRAYBOX-002`):** If any sentinel fails, it silently invokes `BuildAndFixCompleteResidence(saveScene: true)` — **wiping uncaptured manual scene edits and saving `SampleScene.unity`!** |
| **Editor Load** | `[InitializeOnLoad]` + `delayCall` + `playModeStateChanged` | `Canal420LightingTests` (`L26`) | **Previously undocumented auto-runner (`BUILD-008` / `QA-007`):** `TryRunDeferredEditorCheck()` checks `SessionState` (`SessionKey = "Canal420_LightingTests_Verified_v71"`) and automatically runs all 26 lighting tests + `ValidateOpenScene()` + `AuditSceneGeometry()` once per Editor session when entering Edit Mode. |
| **Before Scene Load** | `[InitializeOnLoadMethod]` + `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` | `DayManager.UploadRoomBounds()` (`L3648-3656`) | Uploads global `_CanalRoomBounds` shader array (`RoomBounds`) and zeros `_Canal420DawnFactor`. |
| **`Awake`** | MonoBehaviour | `DayManager` (`L254`) | Sets `Instance` *(no duplicate guard)*, restores brightness/shadow `PlayerPrefs`, resolves/creates HUD, audio, flashlight, horror director, settings, and overlay; prepares lighting, spawns, and transition canvas. |
| **`Awake`** | MonoBehaviour | `PlayerController` (`L226`) | Initializes `CharacterController`, camera, stance, dimensions (`height=1.80`, `radius=0.30`, eye `1.65`), and disables extra colliders on the player. |
| **`Awake`** | MonoBehaviour | `InteractionSystem` (`L162`) | Sets `Instance` *(no duplicate guard)*, initializes raycast origin, procedural HUD, 5-state reticle, subtitle `PlayerPrefs`, and `InventoryState.OnItemAdded` subscription. |
| **`Awake`** | MonoBehaviour | `Canal420AudioManager` (`L381`) | `InitializeBusStates()` → `WarnIfSerializedClipsMissing()` *(non-mutating runtime parity; `AutoAssignImportedClips()` removed per `ARCH-007` / `BUILD-007`, `B1-04`)* → `ApplyImportedOverrides()` → `SynthesizeMissingProceduralFallbacks()` → `SetupCoreAudioSources()` → reads `"Canal420_MasterVolume"`. |
| **`Awake`** | MonoBehaviour | `SanityEffects` (`L152`) | Sets `Instance` *(no duplicate guard)*, resolves `Volume`, initializes post-FX overrides, reads brightness/shadow `PlayerPrefs`. |
| **`Awake`** | MonoBehaviour | `GameSettingsUI` (`L360`) | Loads 16 `PlayerPrefs` keys, enumerates `Screen.resolutions`, applies VSync, and builds 4-tab UI. |
| **`Awake`** | MonoBehaviour | `ObjectiveHUD` (`L86`), `HorrorScreenOverlay` (`L55`), `ProceduralCRTFeed` (`L91`), `AtmosphericParticlesController` (`L116`), `FaucetWaterController` (`L74`) | Initialize singleton/active instances, reset `IsBlockingModalOpen = false` / `lastModalClosedFrame = -100`, build procedural UI/textures/particles. |
| **`OnEnable`** | MonoBehaviour | `DayManager` (`L329`), `SafeBoxPuzzle` (`L122`) | `DayManager` subscribes to 7 static C# events + 2 instance door events (`SubscribeDoorEvents()`); `SafeBoxPuzzle` subscribes to `InventoryState.OnItemAdded`. |
| **`Start`** | MonoBehaviour | `DayManager` (`L304`), `PlayerController`, `GameSettingsUI`, `TVController`, `ProceduralCRTFeed`, `AtmosphericParticlesController` | `DayManager.Start()` checks `MainMenuUI.ShouldDeferDayStartToMainMenu()` to defer Day 1 startup until `AfterSceneLoad` menu bootstrap; other components apply preferences and audio/probe bindings. |
| **After Scene Load** | `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` | `DocumentJournalUI` (`L84`), `InventoryInspectorUI` (`L80`), `MainMenuUI` (`L124`) | Unordered bootstrap (`EnsureExists()`), subscribe persistently to `SceneManager.sceneLoaded` (guarded by static booleans — **unsafe if Domain Reload is disabled**; `ARCH-006`). `MainMenuUI` calls `ShowMainMenu()` → `DayManager.EnterMainMenuShowcase()`. |

> **Hierarchy & Layer Hygiene:** Transient HUD/settings/menu objects (`HUD_Objetivos_Auto`, etc.) must never be saved into `SampleScene.unity`. Layer `30` (unnamed in `TagManager.asset`) isolates volumetric scattering excluded from probes/mirror (`AtmosphericParticlesController.ScatteringLayer`); Layer `31` (unnamed) hosts `InventoryInspectorUI`'s isolated 3D camera at `(0, -500, 0)` (disabled when closed).

### 1.2. State Ownership

| Class | Verified Owned State |
|---|---|
| `DayManager` (`3,948` LOC post-`B2-02`) + `InteriorLightingController` + `Day3ConditionController` + `DayTransitionOverlay` | `currentDay`, `isTransitioning`, `demoEnded`, `completedDay1Tasks`, `completedDay2LinearEvents`, `completedDay3Clues`, `daughtersRoomVisit`, coroutines, prop groups (`Props_Dia1..3`, `Quarto_Filhas`), Margaret climax, Day 4 epilogue (`0` `UnityEngine.UI`); `InteriorLightingController` (`2,172` LOC) owns lighting/emissives/`RoomBounds`/probe queue (`B2-01`); `Day3ConditionController` (`519` LOC) owns Day 3 chemical vertigo/stimulant/crash & `DayTransitionOverlay` (`797` LOC) owns fades/day cards/KENOMA logo/gaze pill (`B2-02`). |
| `DayProgressionRules` (85 LOC) | Pure static progression logic (`CanStartDay2News`, `NextDay3Objective`, `CanonicalClueId`) + `DaughtersRoomVisit` trap timer/interaction state. |
| `NarrativeTime` (22 LOC) | Static pause-aware wait helper (`NarrativeTime.Wait`) synchronized to `ObjectiveHUD.IsGameplayInputSuppressed`. |
| `InventoryState` (259 LOC) | Static `heldItems`, `acquisitionOrder`, `acquiredDays`, `itemCatalog` (8 canonical IDs), `OnItemAdded` event. |
| `PlayerController` (1,530 LOC) | `PlayerController.Instance` singleton (`B2-02`), movement, look, M3 verbs (crouch/zoom/sprint), FOV, stride-driven footsteps, `EnableRestrictedLook`, chemical modifiers (`SetDepressantEffect`, `SetActivatingDrugEffect`, `SetChemicalVertigo`), horror camera sway, `SubsystemRegistration` reset (`B2-02`). |
| `InteractionSystem` (2,150 LOC) | Current `IInteractable`, 2-stage zero-GC raycast/spherecast, prompt pill, 12-item subtitle queue, 4-style modal document reader, pickup toast. |
| `TVController` (1,230 LOC) | `currentState`, `day1ChannelIndex`, `canal420ResistanceStep`, Day 2 News resistance, sofa/TV choreography. |
| `InspectableObject` (806 LOC) | Single-use state (`hasInteracted`), `requiredItemId`, `grantsItemId`, readable document payload, multi-use consumable count (`consumedUseCount`), answering machine tape playback & alert LED. |
| `DoorInteractable` / `AnimatedContainerInteractable` | Lock state, `PlayerHasSafeKey` (delegates to `InventoryState.SafeCorridorKeyId`), hinge/drawer progress, interior access gating (`currentProgress >= 0.72f`), door-settled probe refresh notification. |
| `SafeBoxPuzzle` (1,091 LOC) | `SafeStage` (5 stages), `currentInput`, `isRevealed`, `requiresCircuitPower`, 3D framing, keypad modal, latch/door animation, brass key pickup. |
| `ObjectiveHUD` + `ModalCoordinator` (`355` LOC, `B2-01`) | Single visible pending task, expand/collapse state, ref-counted `PushEventHide`/`PopEventHide`, global modal gate (`CanOpenGameplayModal`, `IsBlockingModalOpen`, `IsAnyBlockingModalActive`, `WasModalClosedRecently`) backed by `ModalCoordinator` stack/token baseline capture & atomic restore (`B2-01`). |
| `DocumentJournalUI` (1,077 LOC) | In-memory session lists of discovered documents (9 total) and clues (17 automatic triggers). **Not persisted to disk.** |
| `MainMenuUI` / `GameSettingsUI` / `SettingsStore` | `Canal420_SavedDay` (`1..3` in `PreferenceStore`), live 3D showcase, End Screen, 4-tab options & all 16 settings keys centralized in `SettingsStore` (`B2-02`), initialized deterministically via `RuntimeBootstrap` (`B2-02`). |
| `Canal420AudioManager` (4,267 LOC) | 8 `AudioBus` states, `Canal420MasterLimiter`, 21 occlusion slots, 7 reverb profiles, power grid flag, rain/fridge/ballast/Day 4 ambience, procedural DSP fallbacks. |
| `PsychologicalHorrorDirector` (990 LOC) | Contextual domestic horror beats, cooldowns, room-bound checks (missing on Beat D — `GAMEPLAY-001`), flashlight anomalies, watcher orchestration. |
| `SanityEffects` / `HorrorScreenOverlay` | URP `Volume` psychological presets, chemical modulation, `safeLift`, 5 procedural subliminal textures (`SubliminalType`). |

### 1.3. Event Bus & Verified Subscription Contracts

```mermaid
flowchart TD
    P["PlayerController"] --> I["InteractionSystem"]
    I --> O["InspectableObject"]
    I --> D["DoorInteractable"]
    I --> T["TVController"]
    I --> S["SafeBoxPuzzle"]
    O -->|OnTaskCompleted| M["DayManager"]
    O -->|AddItem| V["InventoryState"]
    D -->|OnLockedAttemptEvent /\nOnUnlockedAndOpenedEvent| M
    T -->|TransitionToDay /\nOnMissingRemoteBatteriesAttempted| M
    S -->|OnSafeUnlockedGlobal /\nOnSafeNoPowerExamined| M
    S -->|PlayerHasSafeKey| V
    H["HallucinationTrigger"] -->|OnHallucinationCompleted| M
    F["FallingPictureFrame"] -->|OnPictureFrameFell| M
    V -->|OnItemAdded| J["InteractionSystem + SafeBoxPuzzle + DocumentJournalUI"]
    O -->|OnTaskCompleted| J2["DocumentJournalUI"]
    M --> U["ObjectiveHUD"]
    M --> A["Canal420AudioManager & Lighting"]
    M --> E["PsychologicalHorrorDirector & SanityEffects"]
    M --> P
```

Concrete subscription contracts in `DayManager.OnEnable()` (`L329-339`) and `OnDisable()` (`L341-360` — all paired):

| Emitter / Event | Subscriber Method | Effect |
|---|---|---|
| `InspectableObject.OnTaskCompleted` | `DayManager.HandleTaskCompleted` | Updates progression, HUD, Day 3 clue queue, chemical state, and Day 2 beckon cue *(fires prematurely before doc/tape finishes — `GAMEPLAY-004`)*. |
| `InspectableObject.OnLockedRequirementAttempted` | `DayManager.HandleLockedRequirementAttempted` | Reveals hidden sub-objectives for `pegar_fita_banheiro_dia2` and `pegar_fusivel_dia3`. |
| `officeDoor.OnLockedAttemptEvent` | `DayManager.HandleOfficeDoorLockedAttempt` | Reveals `pegar_chave_escritorio`. |
| `officeDoor.OnUnlockedAndOpenedEvent` | `DayManager.HandleOfficeDoorUnlocked` | Completes key and `destrancar_escritorio_dia1` objectives. |
| `corridorLockedDoor.OnLockedAttemptEvent` | `DayManager.HandleCorridorDoorLockedAttempt` | Runs Day 2 locked-door scare and records `sussurros_porta_trancada`. |
| `corridorLockedDoor.OnUnlockedAndOpenedEvent` | `DayManager.HandleCorridorDoorUnlockedDay3` | Arms `TriggerMargaretAttackSequence()` / `RunMargaretDoorTrapSequenceRoutine()`. |
| `TVController.OnMissingRemoteBatteriesAttempted` | `DayManager.HandleDay1MissingRemoteBatteries` | Reveals `pilhas_controle_task`. |
| `HallucinationTrigger.OnHallucinationCompleted` | `DayManager.HandleHallucinationCompleted` | Arms next Day 2 corridor trigger and registers progress. |
| `FallingPictureFrame.OnPictureFrameFell` | `DayManager.HandleDay3PictureFrameFell` | Completes `retrato_margaret_dia3` and routes next objective via `DayProgressionRules.NextDay3Objective`. |
| `SafeBoxPuzzle.OnSafeNoPowerExamined` | `DayManager.HandleDay3SafeNoPowerExamined` | Promotes `restaurar_energia_dia3`. |
| `SafeBoxPuzzle.OnSafeUnlockedGlobal` | `DayManager.HandleDay3SafeUnlocked` | Starts `RunDay3SafeUnlockedSiegeRoutine()`, prepares `Quarto_Filhas`, reveals `destrancar_porta_dia3`. |

- **`InventoryState.OnItemAdded` (3 runtime subscribers, all paired):** `InteractionSystem.HandleInventoryItemAdded()` (toast), `SafeBoxPuzzle.HandleItemStateChanged()` (visor power refresh), `DocumentJournalUI.HandleItemAddedForClue()` (`fita_1009`, `chave_arquivo_pessoal`, `cofre_1009`). `DocumentJournalUI` also subscribes to `InspectableObject.OnTaskCompleted` (`HandleTaskCompletedForClue`).
- **Dead / Unused Hooks (`ARCH-008`):** `AnimatedContainerInteractable.OnContainerFirstOpened` (`L18`) and `OnLockedContainerAttempted` (`L19`) have **0 subscribers**. All 8 serialized `UnityEvent` fields have **0 persistent listeners** in `SampleScene.unity`.
- **Core Contract:** Progression truth lives in `DayManager` + `DayProgressionRules`. `ObjectiveHUD` is a view only; completing a HUD entry without updating `DayManager` does not advance the game.

---

## 2. Days 1–4 State Machine and Critical Couplings

### 2.1. Centralized Transition Pipeline
`TransitionToDay()` → `TransitionRoutine()` → `ApplyDaySetupImmediate()` → `RestorePlayerControlForCurrentDay()`:
1. Guards re-entrancy via `isTransitioning`.
2. Cancels transient coroutines via `StopTransientDayCoroutines()` (which calls `CancelRuntimeProbeRefresh()`, preserving any in-flight GPU cubemap ticket).
3. Closes active modals, clears prompts/subtitles, locks player controls.
4. Fades out, clears post-FX/audio/chemical spikes, resets scene groups, doors, containers, interactables, safe, portrait, clocks, watchers, lighting, probes, and horror director.
5. Plays day title card + wakeup beat, restores player controls, and reveals `ObjectiveHUD`.

### 2.2. Day 1 — Burnout (Sunday, `29/10/1995`)
- **State:** `PsychologicalState.Day1_Burnout`, `Spawn_Dia1`, normal locomotion (`1.815 m/s`, stride `1.14 m`).
- **Required Tasks (`day1RequiredTaskIds`, completable in any order):** `lavar_rosto`, `checar_secretaria`, `olhar_papeis` (Doc #1), `checar_calendario`, plus `InventoryState.HasItem("pilhas_controle")` (`CanSitAtTVDay1()`). `chave_escritorio` unlocks `officeDoor` (`destrancar_escritorio_dia1`).
- **Day 1 TV Tuning Slots (`TVController.day1ChannelIndex`):** `0 = CH 04`, `1 = Static`, `2 = CH 09`, `3 = Static`, `4 = CH 17`, `5 = Static`, `6 = Canal 420`.
- `SofaTVProxy` delegates exclusively when `IsWaitingToSitDay1` is true. `RunSitDownAndTurnOnTVRoutine()` disables sofa colliders, seats the player, and enables restricted look (`38°` yaw, `-18°..+20°` pitch, `eye=1.12m`). After reaching index `6`, two further tuning attempts launch `RunDay1ChannelLockSequence()` (`TVState.Day1_LockedOn420`, 6.4s) → `Day2`.

### 2.3. Day 2 — Depressant Effect (Monday)
- **State:** `PsychologicalState.Day2_Depressant`, depressed locomotion (`1.242 m/s`, look smooth `0.16 s`, camera drop `0.11 m`, stride `0.86 m`, sprint disabled). Cinematic wakeup uses `Spawn_Sofa_Sentado` / `Spawn_Sofa_Levantar`; immediate setup uses `Spawn_Dia2_Sofa`.

```mermaid
flowchart TD
    A["pegar_fita_banheiro_dia2"] --> B["secretaria_fita_dia2"]
    B --> C["vulto_corredor"]
    C --> D["quadros_familia_alterados"]
    D --> E["pre_sussurros_corredor (env)"]
    B --> F["Attempt locked corridor door"]
    F --> G["sussurros_porta_trancada"]
    H["frascos_calmantes_dia2 (Doc #2)"] --> I{"Core clues done?"}
    B --> I
    I --> J{"Door checked OR count >= 5?"}
    G --> J
    E -.-> J
    J -->|Yes| K["DelayedDay2TVActivationRoutine -> ActivateDay2AutonomousNews"]
    K --> L["Interact with TV -> RunDay2NewsAndInvasionSequence"]
    L --> M["RecordDay2EndPose -> Day 3"]
```

- **Exact Unlock Rule (`DayProgressionRules.CanStartDay2News`, `DayProgressionRules.cs:19-24`):** Requires `!day2NewsTriggered`, BOTH `frascos_calmantes_dia2` (can be read last) AND `secretaria_fita_dia2`, plus EITHER `sussurros_porta_trancada` (checking the locked corridor door after the tape) OR `completedDay2LinearEvents.Count >= Math.Max(3, day2EventsNeededForTV)` (`5`).
- `DelayedDay2TVActivationRoutine()` waits via `NarrativeTime.Wait` for modals/document reader to close before activating `TVState.Day2_AutonomousNewsWaiting`. Interacting runs `RunDay2NewsAndInvasionSequence()` (~28s, optional `[E]` Power resistance) and calls `RecordDay2EndPose()` (consumed once on Day 3).
- **Optional VHS Side-Event:** `vhs_nao_apagar_94_opc` → `vcr_visor_opc` → `RunDay2VcrMangledTapeTearRoutine()` (`SubliminalType.Date1009` + journal clue).

### 2.4. Day 3 — Blackout, Systemic Vertigo & Revelation (`03:12`)
- **State:** `PsychologicalState.Day3_Hallucinogen`. `ResolveDay3WakeupPose()` consumes the Day 2 end pose once (with chair-proximity correction; fallback `Spawn_Dia3`). Nightstand clock frozen at `03:12:00`; bookshelf clock stopped at `23:40:18`.
- **Chemical Loop:** `pegar_lanterna_dia3` equips `FlashlightController`. `UpdateDay3SystemicVertigo()` drives camera sway, heartbeat (`>= 0.45`), and thoughts (`>= 0.48`). `IsDay3PrePillGateBlocked()` always returns `false` (pills are optional, zero hard lock). `CanConsumeStimulantCapsule()` requires flashlight + no active chemical routine. `engolir_capsula_dia3` runs `RunStimulantDrySwallowRoutine()` (`2.42 m/s` stimulant speed); `arquivo_metalico_opc` (Doc #8 via `chave_arquivo_pessoal`) runs `RunNewspaperChemicalCrashRoutine()` (`4.6 s`) and arms Phase 2 vertigo if `day3CapsulesConsumedCount < 2`.

```mermaid
flowchart TD
    A["fusivel_reserva"] --> B["restaurar_energia_dia3"]
    B --> C["energia_corredor_ativa"]
    C --> D["RestoreDay3CorridorCircuitLightsRoutine"]
    E["FallingPictureFrame.FallRoutine"] --> F["SetRevealed(true)"]
    F --> G{"Safe revealed AND powered?"}
    C --> G
    G -->|Yes| H["Enter 1009 -> CodeAcceptedWaitingLatch"]
    H --> I["[E] Girar trava -> DoorOpenWaitingKeyPickup"]
    I --> J["[E] Pegar chave -> CompleteSafeKeyPickup"]
    J --> K["chave_porta_corredor + OnSafeUnlockedGlobal"]
    K --> L["Unlock corridorLockedDoor -> Quarto_Filhas"]
```

- **Order Independence (`DayProgressionRules.NextDay3Objective`):** Portrait can fall before power is restored; fuse can be collected before inspecting breaker. Clue reactions queue via `DrainDay3ClueReactions()` (waiting for document reader close; `calendario_d3_opc` and `calendario_folha_anterior_opc` share canonical ID via `CanonicalClueId`; climax cancels pending reactions).
- **`SafeBoxPuzzle` 5 Stages:** `LockedKeypad` → `CodeAcceptedWaitingLatch` → `LatchAndDoorAnimating` → `DoorOpenWaitingKeyPickup` → `Completed`. Entering `1009` unlocks the latch only; `CompleteSafeKeyPickup()` sets `DoorInteractable.PlayerHasSafeKey = true` and invokes `OnSafeUnlockedGlobal`.
- **Margaret's Climax (`DaughtersRoomVisit` + `RunMargaretDoorTrapSequenceRoutine`):**

| Condition inside `Quarto_Filhas` | Result |
|---|---|
| Entering `X >= 2.74`, `Z ∈ [0.60, 6.10]` | Completes `entrar_quarto_dia3`, hides HUD. |
| Depth `X >= 4.45` for `0.20 s` (in Z bounds) | Triggers door slam. |
| `qf_cama_filha_1` or `qf_cama_filha_2` | Schedules door slam in `1.15 s`. |
| `qf_boneca_mesa` | Schedules door slam in `0.95 s`. |
| `qf_caixinha_musica` | Plays winddown melody, schedules door slam in `2.35 s`. |
| `qf_desenho_parede_2` | Optional inspection (does not directly trigger slam). |
| `18 s` accumulated non-suppressed time inside | Fallback trigger (prevents passive softlock). |

- After `SlamShutAndLock()`, `SetPitchBlackTrapDarkness()` zeros all 8 probes and `_Canal420TrapBlackout = 1` for `0.80 s`; `RestoreJumpscareBlackoutAmbient()` sets probes to `0.08`, positions Margaret via `ComputeSafeMargaretClimaxPosition()` inside clear zone `X:[3.08, 4.78], Z:[2.15, 4.48]`, and waits up to `3.20 s` (ends early on player gaze `Dot >= 0.70` for `0.14 s`) before Margaret attack → `Day4_Prelude`.

### 2.5. Day 4 — Interactive Epilogue
- `Spawn_Dia4_QuartoFilhas`, `EnableRestrictedLook(130f, -28f, 28f, customEyeHeight: 1.30f)`, `PsychologicalState.Day4_MelancholicPrelude`, cold sodium-free dawn (`_Canal420DawnFactor`), Objective HUD hidden.
- `BuildDay4GazeTargets()` registers `desenho_parede_2`, `caixinha_musica`, `porta_quarto`, `janela_lacrada`. `WaitForDay4GazeBeatRoutine()` advances on `[E]` or sustained gaze (`0.95 s`, `Dot >= 0.88`) with timeout fallbacks. Ends with `demoEnded = true` → `MainMenuUI.ShowEndScreen()`.

### 2.6. Inventory (8 Canonical IDs) & Reset Guarantees
| Canonical ID | Day | Consumer / Role |
|---|---:|---|
| `chave_escritorio` | 1 | Unlocks `officeDoor` |
| `pilhas_controle` | 1 | Required by `TVController` / `CanSitAtTVDay1()` |
| `fita_secretaria` | 2 | Required by `secretaria_fita_dia2` |
| `lanterna_dia3` | 3 | Equips `FlashlightController`; prerequisite for `CanConsumeStimulantCapsule()` |
| `fusivel_reserva` | 3 | Required by `restaurar_energia_dia3` (`Quadro_Forca`) |
| `energia_corredor_ativa` | 3 | Non-physical state flag (`GetOwnedItems(false)` excludes it); powers `SafeBoxPuzzle` |
| `chave_arquivo_pessoal` | 3 | Unlocks `arquivo_gaveta_alta` (Doc #8 newspaper clipping) |
| `chave_porta_corredor` | 3 | Unlocks `corridorLockedDoor` via `DoorInteractable.PlayerHasSafeKey` |

- **Reset Behavior:** `InventoryState.ClearAll()` runs on every day setup; `ResetAllInspectablesInGroup` restores `hasInteracted`, `consumedUseCount`, pickup meshes, and consumable visuals; `ResetFreeInteriorDoors()` closes unlocked interior doors, while `EnterMainMenuShowcase()` & Day 2/3 setup explicitly force-close `officeDoor` and `corridorLockedDoor` and restore sofa/look state (`B1-04` resolved `GAMEPLAY-003` door/look leaks). `Canal420_SavedDay` stores only day int `1..3` in `PlayerPrefs`; `Continue` calls `DocumentJournalUI.Instance?.ClearRecords()` (`MainMenuUI.cs:642`, remaining `GAMEPLAY-003` scope for `B2-04`).

---

## 3. Modals, Pause, and Input Contract

### 3.1. Global Coordination
All 6 modal entry points (`DocumentJournalUI.OpenJournal`, `InventoryInspectorUI.OpenInspector`, `GameSettingsUI.OpenSettingsMenuAtTab`, `SafeBoxPuzzle.Interact`, `InspectableObject.Interact`, `InteractionSystem.ShowDocument`) now gate through **`ObjectiveHUD.CanOpenGameplayModal(bool allowTvTuning = false, bool allowPauseSettings = false)`** (`ObjectiveHUD.cs`). `ObjectiveHUD.IsAnyBlockingModalActive()` and `InteractionSystem.HasAnyModalOpen` aggregate all 6 modals + `MainMenuUI.IsAnyOpen`, while `ObjectiveHUD.IsGameplayInputSuppressed` covers active modals, `Time.timeScale <= 0.01f`, and the 2-frame post-close debounce (`WasModalClosedRecently(2)`).

### 3.2. Verified Modal Behavior Matrix (`M` = `IsBlockingModalOpen`, `T` = `Time.timeScale`, `A` = `AudioListener.pause`)

| Component | Entry Gate | M | T / A | Controls & Cursor | Close / Caveat |
|---|---|---:|---|---|---|
| `MainMenuUI` | `ShowMainMenu()` | `true` | `1 / false` | Unlocked; showcase camera active | `HideMainMenu()` restores player camera, `0.30 s` interact suppression. |
| `MainMenuUI` (End) | `ShowEndScreen()` | `true` | `— / —` | Unlocked; controls locked | Reloads scene via `ResetSessionForSceneReload()`. |
| `GameSettingsUI` (Gameplay) | `Esc`, `O`, `F1` → `CanOpenGameplayModal(allowTvTuning: true, allowPauseSettings: true)` | `true` | `0 / true` | Saves & locks player controls; cursor unlocked | Restores `T`/`A`/controls, `0.20 s` suppression. Pause during Day 2 News & Day 4 Prelude enabled in `B1-04` (`GAMEPLAY-002` resolved). |
| `GameSettingsUI` (Menu) | `OnOptionsClicked()` | `true` | `1 / false` | Keeps showcase camera & unlocked cursor | Returns to Main Menu keeping `M = true`. |
| `ObjectiveHUD` | `Tab` (blocked if modal active or `WasModalClosedRecently(2)`) | Queries | `— / —` | Untouched | `[TAB]` **never** closes other modals. |
| `DocumentJournalUI` | `J` → `CanOpenGameplayModal()` | `true` | `— / —` | Saves & locks controls; cursor unlocked | Restores controls, `0.24 s` suppression. |
| `InventoryInspectorUI` | `I` → `CanOpenGameplayModal()` | `true` | `— / —` | Saves & locks controls; Layer-31 stage ON | Disables stage, restores controls, `0.24 s` suppression. |
| `SafeBoxPuzzle` | `E` → `CanOpenGameplayModal()` (revealed + powered) | `true` | `— / —` | Unlocks cursor, `SmoothLookAtRoutine()` | Guards `isValidating` on keyboard & `SAIR`; restores FOV/controls, `0.26 s` suppression. |
| `InteractionSystem` (Doc) | `E` → `CanOpenGameplayModal()` | `true` | `— / —` | Unlocks cursor, logs to Journal | Min `> 2` frames & `0.25 s` close guard; restores controls, `0.26 s` suppression. |

> **World-Time Rule:** Journal, Inventory, Document Reader, and Safe Keypad keep `Time.timeScale = 1`. Any narrative timer that must pause during reading MUST use `NarrativeTime.Wait(seconds)` instead of raw `WaitForSeconds`.

### 3.3. Input Ownership Summary
- `E` / LMB / `buttonWest`: `InteractionSystem` (locked cursor, no modal).
- `Tab`: `ObjectiveHUD` (toggles objective pill; switches tabs inside Options/Journal without closing).
- `Ctrl` / `C` / `buttonEast`: `PlayerController` crouch (`1.80 → 1.08 m`, `CanStandUp()` `SphereCastNonAlloc`).
- RMB / `Z` / Left Trigger: `PlayerController` zoom (`-16°` FOV, `0.55×` sensitivity) + focused flashlight beam.
- `Shift` / Left Stick Click: `PlayerController` forward sprint (`1.32×`, disabled in depressant/crouch/zoom).
- `F` / `V`: `FlashlightController` power toggle & focused beam (`24°`, `14.5 m`, `1.75×`).
- `A/D`, `Q/E`, Scroll, LMB: `TVController` Day 1 tuning (with 3-frame post-modal debounce).

---

## 4. Change-Impact Matrix ("Changed X → Check Y → Validate With Z")

### 4.1. Validation & MenuItem Shorthand

**PlayMode `[UnityTest]` Cases (`Assets/Scripts/Editor/Canal420PlayModeTests.cs` — Editor assembly, run under `-testPlatform EditMode` filter `Canal420.EditorTools.Canal420PlayModeTests` until `QA-006` relocates them):**
- **P1:** `PlayMode_MainMenuLiveShowcaseInputIsolationAndSettingsRoundTrip`
- **P2:** `PlayMode_AudioRainDesyncOcclusionSilenceAndPausedVolumeUpdates`
- **P3:** `PlayMode_Day1ToDay4ProgressionContainersVertigoAndEndScreen`
- **P4:** `PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup`
- **P5:** `PlayMode_Day2DoorBeforeTapeAndLatePrescription`
- **P6:** `PlayMode_Day3CluesReplayAndProbeRefresh`
- **P9:** `PlayMode_B1_05_AntiEntrapmentVhsReachabilityAndAudioOcclusionParity`
- **P10:** `PlayMode_B2_02_AllSevenInventoryPreviewsAndDomainReloadDisabledThreeCycleReset`

**Editor Builders, Validators & Suites (`Canal420.EditorTools`):**
- **R:** `Canal420GreyboxBuilder.MenuBuildResidence()` — Menu: `Canal 420/Construir e Corrigir Residência Greybox Completa`
- **U:** `Canal420GreyboxBuilder.MenuBakeOcclusionCulling()` — Menu: `Canal 420/Assar Occlusion Culling (Umbra)`
- **V:** `Canal420SceneValidator.ValidateAllBatch()` / `ValidateOpenScene()` — Menu: `Canal 420/Validar Referências da Cena Aberta`
- **G:** `Canal420SceneValidator.AuditSceneGeometry()` — Menu: `Canal 420/Auditoria Espacial (Z-Fighting, Frestas e Ancoragem)`
- **E:** `Canal420LightingTests.RunAllSuiteBatch()` / `MenuRunAllSuite()` (`42` `[Test]` cases: `26` baseline + `16` Stage 2) — Menu: `Canal 420/Executar Auditoria e Testes de Iluminação` (plus `10` `[UnityTest]` cases in `Canal420PlayModeTests.cs`)
- **B:** Serialized `dotnet build` (Section 6).

### 4.2. Impact Matrix

| Changed Area | Check Coupled Files | Critical Side Effects | Validate With |
|---|---|---|---|
| **Narrative & Lore** | `DayManager.cs`, `InspectableObject.cs`, `DocumentJournalUI.cs`, `TVController.cs`, `roteiro_completo_canal_420.md` | Normalized IDs, `OnTaskCompleted` timing (`GAMEPLAY-004`), clue deduplication, journal logs, verbatim PT-BR sync. | B, E/M4, P3, P5–P7 |
| **Progression & Puzzles** | `DayManager.cs`, `DayProgressionRules.cs`, `InventoryState.cs`, `DoorInteractable.cs`, `SafeBoxPuzzle.cs`, `FallingPictureFrame.cs` | Locks, 8-ID catalog validation, circuit power, key pickup callbacks, Day 2/3 out-of-order paths, resets. | B, E/M4, P3, P5–P7 |
| **Scene, Geometry & Props** | `Canal420GreyboxBuilder.cs`, `Canal420PropDetailBuilders.cs`, `Canal420CharacterModelBuilder.cs`, `PropSelectionRoot.cs`, `Canal420SceneValidator.cs` | `VersionMarkerName` (`v53`), pivots, colliders, spawns, clear zone, `BatchingStatic`, `Canal420ProcessGameScene`, Umbra bake, manual-edit loss (`GRAYBOX-001`). | B, R, U, V, G, E, P1–P7 |
| **Lighting & Shaders** | `InteriorLightingController.cs`, `DayManager.cs`, `SanityEffects.cs`, `ProceduralCRTFeed.cs`, `MirrorHauntController.cs`, `AtmosphericParticlesController.cs`, `Canal420RetroSurfaceGenerator.cs`, `Assets/Shaders/*.shader` | Exposure, 23-shadow-map atlas (`QA-010`), HSV sat `<= 0.45`, linear `_EmissionColor`, cookies, 8 probes, SRP Batcher (`QA-003`). | B, R, V, G, E/M1, P1–P7 |
| **UI & Modals** | `ModalCoordinator.cs`, `DayTransitionOverlay.cs`, `RuntimeBootstrap.cs`, `SettingsStore.cs`, 5 `Canal420.UI` scripts, `InteractionSystem.cs`, `SafeBoxPuzzle.cs`, `PlayerController.cs` | `CanOpenGameplayModal`, `ModalCoordinator` stack/restore, cursor, `Time.timeScale`, `AudioListener.pause`, Day 4/News pause (`GAMEPLAY-002`), non-reload menu reset (`GAMEPLAY-003`), 7 serialized `[I]` preview targets. | B, R, V, G, E/M3, P1–P4, P10 |
| **Player & Controls** | `PlayerController.cs`, `FlashlightController.cs`, `GameSettingsUI.cs`, `InteractionSystem.cs`, `DayManager.cs` | Capsule `1.80×0.30`, eye `1.65`, `CanStandUp()`, reach `3.25 m`, footsteps, zoom/sprint, sofa seating, restricted look. | B, E/M3, P1, P3, P4 |
| **Audio** | `Canal420AudioManager.cs`, `Canal420GreyboxBuilder.cs`, `DayManager.cs`, `TVController.cs`, `InspectableObject.cs`, `DoorInteractable.cs` | 8 buses, 21 occlusion slots, limiter, reverb zones, Day 3 zero phone ringing, `preloadAudioData: 1`, `#if UNITY_EDITOR` clip binding (`ARCH-007`). | B, R, V, G, E/M2, P1–P4 |
| **Horror & Climax** | `PsychologicalHorrorDirector.cs`, `HallucinationTrigger.cs`, `WatcherHallucination.cs`, `HumanoidSpasmAnimator.cs`, `DayManager.cs`, `SanityEffects.cs`, `HorrorScreenOverlay.cs` | Room-bound checks (`GAMEPLAY-001`), camera lock recovery (`GAMEPLAY-005`), climax blackout & clear zone, watcher reset vs disarm. | B, E/Phase3, P3, P4, P6, P7 (+ G/U if geo changed) |

### 4.3. Shader & Export Contracts
- **`Canal420/CRTPhosphorDisplay`:** Linear emission (`1.35` News up to `2.15` interference); `SetBroadcastCeilingDip` dims Living Room ceiling (`0.504 → 0.18`); `ProceduralCRTFeed` runs at 20 FPS sharing `Probe_Sala` (`>= 0.012` intensity hysteresis, `+0.10` max bounce gain, `>= 0.42 s` probe interval, coordinated via `IsAnyProbeRenderInFlight`).
- **`Canal420/LowPolyDirtyLit`:** Packed linear surface map (R=height, GB=derivatives, A=pigment transmission), `_CanalRoomBounds`, `OpalReturn` (joining corridor arms at `Z = 2.02 m` and bridging 3 arches with `smoothstep(-0.055, -0.005, d)`, masking undersides `Y <= 2.10 m`), `floorReturn` shadow sampling (`Y = 0.05 m`), `_PenumbraQuantBlend = 0` on walls/floors/ceilings/tiles. Rendering layers isolate direct spots (bits `0, 5`, `+6` tile) from `OpalReturn` (bit `4` + room bits `1–3`).
- **`Canal420/NightWindowBackdrop`:** Driven by `_Canal420TrapBlackout` (zeroed during climax blackout) and `_Canal420DawnFactor` (sodium-free Day 4 dawn).
- **`Canal420/RainyWindowGlass`:** Premultiplied alpha (`Blend One OneMinusSrcAlpha`, `_ALPHAPREMULTIPLY_ON`).
- **`Canal420/PlanarMirror`:** `MirrorHauntController` `352×380` HDR RT (20 Hz stationary, instant on motion/apparitions); exclusive `M_Mirror_Glass` on `Lamina_Espelho`.
- **`Canal420/VolumetricLightCone`:** Layer `30`, Mie phase + tabletop clip `_Fixture`; `FaucetWaterController.IsRunning` drives bathroom steam (`UpdateFaucetSteam()`).
- **Standalone Exports (`Canal420.Editor.Canal420BuildHelper`):**
  - Windows64: `BuildWindowsStandalone()` (`Canal 420/Exportar Jogo para Windows (.exe)`) → `Mono2x`, `Builds/Windows/Canal420.exe` (no batch entry yet; `BUILD-003`).
  - macOS ARM64: `BuildMacOSStandalone()` / `BuildMacOSStandaloneBatch()` (`Canal 420/Exportar Jogo para macOS (.app)`) → `IL2CPP`, `Builds/macOS/Canal 420.app` (unsigned/unnotarized; `BUILD-003`).

---

## 5. Red List of Invariants and Verified Defect Status

### 5.1. Structural & Geometry Invariants
| Domain | Mandatory Contract |
|---|---|
| Version Marker | `Casa_Base/Greybox_Arquitetura_v54` (`B4-02`); `Greybox_Arquitetura_v53` and older only in `LegacyVersionMarkers`. |
| Residence Shell | `13.20 × 12.20 m`, `X [-6.70, 6.50]`, `Z [-6.00, 6.20]`, height `2.74 m`. |
| Player Capsule | `CharacterController` `height = 1.80`, `radius = 0.30`, camera `Y = 1.65`. |
| Spawns | 6 configured spawns incl. `Spawn_Sofa_Levantar`; `Spawn_Dia4_QuartoFilhas.x <= 3.30`. |
| Sofa / Stove / Interaction | Sofa `>= 4` compound colliders (`Z [-2.54, -1.66]`); `Fogao/Pano_Forno_Frente` direct child (`Mesh_Pano_Forno`); `Porta_Forno_Pivot` (`porta_forno_cozinha`, `SwingHinge`, non-trigger collider); `Fogao_Interagir.minY >= 0.83`; `Estante_Sala_Interagir.maxY <= 1.66`; 5 TV-rack interaction volumes with `<= 0.001 m` overlap. |
| Climax Clear Zone | `Quarto_Filhas` `X [3.08, 4.78]`, `Z [2.15, 4.48]`, zero colliders in `Y (0.025, 1.80)`. |
| Containers / Triggers / Rigs | `>= 10` containers with valid `movingPart` (`gaveta_margaret_trancada` permanently locked; interior access requires `isOpen && !isDay2AjarActive && currentProgress >= 0.72f`); `>= 3` Day 2 triggers (`Trigger_3_SussurrosPorta` = `pre_sussurros_corredor` + `OpenDoorway`); 5 audited 17-bone skinned silhouettes (`1,200–2,500` tris, linked `Animator` + 6 clips); positive signed mesh volumes, 0 open boundary edges, 0 Z-fighting. |

### 5.2. Static Batching & Runtime Processing Invariants
- **Preserve `BatchingStatic`** on static meshes (including the 5 static interactables in `Quarto_Filhas`).
- **Remove `BatchingStatic`** from all 43 moving/animated pivots & subtrees: doors, handles, drawers, `Porta_Forno_Pivot`, `Fita_VHS_2_Grp`, `Visor_VCR`, `Tecla_Cofre_*`, anomaly chairs, `Secretaria_Eletronica_D3/LED_Mensagens`.
- Editable `SampleScene.unity` (`v54`) has **0 `Lote_*`** objects, **`5,415` GOs**, **`5,397` `Canal420AnchorId`**s, and **`336` `PropSelectionRoot`** markers across `Greybox_Arquitetura_v54`, `Ambiente_QuartoFilhas_Greybox`, `TV_Sala`, `Porta_Quarto_Pivot`, and `Props_Dia1..3` (with `PropSelectionOptOut` on `Cabideiro_Entrada/Gancho_0..3`). `Canal420ProcessGameScene.PrepareGameGeometry()` strips `PropSelectionRoot`, `PropSelectionOptOut`, and `Canal420AnchorId` across all scene roots and generates `Lote_*` batches (`127`) on the playable copy only while preserving `ShadowCastingMode` on unbatched small props (`GRAYBOX-006` resolved in `B4-02`).

### 5.3. Lighting, Materials & Audio Invariants
- `RenderSettings.skybox == null`, `RenderSettings.sun == null`, `Directional Light` / `houseMainLight` disabled and zeroed.
- Exactly **`9`** `houseInteriorLights`, **`3`** `secondaryMotivatedLights`, **`1`** `architecturalFillLights`, **`8`** `interiorReflectionProbes` (`Realtime`, `SolidColor`, `boxProjection = true`, `ViaScripting`, `IndividualFaces`, excluding Layers `30` & `31`; `DayOneProbeIntensity = 0.64`; `DoorInteractable` calls `DayManager.NotifyInteriorDoorSettled` -> `InteriorLightingController` on `0.90 s` cooldown).
- Light HSV saturation `<= 0.45f`; `_SurfaceTexStrength ∈ [0.08, 0.30]`; `M_Mirror_Glass == 1` exclusive to Bathroom mirror; `M_Clear_Glass >= 8` panes (`_ALPHAPREMULTIPLY_ON`, `SrcBlend = One`); `SanityEffects` `safeLift >= 0.0008`, `ConfigureOpticalBloom` (`threshold = 1.28`, `scatter = 0.58`, `clamp = 5.2`), 50% brightness = `+1.25 EV`, LogC contrast `2.25 / 2.75 / 2.0 / 1.5`, SSAO radius `0.21` / intensity `0.54`, 7 rebuilt light cookies, arch spill `0.15 / 0.11 / 0 / 0.10 / 0.09`, interior fog `0.0040–0.0062`.
- **Chiaroscuro Calibrations Preserved:** `Luz_Quarto_Cian` (`range 3.80`, `118°/54°`, Day 1 `0.64×`, Day 2 `0.56×`, Day 3 Restored `0.34×`, Safe Brownout `0.22×`); `Luz_Abajur_Margaret` (`range 2.75`, `0.62 / 0.44 / 0.68`, Brownout `0.26`); `Luz_Corredor_Oeste` (`range 3.35`, `122°/48°`, Brownout `0.18`), `Luz_Corredor_Centro` (`range 4.25`, `140°/48°`, `7.97°` tilt), `Luz_Corredor_Leste` (`range 3.70`, `114°/44°`).
- **Audio & Narrative:** 8 `AudioBus` channels, 21 occlusion slots (`< 8°` full, `< 35°` partial), 4 rain sources (`0.00 / 0.27 / 0.53 / 0.79`) + `580 Hz` 2D bed, zero-GC `Canal420MasterLimiter`, `ObjectiveStepTick` procedural only, `EerieLullabyHum → Foley/eerie_lullaby_vocals`, `CassetteTapeHauntD2 → Foley/cassette_tape_haunt_d2`, **zero Day 3 phone ringing** (`PhoneHalfRingAborted` never triggered; `UpdateDay3UnpluggedMachineContinuityBeat()` uses only `LED_Mensagens` + `LightSwitchClick`), `preloadAudioData: 1` on all 76 clips, PT-BR tone dry/exhausted/no puzzle hints (100% synced with `roteiro_completo_canal_420.md`).

### 5.4. Verified Active Defects vs. Demonstrably Resolved Historical Divergences

**Demonstrably Resolved Historical Items (Verified in Commit `5c74d55` — Previous Stale Map Entries Corrected):**
- **RESOLVED (previously stale `L604`):** Programmatic UI opens (`OpenJournal`, `OpenInspector`, `OpenSettingsMenu`, `SafeBoxPuzzle.Interact`, `ShowDocument`) now ALL enforce `ObjectiveHUD.CanOpenGameplayModal(...)`.
- **RESOLVED (previously stale `L611`):** `SafeBoxPuzzle.cs:726-730` displays `"Não. De novo."` (not `"Dia e mês"`) on wrong years `1992`/`1994`/`1995`, fully complying with the anti-hint narrative rule.
- **RESOLVED:** Coalesced reflection probe refresh (`RefreshProbePasses()`), single-consumption Day 2 end pose, `WatcherHallucination.ResetForDay()` vs `DisarmAndHide()`, `InventoryState.AddItem()` catalog validation, Day 1 TV tuning pause, and Living Room/Corridor room bounds (`IsInCorridorForLockedDoor` / `IsInLivingRoomForTvAnomaly`).

**Confirmed Active Defects & Technical Debt (Baseline `C420-AUDIT-20261216-5c74d55`):**

| Priority | Finding ID | Verified Defect / Fragility (`file:line`) | Operational Consequence |
|---|---|---|---|
| **P0** | `GRAYBOX-001` | `Canal420GreyboxBuilder.TryAutoBuildOnceOnLoad()` (`L167`) & `MenuBuildResidence()` silently destroy roots & save scene. | Permanently wipes manual scene edits; duplicates reparented props (`QA-005`). |
| **P0** *(commercial)* | `BUILD-002` | Persistence limited to `PlayerPrefs` (`Canal420_SavedDay` clamped `1..3` + 16 settings). | Incompatible with Steam Auto-Cloud and 12-day campaign (`GAMEPLAY-006`). |
| **P1 (Partial `B2-01` / `B2-02`)** | `ARCH-001` / `ARCH-002` / `ARCH-003` | `B2-01` extracted `InteriorLightingController` & `ModalCoordinator` (`ARCH-003` resolved); `B2-02` extracted `Day3ConditionController` & `DayTransitionOverlay`, reducing `DayManager.cs` `6,659 -> 3,948` LOC (`-2,711` LOC, `0` `UnityEngine.UI`). Remaining `ARCH-002` (4-`.asmdef` split & PlayMode assembly relocation) scheduled for `B2-03`. | Clean `DayManager` orchestration & UI decoupling complete; `.asmdef` & PlayMode assembly isolation pending `B2-03`. |
| **P1** | `HYGIENE-001` / `HYGIENE-006` | 5 missing scripts in `DefaultVolumeProfile.asset`; hardcoded path sites across `11` scripts (`141` unique per-asset triples / `162` non-comment sites, `9` Editor + `2` Runtime). | Moving folders breaks build/batching unless Batch 0 (Runtime-visible `Assets/Scripts/Core/Canal420AssetPaths.cs`) runs first; defer folder moves while manifest discrepancies remain. |
| **P1** | `QA-001` / `QA-002` / `QA-003` | `125` `BindingFlags.NonPublic` test refs; `0/27` genuine-gameplay test flows; cold-batchmode `M1VisualShaders` SRP Batcher false failure. | Fragile tests on refactor; false CI failures; automated tests do not prove full physical reachability. |
| **P2 (Resolved `B1-04`)** | `GAMEPLAY-001` | `PsychologicalHorrorDirector.cs` Beat C (`Banheiro`) & Beat D (`Casal`) now guard on `DayManager.InteriorRoom(p)`. | Resolved in `B1-04`; Master Bedroom alarm click no longer triggers from Bathroom. |
| **P2 (Resolved `B1-04`)** | `GAMEPLAY-002` | `GameSettingsUI.cs` & `ObjectiveHUD.cs` + `TVController.cs` (`NarrativeTime.Wait`) allow `ESC`/Options pause during Day 2 News & Day 4 Prelude. | Resolved in `B1-04`; Day 2 News timeline & subtitles stay synchronized across pause/resume. |
| **P2 (Partial `B1-04` / `B2-04`)** | `GAMEPLAY-003` | `EnterMainMenuShowcase()` & Day 2/3 setup now close `officeDoor`/`corridorLockedDoor` & restore `DisableRestrictedLook()`/`SetSofaCollisionEnabled(true)` (`B1-04`). `OnContinueClicked` (`MainMenuUI.cs:642-647`) still clears `[J]` Journal via `ClearRecords()`. | Door/look showcase & Day 2/3 leaks resolved in `B1-04`; Journal-clear on `Continue` remains scheduled for `B2-04`. |
| **P2 (Resolved `B1-04`)** | `GAMEPLAY-004` | `InspectableObject.cs` defers `OnTaskCompleted` until `ShowDocument` `onClosed`; `DayManager.cs` defers `PlayEastCorridorBeckonCueRoutine` (`NarrativeTime.Wait(6.35f)`) after Day 2 cassette playback. | Resolved in `B1-04`; beckon cue no longer overlaps 6.2s cassette and doc ticks fire on close. |
| **P2 (Resolved `B1-04`)** | `GAMEPLAY-005` | `HallucinationTrigger.cs` wraps `scriptCameraLook` restoration in `try/finally` + `OnDisable()`. | Resolved in `B1-04`; prevents camera softlock if `scriptCameraLook` triggers are used. |
| **P2 (Resolved `B1-04` / `B2-02`)** | `ARCH-004` / `ARCH-005` / `ARCH-006` / `ARCH-007` | `ARCH-007` (`BUILD-007`) resolved in `B1-04`; `B2-02` resolved `ARCH-004`/`005`/`006` (`PlayerController.Instance`, one-time `CacheSceneInteractiveProps` + `watchersCached`, `0` `Resources.FindObjectsOfTypeAll`, `RuntimeBootstrap`, duplicate guards, `SettingsStore`, `SubsystemRegistration` resets across all runtime static classes, `QA-SYS-06` 3-cycle pass). | `Find*` transition spikes, `Resources.FindObjectsOfTypeAll`, bootstrap races, and Domain-Reload-OFF static leaks eliminated. |
| **P1 (Resolved `B1-03`)** | `LIGHT-001` / `LIGHT-002` / `PERF-GPU-001..004` | `B1-03` unbatched window/backdrop meshes (`isPartOfStaticBatch: false`), restored 18% frost/clear glass/parallax, enabled `usePipelineSettings = false` shadow biases (`PC_RPAsset` / 24 lights + `FlashlightController`), and consolidated `LowPolyDirtyLit` / mirror passes *(shadow atlas & MSAA/SMAA/SSAO tuning tracked in `B3-01`)* | Window EditMode-vs-PlayMode parity and shadow-acne fixes verified in `B1-03`. |
| **P3 (Resolved `B1-04` / `B2-01` / `B2-02`)** | `ARCH-008` / `ARCH-009` / `GAMEPLAY-008` | `GAMEPLAY-008` resolved in `B1-04`; `ARCH-009` `GetLampIdentifier` resolved in `B2-01`; `B2-02` resolved remaining `ARCH-008`/`009` dead fields/params (`PsychologicalHorrorDirector.ConfigureForDay`), dead `AnimatedContainerInteractable` events, `TVController.SetVisualReferences` material cleanup, and `FindObjectsByType` transition scans (`PERF-CPU-002`: `11.745 ms -> 6.351 ms`, `-45.9%`). | Eliminated dead hooks and transition CPU/GC spikes. |

### 5.5. Validation Coverage Limits
`ValidateAllBatch()` runs both `ValidateOpenSceneInternal()` and `AuditSceneGeometryInternal()` (throws on errors, allows warnings). Known validator blind spots:
- Missing `FallingPictureFrame` and camera height offsets `> 0.05 m` log warnings rather than errors.
- `AuditWalkwayAndSpawnClearance()` checks 5 spawns by envelope; `Spawn_Sofa_Levantar` is checked only as a serialized reference; no full player nav/walkthrough simulation runs.
- `AuditGroupZFighting()` (`1.9 mm` AABB sweep) does not replace visual inspection of curved geometry.
- `PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup()` tests sequential open/close rather than simultaneous key chords; `PlayMode_AudioRainDesyncOcclusionSilenceAndPausedVolumeUpdates()` does not compare open-vs-closed door occlusion deltas directly.

---

## 6. Execution Protocol for Future Tasks

1. **Protect Manual Scene Edits First (`GRAYBOX-001`):** Before rebuilding or running tests that reopen `SampleScene.unity`, inspect `git status` / create a unique, non-overwriting durable recovery point **outside `Assets/` and volatile directories (`Temp/`, `/tmp/`)** (including generated dependencies and paired `.meta`, verified via an isolated restore check). Saving in Unity does **not** update `Canal420GreyboxBuilder.cs`; preserve authored state and run isolated before/after comparisons before any required rebuild ahead of `B4-01`.
2. **Scope Contracts & Couplings:** Check this map, [ARCHITECTURE.md](ARCHITECTURE.md), and the Impact Matrix (Section 4.2). Trace emitters, subscribers, normalized IDs, serialized refs, `DayProgressionRules`, resets, concurrent coroutines, and cross-day effects across Days 1–4.
3. **Edit Source of Truth:** Structural changes go into `Canal420GreyboxBuilder.cs` (or its partials). Geometry/layout changes require moving `Greybox_Arquitetura_v54` to `LegacyVersionMarkers`, bumping `VersionMarkerName` (`v54 -> v55`), and syncing `Canal420SceneValidator.cs` and tests.
4. **Synchronize Docs & Scene:** Update `roteiro_completo_canal_420.md` for any player-visible text change, plus `ARCHITECTURE.md` and this map for system changes. Rebuild via `MenuBuildResidence()` (`R`) and rebake Umbra via `MenuBakeOcclusionCulling()` (`U`) after geometry/batching edits.
5. **Serialized Build & Validation (Required 0 Errors, 0 Warnings):**
   ```bash
   while ! mkdir "${TMPDIR:-/tmp}/canal420_build.lock" 2>/dev/null; do sleep 1; done
   trap 'rmdir "${TMPDIR:-/tmp}/canal420_build.lock" 2>/dev/null' EXIT
   dotnet build "Assembly-CSharp.csproj" && dotnet build "Assembly-CSharp-Editor.csproj"
   ```
   Execute the progressive per-block gates defined in [TESTING.md](Docs/QA/TESTING.md) §2.1.D (validators `V`/`G`, safe EditMode subset excluding `M3` until `B0-03` isolates `PlayerPrefs`, then full EditMode + PlayMode `P1–P7` plus any newly added tests, and manual real-gameplay verification wherever automated tests rely on reflection injection (`QA-002`)).
6. **Visual & Lighting Verification Methodology:** Use fixed camera specs (`Y = 1.65 m`, `60°` FOV, `1280×720` or `1920×1080` matching `VIS-01..VIS-10` in `Docs/Performance/Evidence/Captures/`). Record draw calls, batches, and SRP Batcher breaks separately (Editor counters never substitute for standalone builds). For corridor diffusion inspection, sample `(-5.63, 1.65, 1.28)` looking along `(1, 0.115, 0)` on Day 1 (fixed exposure, no bloom, Layer `30` hidden), and test lighting at both `50%` and `100%` brightness with Brighter Shadows off/on across portrait, safe keypad, paper under flashlight, TV from sofa, closed doors, and Daughters' Room blackout phases.
