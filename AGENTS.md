# CANAL 420 — Agent Operational Manual and Architecture

> **Mandatory reading and maintenance** — Before editing, consult the [Operational Mental Map](MAPA_MENTAL_OPERACIONAL.md), [Architecture Reference](ARCHITECTURE.md), [Graybox & Persistence Reference](Docs/Art/GRAYBOX.md), [Decisions Ledger](Docs/Production/DECISIONS.md), and the [Documentation Index](Docs/README.md). *(Historical note: `Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md`, `Revisao-manual-v53.md`, `Canal420-Manual-v52.zip`, and v49 HTML/CSV reports are absent on disk and in Git history; verified `SH-01`–`SH-13` and `v50`–`v53` rules are preserved in this manual and `Docs/Art/GRAYBOX.md`.)* After every change, review affected canonical docs and update them in the same delivery.

> **MANDATORY READING BEFORE ANY EDIT**
> **Engine:** Unity 6 (`6000.5.0f1`) | **RP:** URP `17.5.0` Forward+ (`PC_Renderer` w/ SSAO, `PC_RPAsset` w/ HDR, SoftShadows, LightCookies) | **Input:** Unity New Input System (`1.19.0`) | **UI/Tests:** UGUI `2.5.0` / Test Framework `1.7.0`
> **Single Scene:** `Assets/Scenes/SampleScene.unity` (`Greybox_Arquitetura_v54`) | **Official Script (PT-BR):** `roteiro_completo_canal_420.md`
> **Active Branch:** `experimental/nova-versao` *(keep `main` at `a585949` untouched unless explicitly instructed by the developer)* | **Audit Baseline:** `C420-AUDIT-20261216-5c74d55`

---

## 0. Operational Protocol for Agents (Read First)

### 0.1. Source-of-Truth Hierarchy
1. **C# source code (`Assets/Scripts/` & `Assets/Tests/`)** is the runtime/test source of truth compiled across **4 `.asmdef` assemblies** (`Canal420.Runtime`, `Canal420.Editor`, `Canal420.Tests.EditMode`, `Canal420.Tests.PlayMode`, `B2-03`; `InternalsVisibleTo` centralized in `AssemblyInfo.cs` & `EditorAssemblyInfo.cs`).
2. **This `AGENTS.md`** defines operational rules, inviolable invariants, task routing, and verification protocols.
3. **`roteiro_completo_canal_420.md`** is the exact catalog of in-game Brazilian Portuguese dialogue, documents, prompts, and UI strings (keep it synchronized whenever any player-visible text changes).
4. **`SampleScene.unity`** is **derived** from `Canal420GreyboxBuilder.cs` (`v53`). **Never** edit procedurally generated objects only in the Inspector without reflecting the change in the builder (manual edits inside destroyed roots are wiped on regeneration — see [Docs/Art/GRAYBOX.md](Docs/Art/GRAYBOX.md)).
5. **Canonical Engineering & Production Docs** (`ARCHITECTURE.md`, `MAPA_MENTAL_OPERACIONAL.md`, `Docs/Art/GRAYBOX.md`, `Docs/Art/ASSET_INVENTORY.md`, `Docs/Performance/PERFORMANCE_BASELINE.md`, `Docs/QA/TESTING.md`, `Docs/Production/{DECISIONS,RESTRUCTURING_PLAN,BOOST_HANDOFF}.md`) record verified current architecture, established decisions (`ADR-001`–`ADR-012`), and Stage 2 plans (never treat unimplemented Stage 2 proposals as current behavior).

