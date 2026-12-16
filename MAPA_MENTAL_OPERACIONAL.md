# Operational Mental Map — Canal 420

> **Mandatory maintenance for all agents**
> Read this map, the [project manual](AGENTS.md), and the [Shared Overhaul Memory Ledger](Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md) before editing. After every change, review this map and update all affected sections in the same delivery. Check dependencies, day flows, controls, impact matrix, invariants, and tests. Whenever you fix a divergence, record the fix and how it was verified. If nothing changed in the map, state that explicitly in your delivery.

**2026-12-15 — Manual review v53**

The [per-room analysis](Docs/RoomOverhaul/Revisao-manual-v53.md) distinguishes author changes from hypotheses for later passes. The [full manual scene capture](Docs/RoomOverhaul/Canal420-Manual-v52.zip) predates the rebuild. The generators reproduce the composition with 5,414 objects and 273 selectable assemblies. The current working version is v53. Entries below describe earlier versions.

Serialized compilation passed with zero errors and zero warnings. Scene rebuild, Umbra bake, scene validation, spatial audit, and all 26 EditMode tests passed. All seven PlayMode cases passed across two runs: six passed on the first run, and P1 passed after fixing shared-submesh inspection. Comparison against the capture verified hierarchy, transforms, materials, and meshes. Technical adjustments for hinges, earrings, materials, and per-day states are recorded in the analysis.

**2026-12-15 — Selection and pivots in graybox v52**

The rebuild preserved positions, rotations, and scales of the 5,536 original unbatched objects. The generated scene contains 281 selectable assemblies and zero `Lote_*` objects. All seven pieces of `Cabideiro_Entrada/Guarda_Chuva` resolve to the umbrella assembly itself when clicked in the Scene view; the Hierarchy allows moving `Cabo_J_Curvo` individually. In the isolated preview, a 12° rotation and 1 cm local offset on the handle propagated into the batch with less than 0.001 mm positional error. The playable copy produced 128 batches. Serialized compilation passed with zero errors/warnings, Umbra was rebaked, validation and spatial audit passed, and 26/26 EditMode tests passed. Running the seven PlayMode tests on v52 was not yet confirmed at that point.

**Update 2026-12-15 — Room 3 Overhaul (`Corredor_AlaLeste` / `v51`) + Shared Systems (`SH-11`–`SH-13`)**