### 0.2. Mandatory Reading Workflow, Branch Safety & Editor Hook Warnings
* **Reading Order Before Editing (Canonical Across All Docs):**
  1. Always read `AGENTS.md` -> `MAPA_MENTAL_OPERACIONAL.md` -> `Docs/Production/DECISIONS.md` (in that exact order).
  2. For Stage 2 restructuring sessions, immediately continue with `Docs/Production/BOOST_HANDOFF.md` -> `Docs/Production/RESTRUCTURING_PROGRESS.md` -> `Docs/Production/RESTRUCTURING_PLAN.md` (assigned block).
  3. Read the domain reference for your task: `ARCHITECTURE.md` (runtime C# / progression / modals), `Docs/Art/GRAYBOX.md` & `Docs/Art/ASSET_INVENTORY.md` (scene / builders / props / models), `Docs/Performance/PERFORMANCE_BASELINE.md` (URP / shaders / lighting / CPU / memory), `Docs/QA/TESTING.md` (tests / validators / regression matrix), or `Docs/Audit/TECHNICAL_AUDIT.md` (findings & maturity baseline).
* **Branch & Local-Work Protection:**
  * Work on `experimental/nova-versao` (or dedicated feature branches off it). **Never** alter, force-push, or merge into `main` (`a585949`) without explicit developer instruction. Never assume permission for Git commits, tags, branch switches, or external operations.
  * Inspect `git status`, verify Editor/scene identity, and create a **durable, unique, non-overwriting backup outside `Assets/` and outside volatile `Temp/`** (including `SampleScene.unity`, generated dependencies, and paired `.meta` files, verified by an isolated restore check) before any scene rebuild or test that reopens `SampleScene.unity` (see [Docs/Art/GRAYBOX.md](Docs/Art/GRAYBOX.md) §8). A clean `isDirty` flag and a copy inside `Temp/` do **not** establish safety.
* **Editor Auto-Hooks & Pre-Rebuild Safety (`B0-01` Disarmed Behavior — Updated from `v53`):**
  1. **`Canal420GreyboxBuilder` (`[InitializeOnLoad]` + `EnteredEditMode`, `GRAYBOX-001` / `GRAYBOX-002` — Disarmed in `B0-01`; Override Persistence in `B4-01`; `v54` in `B4-02`):** `TryAutoBuildOnceOnLoad()` still runs its read-only sentinel checks on load / `EnteredEditMode`, but silent auto-rebuild (`BuildAndFixCompleteResidence`), silent `EditorSceneManager.SaveScene()`, audio auto-reassign, and `KENOMA.png` / `PlayerSettings.SetIcons` reimport mutations are gated behind `!Application.isBatchMode && EditorPrefs.GetBool("Canal420_EnableAutoRebuild", false)` (default `false`). When disabled, sentinel/audio/icon mismatches emit non-destructive `Debug.LogWarning` messages without mutating scene/assets/settings. Explicit `MenuBuildResidence()` and direct `BuildAndFixCompleteResidence()` both enforce 5 pre-rebuild guards (wrong/unloaded/wrong-project scene, dirty-state confirmation/cancel, saved-but-uncaptured & unknown divergence via external `builder_generation_manifest.json`, unique non-overwriting durable backup outside `Assets/`/`Temp/`/`/tmp/`, and `try/catch` backup/hash/`.meta` verification), attach deterministic `Canal420AnchorId`s (`5,397` IDs in `v54`), and apply `Assets/Settings/Canal420SceneOverrides.asset` (captured via `Canal 420/Capturar Edições Manuais`) before static flags and `PropSelectionRoot` marking (`336` assemblies across all 7 scopes with `PropSelectionOptOut` on `Cabideiro_Entrada/Gancho_0..3`). `PrepareGameGeometry(Scene)` strips `PropSelectionRoot`, `PropSelectionOptOut`, and `Canal420AnchorId` across all root GameObjects before `BatchRoomDetails` (`QA-005`, `B4-01`, `B4-02`).
  2. **`Canal420LightingTests` (`[InitializeOnLoad]` + `EnteredEditMode`, `QA-007` — Disarmed in `B0-01`):** `TryRunDeferredEditorCheck()` immediately returns unless `!Application.isBatchMode && EditorPrefs.GetBool("Canal420_EnableAutoTests", false)` (default `false`). Manual `MenuRunAllSuite()` and CLI `RunAllSuiteBatch()` remain available.
  3. **`PlayerPrefs` Test Isolation (`QA-004` — Resolved in `B0-03`):** All runtime & test preference reads/writes route through `Canal420.Core.PreferenceStore` (`IPreferencesBackend`). `Canal420LightingTests` (`[SetUp]`/`[TearDown]` + `RunAllSuiteAndValidators` + `M3`) and `Canal420PlayModeTests` (`SessionState` + `SubsystemRegistration` surviving `EnterPlayMode` Domain Reload) inject `InMemoryPreferencesBackend`, keeping all 17 `Canal420_*` host keys untouched (`0` diff). Note on macOS: running `[UnityTest]` `EnterPlayMode()` in `-batchmode` still causes Unity's `com.unity.test-framework.performance` (`PT_Run`) and Player runtime (`unity.player_session_count`/`sessionid`) to write via `cfprefsd` (`getpwuid`, unaffected by `$HOME`), while pure EditMode runs (`31/31`) leave the host `.plist` 100% byte-identical.

### 0.3. Hard Constraints (Inviolable Rules)
Before editing or concluding any task, ensure **zero violations** of these automatically audited invariants:

| Domain | Mandatory Invariant | Validator / Test |
|---|---|---|
| **Scene & Builder** | Every structural/prop change goes into `Canal420GreyboxBuilder.cs` (or partials `Canal420PropDetailBuilders.cs` / `Canal420CharacterModelBuilder.cs`). When changing geometry/layout, move the current marker into `LegacyVersionMarkers`, increment `VersionMarkerName` (`v53 -> v54`), and synchronize `Canal420SceneValidator.cs` and `Canal420LightingTests.cs`. Locked shared systems (`SH-01`–`SH-13`) and `v50`–`v53` manual artistic decisions (documented in [Docs/Art/GRAYBOX.md](Docs/Art/GRAYBOX.md) and §7) must not be undone by agents working on remaining rooms. | `Canal420SceneValidator.ValidateOpenScene` |
| **GUIDs, Assets & Paths** | Never move, rename, or delete Unity assets via raw filesystem `mv`/`rm` — always use Unity-aware `AssetDatabase.MoveAsset` / `AssetDatabase.DeleteAsset` so `.meta` GUIDs remain intact. **`HYGIENE-006` Batch 0 Complete (`B1-02`):** Runtime-visible `Assets/Scripts/Core/Canal420AssetPaths.cs` centralizes all asset/folder paths across all **`11` scripts** (`9` Editor + `2` Runtime `Canal420AudioManager.cs` & `DayManager.cs`, incl. `Canal420ProcessGameScene` & `KenomaLogoTexturePostprocessor`), with **`0` raw `"Assets/"` literals** remaining outside `Canal420AssetPaths.cs` (reconciling draft `153`/`146`/`141`/`162` counts). **Batches 1–7 (`Assets/_Project/` folder moves) remain DEFERRED per `PDR-P08`** — NEVER relocate folders into `Assets/_Project/` without explicit owner Go, unique pre-batch recovery points, and `AssetDatabase.MoveAsset` batch verification (see [RESTRUCTURING_PLAN.md](Docs/Production/RESTRUCTURING_PLAN.md) §3). | `ValidateOpenScene` / `Canal420LightingTests` |
| **Geometry & Climax** | Exact perimeter `13.20m x 12.20m` (`X:[-6.70..+6.50]`, `Z:[-6.00..+6.20]`, `H=2.74m`). `Player` `CharacterController`: `height=1.80m`, `radius=0.30m`, camera `Y=1.65m`. `Fogao/Pano_Forno_Frente` is a **direct child of `Fogao`** with `Mesh_Pano_Forno`. `Fogao_Interagir` has `min Y >= 0.83m`. `Estante_Sala_Interagir` has `max Y <= 1.66m`. Climax clear zone in `Quarto_Filhas`: **`X:[3.08, 4.78]`, `Z:[2.15, 4.48]`** with no colliders between `Y=0.025..1.80m`. | `AuditSceneGeometry` |
| **Static Batching** | Static meshes preserve `BatchingStatic`; **remove `BatchingStatic`** from all animated pivots/objects (`Porta_Forno_Pivot`, `Fita_VHS_2_Grp`, `Visor_VCR`, `Tecla_Cofre_*`, doors, drawers, and movable props). Never reparent generated assemblies outside `Greybox_Arquitetura_v54` / `Ambiente_QuartoFilhas_Greybox` (causes silent duplication on rebuild unless captured via `Canal420OverrideCaptureTool`). | `ValidateOpenScene` / `Canal420LightingTests` |
| **Interior Lighting & Layers** | `RenderSettings.skybox == null`, `RenderSettings.sun == null`, `Directional Light` / `DayManager.houseMainLight` disabled and zeroed. Exactly **`9`** `houseInteriorLights`, **`3`** `secondaryMotivatedLights`, **`1`** `architecturalFillLights`, **`8`** `interiorReflectionProbes` (`Realtime`, `SolidColor`, `boxProjection=true`). Light colors with `HSV sat <= 0.45f`. `SanityEffects` must not crush blacks. Layers **`6`** (`Player`), **`7`** (`InteractableProxy`), **`8`** (`AcousticOccluder`), **`30`** (`VolumetricFX`, volumetric cones), and **`31`** (`InventoryPreview3D`, 3D inventory stage, excluded from probes) are named in `ProjectSettings/TagManager.asset` (`B0-04` / `B1-05` / `PDR-P11`), with `Player <-> InteractableProxy` and Layers `30`/`31` collisions disabled in `DynamicsManager.asset` (`m_QueriesHitTriggers: 0`). | `Canal420LightingTests` |
| **IDs & Inventory** | All IDs (`taskId`, `hallucinationId`, `containerId`, `InventoryState`) are normalized (`Trim().ToLowerInvariant()`). `InventoryState.AddItem` only accepts the eight IDs in `itemCatalog`. `Canal420SceneValidator.CheckInventoryIds` checks item grant and requirement fields, including on inactive objects. Optional lore (`*_opc`, `qf_*`) is logged in the journal. `DoorInteractable.PlayerHasSafeKey` delegates to `InventoryState.SafeCorridorKeyId` (`"chave_porta_corredor"`). | `ValidateOpenScene` / `M4` |
| **Modals & Input** | Always coordinate `ObjectiveHUD.IsBlockingModalOpen`, `ObjectiveHUD.IsAnyBlockingModalActive()`, `ObjectiveHUD.WasModalClosedRecently(2)`, and `InteractionSystem.HasAnyModalOpen`. `[TAB]` must **never** close other active modals. When closing any modal, always restore camera, movement, cursor, and `Time.timeScale`. | `PlayMode_ModalConcurrency...` |
| **Audio, Art & Narrative** | **Restored Audio Preservation (`ADR-005`):** NEVER remaster, replace, or artistically overhaul the 76 restored audio clips in `Assets/Audio/`; all `.meta` files under `Assets/Audio/` require `preloadAudioData: 1`. **Zero Phone Ringing on Day 3:** `FoleySoundId.PhoneHalfRingAborted` must never be triggered (Event 5 uses only `LED_Mensagens` + `LightSwitchClick`). `EerieLullabyHum` never maps to `eerie_lullaby_hum.mp3`; `CassetteTapeHauntD2` never maps to `answering_machine_play.mp3`; `ObjectiveStepTick` uses procedural synthesis. **Art & Lore (`ADR-006`/`ADR-007`):** Maintain 1995 Santos/SP coastal Brazilian chiaroscuro aesthetic, dry/exhausted/telegraphic PT-BR tone (never explicit puzzle hints), and intentional `10/09/1994` ambiguity across Days 1–4. | `Canal420LightingTests` / `M2` |
| **Safe Compilation** | Always run `dotnet build` with **0 errors and 0 warnings**, **serialized** via a POSIX lockdir (`canal420_build.lock`) to avoid collisions in `Temp/bin/Debug/`. | Shell `dotnet build` |

### 0.4. Quick Routing Map (Task -> Files -> Validation)
Use this table to locate the exact entry point without exploring unnecessary files:

| If the task involves... | Read / Edit First | Also Synchronize | Validate With |
|---|---|---|---|
| **Day Progression, Puzzles, Climax, Epilogue, Lore** | `Assets/Scripts/Core/DayManager.cs` | `roteiro_completo_canal_420.md`, `ARCHITECTURE.md` | `dotnet build` + `M4` / `PlayMode_Day1ToDay4...` |
| **Geometry, Furniture, Props, Lights, Spawns, Scene** | `Assets/Scripts/Editor/Canal420GreyboxBuilder.cs` (+ partials `Canal420PropDetailBuilders.cs`, `Canal420CharacterModelBuilder.cs`), `Docs/Art/GRAYBOX.md` | `Canal420SceneValidator.cs`, `Canal420LightingTests.cs`, `AGENTS.md`, `Docs/Art/ASSET_INVENTORY.md` | Rebuild scene (after backup!) + `ValidateAllBatch` + `AuditSceneGeometry` |
| **3D Textures / Prints / Materials / Cookies** | `Canal420PrintDetailsGenerator.cs`, `Canal420RetroSurfaceGenerator.cs`, `Assets/Shaders/*.shader` | `roteiro_completo_canal_420.md` (§5), `Docs/Performance/PERFORMANCE_BASELINE.md` | `M1VisualShadersCookiesWindowsAndParticlesInvariants` |
| **Interaction, Subtitles, Reticle, Document Reader** | `Assets/Scripts/Interaction/InteractionSystem.cs`, `InspectableObject.cs`, `DoorInteractable.cs`, `AnimatedContainerInteractable.cs` | `DocumentJournalUI.cs`, `roteiro_completo_canal_420.md` | `dotnet build` + `M3` / `PlayMode_ModalConcurrency...` |
| **CRT TV, Day 1 Tuning, Day 2 News Bulletin** | `Assets/Scripts/Interaction/TVController.cs`, `SofaTVProxy.cs`, `Assets/Scripts/Effects/ProceduralCRTFeed.cs` | `roteiro_completo_canal_420.md` | `ProceduralCRTFeed...` + `PlayMode_MainMenu...` |
| **1009 Safe / Margaret's Portrait** | `Assets/Scripts/Puzzles/SafeBoxPuzzle.cs`, `FallingPictureFrame.cs` | `DayManager.cs`, `roteiro_completo_canal_420.md` | `SafeVisorLight...` + `GameplayFlow...` |
| **Movement, M3 Verbs, Flashlight** | `Assets/Scripts/Player/PlayerController.cs`, `FlashlightController.cs` | `GameSettingsUI.cs` (keybinds/options) | `M3VerbsInventoryModalsSettingsAndMainMenuInvariants` |
| **Menus, HUD, Journal, 3D Inventory, Options** | `Assets/Scripts/UI/MainMenuUI.cs`, `GameSettingsUI.cs`, `ObjectiveHUD.cs`, `DocumentJournalUI.cs`, `InventoryInspectorUI.cs` | `roteiro_completo_canal_420.md` (§4) | `PlayMode_MainMenu...` + `PlayMode_ModalConcurrency...` |
| **Audio, Buses, Occlusion, Reverb, Foley, Rain** | `Assets/Scripts/Audio/Canal420AudioManager.cs` | `Canal420GreyboxBuilder.cs` (overrides) *(preserve audio identity per `ADR-005`)* | `M2Audio...` + `PlayMode_AudioRain...` |
| **Dynamic Horror, Watchers, Mirror, Post-FX** | `PsychologicalHorrorDirector.cs`, `HallucinationTrigger.cs`, `WatcherHallucination.cs`, `SanityEffects.cs`, `HorrorScreenOverlay.cs`, `MirrorHauntController.cs` | `DayManager.cs` | `Phase3...` + `SanityEffects...` + `HorrorScreenOverlay...` |
| **Asset Hygiene, Folder Moves & Settings** | `Docs/Production/RESTRUCTURING_PLAN.md` (§3–§4), `Docs/Audit/Evidence/MIGRATION_MANIFEST_DRAFT.json` *(historical draft — quarantine rollback notes!)* | All 11 scripts holding hardcoded paths (`HYGIENE-006`) | `dotnet build` + `ValidateAllBatch` + progressive per-block test gates (`Docs/QA/TESTING.md` §2.1.D) |
| **QA, Profiling, Builds & Stage 2 Execution** | `Docs/QA/TESTING.md`, `Docs/Performance/PERFORMANCE_BASELINE.md`, `Docs/Production/BOOST_HANDOFF.md` | `Docs/Production/RESTRUCTURING_PROGRESS.md`, `Docs/Production/PROJECT_STATUS.md` | Per-phase acceptance gates in `RESTRUCTURING_PLAN.md` |

---

## 1. Overview and Single-Scene Architecture

**Canal 420** is a first-person psychological horror game about **traumatic dissociation, corporate burnout, and denial of grief**, set in Baixada Santista (coastal São Paulo, Brazil) in the mid-1990s. *(Current implementation covers the 4-day demo slice; expansion to a 12-day commercial campaign is a planned Stage 2/production roadmap track — see [ARCHITECTURE.md](ARCHITECTURE.md) and [Docs/Production/ROADMAP.md](Docs/Production/ROADMAP.md).)*

* **Single Scene (`Assets/Scenes/SampleScene.unity`):** There are no separate scenes per day. `DayManager` controls all **4 Days** by toggling containers (`Props_Dia1`, `Props_Dia2`, `Props_Dia3`, `Quarto_Filhas`), interior lighting, reflection probes, post-processing (`SanityEffects`), and the player's chemical/physical state (`PlayerController`).
* **Menu Shell & Checkpoints (`MainMenuUI.cs`):** Initialized at runtime via `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` with a live 3D camera in the Living Room (`Sala de Estar`) framing the CRT TV in `CRTFeedMode.MainMenuStandby` (`Continuar` with `Dia X` badge, `Jogar`/`Novo jogo`, `Opções` with live preview at `Time.timeScale = 1`, `Sair`), mouse/keyboard/gamepad navigation, per-day checkpoints (`PlayerPrefs` `Canal420_SavedDay`, `1..3`), and closing end screen (`ShowEndScreen`).
* **Idempotent Procedural Generation (`Canal420GreyboxBuilder.cs` — `v54`):** Builds geometry, furniture, colliders, triggers, doors, documents, light cookies, retro materials, rigged meshes, semantic `Canal420AnchorId`s (`5,397`), sparse `Canal420SceneOverrides` deltas, and `DayManager` bindings (`5,415` GOs, `336` `PropSelectionRoot`, `0` `Lote_*` in editable scene; `127` runtime `Lote_*` batches via `Canal420ProcessGameScene`). All validation is automated via `Canal420SceneValidator.cs`, `Assets/Tests/EditMode/` (**52** EditMode tests across 6 domain fixtures + `Canal420LightingTests` runner: `26` baseline + `26` Stage 2 tests), and `Assets/Tests/PlayMode/Canal420PlayModeTests.cs` (**19** PlayMode `[UnityTest]` cases running natively under `-testPlatform PlayMode`).

---

## 2. Story, Lore, and Narrative Tone

* **Dissociative Illusion (Sunday, Oct 29, 1995 — `29/10/1995`):** **Cian Nabs** (34, accounting analyst) believes he lives alone, exhausted after three weeks of financial statements demanded by **Tavares**, kept going by stale coffee, clonazepam, and compounded stimulants.
* **Repressed Reality (Saturday, Sep 10, 1994 — `10/09/1994` / `10/09`):** Over a year earlier, at Rua das Acácias, 420 (Santos/SP), a tragedy occurred involving his wife **Margaret** and their **two daughters (ages 6 and 8)**. Cian locked the girls' bedroom from the outside, hid the key inside the wall safe behind Margaret's portrait (code `1009`), locked the `Jornal da Baixada` newspaper clipping in the metal filing cabinet, and sank into denial.
* **Characters & Symbols:**
  * **Cian Nabs:** short, dry, exhausted, and defensive lines (in PT-BR).
  * **Margaret Nabs:** presence conveyed via the fridge list (`geladeira_bilhetes_opc`), covered plate in the oven (`prato_forno_opc`), torn planner, folded note in the office, grey coat with hidden key, and Day 3 climax.
  * **The Two Daughters:** muffled crying behind the east corridor door, Day 2 microcassette (`LADO A REC 10/09`), VHS `NÃO APAGAR / 94`, and `Quarto_Filhas`.
  * **Tavares:** corporate anchor used by Cian to avoid grief (Day 1 answering machine and desk memo).
  * **Canal 420:** off-air phantom TV frequency whose hypnotic low drone erodes Cian's denial across the 3 days.

---

## 3. Complete Gameplay and Puzzle Flow (Days 1–4)

```mermaid
flowchart TD
    Start(["MainMenuUI (Live 3D Living Room Camera / CRT Standby)"]) --> D1["DAY 1: Burnout & Routine (Sun, 29/10/1995)"]
    subgraph Day_1_Flow ["Day 1"]
        D1 --> D1_A["Spawn_Dia1 -> lavar_rosto -> checar_secretaria (Tavares)"]
        D1_A --> D1_B["Locked Office Door -> chave_escritorio (Dining Dish) -> destrancar_escritorio_dia1"]
        D1_B --> D1_C["olhar_papeis (Doc #1) -> checar_calendario (Oct/95)"]
        D1_C --> D1_D["TV dead remote -> pilhas_controle (Kitchen Drawer) -> Sit and tune CH 04->09->17->420"]
    end

    D1_D --> D2["DAY 2: The Depressant Effect (Monday)"]
    subgraph Day_2_Flow ["Day 2"]
        D2 --> D2_A["Spawn_Dia2 (Depressant Movement) -> frascos_calmantes_dia2 (Mandatory Doc #2)"]
        D2_A --> D2_B["Answering machine missing tape -> fita_secretaria (Bathroom Sink) -> secretaria_fita_dia2 (playable)"]
        D2_B --> D2_C["Corridor: vulto_corredor -> quadros_familia_alterados -> Trigger_3_SussurrosPorta (OpenDoorway)"]
        D2_C -. "Optional: VHS NAO APAGAR/94 in VCR" .-> D2_VCR["Static flash 10/09/94 (SubliminalType.Date1009)"]
        D2_C --> D2_D["Check door after tape + read prescription -> Sep/94 News Bulletin + [E] resistance + Canal 420 takeover"]
    end

    D2_D --> D3["DAY 3: Blackout, Systemic Vertigo & Revelation (03:12)"]
    subgraph Day_3_Flow ["Day 3"]
        D3 --> D3_A["Spawn_Dia3 (No hard lock: IsDay3PrePillGateBlocked == false)"]
        D3_A --> D3_V["UpdateDay3SystemicVertigo — relieved by 2 doses in Capsulas_Estimulante_Dia3"]
        D3_A --> D3_B["lanterna_dia3 (Kitchen Drawer) -> fusivel_reserva (Bathroom) -> Quadro_Forca (energia_corredor_ativa)"]
        D3_B --> D3_C["10/09 Clues (Docs #3–#9): Planner, Note, Sep/94 Cal., Coat->chave_arquivo_pessoal->10/09/94 Newspaper (Crash+Phase 2 Vertigo)"]
        D3_C --> D3_D["Fallen portrait + power -> 1009 -> [E] Turn latch -> [E] Take key"]
        D3_D --> D3_E["Quarto_Filhas -> free exploration (5 optional objects) -> door slams -> turn around -> Margaret attack"]
    end

    D3_E --> D4["DAY 4: Interactive Epilogue (Spawn_Dia4_QuartoFilhas)"]
    D4 --> End(["3 Confession Beats (Gaze / [E]) -> MainMenuUI.ShowEndScreen"])
```

---

The diagram shows one possible route. `DayProgressionRules` (in `DayManager.cs` / `DayProgressionRules.cs`) decides the Day 2 news bulletin unlock and the next Day 3 objective.

* On Day 2, the prescription can be read last. The `pre_sussurros_corredor` event is environmental. Trying the locked corridor door after playing the tape registers `sussurros_porta_trancada`. `CanStartDay2News` requires both the prescription and the tape, plus either checking the door or reaching the configured threshold of distinct events (5 as of v51). `TVController.IsDay2NewsActive` confirms activation.
* On Day 3, `NextDay3Objective` prioritizes the key and electrical circuit. The portrait can fall before power is restored. `DrainDay3ClueReactions` processes clues in order, once per category. The calendar has two equivalent IDs. The climax discards any pending reactions.
* In the daughters' room, the door can slam due to depth (`X >= 4.45 m` for `0.20 s`), accumulated time inside (`18 s`), or interacting with a bed, the doll, or the music box followed by its respective delay. The wall drawing is optional. `RefreshDaughtersRoomTrapLight` preserves active interactions when brightness changes.
* `WatcherHallucination.ResetForDay` clears the triggered state during each day setup and main menu setup. `DisarmAndHide` preserves the triggered state within the same day. The Day 2 end pose is consumed for a single wakeup.
* `RefreshProbePasses` finishes the current probe pass and coalesces new requests into one additional pass. The newspaper chemical crash and stimulant do not cancel the refresh. The horror director receives the first valid newspaper registration immediately, while the audiovisual reaction waits its turn in the queue and waits for the document reader to close.

## 4. Core Systems and Runtime Contracts

### 4.1. Player and Flashlight (`PlayerController.cs`, `FlashlightController.cs`)
* **Psychological States:**
  * Normal (Day 1): `normalMoveSpeed = 1.815f`, `normalStepStride = 1.14f`.
  * Depressant (Day 2): `depressantMoveSpeed = 1.242f`, `depressantLookSmoothTime = 0.16f`, `depressantCameraDrop = 0.11f`, `depressantStepStride = 0.86f`.
  * Stimulant (Day 3): `activatingDrugMoveSpeed = 2.42f`, `normalStepStride = 1.14f`.
  * Systemic Vertigo (`SetChemicalVertigo`): camera sway, response in `SanityEffects.SetStimulantModulation`, and `HeavyHeartbeatThud`.
* **Verbs (M3 — `InputFacade` + Hold/Toggle):** All gameplay & UI verbs route through `Assets/Scripts/Core/InputFacade.cs` backed by `Assets/InputSystem_Actions.inputactions` with interactive keyboard/mouse rebinding persisted via `SaveBindingOverridesAsJson()` (`SettingsStore` / `PreferenceStore`) + Reset-to-Defaults. Crouch (`Ctrl/C/ButtonEast`, `1.80m -> 1.08m`, eye `0.96m`, ceiling clearance guard via `SphereCastNonAlloc`, default Toggle), Zoom (`RMB/Z/LeftTrigger`, `-16°` FOV, `0.55x` sensitivity, default Hold), and Contextual Sprint (`Shift`, `1.32x` speed / `1.12x` stride, disabled in depressant mode, default Hold) each support per-verb Hold/Toggle selection in `GameSettingsUI` (`CONTROLES`).
* **Footsteps & Restricted Look:** Footsteps are driven by actual horizontal travel distance. `EnableRestrictedLook` locks locomotion on the sofa (Day 1: `38°` yaw, `-18°..+20°` pitch, `eye=1.12m`; Day 2: `44°`, `-24°..+22°`) and on Day 4 (`130°` yaw, `-28°..+28°` pitch, `customEyeHeight = 1.30f`).
* **Flashlight (`FlashlightController.cs`):** `[F]` (or rebound key via `InputFacade`) toggles power (localized pill prompt `[<key>] Ligar/Desligar` / `Toggle`), `[V]` or zoom activates focused beam (`24°`, `14.5m`, `1.75x`), dynamic wall pullback via `SphereCastNonAlloc`, impact-normal-oriented indirect hemispherical bounce (`Lanterna_Rebote_Indireto`, runtime-only, no light leak behind walls), and `SetAnomalyIntensity(float)` adds paranormal flicker on Day 3 (clamped smoothly when `Reduced Flashing` is ON).

### 4.2. Interaction, Subtitles, and Modal Document Reader (`InteractionSystem.cs`)
* **2-Stage Zero-GC Detection:** `RaycastNonAlloc` (`3.25m`) + `SphereCastNonAlloc` (`r = 0.24m`, `maxAssistAngle = 14°`, `3.25m`), scored by `angle + (dist * 1.6f)`.
* **Reticle & Toasts:** Procedural `24x24` sprite with 5 states (`Dot`, `Eye`, `Hand`, `Page`, `KeyLock`), `[E] <Action>` prompt pill, and corner VHS-style pickup toast subscribed to `InventoryState.OnItemAdded`.
* **Subtitle Queue (`MaxSubtitleQueueCount = 12`):** Parses speaker/source tags (`[TAVARES]`, `[GRAVAÇÃO]`, `[PLANTÃO]`, `[CANAL ...]`, `[BIP]`), supports `ShowDissociationGlitchSubtitle`, `0.85x–1.35x` scale, and instant display mode.
* **Modal Document Reader (`ShowDocument`):** 4 visual styles (`HandwrittenNote`, `CorporateMemo`, `MedicalPrescription`, `NewspaperClipping`), automatically logs into `DocumentJournalUI`, pauses controls, and closes via `E`, `Q`, `Space`, `Enter`, `ESC`, RMB, or gamepad (`buttonEast`/`buttonSouth`). Visual button label: `E / ESC   Fechar`. `HasAnyModalOpen` aggregates all modals.

### 4.3. User Interfaces (`ObjectiveHUD`, `DocumentJournalUI`, `InventoryInspectorUI`, `MainMenuUI`, `GameSettingsUI`)
* `ObjectiveHUD.CanOpenGameplayModal()` coordinates the document reader, journal, inventory inspector, safe keypad, and options menu. The only intended overlap is Options over Main Menu (`timeScale = 1`, audio active). In-game Options sets `timeScale = 0` and pauses audio. All other modals block player controls. `IsGameplayInputSuppressed` covers pause, active modals, and the two frames immediately after closing. `WaitForNarrativeTime` applies this rule to the Day 2 news bulletin and clue reactions; the daughters' room timer uses the same condition.
* **`ObjectiveHUD.cs` (`[TAB]`):** Displays 1 pending task at a time (`GetCurrentPendingEntry()`), ref-counted suppression (`PushEventHide`/`PopEventHide`), and global coordination via `IsBlockingModalOpen`, `IsAnyBlockingModalActive()`, and `WasModalClosedRecently(frameWindow)`.
* **`DocumentJournalUI.cs` (`[J]`):** 2 tabs (`Documentos`, `Registros`) covering all **9 documents** (`#1–#9`) and narrative clues via `RecordClue`.
* **`InventoryInspectorUI.cs` (`[I]`):** Isolated 3D stage at `(0, -500, 0)`, Layer `31`, `640x640` `RenderTexture`, rotation/zoom for collected items.
* **`MainMenuUI.cs`:** Live 3D Living Room camera (`EnterMainMenuShowcase`), dismissible `Photosensitivity_Notice` banner (`settings.photosensitivity_ack`), buttons `Continuar` (`Dia X`), `Jogar`/`Novo jogo`, `Opções`, `Sair`, atomic JSON day/journal checkpoints (`SaveStorageService` + one-time legacy `Canal420_SavedDay` migration), and `ShowEndScreen` (`Jogar novamente`, `Menu principal`, `Sair`).
* **`GameSettingsUI.cs` (`[ESC / O / F1]`):** `RetroUIStyle`, **4 tabs** (`TabTitles`: `Vídeo`, `Áudio`, `Controles`, `Jogo`; `SectionHeaders`: `VÍDEO`, `ÁUDIO E LEGENDAS`, `CONTROLES`, `JOGO`, localized via `LocalizationService`), 4 runtime graphics presets (`Baixo..Ultra`, applied via runtime URP pipeline overrides over the 2 `QualitySettings.asset` tiers `Mobile`/`PC`), AA (`Desligado/FXAA/SMAA`), dynamic resolutions (`Screen.resolutions`, Native default `3`), `MaxBrightness = 1.00f` (default `0.50f`), brighter shadows toggle, VSync, **`Reduced Flashing`** toggle (`SettingsStore.KeyReducedFlashing`, clamping `HorrorScreenOverlay` flashes `<= 0.14f`, downgrading `ProceduralCRTFeed` shock frames to `DeadGlassResidualPulse`, and stabilizing Day 3 corridor/flashlight flicker), **4 grouped `AudioBus` sliders** (`Master`, `Voice/TV`, `Ambience/SFX`, `Horror Stingers`, default `1.0f`), subtitle scale (`0.85x–1.35x`)/mode, sensitivity, invert Y, FOV (`50°–85°`, default `60°`), headbob (`0–1.5x`), Crouch/Sprint/Zoom Hold-vs-Toggle buttons, interactive keybind rebinding + `Redefinir atalhos`, and Game tab (`Idioma` `pt-BR`/`en-US` switcher backed by `LocalizationService` + `Assets/Resources/Localization/*.json` keeping 3D Santos textures PT-BR per `ADR-006` and `roteiro_completo_canal_420.md` untouched per `ADR-007`, `Reiniciar do Dia 1`, `Voltar ao menu principal`, `Sair do jogo`).

### 4.4. Devices, Puzzles, and Effects
* **`TVController.cs`:** Day 1 manual tuning (`A/D`, `Q/E`, `Scroll`, `LMB`: `CH 04 -> 09 -> 17 -> 420`) and Day 2 Power button resistance.
* **`InspectableObject.cs`:** `ConfigureTask`, `ConfigurePickup`, `ConfigureItemReceiver`, `ConfigureDocument`, `ConfigureMultiUseConsumable`, and continuous answering machine playback (`Secretaria_Eletronica_D1`/`D2`).
* **`SafeBoxPuzzle.cs`:** 3D framing (`SmoothLookAtRoutine`), right-aligned keypad (`COFRE CR-90`), 3D keys `Tecla_Cofre_*`, `SubliminalType.Date1009` flash when entering `1992`/`1994`/`1995`, manual step `[E] Girar trava` (turn latch), and pickup of `chave_porta_corredor`.
* **`AnalogClockController.cs`:** `Despertador_CriadoMudo` (running Days 1–2; frozen at `03:12:00` on Day 3) and `Relogio_Estante_Parado` (always stopped at `23:40:18`).
* **`SanityEffects.cs` / `HorrorScreenOverlay.cs` / `ProceduralCRTFeed.cs` / `MirrorHauntController.cs` / `FaucetWaterController.cs` / `AtmosphericParticlesController.cs`:** Full URP Volume control; 5 procedural textures in `SubliminalType` (`HollowEyes`, `Date1009`, `OpenDoorway`, `StaticTear`, `MargaretImpact`); 20 FPS CRT feed with `Probe_Sala` bounce and `TriggerShockFrame`; planar mirror, faucet water/steam, and atmospheric dust/volumetric light cones.

---

## 5. Script Catalog (42 files / 10 namespaces) and Shaders (6)

### 5.1. Scripts (`Assets/Scripts/`)
| Namespace | Scripts | Summary Role |
|---|---|---|
| `Canal420.Audio` | `Audio/Canal420AudioManager.cs` | Audio engine: 8 buses, ducking, zero-GC limiter, 21 occlusion slots, 7 reverbs, procedural DSP. |
| `Canal420.Core` | `Core/DayManager.cs`, `Core/InteriorLightingController.cs`, `Core/Day3ConditionController.cs`, `Core/DayEnvironmentalLoreAndSaveBridge.cs`, `Core/DayProgressionRules.cs`, `Core/InputFacade.cs`, `Core/LocalizationService.cs`, `Core/NarrativeTime.cs`, `Core/InventoryState.cs`, `Core/PreferenceStore.cs`, `Core/SettingsStore.cs`, `Core/RuntimeBootstrap.cs`, `Core/Canal420AssetPaths.cs`, `Core/Persistence/*`, `Core/Campaign/*`, `Core/PropSelectionRoot.cs` | Modularized Days 1–4 orchestration, lighting/probes, Day 3 vertigo, atomic JSON saves, 5-SO 12-day campaign catalog (`CANAL420_DEMO`), centralized Input System wrapper (`InputFacade`), key-based JSON `LocalizationService` (`pt-BR`/`en-US`), `SettingsStore`, `PreferenceStore`, centralized asset paths. |
| `Canal420.Editor` | `Editor/Canal420BuildHelper.cs`, `Editor/Canal420CampaignAssetGenerator.cs` | Standalone Windows64 (`.exe`) and macOS (`.app` / batch) builds; Days 1–4 `CampaignCatalogSO` generator. |
| `Canal420.EditorTools` | `Canal420GreyboxBuilder.cs` (+ partials `Canal420PropDetailBuilders.cs`, `Canal420CharacterModelBuilder.cs`), `Canal420PrintDetailsGenerator.cs`, `Canal420RetroSurfaceGenerator.cs`, `Canal420SceneValidator.cs`, `Assets/Tests/EditMode/Canal420LightingTests.cs` | `v53` procedural builder, meshes/rigging, prints/surfaces/cookies, validator + spatial audit, thin EditMode test runner (`MenuRunAllSuite` / `RunAllSuiteBatch`). |
| `Canal420.Tests.*` | `Assets/Tests/EditMode/*.cs` (6 domain fixtures + `Canal420TestHelpers`), `Assets/Tests/PlayMode/Canal420PlayModeTests.cs` | `45` EditMode `[Test]` cases (`-testPlatform EditMode`) + `12` native PlayMode `[UnityTest]` cases (`-testPlatform PlayMode` via `SceneManager.LoadSceneAsync`). |
| `Canal420.Effects` | `AtmosphericParticlesController.cs`, `FaucetWaterController.cs`, `HorrorScreenOverlay.cs`, `MirrorHauntController.cs`, `ProceduralCRTFeed.cs`, `SanityEffects.cs` | Dust/volumetric cones, faucet water, subliminal flashes, planar mirror, 20 FPS CRT feed, URP post-processing. |
| `Canal420.Events` | `HallucinationTrigger.cs`, `HumanoidSpasmAnimator.cs`, `PsychologicalHorrorDirector.cs`, `WatcherHallucination.cs` | Day 2 triggers, skeletal spasms, dynamic horror director (no phone ringing), and watcher silhouettes. |
| `Canal420.Interaction` | `AnalogClockController.cs`, `AnimatedContainerInteractable.cs`, `DoorInteractable.cs`, `IInteractable.cs`, `InspectableObject.cs`, `InteractionSystem.cs`, `SofaTVProxy.cs`, `TVController.cs` | 12h clocks, drawers/cabinets/oven, doors, base interface, inspectables, raycast/subtitles/docs, sofa proxy, and TV. |
| `Canal420.Player` | `PlayerController.cs`, `FlashlightController.cs` | FPS controller, M3 verbs, chemical modes, restricted look; `[F]`/`[V]` flashlight with Day 3 anomaly flicker. |
| `Canal420.Puzzles` | `FallingPictureFrame.cs`, `SafeBoxPuzzle.cs` | Margaret's falling portrait on Day 3 and 3D `1009` safe with manual latch and key pickup. |
| `Canal420.UI` | `DocumentJournalUI.cs`, `GameSettingsUI.cs`, `InventoryInspectorUI.cs`, `MainMenuUI.cs`, `ObjectiveHUD.cs` | Journal `[J]`, 4-tab options (`RetroUIStyle`), 3D inspector `[I]`, main menu + end screen, single-objective HUD `[TAB]`. |

### 5.2. URP Shaders (`Assets/Shaders/` — 6 files)
* `Canal420/CRTPhosphorDisplay` (`CRTPhosphorDisplay.shader`): curved CRT tube, scanlines, phosphor mask, chromatic aberration.
* `Canal420/LowPolyDirtyLit` (`LowPolyDirtyLit.shader`): triplanar normal/roughness perturbation, edge/surface wear, and vertex AO.
* `Canal420/NightWindowBackdrop` (`NightWindowBackdrop.shader`): sodium streetlight bokeh and parallax inside window ShadowBoxes.
* `Canal420/PlanarMirror` (`PlanarMirror.shader`): planar reflection for `Lamina_Espelho` in the bathroom.
* `Canal420/RainyWindowGlass` (`RainyWindowGlass.shader`): wet glass with animated falling raindrops.
* `Canal420/VolumetricLightCone` (`VolumetricLightCone.shader`): airborne light scattering with Mie phase and depth fade; tabletops clip the desk lamp and bedside lamp cones.

---

## 6. Event Bus, M4 Contracts, and Inventory

* **Events -> `DayManager`:** `InspectableObject` (`OnTaskCompleted`, `OnLockedRequirementAttempted`), `DoorInteractable` (`OnLockedAttemptEvent`, `OnUnlockedAndOpenedEvent`), `TVController` (`OnMissingRemoteBatteriesAttempted`), `HallucinationTrigger` (`OnHallucinationCompleted`), `FallingPictureFrame` (`OnPictureFrameFell`), `SafeBoxPuzzle` (`OnSafeNoPowerExamined`, `OnSafeUnlockedGlobal`).
* **Broadcast `InventoryState.OnItemAdded(itemId)`:** listened to by `InteractionSystem` (toast), `SafeBoxPuzzle`, and `DocumentJournalUI`.
* **M4 Contracts (`DayManager`):**
  * `ConfigureEnvironmentalLoreReferences` (**8 refs**): `stoveTop`, `ovenPlate`, `vcr`, `vhsNatal93`, `vhsAniv94`, `vhsNaoApagar94`, `fridgeNotes`, `mantleClock`.
  * `ConfigureDaughtersRoomReferences` (**6 refs**): `bed1`, `bed2`, `doll`, `wallDrawing`, `musicBox`, `boardedWindow` (`Janela_Lacrada_Tabuas`).

### Item Catalog in `InventoryState`
| ID (`InventoryState`) | Source | Usage / Consumption | Day |
|---|---|---|---|
| `chave_escritorio` | `Pratinho_Chaves_Copa` (Dining Sideboard) | `Porta_Escritorio_Pivot` | 1 |
| `pilhas_controle` | `Pilhas_Controle_D1` (`Gaveta_Utilitaria_Cozinha`) | `DayManager.CanSitAtTVDay1()` / `TVController` | 1 |
| `fita_secretaria` | `Fita_Cassete_D2` (Bathroom Sink) | `Secretaria_Eletronica_D2` | 2 |
| `lanterna_dia3` | `Lanterna_Dia3` (`Gaveta_Utilitaria_Cozinha`) | `FlashlightController` / Day 3 vertigo trigger | 3 |
| `fusivel_reserva` | `Caixa_Ferramentas_Banheiro` | `Quadro_Forca_Dia3` | 3 |
| `energia_corredor_ativa` | Granted in `restaurar_energia_dia3` | `SafeBoxPuzzle.HasCircuitPower` / power grid | 3 |
| `chave_arquivo_pessoal` | `Guarda_Roupa_Casacos_D3` (Master Bedroom) | `Gaveta_Alta_Arquivo` (`Arquivo_Metalico` -> 1994 Newspaper) | 3 |
| `chave_porta_corredor` (`SafeCorridorKeyId`) | `SafeBoxPuzzle` (`1009` + turn latch) | `Porta_Quarto_Pivot` (`DoorInteractable.PlayerHasSafeKey`) | 3 |

---

## 7. House Spatial Architecture (`Greybox_Arquitetura_v54`)

Perimeter **`13.20m x 12.20m`** (`X:[-6.70..+6.50]`, `Z:[-6.00..+6.20]`), ceiling height `H = 2.74m`, wall thickness `T = 0.16m`, door height `DoorH = 2.14m`, arch height `ArchH = 2.26m`.

Markers up to `Greybox_Arquitetura_v53` belong in `LegacyVersionMarkers`. The scene must contain only `v54` (`B4-02` grouped `Porta_Rua`, grounded `(0,0,0)` kitchen/bath pivots, and extended `PropSelectionRoot` coverage). All six spawn points were preserved during the migration (Room 1 Overhaul `Quarto_Casal` `v50` + Room 3 Overhaul `Corredor_AlaLeste` `v51` + shared systems `SH-01`–`SH-13`; canonical reference in [Docs/Art/GRAYBOX.md](Docs/Art/GRAYBOX.md) and [Docs/Art/ASSET_INVENTORY.md](Docs/Art/ASSET_INVENTORY.md)).

The **manual review `v53`** is the current artistic baseline for new passes *(historical files `Docs/RoomOverhaul/Revisao-manual-v53.md` and `Canal420-Manual-v52.zip` are absent on disk/Git; verified composition is recorded in [Docs/Art/GRAYBOX.md](Docs/Art/GRAYBOX.md) §7)*. Preserve all intentional placements and removals: the master bedroom keeps two equal-volume pillows (`Mesh_Travesseiro_Macio`), one pair of earrings, four wardrobe leaves with three hinges each, and an empty coat rack; the living room bookshelf repeats Margaret's nightstand portrait turned toward the wall; doors have no lower kickplates; the entryway coat rack keeps only `Guarda_Chuva` (no coat or shoes); central rug areas remain clear; the office retains the printed calculator paper tape (do not re-add the removed notepad); kitchen and bathroom cabinet panes use `M_Vidro_Espelhado_Armarios`; only `Lamina_Espelho` uses `M_Mirror_Glass`.

### 7.1. SpawnPoints (`SpawnPoints/`)
| Name | World Position | Euler Angles |
|---|---|---|
| `Spawn_Dia1` | `(-2.22, 0.02, 4.20)` | `(0°, 165°, 0°)` |
| `Spawn_Sofa_Sentado` | `(-0.84, 0.02, -2.14)` | `(0°, 180°, 0°)` |
| `Spawn_Sofa_Levantar` | `(-0.84, 0.02, -2.92)` | `(0°, 180°, 0°)` |
| `Spawn_Dia2` | `(0.22, 0.02, -3.32)` | `(0°, 240°, 0°)` |
| `Spawn_Dia3` | `(-0.84, 0.02, -4.60)` | `(0°, 180°, 0°)` |
| `Spawn_Dia4_QuartoFilhas` | `(3.18, 0.02, 3.29)` | `(4°, 90°, 0°)` |

### 7.2. Rooms and Critical Anchors
* **Corridor & East Wing (`Z:[0.54..2.02], X:[-6.54..+2.52]` + `X:[1.04..2.52], Z:[2.02..6.04]`, Room 3 Overhaul `v51`):** `Porta_Rua` `(-6.614, 0, 1.28)` (`Porta_Rua_Folha` at `(-6.614, 1.051, 1.28)` with beveled panels, lathe-turned peephole, mail slot, curved lever handle, 12-link interlocked toroidal chain), `Capacho_Entrada` `(-6.16, 0, 1.28)`, `Cabideiro_Entrada` `(-5.60, 0, 1.835)` (repositioned umbrella, no coat or shoes; `Gancho_0..3` excluded via `PropSelectionOptOut`), `Passadeira_Corredor` `(-1.60, 0, 1.28)` (east edge `<= 2.003m`, `>= 13.9cm` clear of plaster chips), Answering Machine `(-3.06, 0.765, 1.825)` (with visual clue `Plugue_DC_Desconectado` on Day 3, zero phone ringing), Framed Pictures `(1.057, 1.56, 2.80 / 3.80)`, Margaret's Portrait `(2.503, 1.48, 1.28)` + `Cofre_Parede_1009` `(2.580, 1.48, 1.28)` (100% recessed at `X >= 2.5215m`) + 2 sculpted plaster chips (`Lascas_Gesso_Quadro_1/2`), `Porta_Quarto_Pivot` `(2.60, 0, 4.143)`, East Wing intentionally sparse/austere, and 3 recalibrated chiaroscuro spotlights.
* **Bathroom / `Banheiro` (`X:[-6.54..-3.52], Z:[2.18..6.04]` — Tile Floor):** `Porta_Banheiro_Pivot` `(-5.377, 0, 2.10)`, `Gabinete_Pia_Banheiro` `(-4.02, 0, 5.73)` + `Bancada_Porcelana` `(-4.02, 0.850, 5.73)` (re-pivoted to grounded room centers in `B4-02`), `Fita_Cassete_D2` `(-3.64, 0.890, 5.66)`, `Armario_Remedios_Banheiro` `(-3.600, 1.52, 4.56)`.
* **Master Bedroom / `Quarto_Casal` (`X:[-3.36..+0.88], Z:[2.18..6.04]` — Wood Floor, Room 1 Overhaul `v50`):** `Porta_Quarto_Cian_Pivot` `(-2.217, 0, 2.10)`, `Cama_Casal_Cian` `(-0.88, 0, 4.86)`, `Despertador_CriadoMudo` `(-2.10, 0.560, 5.80)`, `Guarda_Roupa_Cian` `(-3.04, 0, 4.10)`, `Comoda_Quarto` `(0.06, 0, 2.45)`, `Cadeira_Valet_Quarto` `(0.670, 0, 3.22)`, `Porta_Casacos_Quarto` `(0.879, 1.58, 3.22)`. Removed by user request: `Espelho_Penteadeira_Comoda`, `Quadro_Parede_Leste_Quarto`, `Lixeira_Quarto`, `Cesto_Roupas_Quarto`, `Quadro_Virado_Quarto`, `Caixa_Guardada_1`, `Caixa_Topo_GuardaRoupa` (wall above dresser, east wall beyond chair/coat rack, and NW/SW corners stay clean; no `Lote_Casal_M_Folder_Kraft_*` batch).
* **Kitchen & Dining / `Cozinha e Copa` (`X:[-6.54..-2.94], Z:[-5.84..+0.38]` — Tile Floor):** `Geladeira_Copa` `(-6.13, 0, -5.49)` + `Geladeira_Bilhetes_Interagir` `(-6.13, 1.40, -5.09)`, `Balcao_Cozinha_Sul` `(-4.75, 0, -5.52)` (re-pivoted to grounded center in `B4-02`), `Fogao` `(-3.31, 0, -5.495)` (`Porta_Forno_Pivot`, `Prato_Tampado_Forno`, `Pano_Forno_Frente`), `Pratinho_Chaves_Copa` `(-3.22, 0.843, -0.78)`, `Quadro_Forca` `(-6.508, 1.84, -1.05)`.
* **Living Room / `Sala de Estar` (`X:[-2.78..+1.32], Z:[-5.84..+0.38]` — Wood Floor):** `Rack_TV` `(-0.84, 0, -5.49)` (VCR + 3 VHS + `Fita_VHS_2_Grp` + `Visor_VCR`), `TV_Sala` `(-0.84, 0.560, -5.45)`, `Sofa_Sala` `(-0.84, 0, -2.08)`, `Estante_Sala` `(1.115, 0, -0.68)` + `Relogio_Estante_Parado` (`Y = 1.690m`).
* **Office / `Escritório` (`X:[+1.48..+6.34], Z:[-5.84..+0.38]` — Wood Floor):** `Porta_Escritorio_Pivot` `(1.543, 0, 0.46)`, `Mesa_Escritorio` `(5.72, 0, -2.55)`, `Calendario_Parede_Visual` `(6.328, 1.56, -1.05)`, `Arquivo_Metalico` `(6.08, 0, -4.65)`.
* **Daughters' Room / `Quarto_Filhas` (`X:[+2.68..+6.34], Z:[+0.54..+6.04]`):** `Janela_Lacrada_Tabuas` `(6.340, 1.58, 3.29)`, `Cama_Filha_1` `(5.38, 0, 5.26)`, `Cama_Filha_2` `(5.38, 0, 1.32)`, `Boneca_Greybox` `(5.98, 0, 3.29)`, `Caixinha_Musica_Infantil` `(3.26, 0, 0.80)`, `Desenho_Parede_2` `(3.48, 1.46, 0.548)`. Mandatory clear zone: `X:[3.08, 4.78]`, `Z:[2.15, 4.48]`.

---

### 7.3. Residence Rendering `v54` (and Baseline Reference)

* Keep original individual pieces visible in the editable scene (`5,415` GOs, `336` `PropSelectionRoot`, `5,397` `Canal420AnchorId`, `0` `Lote_*`). `MarkPropSelectionRoots` attaches `PropSelectionRoot` (`SelectionBase`) to multi-part assemblies across `Greybox_Arquitetura_v54`, `Ambiente_QuartoFilhas_Greybox`, `TV_Sala`, `Porta_Quarto_Pivot`, and `Props_Dia1..3` (with `PropSelectionOptOut` on `Cabideiro_Entrada/Gancho_0..3`). Click the assembly in the Scene view and use the Hierarchy to edit an individual piece. Preserve mechanical pivots. Never attach the marker to the house root or room root.
* `Canal420ProcessGameScene` prepares the playable game copy (`IProcessSceneWithReport`, order `-100`, matching `scene.name == "SampleScene" || scene.path == Canal420AssetPaths.SampleScenePath`). It strips `PropSelectionRoot`, `PropSelectionOptOut`, and `Canal420AnchorId` across all scene roots before calling `BatchRoomDetails` on the architecture and `Quarto_Filhas/Ambiente_QuartoFilhas_Greybox`. Only this playable copy receives `Lote_*` batches (`127` batches) and disables the combined source renderers while preserving EditMode `ShadowCastingMode` on unbatched small props (`GRAYBOX-006`). Preserve batch boundaries by room, material, and shadow flags, as well as exclusions for moving pivots, interactables, colliders, occluders, and parts crossing doorways/openings. After geometry changes, run the Umbra bake on the editable scene.
* **Manual Edit Persistence (`B4-01`/`B4-02`):** Capture Inspector/Scene View edits with `Canal 420/Capturar Edições Manuais` into `Assets/Settings/Canal420SceneOverrides.asset` before full rebuilds, or use fast menu helpers `Canal 420/Reaplicar Overrides Manuais` and `Canal 420/Reconstruir Apenas Iluminação e Sondas` (`GRAYBOX-009`). Follow [Docs/Art/GRAYBOX.md](Docs/Art/GRAYBOX.md) §8 for recovery backups before any full rebuild.
* Linear surface textures use R for height, GB for periodic derivatives, and A for pattern transmission. `LowPolyDirtyLit` shares the `UnityPerMaterial` declaration across passes. M1 verifies SRP Batcher compatibility for all six shaders and batch bounds.
* `DayManager.SetFixtureColors` maintains temporary per-emitter materials during gameplay; property blocks are restricted to preview. The eight reflection probes are updated via script one face at a time (including partial refreshes of 1–2 adjacent probes via `NotifyInteriorDoorSettled` when an interior door finishes opening/closing). Inventory Layer 31 is excluded from probe captures.
* All four character models use 17 bones each. Preserve the jaw masks of Cian and ShadowDash, skin weights, bind poses, animator controller, and six clips when editing shapes.
* Each ceiling spot retains a single `_HaloLight` subordinated to the same glass dome. The shader receives 19.8% of intensity as approximate diffuse return (`OpalReturn`), unifying the open corridor elbow (`Corredor` + `AlaLeste`) and all 3 arch openings with soft fade (`-0.5..-5.5 cm`), while attenuating undersides under furniture (`Y <= 2.10 m`) and reinforcing AO near the floor. Floor bounce (`floorReturn`) samples shadows on the floor plane (`Y = 0.05 m`) offset `14 cm` along the horizontal normal. Glass haze is axially symmetric and tracks actual light state.
* Preserve `PC_RPAsset.useRenderingLayers` and the eight rectangles in `DayManager.RoomBounds`, shared with decoration batches. In diffuse return, bit 4 marks contribution and bits 1–3 identify the room, with Default turned off. In direct spots, keep Default and bit 5, plus bit 6 for ceramic tile. `Fill_Spill_ArcoCozinha_Sala` (`72°`) and `Luz_Contraluz_Margaret` cast shadows (respecting `Hard`/`Soft` quality), and `NightWindowBackdrop` responds to the global `_Canal420DawnFactor` (cold dawn without sodium streetlights on Day 4) with `RainyWindowGlass` using premultiplied alpha (`One OneMinusSrcAlpha`). See `MAPA_MENTAL_OPERACIONAL.md` and [Docs/Performance/PERFORMANCE_BASELINE.md](Docs/Performance/PERFORMANCE_BASELINE.md) for lighting tests, bounds, and current `VIS-01`–`VIS-10` Metal 4 reference captures *(historical v49 HTML comparison reports are absent on disk/Git; surviving v49 captures are [Docs/Luz-v49/antes-depois.png](Docs/Luz-v49/antes-depois.png) and [Docs/Luz-v49/sete-comodos.png](Docs/Luz-v49/sete-comodos.png))*.
* The builder preserves HDR color grading in `PC_RPAsset`, the dusk volume profile, and camera dithering. The 32-bit HDR render target format is independent of LUT precision. The open flashlight beam uses `46°` and `10.5 m`.
* Kitchen, living room, and corridor probes overlap by `15 cm` across the arches. The north probe starts at `Z = 1.84 m`. During the climax pitch-black phase, all eight probe intensities drop to zero, the safe visor turns off, and window emission stops. When the flashlight returns, probes receive `0.08`. The TV respects power cuts.
* Always match camera transform, FOV, lighting state, day, resolution, and platform when comparing visual captures across versions (see `VIS-01`–`VIS-12` methodology in [Docs/Performance/PERFORMANCE_BASELINE.md](Docs/Performance/PERFORMANCE_BASELINE.md)).

---

## 8. Audio Engine (`Canal420AudioManager.cs`)

* **8 Buses (`AudioBus`) + Limiter:** `Master`, `Ambience`, `Diegetic3D`, `Footsteps`, `TV`, `HorrorStingers`, `UI`, `Voice`; dynamic ducking (`TriggerBusDuck`) and `Canal420MasterLimiter` (zero-GC `OnAudioFilterRead` with NaN/Inf sanitization).
* **Acoustic Occlusion (Zero-GC):** `21` slots (`TV`, `12` Foley3D, `Fridge`, `Ballast`, `Clock`, `Tape`, `4` rain windows) via `RaycastNonAlloc` (`occlusionHitBuffer[48]`), reading `DoorInteractable.CurrentOpenDegrees` and smoothing `AudioLowPassFilter`.
* **7 Reverb Profiles:** `Banheiro`, `Cozinha`, `Corredor`, `Escritorio`, `QuartoFilhas` (`DecayTime = 0.18f`), `QuartoCasal`, `Sala`.
* **Ambience & Assets (`ADR-005` — Preserve Restored Audio Identity):** 4 rain windows with custom rolloff, phases `0.00/0.27/0.53/0.79`, and varied pitch + 2D exterior bed (`580Hz`); `SnapOcclusionImmediate()`, `PulseSilenceDread`, `RefreshLiveBusVolumesImmediate`, `SetPowerGridState`, `SetCorridorFlickerBuzz`, `SetDay4MelancholicBed`, `PlayMusicBoxLullaby`. `57` active `FoleySoundId` values (`58` incl. `None=0`); minimum `60` clips (`76` verified clips currently on disk — `60` `.wav`, `16` `.mp3`, `76/76` referenced & `preloadAudioData: 1`) under `Assets/Audio/` (`Footsteps`, `Ambience`, `Foley`, `Voice`).

---

## 9. Editor, Batchmode, and Build Pipeline

### Unity Editor Menus (`Canal 420/...`) and Batchmode Entry Points
> **Note:** Unity MenuItem strings below are literal PT-BR paths registered in C# attributes; pass them verbatim to `execute_menu_item`. Check side-effect categories (`A` read-only / `B1` in-memory / `B2` `PlayerPrefs`+PlayMode / `C` destructive overwrite) in [Docs/QA/TESTING.md](Docs/QA/TESTING.md) before running!

| Action | Unity Menu (`priority`) | Static Method (Batchmode / Code) | Side-Effect Risk |
|---|---|---|---|
| Rebuild `v53` residence | `Construir e Corrigir Residência Greybox Completa` (`1`) | `Canal420GreyboxBuilder.MenuBuildResidence` | **Cat C** (Destructive rebuild + saves scene & assets) |
| Validate scene references | `Validar Referências da Cena Aberta` (`10`) | `Canal420SceneValidator.ValidateOpenScene` / `ValidateAllBatch` | **Cat A** (`ValidateOpenScene`, read-only on open scene) / **Cat B1** (`ValidateAllBatch` opens scene if unloaded) |
| Spatial / Z-fighting audit | `Auditoria Espacial (Z-Fighting, Frestas e Ancoragem)` (`11`) | `Canal420SceneValidator.AuditSceneGeometry` | **Cat A** (Read-only) |
| EditMode suite (26 tests) | `Executar Auditoria e Testes de Iluminação` (`15`) | `Canal420LightingTests.RunAllSuiteBatch` / `RunBatchBuildAndAudit` | **Cat B2** (Writes `Canal420_SavedDay` in M3; `RunBatchBuildAndAudit` is **Cat C**) |
| Bake Occlusion Culling (Umbra) | `Assar Occlusion Culling (Umbra)` (`16`) | `Canal420GreyboxBuilder.MenuBakeOcclusionCulling` | **Cat C** (Overwrites `OcclusionCullingData.asset` + saves scene) |
| Windows64 Build (`.exe`) | `Exportar Jogo para Windows (.exe)` (`20`) | `Canal420BuildHelper.BuildWindowsStandalone` | **Cat C** (Mutates scripting backend & writes `Builds/Windows`) |
| macOS Build (`.app`) | `Exportar Jogo para macOS (.app)` (`21`) | `Canal420BuildHelper.BuildMacOSStandalone` / `BuildMacOSStandaloneBatch` | **Cat C** (Mutates scripting backend & replaces `Builds/macOS` / root `.app`) |

*(PlayMode suite: `12` `[UnityTest]` tests in `Assets/Tests/PlayMode/Canal420PlayModeTests.cs` via Unity Test Runner — **Cat B2** (`PreferenceStore` + `SaveStorageService` test-isolated). Relocated to `Canal420.Tests.PlayMode.asmdef` in `B2-03` using `SceneManager.LoadSceneAsync`; run natively via `-runTests -testPlatform PlayMode`. EditMode suite (`45` tests across `Assets/Tests/EditMode/`) runs via `-runTests -testPlatform EditMode`. **Cold-CI Caveat (`QA-003` — Resolved in `B0-02`):** `M1VisualShadersCookiesWindowsAndParticlesInvariants` performs static HLSL `UnityPerMaterial` CBUFFER audit in `-nographics` and warmed GPU `ShaderUtil.GetSRPBatcherCompatibilityCode == 0` check on Metal; see [Docs/QA/TESTING.md](Docs/QA/TESTING.md).)*

---

## 10. Completion Checklist (Definition of Done) & Documentation Triggers

Before finishing any delivery:
1. **Serialized build (mandatory — 0 errors, 0 warnings):**
   ```bash
   while ! mkdir "${TMPDIR:-/tmp}/canal420_build.lock" 2>/dev/null; do sleep 1; done
   trap 'rmdir "${TMPDIR:-/tmp}/canal420_build.lock" 2>/dev/null' EXIT
   dotnet build "Canal420.Runtime.csproj" --no-restore -v minimal && dotnet build "Canal420.Editor.csproj" --no-restore -v minimal && dotnet build "Canal420.Tests.EditMode.csproj" --no-restore -v minimal && dotnet build "Canal420.Tests.PlayMode.csproj" --no-restore -v minimal
   ```
2. **If scene/builder/lighting/audio/UI changed:** preserve authored manual state and create a durable non-volatile backup (with isolated before/after diff prior to `B4-01`), rebuild the scene (`MenuBuildResidence`) only when required and verified safe, rebake occlusion after geometry or batching changes (`MenuBakeOcclusionCulling`), validate (`ValidateAllBatch` + `AuditSceneGeometry`), and run the applicable per-block test gate from `Docs/QA/TESTING.md` §2.1.D (excluding `M3` and PlayMode until `B0-03` demonstrates `PlayerPrefs` isolation).
3. **If dialogue, documents, prompts, or UI strings changed:** update `roteiro_completo_canal_420.md`.
4. **If architecture, spawns, IDs, invariants, or counts changed:** update this `AGENTS.md` and `ARCHITECTURE.md`.
5. **Operational Mental Map (`MAPA_MENTAL_OPERACIONAL.md`)** — Check the map against the final diff. Record behavioral changes, dependencies, risks, and verifications in the corresponding sections. State in your delivery which sections were updated or why the change did not affect the map.
6. **Canonical Documentation Sync Triggers:**
   * **Graybox / Builders / Props / 3D Models changed** -> update `Docs/Art/GRAYBOX.md` and `Docs/Art/ASSET_INVENTORY.md` + `ASSET_INVENTORY.csv`.
   * **URP / Shaders / Lighting / Performance / Settings changed** -> update `Docs/Performance/PERFORMANCE_BASELINE.md` (with matched before/after captures).
   * **Tests / Validators / Regression Coverage changed** -> update `Docs/QA/TESTING.md`.
   * **Architectural / Production Decisions or Stage 2 Blocks executed** -> update `Docs/Production/DECISIONS.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`, and `Docs/Production/PROJECT_STATUS.md`.