- **Room 3 Overhaul (`Corredor_AlaLeste`) and Shared Systems (`SH-11`–`SH-13`):** recorded in [Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md](Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md). Fully preserves locked systems `SH-01`–`SH-10`; upgrades and globally locks mitered beveled picture frames `CreateFramedPicture` (`SH-11`, Z-stepped glass cracks without Z-fighting, propagating to Corridor, Living Room, and Office), beveled mail bundles `BuildUnopenedMailBundle` (`SH-12`, clean inter-layer clearance across Corridor, Living Room, and Kitchen/Dining), and Yale/Papaiz keys `BuildDetailedKeyWithTag` (`SH-13`, unobstructed bow hole and exact grounding `min.y >= 0`, Day 3 Safe and Kitchen). Details every corridor anchor (`Porta_Rua_Folha` with beveled panels, lathe-turned peephole, mail slot on the bottom rail with outward-angled flap, lock scaled to `SH-01`, thumbturn deadbolt, and 12-link tangent interlocked toroidal security chain; mitered `Capacho_Entrada`; `Cabideiro_Entrada` with turned post, umbrella hoop, pleated umbrella, coat with lapels/buttons/sleeve, and shoes shifted west clear of the bathroom door; `Passadeira_Corredor` with thin fringes, 3 diamonds, and east edge `<= 2.003 m`, `>= 13.9 cm` clear of plaster chips; `Aparador_Telefone_Corredor` with turned knobs, phone book, and `BuildDetailedBallpointPen`; `Secretaria_Eletronica_D1/D2/D3` with beveled keys, LED bezel, 6 speaker slots, and Day 3 visual clue `Plugue_DC_Desconectado` with cord routed around the back edge of the sideboard and zero phone ringing; `Cofre_Parede_1009` with stepped steel collar, door/wheel/keypad assembly 100% recessed at `X >= 2.5215 m` behind the portrait with no protrusion, felt/key contained inside the cavity, and non-static beveled keys; 2 sculpted irregular plaster chips `Lascas_Gesso_Quadro_1/2` clear of the runner rug and portrait drop path), keeping the East Wing sparse/austere (single nails on Day 2 frames) and recalibrating the 3 L-corridor spotlights (`Luz_Corredor_Oeste/Centro/Leste`) + atmospheric scattering on Days 1–3 (preserving `AssertBeamCoverage`, `Luz_Corredor_Oeste = 0.18f` in brownout, and HSV saturation `<= 0.45f`).
- **Verification status `v51`:** **100% VERIFIED IN LIVE UNITY EDITOR** — serialized `dotnet build` (`Assembly-CSharp.csproj` + `Assembly-CSharp-Editor.csproj`, **0 errors / 0 warnings**), Unity compilation (`read_console`, 0 script errors/warnings), `MenuBuildResidence` (`Greybox_Arquitetura_v51` rebuilt), `MenuBakeOcclusionCulling` (Umbra saved, 186,281 bytes), `ValidateOpenScene` (`0 errors, 0 warnings`), `AuditSceneGeometry` (`PASSED, 0 errors, 0 warnings` — 0 Z-fights, 100% watertight meshes, 100% grounded), **26/26 EditMode tests (`Canal420LightingTests`) + 7/7 PlayMode tests (`Canal420PlayModeTests`) = 33/33 PASS**, plus live URP visual inspection (Entrance/`Porta_Rua_Folha`/12-link chain/doormat, Sideboard/Answering Machine, East Corridor/Margaret's Portrait, East Wing, and Master Bedroom `Spawn_Dia1` after removals).

**Update 2026-12-14 — Room 1 Overhaul (`Quarto_Casal` / `v50`) + Shared Systems**

- **Room 1 Overhaul (`Quarto_Casal`) and Shared Systems (`SH-01`–`SH-10`):** recorded in [Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md](Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md). Globally upgrades doors/hardware/hinges, doorframes/casings/strike plates, beveled thresholds, floor doorstops, opal ceiling plafons, windows/blinds/curtains, 2-step baseboards/crown moldings, light switches/outlets, and reusable props; details the Master Bedroom ("The Split Room": west side Cian vs. east side Margaret) with `Cadeira_Valet_Quarto`, `Porta_Casacos_Quarto`, `Crucifixo_Cabeceira`, `Manta_Peseira_Casal`, sculpted `Travesseiro_Cian`, `Chinelo_Margaret_Esq/Dir`, `Porta_Retrato_Criado_Margaret`, `Frasco_Cabeceira_Cian`, and `Caneta_Agenda_D3` (`M_Mirror_Glass == 1` preserved), and recalibrates `Luz_Quarto_Cian` + `Luz_Abajur_Margaret` for psychological chiaroscuro (Days 1–3; Day 3 Safe Brownout preserved).
- **Verification status `v50`:** incorporated and **live-verified in the `v51` rebuild** (`MenuBuildResidence`, Umbra bake, `ValidateOpenScene`, `AuditSceneGeometry` 0 errors/0 warnings, 26/26 EditMode + 7/7 PlayMode PASS, and URP visual inspection of `Spawn_Dia1`).
- **Post-review removals (user request):** `Espelho_Penteadeira_Comoda`, `Quadro_Parede_Leste_Quarto`, `Lixeira_Quarto` (with `Cartela_Descartada_Lixo` and `Papel_Amassado_*`), `Cesto_Roupas_Quarto`, `Quadro_Virado_Quarto`, `Caixa_Guardada_1`, and `Caixa_Topo_GuardaRoupa` were removed from the builder and the rebuilt `SampleScene.unity` (`v51`), eliminating the `Lote_Casal_M_Folder_Kraft_On_1` batch. Validator (`AuditFurnitureGrounding`) and `Canal420LightingTests` (absence assertions + master bedroom chiaroscuro intensities across Days 1–3) passed live.
- **Historical visual baseline `v49`:** the [per-fixture diffusion study](Docs/Difusao-v49/Canal420-difusao.html), [lighting review](Docs/Luz-v49/Canal420-luz.html), and [visual comparison](Docs/Visual-v49/Canal420-v49.html) remain the historical `v49` reference until new Editor measurements are captured. Section 5 distinguishes remaining risks from resolved divergences.

- For Sections 1 and 2, also consult [DayProgressionRules.cs](Assets/Scripts/Core/DayProgressionRules.cs) for Day 1 tasks, the Day 2 news bulletin unlock, and Day 3 objectives. The `DaughtersRoomVisit` class in that file tracks only time spent inside the room and allows the climax without inspecting objects.
- For Sections 3 and 4, check [NarrativeTime.cs](Assets/Scripts/Core/NarrativeTime.cs). Timers using this class pause whenever the HUD blocks gameplay input, even while `Time.timeScale` equals 1.
- For Sections 5 and 6, also check `CheckProgressionTasks` in [Canal420SceneValidator.cs](Assets/Scripts/Editor/Canal420SceneValidator.cs). Always distinguish static code checks from results obtained in live Unity runs.

---

**Architectural reference:** Unity 6 `6000.5.0f1` · URP `17.5.0` Forward+ · New Input System · UGUI · `Greybox_Arquitetura_v53` (editable scene, with batches generated on the playable copy).

**v49 visual baseline scope** — The [visual comparison](Docs/Visual-v49/Canal420-v49.html) and [runtime samples](Docs/Visual-v49/amostras.csv) cover seven main camera positions, their alternate angles, and the epilogue. Measurements were captured in the Unity Editor on Metal.

---

## 1. Architecture and Real Flow Bus

### 1.1. Initialization

There are two independent initialization cycles.

| Phase | Owner | Operation |
|---|---|---|
| Editor Load | `Canal420GreyboxBuilder` | `[InitializeOnLoad]` registers `TryAutoBuildOnceOnLoad()` and `OnPlayModeStateChanged()`. Checks version, materials, meshes, characters, references, and audio. Can auto-rebuild and save. |
| `Awake` | `DayManager` | Sets `Instance`, restores preferences, resolves references, ensures HUD, audio, flashlight, horror director, settings, and overlay exist. Prepares lighting, spawns, and transitions. |
| `Awake` | `PlayerController` | Initializes `CharacterController`, camera, stance, and dimensions. Disables extra colliders on the player. |
| `Awake` | `InteractionSystem` | Initializes raycast origin, procedural HUD, reticles, subtitle preferences, and inventory subscription. |
| `Awake` | `Canal420AudioManager` | `InitializeBusStates()` → `AutoAssignImportedClips()` in Editor → `ApplyImportedOverrides()` → `SynthesizeMissingProceduralFallbacks()` → `SetupCoreAudioSources()`. |
| `Awake` | `SanityEffects` | Resolves `Volume`, initializes post-processing components, and restores brightness and shadow lift settings. |
| `Awake` | `GameSettingsUI` | Loads `PlayerPrefs`, resolutions, VSync, and builds the UI. |
| `OnEnable` | `DayManager` | Subscribes to global events and specific door events. |
| `AfterSceneLoad` | `MainMenuUI`, `DocumentJournalUI`, `InventoryInspectorUI` | `AutoBootstrap()` → `BootstrapForScene()` → `EnsureExists()`. Also register `SceneManager.sceneLoaded`, with duplicate guards. |
| `Start` | `DayManager` | Waits for main menu via `StartOpeningAfterMainMenuRoutine()` or starts `BeginOpeningTransition()`. |
| `Start` | `PlayerController`, `GameSettingsUI`, `TVController` | Apply preferences, cursor state, graphics settings, and spatial TV audio hookup. |

Relative execution order across different `Awake()` calls must never be assumed. Fallback component lookups and `EnsureExists()` helpers are part of the initialization contract.

Editor-time creation of HUD, settings, and menu uses a transient hierarchy. Avoid saving replicas of `HUD_Objetivos_Auto` inside the house scene. The 3D inventory inspection camera uses Layer 31 and stays disabled when no item is being inspected.

### 1.2. State Ownership

| Class | Owned State |
|---|---|
| `DayManager` | `currentDay`, `isTransitioning`, `demoEnded`, progression, narrative coroutines, lighting, scene prop groups, chemical effects, and climax. |
| `InventoryState` | `heldItems`, `acquisitionOrder`, `acquiredDays`, `itemCatalog`. Shared static state. |
| `PlayerController` | Movement, look, stance, FOV, footsteps, movement restrictions, chemical modifiers, and camera effects. |
| `InteractionSystem` | Current interactable, aim assist, prompts, subtitle queue, document reader, and pickup notifications. |
| `TVController` | `currentState`, `day1ChannelIndex`, `canal420ResistanceStep`, news bulletin resistance, and television sequence. |
| `InspectableObject` | Single-use state, requirements, item grants, documents, consumables, and answering machine playback. |
| `DoorInteractable` / `AnimatedContainerInteractable` | Locks, pivots, animations, interior access gating, and temporary collisions. |
| `SafeBoxPuzzle` | `SafeStage`, code entry, circuit power, reveal state, keypad, latch, door, and key pickup. |
| `ObjectiveHUD` | Ordered objective list, visibility, event suppression ref-count, and global modal signaling. |
| `DocumentJournalUI` | Documents and clue records discovered during the session. |
| `MainMenuUI` / `GameSettingsUI` | Checkpoint, menu showcase, options, and preference persistence. |
| `Canal420AudioManager` | Buses, sources, occlusion, reverb, power grid state, ambiences, and procedural synthesis. |
| `PsychologicalHorrorDirector` | Contextual psychological events, timers, anomalies, and tension escalation. |
| `SanityEffects` / `HorrorScreenOverlay` | Visual psychological state, chemical modulation, panic effects, and subliminal flashes. |

### 1.3. Event Bus

```mermaid
flowchart TD
    P["PlayerController"] --> I["InteractionSystem"]
    I --> O["InspectableObject"]
    I --> D["DoorInteractable"]
    I --> T["TVController"]
    I --> S["SafeBoxPuzzle"]
    O -->|OnTaskCompleted| M["DayManager"]
    O -->|AddItem| V["InventoryState"]
    D -->|Door events| M
    T -->|TransitionToDay| M
    S -->|OnSafeUnlockedGlobal| M
    S -->|PlayerHasSafeKey| V
    H["HallucinationTrigger"] -->|OnHallucinationCompleted| M
    F["FallingPictureFrame"] -->|OnPictureFrameFell| M
    V -->|OnItemAdded| J["Journal & notifications"]
    M --> U["ObjectiveHUD"]
    M --> A["Audio & lighting"]
    M --> E["Horror & post-processing"]
    M --> P
```

Concrete subscription contracts in `DayManager.OnEnable()` and `SubscribeDoorEvents()`:

| Emitter / Event | Subscriber Method | Effect |
|---|---|---|
| `InspectableObject.OnTaskCompleted` | `HandleTaskCompleted` | Updates progression, HUD, clues, chemical state, and per-day events. |
| `InspectableObject.OnLockedRequirementAttempted` | `HandleLockedRequirementAttempted` | Reveals objectives related to the cassette tape and spare fuse. |
| `officeDoor.OnLockedAttemptEvent` | `HandleOfficeDoorLockedAttempt` | Reveals `pegar_chave_escritorio`. |
| `officeDoor.OnUnlockedAndOpenedEvent` | `HandleOfficeDoorUnlocked` | Completes the key and office unlock objectives. |
| `corridorLockedDoor.OnLockedAttemptEvent` | `HandleCorridorDoorLockedAttempt` | Handles Day 2 locked-door attempt and records `sussurros_porta_trancada`. |
| `corridorLockedDoor.OnUnlockedAndOpenedEvent` | `HandleCorridorDoorUnlockedDay3` | Starts Margaret's climax sequence. |
| `TVController.OnMissingRemoteBatteriesAttempted` | `HandleDay1MissingRemoteBatteries` | Reveals `pilhas_controle_task`. |
| `HallucinationTrigger.OnHallucinationCompleted` | `HandleHallucinationCompleted` | Arms the next trigger and records progress. |
| `FallingPictureFrame.OnPictureFrameFell` | `HandleDay3PictureFrameFell` | Completes the portrait beat and reveals the safe objective. |
| `SafeBoxPuzzle.OnSafeNoPowerExamined` | `HandleDay3SafeNoPowerExamined` | Promotes the power restoration objective. |
| `SafeBoxPuzzle.OnSafeUnlockedGlobal` | `HandleDay3SafeUnlocked` | Escalates tension, prepares the daughters' room, and begins the final pressure phase. |

`InventoryState.OnItemAdded` has three verified consumers:

- `InteractionSystem.HandleInventoryItemAdded()` — pickup toast notification.
- `SafeBoxPuzzle.HandleItemStateChanged()` — safe visor power/state update.
- `DocumentJournalUI.HandleItemAddedForClue()` — narrative clue logs.

The journal also subscribes to `InspectableObject.OnTaskCompleted` via `HandleTaskCompletedForClue()`.

**Core contract:** progression lives in `DayManager`. The HUD only reflects that progression. Changing only a task's visual HUD state does not guarantee game advancement.

---

## 2. Days 1–4 State Machine and Critical Couplings

### 2.1. Centralized Transition

The main flow passes through:

`TransitionToDay()` → `TransitionRoutine()` → `ApplyDaySetupImmediate()` → `RestorePlayerControlForCurrentDay()`.

During a transition, the system performs:

1. Re-entrancy guard against simultaneous transitions via `isTransitioning`.
2. Cancellation of temporary coroutines via `StopTransientDayCoroutines()`.
3. Closing modals, clearing prompts, and locking controls.
4. Fade out, effect cleanup, and next-day preparation.
5. Reconfiguring scene objects, lighting, audio, inventory, and player state.
6. Wakeup beat, restoring controls, and displaying the HUD.

`ApplyDaySetupImmediate()` is the primary rebuild point for gameplay state.

### 2.2. Day 1 — Burnout

**Psychological state:** `PsychologicalState.Day1_Burnout`.

`CanSitAtTVDay1()` effectively requires these four tasks in `completedDay1Tasks`:

- `lavar_rosto`
- `checar_secretaria`
- `olhar_papeis`
- `checar_calendario`

It also requires `InventoryState.HasItem("pilhas_controle")`.

`chave_escritorio` acts as the physical prerequisite to access the office documents. `destrancar_escritorio_dia1` is tracked by the HUD and door events.

**Actual TV channel sequence**

| Index | Visual State |
|---|---|
| 0 | Channel 04 |
| 1 | Interference / Static |
| 2 | Channel 09 |
| 3 | Interference / Static |
| 4 | Channel 17 |
| 5 | Interference / Static |
| 6 | Channel 420 |

`SofaTVProxy` delegates interaction exclusively when `IsWaitingToSitDay1` is active.

`RunSitDownAndTurnOnTVRoutine()` disables sofa colliders, seats the player, and enables restricted look. After reaching index 6, two further tuning attempts trigger `RunDay1ChannelLockSequence()` and transition to Day 2.

**Softlock risk:** mismatch between `day1RequiredTaskIds` and `NormalizedTaskId`, unreachable remote batteries, sofa collision not restored, or lost tuning input.

### 2.3. Day 2 — Depressant Effect

**Psychological state:** `PsychologicalState.Day2_Depressant`.

The cinematic wakeup uses `Spawn_Sofa_Sentado` and `Spawn_Sofa_Levantar`. Immediate setup uses `Spawn_Dia2`.

The event chain is armed progressively:

```mermaid
flowchart TD
    A["pegar_fita_banheiro_dia2"] --> B["secretaria_fita_dia2"]
    B --> C["vulto_corredor"]
    C --> D["quadros_familia_alterados"]
    D --> E["pre_sussurros_corredor"]
    B --> F["Attempt locked corridor door"]
    F --> G["sussurros_porta_trancada"]
    H["frascos_calmantes_dia2"] --> I{"Core clues done?"}
    B --> I
    I --> J{"Door checked or event count met?"}
    G --> J
    E -.-> J
    J -->|Yes| K["ActivateDay2AutonomousNews"]
    K --> L["Interact with TV"]
    L --> M["Day 3"]
```

The exact condition in `RegisterDay2LinearProgress()` is equivalent to:

```csharp
!day2NewsTriggered
&& coreCluesDone
&& (
    corridorDoorCheckedAfterTape
    || completedDay2LinearEvents.Count >= requiredCount
)
```

Where:

- `coreCluesDone` requires `frascos_calmantes_dia2` and `secretaria_fita_dia2`.
- `requiredCount = Mathf.Max(3, day2EventsNeededForTV)`, configured to `5`.
- `corridorDoorCheckedAfterTape` requires attempting the corridor door after playing the tape.
- `pre_sussurros_corredor` only contributes to the count when `notifyObjectiveCompletion` permits emitting the event.

`DelayedDay2TVActivationRoutine()` waits for the document reader to close. Activation uses a `1.25 s` or `3.20 s` delay, clamped to at least `2.80 s` when it had to wait on the document reader.

The TV enters `Day2_AutonomousNewsWaiting`. The player must interact with it to start `RunDay2NewsAndInvasionSequence()`.

Power button resistance is optional and timed. At the end, `RecordDay2EndPose()` stores the pose used for the next wakeup.

**Optional lore:** `vhs_nao_apagar_94_opc` → `vcr_visor_opc` → `RunDay2VcrMangledTapeTearRoutine()`. The tape uses local flags on `DayManager`, a `Date1009` flash, and a journal log entry.

### 2.4. Day 3 — Blackout, Vertigo, and Revelation

**Psychological state:** `PsychologicalState.Day3_Hallucinogen`.

`ResolveDay3WakeupPose()` prioritizes the pose recorded at the end of Day 2, with chair-proximity correction. `Spawn_Dia3` serves as fallback.

The nightstand alarm clock freezes at `03:12:00`. The bookshelf clock remains stopped at `23:40:18`.

#### Chemical Progression

- `pegar_lanterna_dia3` equips and turns on `FlashlightController`.
- `UpdateDay3SystemicVertigo()` combines movement, sprinting, discovered clues, and power state.
- Heartbeat starts at intensity `0.45`.
- Vertigo thoughts trigger starting at `0.48`.
- `CanConsumeStimulantCapsule()` requires the flashlight, a valid context, and no chemical effect currently running.
- `engolir_capsula_dia3` starts `RunStimulantDrySwallowRoutine()`.
- `arquivo_metalico_opc` starts `RunNewspaperChemicalCrashRoutine()`, lasting `4.6` seconds.
- Phase 2 vertigo depends on `day3CapsulesConsumedCount < 2`.

`IsDay3PrePillGateBlocked()` always returns `false`. The breaker panel and portrait do not strictly require taking pills first.

#### Electrical and Safe Progression

```mermaid
flowchart TD
    A["fusivel_reserva"] --> B["restaurar_energia_dia3"]
    B --> C["energia_corredor_ativa"]
    C --> D["RestoreDay3CorridorCircuitLightsRoutine"]
    E["FallingPictureFrame.FallRoutine"] --> F["SetRevealed(true)"]
    F --> G{"Safe revealed and powered?"}
    C --> G
    G -->|Yes| H["Enter 1009"]
    H --> I["CodeAcceptedWaitingLatch"]
    I --> J["Turn latch"]
    J --> K["DoorOpenWaitingKeyPickup"]
    K --> L["CompleteSafeKeyPickup"]
    L --> M["chave_porta_corredor"]
    M --> N["Unlock daughters' room"]
```

`SafeBoxPuzzle` has five stages:

`LockedKeypad` → `CodeAcceptedWaitingLatch` → `LatchAndDoorAnimating` → `DoorOpenWaitingKeyPickup` → `Completed`.

Actual key pickup executes:

```csharp
DoorInteractable.PlayerHasSafeKey = true;
OnSafeUnlockedGlobal?.Invoke();
```

Entering the correct code alone does not grant the key yet.

#### Narrative Clues

`completedDay3Clues` tracks discovered categories. `calendario_d3_opc` and `calendario_folha_anterior_opc` share the same category.

When accepting `arquivo_metalico_opc` for the first time, `DayManager` calls `NotifyDay3NewspaperRead()`. The horror director registers the discovery immediately. `DrainDay3ClueReactions()` preserves clue ordering. `RunDay3ClueReactionRoutine()` waits for the document reader to close before applying reactions. P6 verifies replay without duplicate triggers.

The chain `chave_arquivo_pessoal_dia3` → `chave_arquivo_pessoal` → `arquivo_metalico_opc` belongs to narrative investigation. The safe does not gate on how many clues were discovered.

#### Margaret's Climax

`HandleCorridorDoorUnlockedDay3()` → `TriggerMargaretAttackSequence()` → `RunMargaretDoorTrapSequenceRoutine()`.

The sequence halts chemical effects and concurrent horror events, prepares the daughters' room, and enables its five interactables.

| Condition | Result |
|---|---|
| Entering `X ≥ 2.74`, `Z ∈ [0.60, 6.10]` | Completes `entrar_quarto_dia3` and hides HUD. |
| `X ≥ 4.45` for `0.20 s` within Z bounds | Triggers door slam. |
| `qf_cama_filha_1` or `qf_cama_filha_2` | Schedules door slam in `1.15 s`. |
| `qf_boneca_mesa` | Schedules door slam in `0.95 s`. |
| `qf_caixinha_musica` | Plays melody and schedules door slam in `2.35 s`. |
| `qf_desenho_parede_2` | Narrative inspection without directly triggering the door slam. |
| Accumulated `18 s` spent inside the room | Fallback trigger for the sequence. |

After `SlamShutAndLock()`, a blackout occurs, Margaret is positioned via `ComputeSafeMargaretClimaxPosition()`, and the sequence waits up to `3.20 s` before the attack.

The safe visor remains unpowered until `ResetSafeState()`. During the `0.80 s` pitch-black phase, `SetPitchBlackTrapDarkness()` zeroes all eight reflection probes and window sodium backdrops. `RestoreJumpscareBlackoutAmbient()` restores minimal ambient and sets probes to `0.08`, and the flashlight resumes flickering. Brightness adjustments respect the ongoing sequence.

The wait ends early when the player looks at Margaret, satisfying `Vector3.Dot ≥ 0.70` after `0.14 s`.

### 2.5. Day 4 — Epilogue

`GameDay.Day4_Prelude` uses:

- `Spawn_Dia4_QuartoFilhas`.
- `EnableRestrictedLook(130f, -28f, 28f, 1.30f)`.
- `PsychologicalState.Day4_MelancholicPrelude`.
- `RunDay4PreludeEndingRoutine()`.

`BuildDay4GazeTargets()` registers `desenho_parede_2`, `caixinha_musica`, `porta_quarto`, and `janela_lacrada`.

`WaitForDay4GazeBeatRoutine()` accepts either explicit interaction or sustained gaze for `0.95 s` with minimum dot-product alignment `0.88` for auto-completion.

There are two main waits and a conditional third wait for the boarded window; all have timeouts.

The ending sets `demoEnded = true` and calls `MainMenuUI.ShowEndScreen()`.

### 2.6. Inventory and Persistence

| ID | Day | Dependency |
|---|---:|---|
| `chave_escritorio` | 1 | Office door |
| `pilhas_controle` | 1 | `CanSitAtTVDay1()` |
| `fita_secretaria` | 2 | Answering machine |
| `lanterna_dia3` | 3 | Flashlight, vertigo, and stimulant capsules |
| `fusivel_reserva` | 3 | Breaker panel (`Quadro_Forca`) |
| `energia_corredor_ativa` | 3 | Power grid and `HasCircuitPower` |
| `chave_arquivo_pessoal` | 3 | Metal filing cabinet (`Arquivo_Metalico`) |
| `chave_porta_corredor` | 3 | Daughters' room door |

`InventoryState.AddItem()` normalizes IDs and prevents duplicates. `GetOwnedItems(false)` excludes non-physical flags such as `energia_corredor_ativa`.

**Reset rules**

- `InventoryState.ClearAll()` runs on every day setup.
- Unlocked interior doors are closed by `ResetFreeInteriorDoors()`.
- Interactables and containers reset per prop group.
- Safe and portrait expose `ResetSafeState()` and `ResetFrameState()`.
- TV, mirror, faucet, watchers, flashlight, chemical state, and lighting are all reconfigured.
- The journal persists across days within the same session.
- New Game and Continue execute `ClearRecords()`.
- `Canal420_SavedDay` persists only the day index (`1` to `3`). Continuing rebuilds the start of that day.

---

## 3. Modals, Pause, and Input Contract

### 3.1. Global Coordination

`ObjectiveHUD.IsBlockingModalOpen` is a shared static boolean.

`InteractionSystem.HasAnyModalOpen` aggregates:

```csharp
isDocumentOpen ||
ObjectiveHUD.IsBlockingModalOpen ||
SafeBoxPuzzle.IsAnyModalOpen ||
(GameSettingsUI.Instance != null && GameSettingsUI.Instance.IsOpen) ||
DocumentJournalUI.IsAnyOpen ||
InventoryInspectorUI.IsAnyOpen ||
MainMenuUI.IsAnyOpen
```

`ObjectiveHUD.IsAnyBlockingModalActive()` also queries all of these states, including `InteractionSystem.HasAnyModalOpen`.

`NotifyModalClosedThisFrame()` records `Time.frameCount`. `WasModalClosedRecently(2)` remains `true` while the frame delta is `<= 2`.

### 3.2. Actual Behavior Matrix

In the table below, **M** stands for `IsBlockingModalOpen`, **T** for `Time.timeScale`, and **A** for `AudioListener.pause`. A dash (`—`) means the component does not directly modify that state.

| Component | Open / Guards | M | T / A | Cursor & Controls | Normal Close |
|---|---|---|---|---|---|
| `MainMenuUI` | `ShowMainMenu()` | `true` | `1 / false` | Unlocked, visible; movement and look locked. Showcase camera active. | `HideMainMenu()` restores camera, locks cursor, clears M, notifies, and suppresses interaction for `0.30 s`. |
| `MainMenuUI` — End Screen | `ShowEndScreen()` | `true` | `— / —` | Unlocked, visible; movement and look locked. | Restart or return via `ResetSessionForSceneReload()`. |
| `GameSettingsUI` — Gameplay | `Esc`, `O`, `F1`. Checks modals, transitions, TV, and 2-frame window. | `true` | `0 / true` | Saves prior state and locks movement and look. Cursor unlocked. | `1 / false`, clears M, restores saved state, notifies, and suppresses interaction for `0.20 s`. |
| `GameSettingsUI` — Menu | `OnOptionsClicked()` | `true` | `1 / false` | Preserves showcase camera and unlocked cursor. | Keeps M active and returns to main menu with cursor unlocked. |
| `ObjectiveHUD` | `Tab`, only with a pending objective, no active modal, no suppression, and outside recent-close window. | Queries | `— / —` | Does not modify controls. | Toggles objective expansion. |
| `DocumentJournalUI` | `J`, checks modals, TV, transition, Day 4, and recent-close window. | `true` | `— / —` | Saves controls and cursor; locks movement and look. | `CloseJournal()` clears M, notifies, restores state, and suppresses interaction for `0.24 s`. |
| `InventoryInspectorUI` | `I`, same guards as Journal. | `true` | `— / —` | Saves controls and cursor. Enables 3D stage. | `CloseInspector()` disables stage, clears M, notifies, and suppresses interaction for `0.24 s`. |
| `SafeBoxPuzzle` | `Interact()` → `OpenKeypad()`. Requires reveal and power. | `true` | `— / —` | Cursor unlocked, controls locked, and `SmoothLookAtRoutine()` frames keypad. | `CloseKeypad()` clears M, notifies, restores FOV, look, and allowed movement, with `0.26 s` suppression. |
| `InteractionSystem` | `ShowDocument()` logs document and saves player state. | `true` | `— / —` | Cursor unlocked; movement and look locked. | `CloseDocument()` clears M, notifies, restores compatible controls, suppresses interaction for `0.26 s`, and invokes callback. |

**Operational consequence:** Journal, Inventory, Document Reader, and Safe Keypad allow world time (`Time.timeScale = 1`) to keep running. Coroutines using plain `WaitForSeconds` can continue advancing while those modals are open (use `NarrativeTime` / `WaitForNarrativeTime` when timers must pause).

### 3.3. Input Rules

| Input | Owner | Constraint |
|---|---|---|
| `E`, LMB, `buttonWest` | `InteractionSystem` | Requires valid target, locked cursor, and no active modal. |
| `Tab` | `ObjectiveHUD` | Toggles available objective display. |
| `Tab` inside Options or Journal | Respective UI | Switches tabs. Never closes the modal. |
| `Ctrl`, `C`, `buttonEast` | `PlayerController` | Crouch with `CanStandUp()` and `SphereCastNonAlloc`. |
| RMB, `Z`, Left Trigger | `PlayerController` | `-16°` FOV zoom, `0.55x` look sensitivity. |
| `Shift`, Left Stick Click | `PlayerController` | Forward sprint; disabled while in depressant state, crouching, or zooming. |
| `F` / `V` | `FlashlightController` | Toggle flashlight and focused beam. Zoom also enables focused beam. |
| `A/D`, `Q/E`, Scroll, LMB | `TVController` | Custom tuning input, with a 3-frame post-modal guard on Day 1. |

The document reader requires more than 2 frames since opening and at least `0.25 s` before accepting close input. The safe keypad uses an equivalent `0.22 s` guard.

`PlayerController.SetControlsEnabled()` preserves movement locking whenever `IsRestrictedLook` is active.

`PushEventHide()` and `PopEventHide()` manage temporary HUD hiding via ref-counting, independently of the global modal flag.

---

## 4. Impact Matrix for Future Edits ("Changed X → Check Y → Validate with Z")

### Validation References

The seven tests below are confirmed directly in `Canal420PlayModeTests.cs`:

| Ref | Exact Test Name |
|---|---|
| **P1** | `PlayMode_MainMenuLiveShowcaseInputIsolationAndSettingsRoundTrip` |
| **P2** | `PlayMode_AudioRainDesyncOcclusionSilenceAndPausedVolumeUpdates` |
| **P3** | `PlayMode_Day1ToDay4ProgressionContainersVertigoAndEndScreen` |
| **P4** | `PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup` |
| **P5** | `PlayMode_Day2DoorBeforeTapeAndLatePrescription` |
| **P6** | `PlayMode_Day3CluesReplayAndProbeRefresh` |
| **P7** | `PlayMode_Day3PortraitBeforePowerSafeAndRoomModal` |

Editor methods live under namespace `Canal420.EditorTools`:

| Ref | Method |
|---|---|
| **R** | `Canal420GreyboxBuilder.MenuBuildResidence()` |
| **U** | `Canal420GreyboxBuilder.MenuBakeOcclusionCulling()` |
| **V** | `Canal420SceneValidator.ValidateAllBatch()` |
| **G** | `Canal420SceneValidator.AuditSceneGeometry()` |
| **E** | `Canal420LightingTests.RunAllSuiteBatch()` |
| **B** | Serialized compilation described in Section 6. |

Suite **E** contains 26 tests. Methods **P1–P7** belong to the Editor assembly and enter Play Mode via `EnterPlayMode`. In batchmode, filter `Canal420.EditorTools.Canal420PlayModeTests` under `-testPlatform EditMode`. Capture each case's result after domain reload. Oven opening is verified via hinge state with both game-time and real-time deadlines.

### Matrix

| Changed Area | Check Coupled Files | Critical Side Effects | Validate With |
|---|---|---|---|
| **Narrative & Lore** | `DayManager.cs`, `InspectableObject.cs`, `DocumentJournalUI.cs`, `TVController.cs`, `roteiro_completo_canal_420.md` | IDs, event ordering, post-reading thoughts, clues, journal entries, and replay behavior. | B, E/M4, P3, P5–P7 |
| **Progression & Puzzles** | `DayManager.cs`, `InventoryState.cs`, `DoorInteractable.cs`, `SafeBoxPuzzle.cs`, `FallingPictureFrame.cs` | Locks, item requirements, power state, pickup callbacks, room prep, and day resets. | B, E/M4, P3, P5–P7 |
| **Scene & Props** | `Canal420GreyboxBuilder.cs`, prop & character partials, `PropSelectionRoot.cs`, `Canal420SceneValidator.cs` | Hierarchy, pivots, meshes, colliders, spawns, clearances, static flags, and occlusion culling. | B, R, U, V, G, E, P1–P7 |
| **Lighting & Shaders** | `DayManager.cs`, `SanityEffects.cs`, `ProceduralCRTFeed.cs`, `MirrorHauntController.cs`, `AtmosphericParticlesController.cs`, visual generators | Exposure, shadows, saturation, emissives, cookies, reflections, and render cost. | B, R, V, G, E/M1, P1–P7 |
| **UI & Modals** | Five UI scripts, `InteractionSystem.cs`, `SafeBoxPuzzle.cs`, `PlayerController.cs` | Concurrency, cursor state, pause, FOV, residual inputs, and day transitions. | B, R, V, G, E/M3, P1–P4 |
| **Player & Controls** | `PlayerController.cs`, `FlashlightController.cs`, `GameSettingsUI.cs`, `InteractionSystem.cs`, `DayManager.cs` | Capsule dimensions, ceiling check, reach, footsteps, zoom, sprint, sofa seating, and restricted camera. | B, E/M3, P1, P3, P4 |
| **Audio** | `Canal420AudioManager.cs`, builder, `DayManager.cs`, `TVController.cs`, `InspectableObject.cs`, `DoorInteractable.cs` | Occlusion, gain, ducking, pause handling, power state, reverb zones, and narrative continuity. | B, R, V, G, E/M2, P1–P4 |
| **Horror & Climax** | `PsychologicalHorrorDirector.cs`, `HallucinationTrigger.cs`, `WatcherHallucination.cs`, `HumanoidSpasmAnimator.cs`, `DayManager.cs`, effects | Scare concurrency, camera control, lighting blackout, line of sight, audio, and climax exit. | B, E/Phase3, P3, P4, P6, P7, plus G and U if geometry changed |

### Graphics Dependencies

| Shader | Consumer or Contract |
|---|---|
| `Canal420/CRTPhosphorDisplay` | `ProceduralCRTFeed` and `TVController` apply linear emission, from `1.35` during the news bulletin up to a max of `2.15` during interference. In the final `2 s`, `SetBroadcastCeilingDip` dims the living room ceiling fixture from `0.504` to `0.18` at default brightness. |
| `Canal420/LowPolyDirtyLit` | Retro surfaces, AO, normals, roughness, and `DiffuserRadiance`. The URP rendering layer mask distinguishes shadow-casting direct spots from `OpalReturn`. `_CanalRoomBounds` confines diffusion to each room, unifying the open corridor elbow (`4`+`5`) and all 3 arch openings with soft fade and blocking undersides beneath furniture (`Y ≤ 2.10 m`). Floor bounce samples shadows on the floor plane (`Y = 0.05 m`). Walls, ceilings, floors, and tiles use continuous shading (`_PenumbraQuantBlend = 0`). |
| `Canal420/NightWindowBackdrop` | Sodium-lit exterior with parallax. `DayManager` zeroes its contribution during the climax blackout via `_Canal420TrapBlackout` and switches to a cold dawn sky without sodium streetlights on Day 4 via `_Canal420DawnFactor`. |
| `Canal420/RainyWindowGlass` | Premultiplied-alpha transparency (`Blend One OneMinusSrcAlpha`, `_ALPHAPREMULTIPLY_ON`), preserving specular reflections and rain droplets over the night exterior, with premultiplied fog. |
| `Canal420/PlanarMirror` | `MirrorHauntController` and `_ReflectionTex`. Lower condensation/fog responds to reflected luminance. |
| `Canal420/VolumetricLightCone` | `AtmosphericParticlesController` uses Mie phase, scene depth, and tabletop clip height in `_Fixture`. Setting `_Fixture.w = 1` selects horizontal opal glass and preserves the vertical axis even when the reflector is tilted. Fabric lobes and cookies share transmission values. The flashlight uses the angle between beam and viewer. |

`ProceduralCRTFeed` runs at 20 FPS and shares `Probe_Sala` with `DayManager`'s reflection system (`CurrentReflectionProbeBaseIntensity`, hysteresis `>= 0.012` on `Probe_Sala.intensity` to avoid continuous per-frame re-blits of the Forward+ octahedral atlas). Additional TV bounce gain is capped at `0.10` and suspended on power cuts. Both guard against concurrent probe renders.

`FaucetWaterController.IsRunning` drives bathroom steam in `AtmosphericParticlesController.UpdateFaucetSteam()`.

v49 keeps surface data packed into a single linear texture: R holds height, GB hold central differences, and A stores pigment transmission for tiles, rugs, and bedspreads. Negligible-weight triplanar projections are culled after derivative evaluation. Bay and port engravings are generated text-free by `Canal420PrintDetailsGenerator`.

The mirror clips projection to the glass bounds. Its HDR target is `352 × 380` px. A stationary visible mirror updates at 20 Hz, with immediate updates on camera motion or apparition events. The TV runs at 20 FPS with a minimum `0.42 s` interval between regular probe updates. The 3D inventory inspector shares materials by color and suspends its camera when empty.

### Export / Builds

| Platform | Confirmed Method | Configuration |
|---|---|---|
| Windows | `Canal420.Editor.Canal420BuildHelper.BuildWindowsStandalone()` | Windows64, Mono, `Builds/Windows/Canal420.exe` |
| macOS | `Canal420.Editor.Canal420BuildHelper.BuildMacOSStandaloneBatch()` | ARM64, IL2CPP, `Builds/macOS/Canal 420.app` |

Both export exclusively `SampleScene.unity` and restore prior scripting backend settings. The macOS export also replaces any existing `.app` copy in the workspace root.

---

## 5. Red List of Invariants and Discovered Divergences

### 5.1. Structural Invariants

| Domain | Mandatory Contract |
|---|---|
| Version | `Casa_Base/Greybox_Arquitetura_v53`, with `Greybox_Arquitetura_v52` (and older) only inside `LegacyVersionMarkers`. |
| Residence | `13.20 × 12.20 m`, `X [-6.70, 6.50]`, `Z [-6.00, 6.20]`, height `2.74 m`. |
| Player | `CharacterController` height `1.80`, radius `0.30`, camera at `Y = 1.65`. |
| Spawns | Six configured references, including `Spawn_Sofa_Levantar`. `Spawn_Dia4_QuartoFilhas.x ≤ 3.30`. |
| Sofa | At least four compound colliders covering roughly `Z [-2.54, -1.66]`. |
| Stove | `Pano_Forno_Frente` directly under `Fogao`, using `Mesh_Pano_Forno`. |
| Oven | `Porta_Forno_Pivot`, ID `porta_forno_cozinha`, `SwingHinge`, enabled non-trigger collider. |
| Interaction | `Fogao_Interagir.minY ≥ 0.83` and `Estante_Sala_Interagir.maxY ≤ 1.66`. |
| TV Rack | Five interaction volumes with no 3D overlap exceeding `0.001 m` tolerance. |
| Climax | Clear zone `X [3.08, 4.78]`, `Z [2.15, 4.48]`, `Y (0.025, 1.80)`. |
| Containers | At least ten, each with a valid `movingPart`, and `gaveta_margaret_trancada` permanently locked. |
| Hallucinations | At least three triggers. `Trigger_3_SussurrosPorta` requires `pre_sussurros_corredor` and `OpenDoorway`. |
| Characters | Five audited silhouettes, meshes between 1,200 and 2,500 triangles, at least 15 bones, linked `Animator` and controller. |
| Meshes | Positive signed volume, zero open boundary edges, zero inverted normals. |
| Transforms | Finite values, positive scales, proper grounding, and no detectable Z-fighting. |

Access to container interiors depends on:

```csharp
isOpen && !isDay2AjarActive && currentProgress >= 0.72f
```

`RefreshInteriorAccess()` enforces this restriction only at runtime, which is why the scene validator expects interior colliders to remain enabled in the generated scene.

v53 preserves clear rug centers, doors without lower kickplates, the umbrella alone on the entryway coat stand, and the living-room bookshelf photo frame turned toward the wall. The master bedroom uses two instances of `Mesh_Travesseiro_Macio`. Each wardrobe door leaf carries three hinges. The office audit requires the printed calculator paper tape; the previously removed notepad must not be re-added for an outdated test expectation.

### 5.2. Static Batching

**Preserve `BatchingStatic` on static meshes**, including the five interactive objects inside the daughters' room.

**Remove `BatchingStatic` from movable hierarchies**, especially:

- Doors, handles, drawers, and their synchronized child parts.
- `Porta_Forno_Pivot`.
- `Fita_VHS_2_Grp` and `Visor_VCR`.
- `Tecla_Cofre_*`.
- Chairs subject to anomaly movement.
- `Secretaria_Eletronica_D3/LED_Mensagens`.

`ConfigureStaticFlagsAndBatching()` excludes moving pivots and ignores the selection marker. `MarkPropSelectionRoots` marks assemblies that have their own local position and at least two direct visual child parts. Clicking in the Scene view selects the nearest marked assembly; select a child in the Hierarchy to adjust an individual piece. Use Pivot mode to preserve suspension points and Center mode to rotate around visual center.

`Canal420ProcessGameScene` implements `IProcessSceneWithReport` on the playable copy. `PrepareGameGeometry` removes selection markers and calls `BatchRoomDetails` on the architecture and `Ambiente_QuartoFilhas_Greybox`. Batches use current transforms and in-memory meshes, grouped by room, material, cast-shadow, and receive-shadow flags. Only the playable copy disables the combined source renderers. After Unity's native static batching, P1 inspects the renderer's submesh range via `m_StaticBatchInfo` (the shared mesh's total submesh count includes other objects). M1 rejects `Lote_*` objects in the editable scene and tests conversion in an isolated preview. M1 and P1 verify unique names, bounds, materials, submesh integrity, flags, and absence of colliders on batch objects.

Clear stale vertex channels with `Mesh.Clear(false)` before updating any generated mesh. Compare two consecutive rebuilds including bone weights, indices, bind poses, animator controller, and all six clips. All four character meshes have 17 bones per rig; the jaw mask of Cian and ShadowDash differs from Margaret and ChildWatcher.

### 5.3. Lighting and Materials

| Element | Invariant |
|---|---|
| `RenderSettings.skybox` / `sun` | `null` |
| `Directional Light` / `houseMainLight` | Disabled and zeroed when present |
| `houseInteriorLights` | 9 |
| `secondaryMotivatedLights` | 3 |
| `architecturalFillLights` | 1 |
| `interiorReflectionProbes` | 8, `Realtime`, `SolidColor`, `boxProjection = true` |
| Saturation | Max `0.45` across all lights, including inactive ones, after applying each day |
| `_SurfaceTexStrength` | `[0.08, 0.30]` on applicable retro materials |
| `M_Mirror_Glass` | Exclusive to the bathroom mirror sheet (`Lamina_Espelho`). Cabinet glass panels use `M_Vidro_Espelhado_Armarios` without any extra planar camera. |
| `M_Clear_Glass` | At least eight transparent glass panes |
| `M_Clear_Glass` and `M_Frosted_Glass` | `CreateTransparentGlassMat` preserves URP Lit specular reflections using `_ALPHAPREMULTIPLY_ON` and `SrcBlend = One`. Test M1 verifies both materials after rebuild. |
| ShadowBoxes | Physical openings and `TwoSided` enclosure panels |
| `SanityEffects` | `safeLift` minimum `0.0008`, keeping dark areas legible |

Day 1 dusk highlights the living room floor lamp, Margaret's bedside lamp, the office desk lamp, and the bathroom mirror sconce. Day 2 cools the house and emphasizes the TV. On Day 3, the east corridor flickers with filament color shift, and restored power illuminates both the portrait and the safe keypad. On Day 4, the daughters' room opens to a cold dawn.

- Each ceiling plafon keeps its shadow-casting spot inside the glass dome (vertically aligned, with max tilt `<= 8°` only on the two long spans) and reuses the single `_HaloLight` under `Estado_Ligado`. This represents near-field diffusion and first bounce without extra specular glare. `SyncLampFixtureVisual` applies the same color and `19.8%` of instantaneous intensity to the return light. Range is `2.26 m` on the two corridor spans and `3.36 m` in rooms. `OpalReturn` joins both corridor arms at `Z = 2.02 m`, bridges all 3 arch openings without bleeding through solid walls (`smoothstep(-0.055, -0.005, d)`), tapers wrap near the floor, and masks undersides below `2.10 m`. Floor bounce (`floorReturn`, below `78 cm`) samples shadows on the floor plane (`Y = 0.05 m`, offset `14 cm` along the horizontal normal). Ceramic tile uses a more neutral response than wood.
- `DayManager.RoomBounds` is the single source of the eight XZ rectangles for `DecorationRoom` and the shader. When modifying the floor plan, update bounds alongside architecture and reflection probes. Keep `PC_RPAsset.useRenderingLayers` enabled. Diffuse return uses bit 4 and bits 1–3 for the room cell, without bit 0. Direct spots use bits 0 and 5, plus bit 6 for tile floors. Reserve these bit combinations exclusively for ceiling fixtures. Opaque materials for books, plants, soap, painted lamp metal, and character skin/clothing use clean `LowPolyDirtyLit` for coherent indirect response; `M_Office_Cabinet_Metal` stays on `URP/Lit` with `metallic = 0.04` (dielectric enamel).
- The generator rebuilds seven light cookies. The arch spill (`Fill_Spill_ArcoCozinha_Sala`, `72°`) and Margaret's backlight (`Luz_Contraluz_Margaret`) cast shadows respecting graphics quality (`Hard`/`Soft`). The arch spill inherits the kitchen light color and stays off in the main menu. At 50% brightness, its intensities are `0.15` on Day 1, `0.11` on Day 2, `0` during blackout, `0.10` after breaker restoration, and `0.09` after the safe. Exponential interior fog uses restrained densities (`0.0040–0.0062`) to preserve depth without washing out dark shadows.
- The safe visor uses an `18.5 cm` spot tilted over the keypad. LEDs, fixtures, and the TV receive linear emission via `SetVector`. Lamp shades track source power. `AtmosphericParticlesController` clips bedside and office lamp scattering above their respective tabletops. The focused flashlight uses `24°`, `14.5 m`, and `1.75x` gain, with wall pullback (`SphereCastNonAlloc`) and impact-normal-oriented indirect hemispherical bounce (`Lanterna_Rebote_Indireto`, runtime-only).
- `SanityEffects.ConfigureOpticalBloom` sets threshold `1.28` (gamma), scatter `0.58`, clamp `5.2`, high-quality filter, and white tint. `PC_RPAsset` uses HDR color grading with Neutral tonemapping, 32-bit buffer, and camera dithering even on Low quality. The 50% brightness reference adds `+1.25 EV` to each day's exposure. LogC contrast values are `2.25 / 2.75 / 2.0 / 1.5`. The saved profile includes Day 1 `Medium3` film grain. Depth-based SSAO uses radius `0.21` and intensity `0.54`.
- The builder configures each probe while inactive before registering it in realtime mode. Probes use `ViaScripting` and `IndividualFaces`, excluding Layers 30 and 31. Day 1 base intensity is `0.64`. Most probes inset `7.5 cm` into walls and `12 cm` into floor/ceiling with `7 cm` blend distance. Bounds facing the two arches overlap by `15 cm`. The north corridor probe begins at `Z = 1.84 m` with `14 cm` blend distance and `16 cm` vertical margin. When an interior door finishes opening or closing, `DoorInteractable` calls `DayManager.NotifyInteriorDoorSettled` (`0.90 s` cooldown) to refresh only the 1–2 adjacent probes. Verify coverage on the floor, through the arches, and around the corridor bend without extending the north probe into the safe.
- **Lighting realism pass (code + compilation verified; live rebuild/tests pending whenever Unity MCP bridge is offline):** fixed leaks on `Fill_Spill_ArcoCozinha_Sala` and `Luz_Contraluz_Margaret`, seams and under-furniture bleed in `OpalReturn`, floor shadow sampling in `floorReturn`, excessive ceiling spot tilt, premultiplied alpha on `RainyWindowGlass`, sodium-free dawn in `NightWindowBackdrop` (`_Canal420DawnFactor`), dielectric metallic on painted surfaces, interior fog density, flashlight pullback and hemispherical bounce, and door-settled probe refreshes. Whenever opening/focusing Unity Editor after shader/lighting edits, run `R`, `U`, `V`, `G`, `E`, and `P1–P7` to materialize parameters in the scene and validate Metal/Editor shader compilation.
- **Room 1 Overhaul (`Quarto_Casal`, `v50`) — chiaroscuro recalibration (code + compilation verified; live-verified in `v51`):** `Luz_Quarto_Cian` tuned to `range = 3.80 m`, `spotAngle = 118°`, `innerSpotAngle = 54°` and reduced `DayManager` curves (Day 1 `0.64x` with slight burnout cooling, Day 2 `0.56x` cold depressant, Day 3 Restored `0.34x`, Day 3 Safe Brownout preserved at `0.22x`); `Luz_Abajur_Margaret` raised to `range = 2.75 m`, `shadowBias = 0.012`, `shadowNormalBias = 0.10`, intensities `0.62 / 0.44 / 0.68` (Safe Brownout preserved at `0.26`), with `AtmosphericParticlesController` recalibrated to keep `Z_max = 6.13 m < 6.20 m` and clip at `Tampo_Criado`. `Espelho_Penteadeira_Comoda` was removed on request; `M_Print_Espelho_Envelhecido` remains available in the generator but unused in-scene, and `M_Mirror_Glass == 1` stays exclusive to the Bathroom. Full reference in [Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md](Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md).
- **Room 3 Overhaul (`Corredor_AlaLeste`, `v51`) — L-corridor 3-spot chiaroscuro (live-verified in Editor — 33/33 tests + URP):** `Luz_Corredor_Oeste` (`range = 3.35 m`, `spotAngle = 122°`, `innerSpotAngle = 48°`, Day 1 `1.34 × 0.68 = 0.911`, Day 2 `0.90 × 0.60 = 0.540`, Day 3 Restored `0.48`, Day 3 Safe Brownout preserved at `0.18`), `Luz_Corredor_Centro` (`range = 4.25 m`, `spotAngle = 140°`, `innerSpotAngle = 48°`, `7.97°` tilt preserved covering all 3 `AssertBeamCoverage` points, Day 1 `1.34 × 0.56 = 0.750`, Day 2 `0.90 × 0.48 = 0.432`, Day 3 Restored `0.56`, Safe Brownout `0.56 × 0.42 = 0.235`), and `Luz_Corredor_Leste` (`range = 3.70 m`, `spotAngle = 114°`, `innerSpotAngle = 44°`, Day 1 `0.48`, Day 2 `0.36` cooler, Day 3 Restored `0.46` with filament sputter/cooling). `hall` scattering in `AtmosphericParticlesController` set to `radius = 0.68`, `length = 0.92`, `density = 0.0076`, `halo = 0.28` with `Corredor_AlaNorte` restricted to `Z ∈ [2.13..5.93]`. Full reference in [Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md](Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md).

### 5.4. Audio and Narrative

- Eight `AudioBus` channels and 21 occlusion slots.
- Four rain sources with phase offsets `0.00 / 0.27 / 0.53 / 0.79`.
- Distinct pitches, custom rolloff, and a 2D exterior rain bed low-passed at `580 Hz`.
- `Canal420MasterLimiter.ProcessBuffer()` sanitizes non-finite values.
- `ComputeOcclusionWeight()` treats doors below `8°` as fully occluding and below `35°` as partially occluding.
- `ObjectiveStepTick` ignores imported overrides and uses procedural synthesis.
- `EerieLullabyHum` maps to `Foley/eerie_lullaby_vocals`.
- `CassetteTapeHauntD2` maps to `Foley/cassette_tape_haunt_d2`.
- `PhoneHalfRingAborted` remains defined and synthesizable, with zero playback calls anywhere in runtime scripts.
- `UpdateDay3UnpluggedMachineContinuityBeat()` uses only `LED_Mensagens` and `LightSwitchClick`, gated on reading the newspaper.
- `preloadAudioData: 1` remains a documented requirement across all `.meta` files under `Assets/Audio/`.

**Narrative contract:** brief, exhausted, defensive lines (in PT-BR). The repressed `10/09/1994` timeline must surface gradually. All nine documents, journal logs, prompts, and printed textures must stay synchronized with `roteiro_completo_canal_420.md`.

### 5.5. Divergences and Technical Fragilities

| Priority | Verified Finding | Consequence |
|---|---|---|
| **High** | The climax room has five interactive objects, yet can trigger via depth, time spent, or individual inspections. | The summary flow in `AGENTS.md` could be misread as requiring all five objects. |
| **High** | `RegisterDay2LinearProgress()` accepts either checking the locked door or reaching the event threshold after core clues. | Enforcing a strictly linear hallucination chain would alter existing progression behavior. |
| **High** | `InspectableObject.Interact()` emits `OnTaskCompleted` before opening the document reader and at the start of tape playback. | New narrative reactions must account for document reading time and tape playback duration. |
| **High** | `ObjectiveHUD.IsBlockingModalOpen` is a global boolean. Public methods such as `OpenJournal()`, `OpenInspector()`, and `OpenSettingsMenu()` do not replicate all shortcut guards. | Concurrent programmatic calls can overwrite saved control states and prematurely release the modal lock. |
| **High** | `HallucinationTrigger` can lock the player during a scripted camera turn and only restores control when `IsBlockingModalOpen` is false. | Controls could remain stuck if another modal captures state mid-sequence. Requires PlayMode reproduction. |
| **High** | The progression test uses reflection, calls `ApplyDaySetupImmediate()`, and injects items/events directly. | Passing the test does not prove every puzzle is physically reachable and completable through normal player interaction. |
| Fixed | Day 2 end pose is consumed once on Day 3 wakeup and cleared on all other days. | Verify P3 and P5 transitions. |
| Reviewed | `DisarmAndHide()` preserves the triggered state within the same day; `ResetForDay()` clears it during day/menu setup. | Test restarting without reloading the scene. |
| Fixed | `RefreshProbePasses()` finishes the active pass and coalesces new requests into one additional pass. | P6 covers newspaper crash, stimulant, and probe refreshes. |
| Fixed | `InventoryState.AddItem()` accepts only catalog IDs. | M4 and `CheckInventoryIds` also cover inactive emitters. |
| **Medium** | The safe hint message for `1992`, `1994`, and `1995` explicitly says `"Dia e mês"` ("Day and month"). | Tension between the current text (also in the script) and the rule against explicit puzzle hints. |
| **Medium** | `DayManager` coordinates progression, lighting, chemistry, UI, and cinematics. | High coupling, especially during resets and coroutine cancellations. |

### 5.6. Validation Coverage Limits

`ValidateAllBatch()` internally runs both `ValidateOpenSceneInternal()` and `AuditSceneGeometryInternal()`. It throws on errors while allowing warnings.

Notable gaps between the project contract and validator implementation:

- Missing `FallingPictureFrame` produces a warning rather than an error.
- Camera height offset exceeding `0.05 m` produces a warning.
- `AuditWalkwayAndSpawnClearance()` checks five spawns by name and envelope; `Spawn_Sofa_Levantar` is checked only as a serialized reference.
- Circulation audit does not simulate a full player walkthrough.
- `AuditGroupZFighting()` uses a `1.9 mm` tolerance and sweeps AABBs along X; this triage does not replace visual inspection of curved surfaces.
- The saturation check inside the validator targets specific materials; full light saturation guarantees also rely on the EditMode suite.
- `PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup()` exercises sequential open/close cycles without directly simulating every simultaneous key chord.
- `PlayMode_AudioRainDesyncOcclusionSilenceAndPausedVolumeUpdates()` verifies rain, silence, power state, and volumes, but does not explicitly compare occlusion values between open and closed doors.

These points represent risks identified through static analysis rather than confirmed runtime failures.

---

## 6. Execution Protocol for Future Tasks

Before a future manual pass, keep a backup copy of the last generated scene to diff against manual edits. The v52 archive is historical and must not be used as a baseline for detecting new changes on v53.

**1. Scope the impact**

Consult this map, `AGENTS.md`, the current repository state, and the exact symbols related to the task. Before rebuilding or running tests that reopen the scene, diff the open scene against the saved one and preserve manual work. Saving in Unity does not update the builder; port desired edits into C# code before rebuilding. Preserve preexisting changes and expand generator reads only as needed.

**2. Verify contracts and dependencies**

Trace emitters, subscribers, normalized IDs, serialized references, progression conditions, resets, concurrent coroutines, and cross-day effects across all four days.

**3. Implement in the source of truth**

Edit the owning C# scripts. Structural changes must be reflected in the builder or its partial classes. Geometry/layout changes require updating `LegacyVersionMarkers`, incrementing `VersionMarkerName` (`v53 -> v54`), and synchronizing the validators.

**4. Synchronize documentation and scene**

Update `roteiro_completo_canal_420.md` for any player-visible text change and `AGENTS.md` for architectural changes. Rebuild the residence with `MenuBuildResidence()`. After geometry or batching changes, run `MenuBakeOcclusionCulling()` and confirm the scene's occlusion data link.

**5. Build and validate**

Always run the serialized build:

```bash
while ! mkdir "${TMPDIR:-/tmp}/canal420_build.lock" 2>/dev/null
do
    sleep 1
done

trap 'rmdir "${TMPDIR:-/tmp}/canal420_build.lock" 2>/dev/null' EXIT

dotnet build "Assembly-CSharp.csproj" &&
dotnet build "Assembly-CSharp-Editor.csproj"
```

Require **0 errors and 0 warnings**. Then execute the validators and test suites required by the impact matrix, including real gameplay validation whenever automated tests do not cover the changed behavior.

**6. Review and deliver**

Inspect the final diff, confirm invariants, check coupled systems for regressions, and report changed files, test results, limitations, and residual risks.

---

**v49 verification methodology** — Compare the same camera at `1.65 m` height, `60°` FOV, `1280 × 720`. Record available counters separately: draw calls, batches, and SRP Batcher breaks are distinct metrics. Editor numbers do not substitute for standalone executable measurements.

To inspect diffusion, place the camera at `(-5.63, 1.65, 1.28)` looking along `(1, 0.115, 0)`. On Day 1, repeat with fixed exposure, no bloom, and Layer 30 hidden, isolating each ceiling fixture and its diffuse return. Check doorframes head-on, walk down to the portrait and back, and inspect the far side of the bathroom wall. Distinguish perspective darkening and crown-molding contact shadow from abrupt intensity steps. Compare GPU and CPU along the same path.

To review lighting, record the brightness setting and brighter-shadows toggle. Check both `50%` and the upper limit. Compare the portrait, safe keypad, paper under the flashlight, TV viewed from the sofa, closed door, and daughters' room before, during, and after the pitch-black phase, including low angles on both tabletops. Lighting tests validate cookies, geometric coverage, probe weights across openings, HDR profile, and climax blackout, while visual inspection remains necessary to catch halos and blotches.
