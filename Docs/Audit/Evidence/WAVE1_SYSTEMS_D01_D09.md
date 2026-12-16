# Canal 420 — Wave 1 Technical Audit Evidence: Domain 01 (Software Architecture & `DayManager`) and Domain 09 (Gameplay & Narrative Systems)

> **Audit Baseline ID:** `C420-AUDIT-20261216-5c74d55`
> **Repository Revision:** Branch `experimental/nova-versao`, Commit `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`main` untouched at `a585949`)
> **Audit Date:** 2026-12-16
> **Author Agent:** `@systems` (Stage 1 — Audit, Analysis, Evidence & Documentation)
> **Scope:** Domain 01 (Principal Software Architect), §10.1 (`DayManager` Deep Audit & Extraction Feasibility), `.asmdef` Feasibility Audit, Domain 09 (Gameplay & Narrative Systems Architect), §12 Historical Risk Verification, `roteiro_completo_canal_420.md` Narrative Parity Cross-Check, and 12-Day Campaign Scalability Architecture.
> **Safeguards Compliance:** Read-only audit against `Assets/`, `Packages/`, `ProjectSettings/`, `roteiro_completo_canal_420.md`, and Git state. Zero Unity MCP calls.

---

## Epistemological Classification Standard

To avoid conflating stale repository documentation with current runtime reality, every statement in this document is strictly categorized into one of five epistemic classes:
1. **Verified Current Implementation:** Directly inspected in C# source files, `.csproj`/`.slnx`, or `SampleScene.unity` at commit `5c74d55`.
2. **Historical Claim:** Statement asserted in `AGENTS.md`, `MAPA_MENTAL_OPERACIONAL.md`, or §12 risk checklists prior to this audit (explicitly checked against source).
3. **Confirmed Active Defect:** Reproducible code-level defect or broken invariant proven with exact `file:line` evidence in commit `5c74d55`.
4. **Hypothesis / Runtime Verification Target:** Behavior inferred from static analysis that requires PlayMode/Editor execution by `@unityqa` to confirm runtime manifestation or edge-case timing.
5. **Recommendation:** Engineering design or refactoring proposal grounded in verified findings and solo-indie operational constraints.

---

## 1. Domain 01 — Software Architecture & Full 42-Script Codebase Audit

### 1.1 Complete Codebase Inventory (42 C# Scripts, 10 Namespaces, 63,761 LOC)

**Status:** *Verified Current Implementation* (static scan across `Assets/Scripts/**/*.cs`).

| Namespace | Scripts | Total LOC | Files (with Exact LOC) | Primary Architectural Role |
|---|---:|---:|---|---|
| `Canal420.Audio` | 1 | 4,267 | `Canal420AudioManager.cs` (4,267) | Audio engine (8 buses, ducking, zero-GC limiter `Canal420MasterLimiter`, 21 occlusion slots, 7 reverb profiles, procedural DSP, `#if UNITY_EDITOR` clip auto-loader). |
| `Canal420.Core` | 5 | 7,060 | `DayManager.cs` (6,685), `InventoryState.cs` (259), `DayProgressionRules.cs` (85), `NarrativeTime.cs` (22), `PropSelectionRoot.cs` (9) | Central campaign orchestrator (`DayManager`), pure progression & daughters' room trap rules (`DayProgressionRules`, `DaughtersRoomVisit`), global 8-item inventory catalog (`InventoryState`), modal-aware coroutine wait helper (`NarrativeTime`), Editor selection marker (`PropSelectionRoot`). |
| `Canal420.Effects` | 6 | 5,873 | `ProceduralCRTFeed.cs` (1,762), `SanityEffects.cs` (944), `AtmosphericParticlesController.cs` (934), `MirrorHauntController.cs` (852), `FaucetWaterController.cs` (708), `HorrorScreenOverlay.cs` (673) | 20 FPS CRT pixel synth & probe bounce, URP Volume post-FX, bounded volumetric cones & room dust, planar mirror rig, bathroom faucet water sim, procedural subliminal overlay. |
| `Canal420.Events` | 4 | 2,884 | `HallucinationTrigger.cs` (999), `PsychologicalHorrorDirector.cs` (990), `HumanoidSpasmAnimator.cs` (502), `WatcherHallucination.cs` (393) | Corridor triggers & scripted scares, dynamic horror pacing director, rigged skeletal/procedural spasm animator, gaze-reactive silhouette watchers. |
| `Canal420.Interaction` | 8 | 5,707 | `InteractionSystem.cs` (2,150), `TVController.cs` (1,230), `InspectableObject.cs` (806), `AnimatedContainerInteractable.cs` (693), `DoorInteractable.cs` (600), `AnalogClockController.cs` (179), `SofaTVProxy.cs` (36), `IInteractable.cs` (13) | 2-stage raycast/spherecast interact driver + subtitle queue + modal document reader, Day 1/2 CRT TV state machine, generic interactables, drawers/cabinets/oven, hinged doors, 12h mechanical clocks, sofa interact proxy, sole interface contract (`IInteractable`). |
| `Canal420.Player` | 2 | 2,569 | `PlayerController.cs` (1,507), `FlashlightController.cs` (1,062) | FPS CharacterController with 3 chemical modes, M3 verbs (crouch/zoom/sprint), restricted look, stride-driven footsteps; `[F]`/`[V]` flashlight with indirect hemispherical bounce & Day 3 anomaly flicker. |
| `Canal420.Puzzles` | 2 | 1,425 | `SafeBoxPuzzle.cs` (1,091), `FallingPictureFrame.cs` (334) | Day 3 `1009` wall safe (`COFRE CR-90`) with 3D framing, keypad modal, manual latch & brass key; Margaret's falling picture frame trigger. |
| `Canal420.UI` | 5 | 6,926 | `GameSettingsUI.cs` (2,579), `MainMenuUI.cs` (1,409), `InventoryInspectorUI.cs` (1,163), `DocumentJournalUI.cs` (1,077), `ObjectiveHUD.cs` (698) | 4-tab retro UGUI options (`RetroUIStyle`), live 3D Main Menu + checkpoints + End Screen, Layer-31 3D item inspector (`[I]`), 2-tab journal (`[J]`), single-objective HUD (`[TAB]`) & static modal coordination hub. |
| `Canal420.Editor` | 1 | 259 | `Canal420BuildHelper.cs` (259) | Standalone Windows64 (`.exe`) & macOS (`.app`/batch) build automation menu items. |
| `Canal420.EditorTools` | 8 | 26,791 | `Canal420GreyboxBuilder.cs` (7,524), `Canal420PropDetailBuilders.cs` (6,384), `Canal420LightingTests.cs` (4,217), `Canal420PrintDetailsGenerator.cs` (3,104), `Canal420SceneValidator.cs` (2,297), `Canal420CharacterModelBuilder.cs` (1,705), `Canal420RetroSurfaceGenerator.cs` (787), `Canal420PlayModeTests.cs` (773) | Idempotent procedural scene/geometry/rig/texture/cookie builder (`v53`), automated structural/geometry/lighting validator, 26 EditMode tests, and 7 PlayMode tests. |
| **Total** | **42** | **63,761** | **33 Runtime scripts (36,711 LOC) + 9 Editor/Test scripts (27,050 LOC)** | **Zero `.asmdef` files** — compiled into Unity predefined `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` (`netstandard2.1`, C# `LangVersion 9.0`). |

---

### 1.2 Exact Type-Level Dependency Graph & Circular SCC Proof

**Methodology:** Parsed all 42 scripts stripping comments and string literals, resolving exact declared type tokens (`class`, `struct`, `interface`, `enum`) across namespaces (ignoring unused `using` directives). Ran Tarjan's Strongly Connected Components (SCC) algorithm on the 8 runtime namespaces.

**Critical Architectural Finding (`ARCH-001`):** **All 8 runtime namespaces collapse into 1 single Strongly Connected Component (SCC).** There is zero architectural layering (no leaf Core/Data layer, no acyclic flow from Core → Gameplay → UI).

| Source Namespace | Target Namespace | Ref Count | Concrete Type References Creating the Edge |
|---|---|---:|---|
| `Canal420.Audio` | `Canal420.Interaction` | 1 | `DoorInteractable` (occlusion cache & open-angle lookup at `Canal420AudioManager.cs:316,2144,2195,2272`) |
| `Canal420.Audio` | `Canal420.Player` | 1 | `PlayerController` (player root cache at `Canal420AudioManager.cs:2176`) |
| `Canal420.Core` | `Canal420.Audio` | 2 | `Canal420AudioManager`, `FoleySoundId` |
| `Canal420.Core` | `Canal420.Effects` | 7 | `FaucetWaterController`, `HorrorScreenOverlay`, `MirrorHauntController`, `ProceduralCRTFeed`, `PsychologicalState`, `SanityEffects`, `SubliminalType` |
| `Canal420.Core` | `Canal420.Events` | 5 | `HallucinationTrigger`, `HumanoidSpasmAnimator`, `PsychologicalHorrorDirector`, `SpasmAnimMode`, `WatcherHallucination` |
| `Canal420.Core` | `Canal420.Interaction` | 8 | `AnalogClockController`, `AnimatedContainerInteractable`, `DocumentStyle`, `DoorInteractable`, `InspectableObject`, `InteractionSystem`, `SofaTVProxy`, `TVController` |
| `Canal420.Core` | `Canal420.Player` | 2 | `FlashlightController`, `PlayerController` |
| `Canal420.Core` | `Canal420.Puzzles` | 2 | `FallingPictureFrame`, `SafeBoxPuzzle` |
| `Canal420.Core` | `Canal420.UI` | 6 | `DocumentJournalUI`, `GameSettingsUI`, `InventoryInspectorUI`, `MainMenuUI`, `ObjectiveHUD`, `RetroUIStyle` |
| `Canal420.Effects` | `Canal420.Audio` | 2 | `Canal420AudioManager`, `FoleySoundId` |
| `Canal420.Effects` | `Canal420.Core` | 4 | `DayManager`, `GameDay`, `InventoryState`, `NarrativeTime` |
| `Canal420.Effects` | `Canal420.Events` | 2 | `HumanoidSpasmAnimator`, `SpasmAnimMode` |
| `Canal420.Effects` | `Canal420.Interaction` | 3 | `DoorInteractable`, `InteractionSystem`, `TVController` |
| `Canal420.Effects` | `Canal420.Player` | 2 | `FlashlightController`, `PlayerController` |
| `Canal420.Effects` | `Canal420.UI` | 2 | `MainMenuUI`, `ObjectiveHUD` |
| `Canal420.Events` | `Canal420.Audio` | 2 | `Canal420AudioManager`, `FoleySoundId` |
| `Canal420.Events` | `Canal420.Core` | 3 | `DayManager`, `GameDay`, `NarrativeTime` |
| `Canal420.Events` | `Canal420.Effects` | 4 | `HorrorScreenOverlay`, `MirrorHauntController`, `SanityEffects`, `SubliminalType` |
| `Canal420.Events` | `Canal420.Interaction` | 3 | `DoorInteractable`, `InteractionSystem`, `TVController` |
| `Canal420.Events` | `Canal420.Player` | 2 | `FlashlightController`, `PlayerController` |
| `Canal420.Events` | `Canal420.Puzzles` | 1 | `FallingPictureFrame` |
| `Canal420.Events` | `Canal420.UI` | 1 | `ObjectiveHUD` |
| `Canal420.Interaction` | `Canal420.Audio` | 4 | `Canal420AudioManager`, `FoleySoundId`, `SpeechVoiceType`, `TVAudioLoopMode` |
| `Canal420.Interaction` | `Canal420.Core` | 4 | `DayManager`, `GameDay`, `InventoryItemDef`, `InventoryState` |
| `Canal420.Interaction` | `Canal420.Effects` | 6 | `CRTFeedMode`, `FaucetWaterController`, `HorrorScreenOverlay`, `ProceduralCRTFeed`, `SanityEffects`, `SubliminalType` |
| `Canal420.Interaction` | `Canal420.Player` | 1 | `PlayerController` |
| `Canal420.Interaction` | `Canal420.Puzzles` | 2 | `FallingPictureFrame`, `SafeBoxPuzzle` |
| `Canal420.Interaction` | `Canal420.UI` | 5 | `DocumentJournalUI`, `GameSettingsUI`, `MainMenuUI`, `ObjectiveHUD`, `RetroUIStyle` |
| `Canal420.Player` | `Canal420.Audio` | 2 | `Canal420AudioManager`, `FoleySoundId` |
| `Canal420.Player` | `Canal420.Core` | 2 | `DayManager`, `GameDay` |
| `Canal420.Player` | `Canal420.Interaction` | 3 | `DoorInteractable`, `InteractionSystem`, `TVController` |
| `Canal420.Player` | `Canal420.UI` | 2 | `MainMenuUI`, `ObjectiveHUD` |
| `Canal420.Puzzles` | `Canal420.Audio` | 2 | `Canal420AudioManager`, `FoleySoundId` |
| `Canal420.Puzzles` | `Canal420.Core` | 2 | `DayManager`, `InventoryState` |
| `Canal420.Puzzles` | `Canal420.Effects` | 3 | `HorrorScreenOverlay`, `SanityEffects`, `SubliminalType` |
| `Canal420.Puzzles` | `Canal420.Interaction` | 3 | `DoorInteractable`, `IInteractable`, `InteractionSystem` |
| `Canal420.Puzzles` | `Canal420.Player` | 1 | `PlayerController` |
| `Canal420.Puzzles` | `Canal420.UI` | 2 | `ObjectiveHUD`, `RetroUIStyle` |
| `Canal420.UI` | `Canal420.Audio` | 2 | `Canal420AudioManager`, `FoleySoundId` |
| `Canal420.UI` | `Canal420.Core` | 4 | `DayManager`, `GameDay`, `InventoryItemDef`, `InventoryState` |
| `Canal420.UI` | `Canal420.Effects` | 1 | `SanityEffects` |
| `Canal420.UI` | `Canal420.Interaction` | 4 | `DocumentStyle`, `DoorInteractable`, `InspectableObject`, `InteractionSystem` |
| `Canal420.UI` | `Canal420.Player` | 1 | `PlayerController` |
| `Canal420.UI` | `Canal420.Puzzles` | 1 | `SafeBoxPuzzle` |
| `Canal420.EditorTools` | All 8 Runtime NS | 40 | Builder/Validator/Tests configure and assert across all 8 runtime namespaces. |
| `Canal420.Editor` | None | 0 | `Canal420BuildHelper.cs` only uses `UnityEditor` / `UnityEngine` / `System`. |

**Tarjan SCC Result (Runtime):**
- **SCC #1 (8/8 namespaces):** `{Audio, Core, Effects, Events, Interaction, Player, Puzzles, UI}` — dense bidirectional mesh (44 directed cross-namespace edges out of 56 possible pairs = **78.6% graph density**!).

---

### 1.3 SOLID, Interfaces, Static State, Singletons, Lifecycle & Event Bus Audit

#### A. Interfaces & Inheritance vs Composition
- **Sole interface in 63,761 LOC:** `IInteractable` (`Assets/Scripts/Interaction/IInteractable.cs:1-13`), implemented by 7 concrete interactable classes (`InspectableObject`, `DoorInteractable`, `AnimatedContainerInteractable`, `TVController`, `SofaTVProxy`, `SafeBoxPuzzle`, `FallingPictureFrame`).
- **Zero dependency-inversion interfaces** exist for services (`IAudioService`, `IModalCoordinator`, `ISaveStorage`, `IDayContext`, `IPlayerController`). Consequently, every domain script directly references concrete singletons (`DayManager.Instance`, `Canal420AudioManager.Instance`, `ObjectiveHUD.IsBlockingModalOpen`, `MainMenuUI.IsAnyOpen`).
- **Composition vs Inheritance:** Shallow inheritance is healthy (`MonoBehaviour` directly on all 33 runtime components; no deep inheritance hierarchies). The primary SOLID violations are **Single Responsibility Principle** (`DayManager` at 6,685 LOC, `Canal420AudioManager` at 4,267 LOC, `GameSettingsUI` at 2,579 LOC, `InteractionSystem` at 2,150 LOC) and **Dependency Inversion Principle**.
- **Clean pure-C# islands (positive pattern):** `DayProgressionRules.cs` (85 LOC, pure static functions + `DaughtersRoomVisit` state struct) and `NarrativeTime.cs` (22 LOC) are clean, decoupled, easily unit-testable designs that should serve as the blueprint for future extractions.

#### B. Singleton Lifecycle & Static Mutable State Audit

| Singleton / Static Owner | File:Line | `Awake` Dup Guard | `OnDestroy` Clears Null | `DontDestroyOnLoad` | Static Mutable Fields Lacking `SubsystemRegistration` Reset |
|---|---|:---:|:---:|:---:|---|
| `Canal420AudioManager.Instance` | `Canal420AudioManager.cs:186` | Yes (`L383`) | Yes (`L477`) | No | None (clean) |
| `DayManager.Instance` | `DayManager.cs:28` | **No** (`L256`) | Yes (`L378`) | No | `lampVisualCache` (cleared in `OnDestroy:380`, not on Domain Reload skip); global shader floats ARE reset via `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` (`L3651`) |
| `HorrorScreenOverlay.Instance` | `HorrorScreenOverlay.cs:17` | Yes (`L57`) | Yes (`L70`) | No | None |
| `SanityEffects.Instance` | `SanityEffects.cs:19` | **No** (`L154`) | Yes (`L201`) | No | None |
| `InteractionSystem.Instance` | `InteractionSystem.cs:28` | **No** (`L164`) | Yes (`L212`) | No | None |
| `DocumentJournalUI.Instance` | `DocumentJournalUI.cs:19` | Yes (`L141`) | Yes (`L166`) | No | `sceneLoadedSubscribed`, `hasBootstrappedSceneHandle` (`L103-104`) |
| `GameSettingsUI.Instance` | `GameSettingsUI.cs:195` | Yes (`L362`) | Yes (`L398`) | No | None |
| `InventoryInspectorUI.Instance` | `InventoryInspectorUI.cs:20` | Yes (`L137`) | Yes (`L158`) | No | `sceneLoadedSubscribed`, `hasBootstrappedSceneHandle` (`L99-100`) |
| `MainMenuUI.Instance` | `MainMenuUI.cs:19` | Yes (`L245`) | Yes (`L257`) | No | `sceneLoadedSubscribed`, `hasBootstrappedSceneHandle`, `pendingSkipMenuOnNextSceneLoad`, `pendingSkipStudioLogoOnNextSceneLoad`, `pendingStartDayOnNextSceneLoad`, `SuppressAutoBootstrapForTests` (`L104-109, 24`) |
| `ObjectiveHUD.Instance` | `ObjectiveHUD.cs:15` | **No** (`L88`) | Yes (`L103`) | No | `IsBlockingModalOpen`, `lastModalClosedFrame` (`L16, 29` — reset in `Awake:89-90` & `OnDestroy:104`, safe on reload, stale if `ObjectiveHUD` missing) |
| `InventoryState` (static class) | `InventoryState.cs:27` | N/A | N/A | N/A | `ownedItems` (`HashSet<string>`), `OnItemAdded` — cleared in `DayManager.ApplyDaySetupImmediate` / `MainMenuUI`, NOT in `SubsystemRegistration` |
| `SafeBoxPuzzle.activeOpenSafe` | `SafeBoxPuzzle.cs:18` | N/A | Yes (`L150-153`) | N/A | Reset in `OnDestroy` & `CloseKeypad` |
| `ProceduralCRTFeed.activeInstance` | `ProceduralCRTFeed.cs:78` | N/A | Yes (`L133-136`) | N/A | Reset in `OnDestroy` |

**Enter Play Mode without Domain Reload Verdict (`ARCH-006`):** Unsafe today. `DocumentJournalUI`, `InventoryInspectorUI`, and `MainMenuUI` keep `sceneLoadedSubscribed = true` and `hasBootstrappedSceneHandle` across Play sessions if Domain Reload is disabled, and `pendingSkip*` / `InventoryState.ownedItems` lack `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` resets.

#### C. Initialization Order Chain
1. **Editor Load (`[InitializeOnLoad]`):** `Canal420GreyboxBuilder` (`L31`) and `Canal420LightingTests` (`L26`) register `EditorApplication.delayCall` hooks (note: also audited by `@custodian` in `BUILD-008`).
2. **Pre-Scene Load (`[InitializeOnLoadMethod]` + `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`):** `DayManager.UploadRoomBounds()` (`L3648-3656`) uploads `_CanalRoomBounds` and zeros `_Canal420DawnFactor`.
3. **Scene `Awake()` (Undefined script execution order — default `0` for all scripts!):** 10 singletons bind `Instance`, read scattered `PlayerPrefs` (`DayManager:257-259`, `Canal420AudioManager:400`, `SanityEffects:172-173`, `InteractionSystem:187-188`, `PlayerController:243-246`, `GameSettingsUI:425-451`), and build UGUI canvases.
4. **Scene `OnEnable()`:** `DayManager` subscribes to 7 static events + 2 instance door events (`L329-339`); `SafeBoxPuzzle` subscribes to `InventoryState.OnItemAdded` (`L124`).
5. **Scene `Start()`:** `DayManager.Start()` (`L304-327`) starts Day 1 or waits for `MainMenuUI`; `ProceduralCRTFeed`, `AtmosphericParticlesController`, `TVController`, `PlayerController` run lazy reference fallbacks.
6. **Post-Scene Load (`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`):** `DocumentJournalUI.BootstrapOnSceneLoad()` (`L84`), `InventoryInspectorUI.BootstrapOnSceneLoad()` (`L80`), and `MainMenuUI.BootstrapOnSceneLoad()` (`L124`) execute **in arbitrary order** after `Start()`, instantiating runtime UI singletons and subscribing permanently to `SceneManager.sceneLoaded`.
   - **Coupling risk (`ARCH-005`):** `DayManager.Start()` runs *before* `MainMenuUI.BootstrapOnSceneLoad()` (`AfterSceneLoad`), so `DayManager.Start()` (`L308`) checks `MainMenuUI.ShouldDeferDayStartToMainMenu()` (which uses a static check on `pendingSkipMenuOnNextSceneLoad` / `SuppressAutoBootstrapForTests`) to avoid booting Day 1 gameplay for 1 frame before `MainMenuUI` spawns and calls `EnterMainMenuShowcase()`. This works today but relies on fragile implicit ordering between `Start()` and `AfterSceneLoad`.

#### D. Event Bus & Subscription Leak Audit (All 12 C# Events + 8 `UnityEvent` Hooks)

| Event Declaration | File:Line | Subscribers (`+=`) | Unsubscribers (`-=`) | Audit Verdict |
|---|---|---:|---:|---|
| `InventoryState.OnItemAdded` | `InventoryState.cs:148` | 4 (`DocumentJournalUI:151`, `SafeBoxPuzzle:124`, `InteractionSystem:198`, `PlayModeTests:620`) | 4 (`L165`, `L130`, `L210`, `L632`) | **Healthy** (all paired). |
| `InspectableObject.OnTaskCompleted` | `InspectableObject.cs:12` | 2 (`DayManager:331`, `DocumentJournalUI:150`) | 2 (`DayManager:348`, `DocumentJournalUI:164`) | **Healthy** (paired), but fires *prematurely* before doc/tape finishes (`GAMEPLAY-004`). |
| `InspectableObject.OnLockedRequirementAttempted` | `InspectableObject.cs:13` | 1 (`DayManager:332`) | 1 (`DayManager:349`) | **Healthy** (paired). |
| `TVController.OnMissingRemoteBatteriesAttempted` | `TVController.cs:15` | 1 (`DayManager:333`) | 1 (`DayManager:350`) | **Healthy** (paired). |
| `HallucinationTrigger.OnHallucinationCompleted` | `HallucinationTrigger.cs:23` | 1 (`DayManager:334`) | 1 (`DayManager:351`) | **Healthy** (paired). |
| `FallingPictureFrame.OnPictureFrameFell` | `FallingPictureFrame.cs:14` | 1 (`DayManager:335`) | 1 (`DayManager:352`) | **Healthy** (paired). |
| `SafeBoxPuzzle.OnSafeNoPowerExamined` | `SafeBoxPuzzle.cs:20` | 1 (`DayManager:336`) | 1 (`DayManager:353`) | **Healthy** (paired). |
| `SafeBoxPuzzle.OnSafeUnlockedGlobal` | `SafeBoxPuzzle.cs:21` | 1 (`DayManager:337`) | 1 (`DayManager:354`) | **Healthy** (paired). |
| `DoorInteractable.OnLockedAttemptEvent` (instance) | `DoorInteractable.cs:48` | 2 (`DayManager.SubscribeDoorEvents`) | 2 (`DayManager.UnsubscribeDoorEvents`) | **Healthy** (paired in `OnEnable:338` / `OnDisable:355`). |
| `DoorInteractable.OnUnlockedAndOpenedEvent` (instance) | `DoorInteractable.cs:49` | 2 (`DayManager.SubscribeDoorEvents`) | 2 (`DayManager.UnsubscribeDoorEvents`) | **Healthy** (paired in `OnEnable:338` / `OnDisable:355`). |
| `AnimatedContainerInteractable.OnContainerFirstOpened` | `AnimatedContainerInteractable.cs:18` | **0** | **0** | **Dead Event (`ARCH-008`)** — invoked at runtime with zero listeners (e.g., `guarda_roupa_cian`, `arquivo_gaveta_alta`). |
| `AnimatedContainerInteractable.OnLockedContainerAttempted` | `AnimatedContainerInteractable.cs:19` | **0** | **0** | **Dead Event (`ARCH-008`)** — invoked at runtime with zero listeners. |
| 8 serialized `UnityEvent` fields (`DoorInteractable` x4, `InspectableObject` x2, `FallingPictureFrame` x1, `SafeBoxPuzzle` x1) | Multiple | 0 persistent listeners in `SampleScene.unity` | N/A | **Unused Inspector hooks** (no leak; zero serialized delegates). |
| `SceneManager.sceneLoaded` | `DocumentJournalUI:90`, `InventoryInspectorUI:86`, `MainMenuUI:130` | 3 (static-bool guarded) | 0 | Safe within standard Domain Reload; leaks duplicate/stale guard if Domain Reload disabled (`ARCH-006`). |

#### E. Runtime Service Lookup Sprawl (`Find*` Audit — 76 Calls Across 18 Runtime Scripts)
**Status:** *Verified Current Implementation* (`ARCH-004`).

- **76 runtime `Find*` calls** across 18 scripts (`61` `FindAnyObjectByType`, `8` `FindObjectsByType`, `4` `GameObject.Find`, `1` `Resources.FindObjectsOfTypeAll`).
- **Worst offenders (full-scene / full-memory linear scans):**
  1. `InventoryInspectorUI.cs:642` (`FindSceneObjectByName`): Calls `Resources.FindObjectsOfTypeAll<Transform>()` scanning **every loaded Transform in Unity memory** (scene objects, prefabs, hidden assets, Editor objects) on first inspection of each item.
  2. `PsychologicalHorrorDirector.cs:886` (`CacheSceneInteractiveProps`): Calls `FindObjectsByType<Transform>(FindObjectsInactive.Include)` scanning all **5,414 scene Transforms** on every `ConfigureForDay` call (every day transition AND Main Menu showcase entry). Also maintains 3 dead/unassigned fields (`ceilingLights`, `eastCorridor`, `activeHauntedLight` at `L99-106`).
  3. `MirrorHauntController.cs:841` (`FindSceneObjectByName`): Calls `FindObjectsByType<Transform>(FindObjectsInactive.Include)` across all 5,414 Transforms.
  4. `PlayerController` has **no `static Instance`**, driving **21 `FindAnyObjectByType<PlayerController>()` calls** across 13 runtime scripts (`Canal420AudioManager`, `DayManager`, `SanityEffects`, `HallucinationTrigger`, `WatcherHallucination`, `AnimatedContainerInteractable`, `DoorInteractable`, `TVController`, `FallingPictureFrame`, `SafeBoxPuzzle`, `DocumentJournalUI`, `GameSettingsUI`, `InventoryInspectorUI`, `MainMenuUI`).
  5. `DayManager.GetLampIdentifier(Light)` (`L383-389`): Allocates interpolated lowercase strings (`$"{parent.name}_{l.name}".ToLowerInvariant()`) on every lighting pass instead of caching light roles once.

#### F. Fragmented `PlayerPrefs` Persistence & Editor/Runtime Separation
- **17 `PlayerPrefs` keys** (16 settings keys + `Canal420_SavedDay` clamped `1..3`) are written by `GameSettingsUI` and `MainMenuUI`, yet independently read with duplicated string literals and fallback defaults across **6 runtime scripts**: `GameSettingsUI.cs:425-451`, `MainMenuUI.cs:188-215`, `DayManager.cs:257-259`, `Canal420AudioManager.cs:400` (`"Canal420_MasterVolume"` literal), `SanityEffects.cs:172-173` (`"Canal420_Brightness"`, `"Canal420_BrightShadows"` literals), `InteractionSystem.cs:187-188`, and `PlayerController.cs:243-246`. *(Note: persistence format & Steam Cloud limitations are also cataloged by `@custodian` in `BUILD-002`.)*
- **Runtime `#if UNITY_EDITOR` blocks (6 files):**
  - `Canal420AudioManager.cs:392, 1104-1228` (`AutoAssignImportedClips()` uses `UnityEditor.AssetDatabase` + `EditorUtility.SetDirty` directly inside runtime `Awake()`!).
  - `DayManager.cs:214-222, 357-359, 367-369, 719-720, 3648, 4189, 4282-4362` (`EditorApplication.update` EditMode probe refresh queue embedded in runtime `DayManager`).
  - `GameSettingsUI.cs:217, 344, 383, 1321, 1364, 1712, 2378` (Retina resolution default, Editor `Screen.SetResolution` skip, `EditorApplication.isPlaying = false`).
  - `MainMenuUI.cs:25, 34, 756, 993` (`SessionState` test guard, `EditorApplication.isPlaying = false`).
  - `PlayerController.cs:437` (Alt-cursor unlock in Editor).
  - `ObjectiveHUD.cs:552` (`HideFlags.DontSaveInEditor`).
  - All 6 are syntactically `#if`-guarded, so standalone builds compile cleanly, but `Canal420AudioManager.AutoAssignImportedClips` and `DayManager`'s EditMode probe queue blur runtime/editor boundaries (`ARCH-007`).

---

## 2. §10.1 `DayManager` Deep Audit & Lean Extraction Plan

### 2.1 Complete Structural Profile of `Assets/Scripts/Core/DayManager.cs`

**Status:** *Verified Current Implementation*.
- **Exact Size:** **6,685 LOC** (18.2% of all runtime C# code in a single class).
- **Serialized Surface:** **53 `[SerializeField]` declarations** (`L31-109`), wired procedurally by **6 `Configure*` methods** (`L5831-5953`) invoked by `Canal420GreyboxBuilder.cs:595-643`:
  - `ConfigureManagerReferences(...)` (`L5831`) — 21 parameters (groups, 5 spawns, 7 core refs, 3 light refs, Margaret jumpscare).
  - `ConfigureExtendedLightingReferences(...)` (`L5877`) — `secondaryMotivatedLights[3]`, `architecturalFillLights[1]`, `interiorReflectionProbes[8]`.
  - `ConfigureSofaReferences(...)` (`L5885`) — `sofaRootTransform`, `spawnSofaLevantar`.
  - `ConfigureStudioLogoTexture(...)` (`L5892`) — `KENOMA.png`.
  - `ConfigureEnvironmentalLoreReferences(...)` (`L5898`) — 8 `InspectableObject` refs (stove, oven plate, VCR, 3 VHS tapes, fridge notes, mantle clock).
  - `ConfigureDaughtersRoomReferences(...)` (`L5916`) — 5 `InspectableObject` refs + `daughtersBoardedWindowTarget`.
- **Runtime State & Coroutines:** **136 private/static fields**, **14 public properties**, **156 methods**, and **19 `IEnumerator` coroutines** (`L682`, `1011`, `1033`, `1370`, `1472`, `1560`, `1575`, `1860`, `1910`, `1983`, `2355`, `4233`, `4270`, `4364`, `4568`, `5268`, `5361`, `5695`, `6335`).
- **External Consumer Footprint:** **26 scripts** reference `DayManager` / `GameDay` (**25 scripts** reference `DayManager` directly; top runtime callers: `TVController` 27 refs, `MainMenuUI` 24, `MirrorHauntController` 20, `GameSettingsUI` 19, `DocumentJournalUI` 18, `PsychologicalHorrorDirector` 16, `HallucinationTrigger` 15, `ProceduralCRTFeed` 13, `InteractionSystem` 11, `WatcherHallucination` 11; top Editor callers: `Canal420LightingTests` 66, `Canal420GreyboxBuilder` 35, `Canal420PlayModeTests` 31).

### 2.2 Responsibility Decomposition Map (`DayManager.cs`)

| # | Responsibility Cluster | Exact Line Ranges | Approx. LOC | Key Methods & Coroutines | Cohesion Assessment |
|---|---|---|---:|---|---|
| 1 | Session Lifecycle, Showcase & Core Day Transitions | `L254-381`, `L518-731`, `L2274-3022` | ~1,000 | `Awake`, `Start`, `OnEnable`/`OnDisable`/`OnDestroy`, `EnterMainMenuShowcase`, `ExitMainMenuShowcase`, `BeginNewGameFromMainMenu`, `TransitionToDay`, `TransitionRoutine`, `ApplyDaySetupImmediate`, `StopTransientDayCoroutines` | **Core `DayManager` identity** — keep as lean orchestrator. |
| 2 | Days 1–3 Progression, Event Handlers & Objective Routing | `L819-1147`, `L1546-2138` | ~920 | `HandleTaskCompleted`, `HandleLockedRequirementAttempted`, `HandleHallucinationCompleted`, `HandleDay3PictureFrameFell`, `HandleDay3SafeUnlocked`, `PopulateObjectivesForDay`, `CheckDay2TVTrigger`, `DrainDay3ClueReactions`, `RunDay3ClueReactionRoutine`, `DelayedDay2TVActivationRoutine`, `RunDay3SafeUnlockedSiegeRoutine` | Partially extracted (`DayProgressionRules.cs`); event routing stays thin once pure rules expand. |
| 3 | Day 3 Systemic Vertigo & Stimulant Chemical State Machine | `L1148-1545` | ~398 | `UpdateDay3SystemicVertigo`, `CanConsumeStimulantCapsule`, `RunStimulantDrySwallowRoutine`, `RunNewspaperChemicalCrashRoutine`, `StopAndResetStimulantEffectsImmediate` | **Self-contained cohesive unit** — prime clean extraction. |
| 4 | Interior Lighting, Emissive Fixtures, `RoomBounds` & Reflection Probe Engine | `L383-517`, `L733-818`, `L1575-1725`, `L3023-4481` | **~1,830** | `ApplyAtmosphericLightingForDay`, `SetFixtureColors`, `SyncLampFixtureVisual`, `ApplyBrightnessAndShadowQuality`, `InteriorRoom`/`RoomBounds`, `RequestReflectionProbeRefresh`, `RefreshProbePasses`, `StaggeredReflectionProbeRefreshRoutine`, `RefreshDoorAdjacentProbesRoutine`, EditMode serialized probe queue (`L4282-4362`) | **Largest alien subsystem (~27% of file!)** — highest-ROI extraction. |
| 5 | Day 3 Daughters' Room Door-Trap & Margaret Climax Sequence | `L4482-5182` | ~700 | `TriggerMargaretDoorTrapIfReady`, `RunMargaretDoorTrapSequenceRoutine` (546-line single coroutine!), `RefreshDaughtersRoomTrapLight`, `SetMargaretChiaroscuroLightsActive`, clear-zone math | Cohesive narrative climax; keep atomic until multi-day sequence runner exists. |
| 6 | Day 4 Interactive Epilogue & Gaze Beats | `L5183-5509` | ~327 | `RunDay4PreludeEndingRoutine`, `WaitForDay4GazeBeatRoutine`, `ShowDay4GazePrompt`/`HideDay4GazePrompt` | Cohesive epilogue sequence; defer extraction until Days 5–12 data-driven beats. |
| 7 | Procedural Transition UI, Day Cards, Studio Logo & Gaze Pill | `L5510-5830` | ~321 | `BuildTransitionCanvasIfNeeded`, `BuildStudioLogoIfNeeded`, `PlayStudioLogoIntroRoutine`, `ShowDayCard`, `SetBlackFadeAlphaImmediate` | **Self-contained UGUI presentation layer** — clean extraction. |
| 8 | Environmental Lore Props Sync (Clocks, Front Door, Oven, VCR/VHS, Fridge) | `L5954-6672` | ~719 | `SyncClocksForDay`, `SyncFrontDoorForDay`, `SyncKitchenOvenForDay`, `SyncRackVcrAndTapesForDay`, `RunDay2VcrMangledTapeTearRoutine`, `SyncFridgeNotesDocument`, `SyncMantleClockInspectable`, `SetSofaCollisionEnabled` | Scenario-specific prop adapters; best replaced by data-driven day prop states in 12-day design. |
| 9 | Builder Wiring Surface (`Configure*`) | `L5831-5953` | ~123 | 6 `Configure*` methods called by `Canal420GreyboxBuilder.cs` | Must remain backward-compatible during phased migration. |

### 2.3 Evaluation Matrix of All 11 §10.1 Extraction Candidates (Solo-Indie Lean Verdict)

> **Design Principle:** Avoid creating 10 new MonoBehaviour singletons or splitting `DayManager` into `partial class` files without breaking coupling. For a solo indie developer, every extracted component must either (a) eliminate >300 LOC of cohesive non-core logic behind a narrow interface, or (b) fix an active architectural defect (like scattered modal restore logic).

| §10.1 Candidate | Verdict | Target Form | Est. LOC Moved | Justification (Retain vs Defer vs Reject) | Primary Affected Consumers & Serialized Refs |
|---|---|---|---:|---|---|
| **`DayManager`** | **RETAIN (Lean Orchestrator)** | `MonoBehaviour` on `GameManagers` | Core (~1,400–1,800 LOC target) | Retains day lifecycle, scene-group toggling, event dispatch, and delegation to extracted collaborators. Preserves `DayManager.Instance` facade so 25 external consumers migrate incrementally with zero big-bang breakage. | All 25 scripts (facade delegates to extracted components). |
| **`LightingController`** (`InteriorLightingController`) | **EXTRACT (Phase 1 — Highest ROI)** | `MonoBehaviour` on `GameManagers` (or sibling) | **~1,830 LOC** | Lighting mood presets, emissive fixture material swapping (`fixtureMaterials`, `lampVisualCache`), shadow/brightness scaling, `RoomBounds`/`InteriorRoom`, and coalesced `RefreshProbePasses` + EditMode probe queue have zero gameplay logic. Moves 27% of `DayManager` out cleanly. | `GameSettingsUI` (brightness/shadows), `ProceduralCRTFeed` (`CurrentReflectionProbeBaseIntensity`, `IsRefreshingReflectionProbes`), `DoorInteractable` (`NotifyInteriorDoorSettled`), `PsychologicalHorrorDirector`, `Canal420LightingTests` (66 refs), `Canal420GreyboxBuilder` (`houseMainLight`, `houseInteriorLights[9]`, `day3RestoredCircuitLight`, `secondaryMotivatedLights[3]`, `architecturalFillLights[1]`, `interiorReflectionProbes[8]`). |
| **`ModalManager`** (`ModalCoordinator`) | **EXTRACT (Phase 1 — Fixes Active Risk)** | Plain C# service owned by `ObjectiveHUD` / `GameManagers` | ~180 LOC (deduplicates 6 UI classes) | Currently 6 classes (`ObjectiveHUD`, `InteractionSystem`, `DocumentJournalUI`, `InventoryInspectorUI`, `GameSettingsUI`, `SafeBoxPuzzle`) independently mutate `ObjectiveHUD.IsBlockingModalOpen`, cache `savedCanMove`/`savedCanLook`/`savedCursorLocked`, and manage `Time.timeScale`/`AudioListener.pause`. A single push/pop modal stack with a `ModalToken` guarantees atomic control restoration and eliminates re-entrancy / unpausable-state bugs (`ARCH-003`, `GAMEPLAY-002`). | `ObjectiveHUD`, `InteractionSystem`, `DocumentJournalUI`, `InventoryInspectorUI`, `GameSettingsUI`, `SafeBoxPuzzle`, `MainMenuUI`, `TVController`, `PlayerController`. |
| **`PlayerConditionSystem`** (`Day3ConditionController`) | **EXTRACT (Phase 2 — High Cohesion)** | Plain C# class or sibling `MonoBehaviour` | ~398 LOC | Encapsulates Day 3 systemic vertigo (`UpdateDay3SystemicVertigo`), stimulant dry-swallow boost, and newspaper crash (`RunNewspaperChemicalCrashRoutine`). Cleanly extensible for future days' psychological/chemical states (12-day campaign). | `DayManager`, `PlayerController` (`SetChemicalVertigo`, `SetActivatingDrugEffect`), `SanityEffects`, `InspectableObject` (`CanConsumeStimulantCapsule`). |
| **`DayTransitionController`** (`DayTransitionOverlay`) | **EXTRACT (Phase 2 — Clean Presentation)** | Sibling `MonoBehaviour` on `GameManagers` | ~450 LOC | Owns `HUD_DayTransition_Auto`, `KENOMA.png` intro, black fade, day title cards, Day 4 gaze pill, and wakeup fade choreography. Removes `UnityEngine.UI` dependency from `DayManager`! | `DayManager`, `MainMenuUI` (`SetBlackFadeAlphaImmediate`), `Canal420GreyboxBuilder` (`studioLogoTexture`). |
| **`DayDefinition`** | **INTRODUCE (Phase 3 — 12-Day Enabler)** | `ScriptableObject` (`Assets/Data/Days/`) | New (~150 LOC schema) | Essential data asset to scale from 4 hardcoded `switch (day)` blocks to 12 days without ballooning `DayManager` to 18,000+ LOC (see Section 7). | `DayManager`, `LightingController`, `DocumentJournalUI`, `InventoryState`, `Canal420GreyboxBuilder`. |
| **`ProgressionSystem`** | **KEEP PURE STATIC (Expand Existing)** | Pure C# classes (`DayProgressionRules.cs`) | Incremental (+150 LOC) | `DayProgressionRules.cs` + `DaughtersRoomVisit` already prove pure, deterministic, unit-testable progression logic works cleanly without another MonoBehaviour singleton. Expand this pattern for Day 1/2/3/5–12 rule tables instead of adding a heavy `ProgressionSystem` MonoBehaviour. | `DayManager`, `Canal420LightingTests` (direct unit tests via `InternalsVisibleTo`). |
| **`CheckpointSystem`** | **DEFER → `SaveSystem` (Phase 3)** | Plain C# JSON serializer (not MonoBehaviour) | ~40 LOC today → ~250 LOC | Today checkpointing is only 40 lines in `MainMenuUI.cs:184-216` (`Canal420_SavedDay`). Do NOT extract a thin wrapper around `PlayerPrefs`; instead replace directly with JSON `SaveSystem` (`SaveSlotData`: day + journal docs + clues + flags) when preparing for 12-day + Steam Cloud (`BUILD-002`, `GAMEPLAY-003`). | `MainMenuUI`, `DayManager`, `DocumentJournalUI`, `InventoryState`. |
| **`NarrativeDirector`** | **DEFER / DO NOT MERGE** | Keep `PsychologicalHorrorDirector` separate | 0 LOC now | Merging dynamic ambient horror (`PsychologicalHorrorDirector`) with scripted day progression/climax would create a second God Object. Keep dynamic horror pacing separate; drive scripted narrative cues from `DayDefinition` beat tables in Phase 3. | `PsychologicalHorrorDirector`, `DayManager`. |
| **`CinematicController`** | **REJECT Generic Engine** | Keep focused `Day3ClimaxSequence` / `Day4EpilogueSequence` only when needed | 0 LOC now | Building a generic timeline/cinematic DSL for 2 bespoke sequences (Margaret door trap + Day 4 gaze confession) is classic solo-dev over-engineering. Keep them as isolated private/helper runners; extract a small `CameraControlLease` helper inside `PlayerController` instead to fix camera-ownership races (`GAMEPLAY-005`). | `DayManager`, `HallucinationTrigger`, `SafeBoxPuzzle`, `TVController`, `PlayerController`. |
| **`GameStateManager`** | **REJECT** | None | 0 LOC | In a single-scene architecture, `MainMenuUI` + `DayManager` already model the 3 top-level states (`MainMenuShowcase`, `PlayingDay`, `EndScreen`). Adding `GameStateManager` creates redundant indirection and a 11th singleton without solving any active defect. | None. |

### 2.4 Smallest Safe Extraction, Migration Sequence, Characterization Tests & Rollback

- **Smallest Safe Extraction (Minimum Viable De-Risking):** Extract **only** `InteriorLightingController` (~1,830 LOC) and `ModalCoordinator` (~180 LOC), while retaining delegating facade methods on `DayManager` (e.g., `DayManager.ApplyAtmosphericLightingForDay` forwards to `lightingController.ApplyForDay(...)`). This cuts `DayManager` by ~27% and resolves modal ownership fragility with **zero breaking changes** to `Canal420LightingTests` or external scripts.
- **Critical Unity Serialization Warning:** All 53 `[SerializeField]` references on `DayManager` are serialized into `Assets/Scenes/SampleScene.unity`. Moving serialized light/probe arrays off `DayManager` onto `InteriorLightingController` **WILL clear those references in `SampleScene.unity`** unless `Canal420GreyboxBuilder.cs` wires `InteriorLightingController` AND the scene is rebuilt via `Canal 420/1. Construir Casa Completa (Greybox + Luzes + Props)` + validated with `Canal420SceneValidator.ValidateOpenScene`.
- **Phased Migration Sequence:**
  1. **Phase 0 (Characterization Baseline):** Freeze existing 26 EditMode + 7 PlayMode tests as green gate; add pure-C# characterization tests covering `DayProgressionRules`, `DaughtersRoomVisit`, `ModalCoordinator` stack invariants, and `InteriorLightingController` brightness/probe coalescing.
  2. **Phase 1 (`ModalCoordinator` + `InteriorLightingController`):** Add components on `GameManagers`, wire via `Canal420GreyboxBuilder`, delegate from `DayManager` facade methods, rebuild scene, run all 33 tests + `AuditSceneGeometry`.
  3. **Phase 2 (`DayTransitionOverlay` + `Day3ConditionController`):** Move UGUI day-card/logo canvas and Day 3 vertigo/stimulant logic out of `DayManager`; remove `using UnityEngine.UI;` from `DayManager`.
  4. **Phase 3 (Data-Driven `DayDefinition` + JSON `SaveSystem`):** Migrate Days 1–4 into 4 `DayDefinition` assets as proof-of-concept before authoring Days 5–12.
- **Rollback Plan:** Every phase lands as a self-contained commit on `experimental/nova-versao` (with `main` pinned at `a585949`). Because `SampleScene.unity` is deterministically derived from `Canal420GreyboxBuilder.cs`, rolling back any phase is `git revert <commit>` + scene rebuild + 33-test verification.

---

## 3. `.asmdef` Feasibility Matrix

**Status:** *Verified Current Implementation* (`ARCH-002`).

### 3.1 Pre-Conditions Verified at Commit `5c74d55`
- **Current Assembly Layout:** **0 `.asmdef` files**. All 33 runtime scripts compile into `Assembly-CSharp.csproj` and all 9 Editor/Test scripts compile into `Assembly-CSharp-Editor.csproj`, referenced directly by tracked `Canal 420.slnx`.
- **Scene Serialization Safety (`SampleScene.unity`):** All **388** occurrences of `Assembly-CSharp` in `Assets/Scenes/SampleScene.unity` are Unity 6 `m_EditorClassIdentifier: Assembly-CSharp::Canal420...` metadata annotations only. Verified **0** `m_TargetAssemblyTypeName` entries and **0** `[SerializeReference]` usages across all 42 scripts. Standard `MonoBehaviour` components deserialize exclusively by `.cs.meta` script GUID — moving scripts into a named `.asmdef` preserves **100% of serialized scene references** without data loss.
- **Runtime Reflection:** **0** occurrences of `System.Reflection`, `Type.GetType(...)`, or `Assembly.Load(...)` in runtime scripts (also corroborated by `@custodian` in `#14`).
- **`internal` Runtime Symbols:** **24** `internal` runtime declarations exist (`DayProgressionRules`, `DaughtersRoomVisit`, `NarrativeTime`, `RetroUIStyle`, `ObjectiveHUD.CanOpenGameplayModal`, etc.), with **0** referenced by Editor scripts today. Adding `[assembly: InternalsVisibleTo("Canal420.Tests.Editor")]` enables direct unit testing of pure C# logic!
- **Editor/Test Dependencies Verified in `.csproj`:**
  - Runtime needs: `Unity.InputSystem`, `Unity.RenderPipelines.Universal.Runtime`, `Unity.RenderPipelines.Core.Runtime`, `UnityEngine.UI`.
  - Editor needs: `Canal420.Runtime`, `Unity.RenderPipelines.Universal.Editor`, `Unity.RenderPipelines.Universal.Runtime`, `Unity.RenderPipelines.Core.Runtime`, `Unity.InputSystem`, `UnityEngine.UI`.
  - Tests need: `Canal420.Runtime`, `Canal420.Editor`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` (`overrideReferences: true`), `defineConstraints: ["UNITY_INCLUDE_TESTS"]` (note: `Canal420PlayModeTests.cs` currently lives under `Assets/Scripts/Editor/` and uses `[UnityTest]` — check whether Unity Test Runner requires moving PlayMode tests to a non-Editor `Tests/PlayMode/` `.asmdef` when switching away from predefined assemblies!).
- **Tooling / Workflow Impact:** `AGENTS.md`, `MAPA_MENTAL_OPERACIONAL.md`, and `Canal 420.slnx` hardcode `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` for serialized `dotnet build`. Introducing `.asmdef` requires updating the `.slnx` solution generation and build commands to target `Canal420.Runtime.csproj` / `Canal420.Editor.csproj` (or `Canal 420.slnx`). Unity MCP/AI packages (`com.unity.ai.assistant`) inspect loaded `AppDomain` assemblies dynamically and are unaffected.

### 3.2 Topology Comparison Matrix

| Topology Option | Feasible Today? | Compile-Time Benefit | Risk Level | Concrete Blockers / Required Prerequisites | Recommendation |
|---|:---:|---|---|---|---|
| **A. Current Predefined (`Assembly-CSharp` + `Assembly-CSharp-Editor`)** | Yes (Active) | Baseline | Zero | No explicit dependency boundaries; tests and builder mixed in one Editor assembly; every script change recompiles all 33 runtime scripts. | Acceptable short-term during Stage 1/early Stage 2 only. |
| **B. 2-Assembly Split (`Canal420.Runtime` + `Canal420.Editor`)** | **Yes (Immediate)** | Isolates `Canal420.Runtime` from `UnityEditor` leakage & speeds Editor-only edits | Low | Update `Canal 420.slnx` & `dotnet build` docs; add `Unity.InputSystem`, URP, UGUI refs; move `Canal420PlayModeTests.cs` out of Editor-only assembly if PlayMode runner requires a runtime test assembly. | Good minimal step if skipping separate test assemblies. |
| **C. 3-Assembly Split (`Canal420.Runtime` + `Canal420.Editor` + `Canal420.Tests.EditMode` + `Canal420.Tests.PlayMode`)** | **Yes (Low Prep)** | Clean runtime/editor/test isolation + `InternalsVisibleTo` for pure unit tests (`DayProgressionRules`) + excludes tests from player builds via `UNITY_INCLUDE_TESTS` | Low–Medium | Same as B, plus split `Canal420LightingTests.cs` (EditMode) and `Canal420PlayModeTests.cs` (PlayMode) into dedicated `Assets/Tests/EditMode/` and `Assets/Tests/PlayMode/` `.asmdef` folders (`Canal420PlayModeTests.cs` currently compiles in Editor assembly — verify no `[InitializeOnLoad]` side effects). | **Recommended Target** for commercial/12-day phase. |
| **D. Fine-Grained Per-Namespace `.asmdef` (8 runtime assemblies)** | **NO (Blocked)** | Theoretical incremental rebuild | High | **Blocked by `ARCH-001`:** All 8 runtime namespaces form 1 circular SCC (44 cross-namespace type edges). Cannot compile without introducing service interfaces and inverting dependencies across 25+ scripts first. | **Reject** for solo-indie scale; reconsider only `Canal420.Data` (leaf SOs/models) when building 12-day campaign. |

---

## 4. Domain 09 — Gameplay & Narrative Systems Audit (Days 1–4)

### 4.1 Complete Days 1–4 State, Progression, Out-of-Order & Route Matrix

**Status:** *Verified Current Implementation* (`DayManager.cs`, `DayProgressionRules.cs`, `TVController.cs`, `SafeBoxPuzzle.cs`, `FallingPictureFrame.cs`, `Canal420GreyboxBuilder.cs`).

| Day | Spawn & Chemical State | Mandatory Progression Gates | Valid Out-of-Order / Alternate Routes | Optional Lore & Interactive Props | Completion Trigger & Transition |
|---|---|---|---|---|---|
| **Day 1** (`GameDay.Day1`, Sun `29/10/1995`) | `Spawn_Dia1` (Master Bedroom). Normal speed (`1.815 m/s`, stride `1.14m`), `Day1_Burnout` post-FX. | 4 required tasks (`day1RequiredTaskIds` at `DayManager.cs:75-81`): `lavar_rosto` (Bathroom sink), `checar_secretaria` (Corridor answering machine — Tavares), `olhar_papeis` (Office Doc #1), `checar_calendario` (Office Oct/95 calendar). Plus 2 lock/item gates: `chave_escritorio` (Dining dish) to unlock `officeDoor`, and `pilhas_controle` (Kitchen drawer 1) to power TV remote. | All 4 required tasks can be completed in **any order**. Player can pick up `chave_escritorio` or `pilhas_controle` proactively *before* hitting the locked office door or dead TV remote (hidden HUD sub-tasks only reveal if blocked first). If player sits on sofa early without tasks/batteries, TV allows standing up cleanly. | `geladeira_bilhetes_opc` (Doc #9), `gaveta_afastamento_opc` (Doc #7 in office desk drawer), `arquivo_gaveta_media_opc`, `prato_forno_opc`, `fogao_opc`, `mesa_jantar_opc`, `vcr_visor_opc`, 3 VHS tapes, `relogio_estante_parado_opc`, `estante_sala_opc`, `poltrona_opc`, `espelho_dia1_opc`, `quadros_familia_d1_opc`, `retrato_margaret_d1_opc`, `guarda_roupa_d1_opc`, `porta_rua_opc`, `despertador_quarto_opc`, etc. | `TVController` manual tuning (`A/D`, `Q/E`, `Scroll`, `LMB`) from `CH 04 → 09 → 17 → 420` (`TVState.Day1_LockedOn420`, 6.4s unskippable hypnosis) → `TransitionToDay(GameDay.Day2)`. |
| **Day 2** (`GameDay.Day2`, Monday) | `Spawn_Dia2_Sofa` (Living Room). **Depressant mode** (`1.242 m/s`, look smooth `0.16s`, camera drop `-0.11m`, stride `0.86m`, sprint disabled), `Day2_Depressant` post-FX. | Governed by pure `DayProgressionRules.CanStartDay2News(...)` (`DayProgressionRules.cs:19-24`): requires (1) `frascos_calmantes_dia2` (Doc #2, living room coffee table), (2) `secretaria_fita_dia2` (requires `fita_secretaria` from bathroom sink edge), AND (3) **either** `sussurros_porta_trancada` (trying locked corridor door after tape) **or** `completedCount >= day2EventsNeededForTV` (`5` distinct Day 2 events). | **Prescription can be read last** (`DayProgressionRules.cs:19-20`). Player can grab `fita_secretaria` before inspecting the beeping answering machine. Corridor triggers (`Trigger_1` `vulto_corredor`, `Trigger_2` `quadros_familia_alterados`, `Trigger_3` `pre_sussurros_corredor`) arm dynamically after `secretaria_fita_dia2`; `pre_sussurros_corredor` is environmental only and does NOT substitute for checking the locked door unless total events reach 5. News bulletin waits until modals close (`NarrativeTime.Wait` / `ObjectiveHUD.IsGameplayInputSuppressed`). | **VHS side-event:** Picking up `vhs_nao_apagar_94_opc` from rack and inserting into `vcr_visor_opc` plays `RunDay2VcrMangledTapeTearRoutine` (`SubliminalType.Date1009` flash + journal clue). Also `espelho_dia2_opc` (haunted mirror `"A PORTA DO FUNDO"`), `lanterna_vazia_d2_opc`, `quadro_forca_d2_opc`, `casaco_margaret_d2_opc` (wardrobe ajar on Day 2), `calendario_d2_opc`, `arquivo_gaveta_media_opc`. | TV self-activates (`DelayedDay2TVActivationRoutine`, `assistir_plantao_dia2`) → Player approaches/interacts → `TVState.Day2_PlayingNewsSequence` (~28s Sep/94 News Bulletin + `[E]` Power button resistance + Canal 420 takeover; records player pose for Day 3 wakeup at `DayManager.cs:1100-1114`) → `TransitionToDay(GameDay.Day3)`. |
| **Day 3** (`GameDay.Day3`, Tuesday `03:12`) | Recorded Day 2 end pose (consumed once, fallback `Spawn_Dia3` at `(-0.84, 0.02, -4.55)`). Blackout + `Day3_Hallucinogen` post-FX + **Systemic Vertigo** (`UpdateDay3SystemicVertigo`, no hard lock — `IsDay3PrePillGateBlocked` is `false` at `DayManager.cs:1173`). Stimulant speed (`2.42 m/s`) while boosted. | Governed by `DayProgressionRules.NextDay3Objective(...)` (`DayProgressionRules.cs:31-53`): (1) `pegar_lanterna_dia3` (Kitchen drawer 1 → grants `lanterna_dia3`), (2) `fusivel_reserva` (Bathroom toolbox) → `restaurar_energia_dia3` (Kitchen breaker → grants `energia_corredor_ativa`), (3) Trigger `FallingPictureFrame` (`retrato_margaret_dia3`), (4) Enter `1009` on `Cofre_Parede_1009` + `[E] Girar trava` + `[E] Pegar chave` (`chave_porta_corredor`), (5) Unlock `Porta_Quarto_Pivot` (`destrancar_porta_dia3`) and enter `Quarto_Filhas`. | **Highly non-linear & resilient:** Stimulant pills (`engolir_capsula_dia3`, 2 doses) are **optional** (only relieve Phase 1/2 vertigo; require lantern first via `CanConsumeStimulantCapsule` at `DayManager.cs:1264`). Portrait can fall **before** power is restored (`NextDay3Objective` redirects cleanly to fuse/breaker). `fusivel_reserva` can be collected before inspecting breaker. All 10/09 clues (Docs #3–#6 & #8) are optional and queued sequentially via `DrainDay3ClueReactions` (never overlap; discarded if climax begins). Calendar accepts either `calendario_folha_anterior_opc` or `calendario_d3_opc` (`CanonicalClueId`). | Docs #3 (`estimulante_frasco_dia3_opc`), #4 (`agenda_margaret_dia3_opc`), #5 (`bilhete_margaret_dia3_opc`), #6 (`calendario_folha_anterior_opc`), #8 (`arquivo_metalico_opc` — requires `chave_arquivo_pessoal` from Margaret's coat -> triggers **Newspaper Chemical Crash + Phase 2 Vertigo**!). Also `espelho_dia3_opc`, `secretaria_d3_opc`, `despertador_quarto_opc` (frozen `03:12`), `porta_rua_opc`, and 5 objects inside `Quarto_Filhas` (`qf_cama_filha_1`, `qf_cama_filha_2`, `qf_boneca_mesa`, `qf_caixinha_musica`, `qf_desenho_parede_2`). | Inside `Quarto_Filhas`, `DaughtersRoomVisit` (`DayProgressionRules.cs:56-84`) triggers door slam on **any** of: depth `X >= 4.45m` for `0.20s`, `18s` accumulated non-suppressed time inside, or interacting with beds/doll/music box (+ delay; wall drawing optional) → `RunMargaretDoorTrapSequenceRoutine` (door slam → player turns around → Margaret lunge + `SubliminalType.MargaretImpact`) → `TransitionToDay(GameDay.Day4_Prelude)`. |
| **Day 4** (`GameDay.Day4_Prelude`, Epilogue) | `Spawn_Dia4_QuartoFilhas`. Restricted look (`130°` yaw, `-28°..+28°` pitch, `customEyeHeight = 1.30f`), `Day4_MelancholicPrelude`, dawn lighting, Objective HUD hidden. | 3 interactive confession beats (`RunDay4PreludeEndingRoutine` at `DayManager.cs:5361-5509`): (1) `desenho_parede_2` (`[E] Observar desenho na parede`), (2) `caixinha_musica` (`[E] Ouvir caixinha de música`), (3) `porta_quarto` (`[E] Olhar a porta trancada`) / `janela_lacrada` (`[E] Olhar a janela lacrada`). | Each beat advances on **either** sustained gaze alignment **or** pressing `[E]` (with `Day4GazePrompt_Pill` feedback). Note: `GameSettingsUI` currently blocks pausing during all of Day 4 (`GAMEPLAY-002`). | None (seated/restricted epilogue). | Final monologue & fade → `demoEnded = true` → `MainMenuUI.Instance.ShowEndScreen()` (`Jogar novamente`, `Menu principal`, `Sair`). |

---

### 4.2 Complete 8-Item Inventory & Lock Contract Matrix

**Status:** *Verified Current Implementation* (`InventoryState.cs:1-259`, `DoorInteractable.cs`, `Canal420GreyboxBuilder.cs`). All IDs are normalized via `Trim().ToLowerInvariant()`, validated against `itemCatalog` (rejecting unknown IDs), and audited by `Canal420SceneValidator.CheckInventoryIds` (including inactive objects).

| # | Canonical ID | Day | Type | Source (`taskId` / Object) | Consumer (`requiredItemId` / Logic) | Shown in `[I]` 3D Inspector? | Notes & Lock Guarantees |
|---|---|---|---|---|---|:---:|---|
| 1 | `chave_escritorio` | 1 | Physical Key | `pegar_chave_escritorio` (`Chave_Escritorio` in Dining dish) | `officeDoor` (`DoorInteractable` Day 1 lock) | Yes (`Chave_Escritorio_Mesh`) | Automatically consumed conceptually by unlocking; remains inspectable during Day 1. |
| 2 | `pilhas_controle` | 1 | Consumable Item | `pilhas_controle_task` (Kitchen drawer 1) | `TVController` (Day 1 TV remote check) | Yes (`Pilhas_Controle_Visual`) | Checked via `InventoryState.HasItem("pilhas_controle")`. |
| 3 | `fita_secretaria` | 2 | Media Item | `pegar_fita_banheiro_dia2` (Bathroom sink rim) | `secretaria_fita_dia2` (`InspectableObject` receiver) | Yes (`Fita_Cassete_Banheiro`) | Triggers journal clue `fita_1009` on pickup via `DocumentJournalUI.OnItemAdded`. |
| 4 | `lanterna_dia3` | 3 | Equipment | `pegar_lanterna_dia3` (Kitchen drawer 1) | `FlashlightController` (`SetEquipped(true)`) + `CanConsumeStimulantCapsule` | Yes (`Lanterna_Mao_Mesh`) | Grants `[F]` toggle & `[V]`/RMB focus beam. |
| 5 | `fusivel_reserva` | 3 | Puzzle Item | `pegar_fusivel_dia3` (Bathroom toolbox) | `restaurar_energia_dia3` (Kitchen `Quadro_Forca` receiver) | Yes (`Fusivel_Reserva_Mesh`) | Grants `energia_corredor_ativa` on installation. |
| 6 | `energia_corredor_ativa` | 3 | **State Flag** | Granted by `DayManager.HandleTaskCompleted("restaurar_energia_dia3")` | `SafeBoxPuzzle.IsCircuitPowered()` + `DayProgressionRules.NextDay3Objective` | **No** (`isStateFlag = true`) | Hidden from `[I]` list (`GetOwnedItems(includeStateFlags: false)`). |
| 7 | `chave_arquivo_pessoal` | 3 | Optional Key | `chave_arquivo_pessoal_dia3` (Margaret's grey coat in Master Bedroom wardrobe) | `arquivo_gaveta_alta` (`AnimatedContainerInteractable` in Office) | Yes (`Chaveiro_Portao` w/ `Chave_Escritorio_Mesh` silver fallback!) | Unlocks top metal file drawer containing Doc #8 (10/09/94 newspaper). |
| 8 | `chave_porta_corredor` | 3 | Progression Key | `SafeBoxPuzzle.CompleteSafeKeyPickup()` (`Cofre_Parede_1009`, code `1009`) | `corridorLockedDoor` (`DoorInteractable.PlayerHasSafeKey` delegates directly to `InventoryState.SafeCorridorKeyId`) | Yes (`Chave_Cofre_Latao`) | Triggers journal clue `cofre_1009` & `RunDay3SafeUnlockedSiegeRoutine`. |

---

### 4.3 Optional vs Mandatory Lore (9 Documents) & Journal Persistence

- **Mandatory Documents (2):** Doc #1 (`olhar_papeis` — Day 1 Tavares memo) and Doc #2 (`frascos_calmantes_dia2` — Day 2 Clonazepam B1 prescription).
- **Optional Documents (7):** Doc #3 (`estimulante_frasco_dia3_opc`), Doc #4 (`agenda_margaret_dia3_opc`), Doc #5 (`bilhete_margaret_dia3_opc`), Doc #6 (`calendario_folha_anterior_opc`), Doc #7 (`gaveta_afastamento_opc`), Doc #8 (`arquivo_metalico_opc` — 11/09/1994 newspaper clipping), Doc #9 (`geladeira_bilhetes_opc`).
- **Automatic Journal Clues (`DocumentJournalUI.RecordClue`):** 17 distinct narrative clues recorded from tasks, items, VHS tear, and inspections.
- **Journal Persistence Defect (`GAMEPLAY-003`):** `DocumentJournalUI` stores `documents` and `clues` strictly in RAM (`List<DocumentEntry>`, `List<ClueEntry>`). There is **zero persistence** to disk/`PlayerPrefs`, and `MainMenuUI.OnContinueClicked()` (`MainMenuUI.cs:642`) explicitly executes `DocumentJournalUI.Instance?.ClearRecords()`. Players who exit after Day 1/2 and click `Continuar` start Day 2/3 with an empty `[J]` journal, losing prior dates, memos, and prescriptions.

---

### 4.4 Camera Ownership & Modal Concurrency Matrices

#### A. Camera Ownership & Control Handoff Matrix

| Owner | Entry Mechanism | Control Mutation | Exit / Restore Mechanism | Cancellation / Edge-Case Risk |
|---|---|---|---|---|
| `PlayerController` | Default gameplay | Free WASD + mouse look + M3 verbs (`Crouch`, `Zoom`, `Sprint`) | Always base owner | Clean. |
| `MainMenuUI` | `ShowMainMenu()` / `ApplyShowcaseCameraPose()` (`L477-516`) | Moves `Camera.main` to Living Room showcase pose, disables `PlayerController` | `RestorePlayerCameraPose()` (`L518-563`) | Clean on normal launch; however `DayManager.EnterMainMenuShowcase()` omits `player.DisableRestrictedLook()` and `SetSofaCollisionEnabled(true)` (`GAMEPLAY-003`). |
| `TVController` (Day 1/2 Sofa) | `Interact()` → `SitAndStartDay1TVRoutine()` / `StartDay2NewsSequence()` | Teleports player to `SofaSitPoint`, disables sofa colliders, calls `player.EnableRestrictedLook(...)` | `StandUpFromSofa()` or Day transition (`ApplyDaySetupImmediate`) | Clean on Day 1 standup; Day 1 `Day1_LockedOn420` (6.4s) & Day 2 `Day2_PlayingNewsSequence` (~28s) cannot be paused (`GAMEPLAY-002`). |
| `SafeBoxPuzzle` | `OpenKeypad()` → `SmoothLookAtRoutine()` (`L560-614`) | Locks player move/look, unlocks cursor, smoothly rotates camera to safe dial | `CloseKeypad(restoreControls)` restores `savedCanMove`/`savedCanLook`/`savedCursorLocked` | Clean (`OnDisable` also cleans up). Minor dead-code check at `SafeBoxPuzzle.cs:537` (`GAMEPLAY-008`). |
| `HallucinationTrigger` | `StartCoroutine(RunSequence...)` (`L446-533`) | Optional `scriptCameraLook` locks movement & smoothly turns camera to `lookPoint` | Inline restore at `L529`/`L841` (skipped if `IsBlockingModalOpen`!) | **Latent Defect (`GAMEPLAY-005`):** Mitigated in v53 only because all 3 Day 2 triggers disable `scriptCameraLook` (`GreyboxBuilder.cs:4742, 4769, 4780`). Any future trigger with `scriptCameraLook=true` lacks `OnDisable`/`ResetHallucinationState` control restore! |
| `DayManager` (Day 3 Climax & Day 4) | `RunMargaretDoorTrapSequenceRoutine()` (`L4568`) / `ApplyDaySetupImmediate(Day4)` (`L2901`) | Locks controls / forced camera snap toward Margaret; Day 4 uses `EnableRestrictedLook(130°, -28°..+28°, eye=1.30m)` | Transitions to Day 4 / `ShowEndScreen()` | Clean handoff; Day 4 blocks `GameSettingsUI` completely (`GAMEPLAY-002`). |

#### B. Modal Concurrency Matrix

| Modal / UI | Hotkey / Trigger | Entry Guard | Sets `IsBlockingModalOpen`? | `Time.timeScale` | `AudioListener.pause` | `[TAB]` Isolated? | Close Restore Guarantee |
|---|---|---|:---:|:---:|:---:|:---:|---|
| Document Reader (`InteractionSystem`) | `[E]` on doc | `ObjectiveHUD.CanOpenGameplayModal()` (`L1434`) | Yes (`L1464`) | `1` (gameplay input suppressed via `IsGameplayInputSuppressed`) | `false` | Yes | Restores `savedCanMove`/`savedCanLook`/`savedCursorLocked`; marks `MarkModalClosedNow()`. |
| Journal (`DocumentJournalUI`) | `[J]` | `ObjectiveHUD.CanOpenGameplayModal()` (`L452`) | Yes (`L469`) | `1` | `false` | Yes | Restores saved player state; marks `MarkModalClosedNow()`. |
| 3D Inspector (`InventoryInspectorUI`) | `[I]` | `ObjectiveHUD.CanOpenGameplayModal()` (`L269`) | Yes (`L288`) | `1` | `false` | Yes | Restores saved player state; marks `MarkModalClosedNow()`. |
| Safe Keypad (`SafeBoxPuzzle`) | `[E]` on powered safe | `ObjectiveHUD.CanOpenGameplayModal()` (`L407`) | Yes (`L454`) | `1` | `false` | Yes | Restores saved player state; guards `isValidating` on keyboard & `SAIR` button (`L846, 1019`). |
| Options (`GameSettingsUI`) | `[ESC / O / F1]` | `MainMenuUI.IsMainMenuOpen \|\| ObjectiveHUD.CanOpenGameplayModal(allowTvTuning: true)` (`L578`) + **blocks Day 4 (`L459`)** | Yes (`L601`) | **`0`** in gameplay / **`1`** over Main Menu (`L602`) | **`true`** in gameplay / **`false`** over Main Menu (`L603`) | Yes | Restores `savedTimeScale`, `savedAudioPause`, player state; marks `MarkModalClosedNow()`. |
| Main Menu / End Screen (`MainMenuUI`) | Boot / Settings / End | Top-level showcase | Yes (`IsMainMenuOpen` / `IsEndScreenOpen`) | `1` | `false` | Yes (HUD hidden) | Clean handoff to `BeginNewGameFromMainMenu` / `TransitionToDay`. |
| Objective HUD (`ObjectiveHUD`) | `[TAB]` | Blocked whenever `IsAnyBlockingModalActive()` or `WasModalClosedRecently(2)` | Never | Unchanged | Unchanged | **Yes** — `[TAB]` never closes other modals. | N/A (non-blocking HUD drawer). |

---

### 4.5 Softlock & Recovery Audit (Days 1–4)

**Verdict:** **0 confirmed hard softlocks** on normal single-session Days 1–4 playthroughs. Every progression gate was audited:
- **Day 1:** Office key (`Chave_Escritorio`) and batteries (`Pilhas_Controle`) live in unlocked rooms/containers (`Casa_Base` / `Props_Dia1`) and cannot be destroyed or lost; TV standup always works if tasks incomplete.
- **Day 2:** `fita_secretaria` is on bathroom sink edge (always reachable); prescription (`frascos_calmantes_dia2`) can be read before OR after tape (`DayProgressionRules.CanStartDay2News`); news bulletin waits cleanly for modals to close.
- **Day 3:** `IsDay3PrePillGateBlocked` is `false` (no softlock if player skips pills); `lanterna_dia3`, `fusivel_reserva`, `Quadro_Forca`, portrait, safe (`1009`), and `corridorLockedDoor` work regardless of portrait-before-power or fuse-before-breaker ordering; `Quarto_Filhas` climax clear zone (`X:[3.08, 4.78]`, `Z:[2.15, 4.48]`) guarantees unobstructed Margaret lunge; `DaughtersRoomVisit` has a 18s fallback timer so players cannot get stuck indefinitely inside the daughters' room even without touching objects.
- **Non-Reload `Return to Main Menu` -> `Continue` Recovery:** `InspectableObject.SetInteractableState(true, resetUsedState: true)` (`InspectableObject.cs:614-637`), `SafeBoxPuzzle.ResetSafeState()`, `FallingPictureFrame.ResetFrameState()`, `AnimatedContainerInteractable.ResetForDay()`, and `SetKitchenDrawerFlashlightVisualVisible(true)` (`DayManager.cs:2742`) properly reset Day 1–3 puzzle states so `Continue` does **not** hard-softlock — *however*, `officeDoor` / `corridorLockedDoor` physical state, `player.restrictedLookActive`, and `DocumentJournalUI` records leak/wipe (`GAMEPLAY-003`).

---

## 5. §12 Historical Risk Verification Table (Demonstrably Resolved vs Confirmed Active Defects)

**Status:** *Strict forensic separation based on direct inspection of commit `5c74d55`.*

| # | §12 Historical Risk / Audit Question | Classification | Exact Source Evidence (`file:line` & Symbol) | Forensic Summary |
|---|---|---|---|---|
| 1 | Programmatic UI calls (`OpenJournal`, `OpenInspector`, `OpenSettingsMenu`) bypassing modal concurrency guards | **Demonstrably Resolved** *(Docs stale!)* | `ObjectiveHUD.cs:139-146` (`CanOpenGameplayModal`), `DocumentJournalUI.cs:452`, `InventoryInspectorUI.cs:269`, `GameSettingsUI.cs:578`, `SafeBoxPuzzle.cs:407`, `InspectableObject.cs:239`, `InteractionSystem.cs:1434` | All entry points now funnel through `ObjectiveHUD.CanOpenGameplayModal(...)`. **Stale Doc Alert:** `MAPA_MENTAL_OPERACIONAL.md:604` still falsely lists this as an active High risk. |
| 2 | Safe wrong-year hint `"Dia e mês"` violating anti-hint narrative tone | **Demonstrably Resolved** *(Docs stale!)* | `SafeBoxPuzzle.cs:726-730` (`ValidateCodeRoutine`), `roteiro_completo_canal_420.md:851` | Code displays `"Não. De novo."` (100% compliant with PT-BR tone and script). **Stale Doc Alert:** `MAPA_MENTAL_OPERACIONAL.md:611` still falsely claims `"Dia e mês"`. |
| 3 | Interrupted `ReflectionProbe` refresh coroutines leaving stale/black cubemaps | **Demonstrably Resolved** | `DayManager.cs:4184-4280` (`RequestReflectionProbeRefresh`, `CancelRuntimeProbeRefresh`, `RefreshProbePasses`), `ProceduralCRTFeed.cs:80-85, 275, 416-427` | Coalesced via `probeRefreshPending`; preserves `inFlightProbe` GPU ticket across cancellations and coordinates with `ProceduralCRTFeed.IsAnyProbeRenderInFlight`. |
| 4 | Day 2 end-pose restoration leaking across unrelated days / Main Menu | **Demonstrably Resolved** | `DayManager.cs:524` (`EnterMainMenuShowcase`), `L1109-1111` (`ResolveDay3WakeupPose` single consumption), `L2681` (cleared on non-Day 3) | Consumed strictly once on Day 3 entry and cleared on all other transitions and menu showcase. |
| 5 | Watcher hallucinations failing to reset across days or re-firing same day | **Demonstrably Resolved** | `WatcherHallucination.cs:146-167` (`ResetForDay` clears `hasTriggered`; `DisarmAndHide` preserves `hasTriggered`), `DayManager.cs:2941-2953` | Cleanly separated cross-day reset vs same-day disarm. |
| 6 | Pause (`ESC`) conflicting with Day 1 TV manual tuning | **Demonstrably Resolved** | `GameSettingsUI.cs:578` (`allowTvTuning: true`), `TVController.cs:166-190` (`Time.timeScale > 0.01f`, `!IsAnyBlockingModalActive()`, `!WasModalClosedRecently(3)`, `Cursor.lockState == Locked`) | Pausing during `TVState.Day1_SeatedSurfing` freezes input cleanly and resumes without spurious channel clicks. |
| 7 | TV thermal crack / locked corridor door latch firing outside Living Room / Corridor | **Demonstrably Resolved** | `PsychologicalHorrorDirector.cs:494-508` (`IsInCorridorForLockedDoor`, `IsInLivingRoomForTvAnomaly`) | Both events enforce room bounds (`InteriorRoom(p)`). |
| 8 | **Horror triggers firing through solid walls outside intended rooms** | **CONFIRMED ACTIVE DEFECT (P2 — `GAMEPLAY-001`)** | `PsychologicalHorrorDirector.cs:467-491`, `Canal420GreyboxBuilder.cs:3167` (`Despertador_CriadoMudo` at `(-2.10, 0.56, 5.80)`) | **Beat D (Bedroom Nightstand Clock Click)** checks only `Vector3.Distance(p, alarmClockWorldPos) < 2.6f` with **no room-bounds check**. Because the Bathroom/Bedroom dividing wall is at `X = -3.44` (`1.34m` away), standing inside the Bathroom at `(-3.65, y, 5.40)` (`dist = 1.69m < 2.60m`) triggers the Master Bedroom alarm clock click through a solid wall! (Beat C `Box_Chuveiro` at `(-5.97, 1.25, 5.47)` stays inside Bathroom within `2.25m` radius, but also lacks an explicit `InteriorRoom(p) == "Banheiro"` guard.) |
| 9 | **Unpausable long narrative sequences (`ESC` blocked during Day 2 News, Day 1 420 Lock & entire Day 4 Epilogue)** | **CONFIRMED ACTIVE DEFECT (P2 — `GAMEPLAY-002`)** | `GameSettingsUI.cs:456-470, 578`, `DayManager.cs:5277` (`WaitForDay4GazeBeatRoutine`) | `GameSettingsUI.Update()` hard-blocks and auto-closes Options during all of `GameDay.Day4_Prelude` (~45s interactive epilogue — even though `DayManager.cs:5277` explicitly handles pause during Day 4 gaze beats!), and `allowTvTuning: true` excludes `TVState.Day2_PlayingNewsSequence` (~28s) and `Day1_LockedOn420` (6.4s). Players cannot pause, adjust volume/subtitles, or quit via `ESC`. |
| 10 | **Non-reload `Return to Main Menu` / `Continue` state leakage & Journal wipe** | **CONFIRMED ACTIVE DEFECT (P2 — `GAMEPLAY-003`)** | `GameSettingsUI.cs:2310-2338` (`ReturnToMainMenuFromSettings`), `MainMenuUI.cs:627-648` (`OnContinueClicked` `reloadScene: false`, `ClearRecords`), `DayManager.cs:518-621` (`EnterMainMenuShowcase`), `L2173` (`ResetFreeInteriorDoors`), `L2806, 2863` (`forceCloseImmediately: false`) | Returning to menu without reload skips closing `officeDoor` & `corridorLockedDoor` (leaving them physically open in showcase and `officeDoor` open on Day 2/3 `Continue`), skips `player.DisableRestrictedLook()` & `SetSofaCollisionEnabled(true)` in showcase, and wipes all Day 1–2 Journal records on `Continue`. |
| 11 | **Premature `OnTaskCompleted` firing before document read / tape playback finishes** | **CONFIRMED ACTIVE DEFECT (P2 — `GAMEPLAY-004`)** | `InspectableObject.cs:366, 439, 468`, `DayManager.cs:909, 1560-1573` (`PlayEastCorridorBeckonCueRoutine`) | `OnTaskCompleted` fires *before* `ShowDocument()` (playing `ObjectiveStepTick` and notifying `PsychologicalHorrorDirector` before reading starts) and at the *start* of Day 2's 6.2s haunted cassette playback — causing `PlayEastCorridorBeckonCueRoutine` (`BulbFlickerBuzz` + `DistantFloorCreak` at `1.35s`) to play directly over the cassette audio. |
| 12 | **Concurrent/interrupted scripted camera lock leak in `HallucinationTrigger`** | **CONFIRMED LATENT DEFECT (P2 — `GAMEPLAY-005`)** | `HallucinationTrigger.cs:446-533, 836-845, 899-909` (mitigated in v53 by `Canal420GreyboxBuilder.cs:4742, 4769, 4780`) | If `OnDisable()` or `ResetHallucinationState()` cancels `activeSequenceCoroutine` mid-camera-turn, or if a modal sets `IsBlockingModalOpen` mid-turn, `player.SetControlsEnabled` and `ResetPostureAndFovOffsets` are never restored. Currently dormant only because v53 Day 2 triggers disable `scriptCameraLook`. |
| 13 | **Minor coroutine/rendering inconsistencies (sRGB `_EmissionColor`, unpaused `WaitForSeconds`, dead code)** | **CONFIRMED ACTIVE DEFECT (P3 — `GAMEPLAY-008`)** | `DayManager.cs:6383, 6401` (`SetColor` sRGB on `_EmissionColor` + direct `screenRenderer.material`), `DayManager.cs:1608`, `FallingPictureFrame.cs:255` (`WaitForSeconds` ignoring modals), `SafeBoxPuzzle.cs:537` (unreachable `isUnlocked && validateCoroutine != null`), `DayManager.cs:705-715` (fallback `R` omits `ClearRecords`) | Low player impact in v53, but inconsistent with linear `_EmissionColor` (`TVController.cs:1209`) and `NarrativeTime.Wait` modal-pause convention. |


---

## 6. Narrative Script Parity (`roteiro_completo_canal_420.md`) & Stale Documentation Discrepancies

**Methodology:** Automated C# lexer cross-checked all player-visible string literals (9 modal documents, 8 inventory definitions, 17 journal clues, Day 1–4 subtitles/prompts/objectives, UI menus, safe keypad, CRT OSD/tickers, and `Canal420PrintDetailsGenerator` texts) against `roteiro_completo_canal_420.md` (1,007 lines, read-only).

**Overall Parity Verdict:** **Runtime C# ↔ `roteiro_completo_canal_420.md` synchronization is exceptionally strong** (0 missing or drifted lines across all 9 document bodies, 8 inventory items, Day 1–4 dialogue/prompts, UI tabs, and CRT tickers). The discrepancies discovered are minor orphan assets, unreachable fallback UI text, and **stale claims in `MAPA_MENTAL_OPERACIONAL.md`**:

| # | Source Location | Script / Doc Claim | Exact C# / Asset Reality | Category | Impact |
|---|---|---|---|---|---|
| 1 | `Canal420PrintDetailsGenerator.cs:136, 184, 1182-1201` vs `roteiro_completo_canal_420.md:975` | `roteiro` accurately notes: *"Na v53, os envelopes da entrada, da copa e do rack não exibem texto de endereço impresso."* | `Canal420PrintDetailsGenerator.cs` STILL generates and saves `Tex_Envelope_Carta.png` and `M_Print_Envelope` containing `"CIAN NABS"`, `"RUA DAS ACACIAS, 420"`, and `"VENCIDO"`, even though `BuildMailStack` has 0 callers passing `MailFinish.Standard` in v53. | Orphan generated texture/material | Low (dead asset/code clutter; no player-visible drift). |
| 2 | `DayManager.cs:703-726, 5652` vs `roteiro_completo_canal_420.md:770-773` | `roteiro` §4.1 documents only `MainMenuUI`'s `EndScreen_Panel` (`Jogar novamente`, `Menu principal`, `Sair`). | `DayManager.cs:5652` builds an unreachable fallback label `"R  Reiniciar     ESC  Sair"` (`endDemoHintObj`), and `DayManager.cs:705-715` handles `R`/`ESC` only if `MainMenuUI` is absent (and omits `DocumentJournalUI.Instance?.ClearRecords()` on `R`). | Unlisted legacy fallback UI | Low (dead in normal builds where `MainMenuUI` auto-bootstraps). |
| 3 | `MAPA_MENTAL_OPERACIONAL.md:604` | Lists *"Modais programáticos que ainda não passam por `ObjectiveHUD.CanOpenGameplayModal()`"* as an active **High** risk. | **False / Stale:** All 6 programmatic modal entry points call `ObjectiveHUD.CanOpenGameplayModal(...)` (`DocumentJournalUI:452`, `InventoryInspectorUI:269`, `GameSettingsUI:578`, `SafeBoxPuzzle:407`, `InspectableObject:239`, `InteractionSystem:1434`). | Stale operational doc | Medium (misleads engineers/agents into fixing already-resolved code). |
| 4 | `MAPA_MENTAL_OPERACIONAL.md:611` | Claims `SafeBoxPuzzle` displays `"Dia e mês"` on wrong year input, violating anti-hint narrative rule. | **False / Stale:** `SafeBoxPuzzle.cs:726-730` displays `"Não. De novo."` (100% synchronized with `roteiro_completo_canal_420.md:851`). | Stale operational doc | Medium (contradicts verified runtime narrative tone). |
| 5 | `AGENTS.md` / `MAPA_MENTAL_OPERACIONAL.md` | References `Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md` (`SH-01`–`SH-13`) and 6 other docs. | Absent from disk and Git history (corroborated by `@custodian` `BUILD-009` in `#14`). | Missing doc references | High for agent onboarding; fixed in Wave 2 docs refresh. |

---

## 7. 12-Day Campaign Scalability Architecture Proposal (Solo-Indie, Data-Driven)

> **Non-Invention Constraint:** This architecture scales Canal 420 from the current 4-day demo (`Day1`–`Day4_Prelude`, ~15 min/day) to a commercial **12-day campaign (~3 hours total)** strictly at the systems/data level — **zero future story content is invented and the `10/09/1994` mystery remains untouched.**

### 7.1 Why Current Hardcoded Architecture Fails Beyond Day 4 (`GAMEPLAY-006`)
1. `GameDay` enum (`DayManager.cs:18-24`), `switch (day)` blocks (`DayManager.cs:2757-2909`, `3050-3400`), and `MainMenuUI` `PlayerPrefs` clamp `Mathf.Clamp(saved, 1, 3)` (`MainMenuUI.cs:186-210`) hardcode 3 playable days + 1 epilogue.
2. `DayManager` already hits **6,685 LOC** for 4 days; continuing the current `Props_DiaN` + inline C# coroutine/switch pattern to 12 days would push `DayManager.cs` past **~16,000–20,000 LOC** and bloat `SampleScene.unity` from 5,414 GameObjects to >15,000 inactive scene objects loaded simultaneously in RAM.
3. All 9 documents, 8 items, 17 clues, and ~889 PT-BR strings are hardcoded inline inside `Canal420GreyboxBuilder.cs`, `DayManager.cs`, and `InventoryState.cs` — making multi-day authoring and localization (`BUILD-004`) prohibitively slow and error-prone.

### 7.2 Lean Solo-Indie `ScriptableObject` Data Architecture

Keep the single-scene coastal residence (`Casa_Base` in `SampleScene.unity`) as the persistent architectural stage, while replacing per-day C# `switch` blocks with **5 small, Inspector-editable `ScriptableObject` asset types** under `Assets/Data/`:

| Asset Type (`ScriptableObject`) | Purpose & Fields | Replaces Today's Hardcoding |
|---|---|---|
| **`CampaignCatalogSO`** | Ordered `List<DayDefinitionSO> days` (indices `1..12`), `bool isDemoBuild` (`maxPlayableDayIndex` for `CANAL420_DEMO` SKU), `ItemCatalogSO`, `DocumentCatalogSO`. | Replaces `GameDay` enum hardcoding and `Mathf.Clamp(..., 1, 3)` in `MainMenuUI.cs`. |
| **`DayDefinitionSO`** | `int dayNumber`, `string titleKey`, `string subtitleKey`, `string spawnPointId`, `PsychologicalState sanityPreset`, `PlayerChemicalProfile moveProfile`, `LightingMoodPresetSO lightingPreset`, `AudioDayMoodPreset audioMood`, `GameObject dayPropsPrefab` (instantiated/destroyed per day instead of 12 permanent inactive scene trees!), `List<ObjectiveDefinition> objectives`, `List<ProgressionGateRule> unlockRules`, `List<DoorDayConfig> doorStates`, `List<ContainerDayConfig> containerStates`, `ClockDayConfig clockConfig`, `List<HorrorBeatSchedule> horrorBeats`. | Replaces 4 `Props_DiaN` hierarchies in `SampleScene.unity`, `ApplyDaySetupImmediate` switch, `PopulateObjectivesForDay`, `SyncClocksForDay`, `SyncFrontDoorForDay`, etc. |
| **`DocumentDefinitionSO`** | `string documentId`, `DocumentStyle style`, `string titleLocKey`, `string bodyLocKey`, `string afterReadSubtitleKey`, `string journalSummaryLocKey`, `bool grantsProgressionFlag`, `string flagId`. | Replaces inline `ConfigureDocument(...)` multiline strings in `Canal420GreyboxBuilder.cs` & `DayManager.cs`. |
| **`ItemDefinitionSO`** | `string itemId`, `string displayNameLocKey`, `string hintLocKey`, `string descriptionLocKey`, `bool isStateFlag`, `GameObject inspectPreviewPrefab` (eliminates `Resources.FindObjectsOfTypeAll<Transform>()` at `InventoryInspectorUI.cs:642`!). | Replaces hardcoded `itemCatalog` array in `InventoryState.cs:31-145` and runtime scene-name scraping. |
| **`LightingMoodPresetSO`** | Per-room intensity/color multipliers, fog color/density, `DaySky`/`Equator`/`Ground`, `ReflectionProbe` base intensity, blackout flags, dawn factor. | Replaces 1,200+ LOC of hardcoded per-day lighting switches inside `DayManager.cs:3050-3950`. |

### 7.3 Per-Day Dynamic Prop Lifecycle & JSON `SaveSlotData`
- **Dynamic Day Prefabs (Memory & Scene Scaling):** Instead of keeping `Props_Dia1`..`Props_Dia12` permanently serialized inside `SampleScene.unity`, `Casa_Base` stays in `SampleScene.unity` while each `DayDefinitionSO` references a `Props_Dia{N}.prefab` (or Addressable prefab). On day transition, `DayManager` destroys the previous day's instantiated `Props_Dia{N}` root and instantiates the next day's prefab — keeping active scene GO count flat (~5,500 GOs) at Day 12!
- **Atomic JSON `SaveSlotData` (`Application.persistentDataPath/saves/slot_0.json`):** Replaces `PlayerPrefs("Canal420_SavedDay")` (resolving both `GAMEPLAY-003` and `@custodian`'s `BUILD-002`):
  ```json
  {
    "schemaVersion": 1,
    "currentDayIndex": 3,
    "completedFlags": ["lavar_rosto", "frascos_calmantes_dia2"],
    "discoveredDocumentIds": ["olhar_papeis", "frascos_calmantes_dia2"],
    "discoveredClueIds": ["checar_secretaria", "fita_1009"],
    "carryOverItemIds": [],
    "savedTimestampUtc": "2026-12-16T05:00:00Z"
  }
  ```
  - Atomic write (`write .tmp` → `File.Replace` / move) prevents save corruption on crash/power loss.
  - Restores full `[J]` Journal history across sessions and across `Continuar` clicks, compatible with Steam Auto-Cloud.
- **Migration Path (Zero Big-Bang Rewrite):** Keep Days 1–4 working continuously by first extracting `InteriorLightingController` + `ModalCoordinator` + JSON `SaveSystem` (Phase 1–2), then converting Days 1–4 into 4 `DayDefinitionSO` assets validated against the exact existing 33 EditMode/PlayMode tests before authoring Day 5.

---

## 8. Standardized §8 Findings Catalog

### Summary Severity Index

| Priority | Count | Finding IDs |
|---|---:|---|
| **P0 (Critical)** | 0 | *(Note: `PlayerPrefs` commercial persistence / Steam Cloud is P0 in `@custodian`'s `BUILD-002`; gameplay/architecture defects here are P1–P3.)* |
| **P1 (High)** | 4 | `ARCH-001`, `ARCH-002`, `ARCH-003`, `GAMEPLAY-006` |
| **P2 (Medium)** | 10 | `ARCH-004`, `ARCH-005`, `ARCH-006`, `ARCH-007`, `GAMEPLAY-001`, `GAMEPLAY-002`, `GAMEPLAY-003`, `GAMEPLAY-004`, `GAMEPLAY-005`, `GAMEPLAY-007` |
| **P3 (Low)** | 3 | `ARCH-008`, `ARCH-009`, `GAMEPLAY-008` |
| **Total** | **17** | **9 Architecture (`ARCH-001`..`ARCH-009`) + 8 Gameplay/Narrative (`GAMEPLAY-001`..`GAMEPLAY-008`)** |

---

### Domain 01 Findings (`ARCH-001` .. `ARCH-009`)

#### `ARCH-001` — Single 8-Namespace Circular Dependency SCC and `DayManager` 6,685-LOC God Object
- **ID:** `ARCH-001`
- **Title:** Single 8-Namespace Circular Dependency SCC and `DayManager` 6,685-LOC God Object
- **Domain:** Domain 01 — Software Architecture & §10.1
- **Description:** All 8 runtime namespaces (`Audio`, `Core`, `Effects`, `Events`, `Interaction`, `Player`, `Puzzles`, `UI`) form 1 single circular Strongly Connected Component (44 cross-namespace type edges; 78.6% density), anchored by `DayManager.cs` (6,685 LOC, 53 `[SerializeField]`s, 136 private/static fields, 156 methods, 19 coroutines, 25 external script consumers) mixing 10 unrelated responsibilities including ~1,830 LOC of lighting/probe rendering and ~321 LOC of UGUI construction.
- **Evidence:** `Assets/Scripts/Core/DayManager.cs:1-6685` (imports all 7 sibling runtime namespaces at `L8-14`); `Assets/Scripts/Audio/Canal420AudioManager.cs:3-4, 316, 2144, 2176` (`Audio` → `DoorInteractable`, `PlayerController`); Section 1.2 Tarjan SCC table; Section 2.2 responsibility map.
- **Current vs Expected:** Currently any edit in lighting, UI, audio, or progression risks cascading across `DayManager` and prevents modular assembly boundaries. Expected: a lean `DayManager` orchestrator (<2,000 LOC) delegating lighting/probes, modal coordination, transition overlay, and player chemical condition to focused components behind clean contracts.
- **Root Cause:** Iterative rapid prototyping across 53 greybox revisions (`v1`–`v53`) accumulated cross-cutting runtime features directly inside `DayManager` using concrete singleton references instead of narrow interfaces.
- **Impact & Priority:** **P1 (High)** — Directly drives regression risk, slows iteration, blocks per-subsystem testing, and makes scaling to a 12-day campaign unsustainable.
- **Confidence:** **High** (verified via exact AST/token type graph and full-file read).
- **Implementation Risk:** **Medium** — Moving `[SerializeField]` references off `DayManager` breaks `SampleScene.unity` YAML bindings unless `Canal420GreyboxBuilder.cs` is updated and the scene is rebuilt simultaneously.
- **Recommended Solution & Alternatives:**
  - *Recommended (Lean Indie Plan):* Extract `InteriorLightingController` (~1,830 LOC) and `ModalCoordinator` (~180 LOC) first while keeping delegating facade methods on `DayManager`; follow in Phase 2 with `Day3ConditionController` (~398 LOC) and `DayTransitionOverlay` (~450 LOC). Break `Audio → Interaction/Player` cycle with an `IAudioOccluderDoor` interface or simple open-fraction callback.
  - *Alternative A (Rejected):* Splitting `DayManager` into `partial class` files — improves visual scrolling only, preserves 100% of coupling and shared mutable state.
  - *Alternative B (Rejected):* Splitting into all 11 §10.1 MonoBehaviour singletons — introduces unnecessary indirection for a solo developer.
- **Dependencies / Affected Systems:** `Canal420GreyboxBuilder.cs` (`L595-643`), `Canal420LightingTests.cs` (66 refs), `Canal420PlayModeTests.cs` (31 refs), `TVController`, `MainMenuUI`, `GameSettingsUI`, `ProceduralCRTFeed`, `SampleScene.unity`.
- **Implementation / Validation / Rollback:** Implement phase-by-phase on `experimental/nova-versao` (Section 2.4). Validate after each phase via `dotnet build` (0 warnings/errors), scene rebuild, `Canal420SceneValidator.ValidateOpenScene`, `AuditSceneGeometry`, and all 33 EditMode/PlayMode tests. Rollback via `git revert <phase_commit>` + scene rebuild.
- **Status:** Confirmed Active Architectural Debt.

#### `ARCH-002` — Zero `.asmdef` Boundaries; Mixed Predefined Assemblies & Test Placement
- **ID:** `ARCH-002`
- **Title:** Zero `.asmdef` Boundaries; Mixed Predefined Assemblies & Test Placement
- **Domain:** Domain 01 — Software Architecture
- **Description:** All 42 scripts compile into Unity's predefined `Assembly-CSharp` and `Assembly-CSharp-Editor` assemblies (0 `.asmdef` files). `Canal420PlayModeTests.cs` resides in `Assets/Scripts/Editor/` alongside `Canal420GreyboxBuilder.cs`, and pure C# logic (`DayProgressionRules`, `DaughtersRoomVisit`) is `internal` with no `InternalsVisibleTo` test assembly.
- **Evidence:** `Canal 420.slnx`, `Assembly-CSharp.csproj`, `Assembly-CSharp-Editor.csproj`, `Assets/Scripts/Editor/Canal420PlayModeTests.cs`, `Assets/Scripts/Core/DayProgressionRules.cs:8` (`internal static class`), `SampleScene.unity` (388 `m_EditorClassIdentifier` only; 0 `m_TargetAssemblyTypeName`; 0 `[SerializeReference]`).
- **Current vs Expected:** Currently every single-line script edit recompiles all 33 runtime scripts or all 9 editor/test scripts, and Editor/Runtime boundaries rely solely on folder conventions and `#if UNITY_EDITOR`. Expected: clean 3-assembly layout (`Canal420.Runtime`, `Canal420.Editor`, plus separated `Canal420.Tests.EditMode` / `Canal420.Tests.PlayMode` with `UNITY_INCLUDE_TESTS` and `InternalsVisibleTo`).
- **Root Cause:** Project remained on Unity default predefined assemblies since initial greybox creation.
- **Impact & Priority:** **P1 (High)** — Slows compile cycles, blocks direct pure-C# unit testing of `internal` progression rules, and fails to enforce compile-time isolation between runtime, editor, and test code.
- **Confidence:** **High** (verified `.csproj`, `.slnx`, `SampleScene.unity` YAML, and `internal` symbol scan).
- **Implementation Risk:** **Low–Medium** — Scene MonoBehaviour references remain intact (deserialized by script `.meta` GUID), but `.slnx` and documented `dotnet build` CLI commands must be updated, and `Canal420PlayModeTests.cs` must be placed in a non-Editor test assembly for Unity Test Runner PlayMode execution.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Create `Assets/Scripts/Canal420.Runtime.asmdef`, `Assets/Scripts/Editor/Canal420.Editor.asmdef`, and move tests into `Assets/Tests/EditMode/Canal420.Tests.EditMode.asmdef` + `Assets/Tests/PlayMode/Canal420.Tests.PlayMode.asmdef` with `[assembly: InternalsVisibleTo("Canal420.Tests.EditMode")]`. Update `Canal 420.slnx` and `AGENTS.md` build commands.
  - *Alternative (Minimal):* 2-assembly split (`Canal420.Runtime` + `Canal420.Editor`) only; leaves tests mixed with Editor builder.
- **Dependencies / Affected Systems:** `Canal 420.slnx`, `AGENTS.md`, `MAPA_MENTAL_OPERACIONAL.md`, `Unity.InputSystem`, URP packages, `UnityEngine.TestRunner`, `nunit.framework.dll`.
- **Implementation / Validation / Rollback:** Add `.asmdef` files, regenerate `.csproj`/`.slnx` via Unity, verify `dotnet build` (0 warnings/errors), verify `SampleScene.unity` opens with 0 missing scripts, run all 33 EditMode + PlayMode tests. Rollback by deleting `.asmdef` files, restoring `Canal420PlayModeTests.cs` path, and regenerating `.csproj`/`.slnx`.
- **Status:** Confirmed Active Architectural Debt.

#### `ARCH-003` — Fragmented Static Modal State & Duplicated Control-Restoration Across 6 UI/Gameplay Classes
- **ID:** `ARCH-003`
- **Title:** Fragmented Static Modal State & Duplicated Control-Restoration Across 6 UI/Gameplay Classes
- **Domain:** Domain 01 — Software Architecture (cross-cutting Domain 09)
- **Description:** Six separate classes (`ObjectiveHUD`, `InteractionSystem`, `DocumentJournalUI`, `InventoryInspectorUI`, `GameSettingsUI`, `SafeBoxPuzzle`) independently read/write a single global static boolean `ObjectiveHUD.IsBlockingModalOpen`, cache private copies of `savedCanMove`/`savedCanLook`/`savedCursorLocked`, and manually manage `Time.timeScale` and `AudioListener.pause`.
- **Evidence:** `Assets/Scripts/UI/ObjectiveHUD.cs:16, 29, 115-146`; `Assets/Scripts/Interaction/InteractionSystem.cs:1456-1470, 1545-1565`; `Assets/Scripts/UI/DocumentJournalUI.cs:452-525`; `Assets/Scripts/UI/InventoryInspectorUI.cs:269-340`; `Assets/Scripts/UI/GameSettingsUI.cs:578-690, 2310-2338`; `Assets/Scripts/Puzzles/SafeBoxPuzzle.cs:440-555`.
- **Current vs Expected:** Currently any new modal or transition edge case (like `ReturnToMainMenuFromSettings` at `GameSettingsUI.cs:2315`) must manually remember to close 4 peer modals and reset global booleans/cursor/timeScale without stepping on another modal's saved state. Expected: a single `ModalCoordinator` service managing an explicit modal stack (`AcquireModal(ModalId, ModalOptions)` → `ReleaseModal(ModalToken)`), atomically capturing baseline player/audio/timeScale state on depth `0→1` and restoring on depth `1→0`.
- **Root Cause:** Modals were added incrementally across milestones (M1–M4) around an ad-hoc `ObjectiveHUD.IsBlockingModalOpen` static flag.
- **Impact & Priority:** **P1 (High)** — Directly underlies modal-lock, pause-blocking (`GAMEPLAY-002`), and non-reload menu-exit bugs (`GAMEPLAY-003`).
- **Confidence:** **High** (verified across all 6 files).
- **Implementation Risk:** **Low–Medium** — Well-covered by existing `PlayMode_ModalConcurrency...` tests.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Introduce `ModalCoordinator` (plain C# class exposed via `ObjectiveHUD` or `GameManagers`) with `PushModal(ModalDescriptor)` / `PopModal(ModalHandle)` and explicit `allowOverMainMenu` / `pauseSimulation` flags; refactor the 6 callers to delegate control/timeScale/audio save-restore to `ModalCoordinator`.
  - *Alternative:* Retain current static flags and keep patching individual callers (high regression risk as campaign grows).
- **Dependencies / Affected Systems:** `ObjectiveHUD`, `InteractionSystem`, `DocumentJournalUI`, `InventoryInspectorUI`, `GameSettingsUI`, `SafeBoxPuzzle`, `MainMenuUI`, `PlayerController`, `TVController`.
- **Implementation / Validation / Rollback:** Implement `ModalCoordinator` with unit tests for stack depth, re-entrancy, and forced `ClearAllModals()` on menu/day transitions; run `PlayMode_ModalConcurrency...` and `PlayMode_MainMenu...`. Rollback via commit revert.
- **Status:** Confirmed Active Architectural Debt.

#### `ARCH-004` — Runtime Service Lookup Sprawl (76 `Find*` Calls, Including `Resources.FindObjectsOfTypeAll<Transform>()`)
- **ID:** `ARCH-004`
- **Title:** Runtime Service Lookup Sprawl (76 `Find*` Calls, Including Full-Memory `Resources.FindObjectsOfTypeAll<Transform>()`)
- **Domain:** Domain 01 — Software Architecture & Performance
- **Description:** Runtime scripts execute 76 `Find*` lookups across 18 files, including full-memory scans (`Resources.FindObjectsOfTypeAll<Transform>()` in `InventoryInspectorUI.cs:642`), full-scene 5,414-Transform linear scans on every day transition and menu showcase (`PsychologicalHorrorDirector.cs:886`, `MirrorHauntController.cs:841`), and 21 scattered `FindAnyObjectByType<PlayerController>()` calls because `PlayerController` has no `Instance` or service registry.
- **Evidence:** `Assets/Scripts/UI/InventoryInspectorUI.cs:642`; `Assets/Scripts/Events/PsychologicalHorrorDirector.cs:873, 886` (also unused fields `ceilingLights`/`eastCorridor`/`activeHauntedLight` at `L99-106`); `Assets/Scripts/Effects/MirrorHauntController.cs:841`; `Assets/Scripts/Core/DayManager.cs:383-389` (`GetLampIdentifier` string allocations); Section 1.3.E lookup breakdown (76 total calls).
- **Current vs Expected:** Currently day transitions, showcase entries, and first-time item inspections stall performing O(N) global Transform scans and string comparisons. Expected: serialized builder references (`ItemDefinitionSO.inspectPreviewPrefab`, serialized anchor Transforms on `PsychologicalHorrorDirector`/`MirrorHauntController`) and a cached `PlayerController.Instance` (or scene service registry).
- **Root Cause:** Runtime UI singletons bootstrap dynamically (`AfterSceneLoad`) without serialized references, and several scene anchors were looked up by GameObject name instead of wired by `Canal420GreyboxBuilder`.
- **Impact & Priority:** **P2 (Medium)** — Noticeable frame-time hitch risk on transitions and first `[I]` item inspection (scales linearly worse as scene grows toward 12 days) plus brittle name-string coupling.
- **Confidence:** **High** (exact call counts extracted directly from runtime C#).
- **Implementation Risk:** **Low** — Pure lookup replacement and caching.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Add `PlayerController.Instance` (with `Awake`/`OnDestroy` cleanup) to replace 21 `FindAnyObjectByType<PlayerController>()` calls; replace `InventoryInspectorUI.FindSceneObjectByName` with direct preview prefab/Transform registry (zero `Resources.FindObjectsOfTypeAll`); wire `PsychologicalHorrorDirector` and `MirrorHauntController` prop Transforms directly from `Canal420GreyboxBuilder` and delete dead fields `L99-106`.
  - *Alternative:* Cache scene lookup map once on `Awake()` (reduces repeated scans but retains name-string fragility).
- **Dependencies / Affected Systems:** `PlayerController`, `InventoryInspectorUI`, `PsychologicalHorrorDirector`, `MirrorHauntController`, `Canal420GreyboxBuilder`.
- **Implementation / Validation / Rollback:** Wire refs in builder, remove `Resources.FindObjectsOfTypeAll`, rebuild scene, verify `[I]` preview models for all 7 inspectable items + all 33 tests. Rollback via revert.
- **Status:** Confirmed Active Defect / Performance Debt.

#### `ARCH-005` — Implicit `Start()` vs `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` Bootstrap Ordering & Missing Singleton Duplicate Guards
- **ID:** `ARCH-005`
- **Title:** Implicit `Start()` vs `AfterSceneLoad` Bootstrap Ordering & Missing Singleton Duplicate Guards
- **Domain:** Domain 01 — Software Architecture
- **Description:** Runtime initialization relies on implicit ordering between `DayManager.Start()` (default execution order `0`) and three unordered `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` bootstrappers (`MainMenuUI:124`, `DocumentJournalUI:84`, `InventoryInspectorUI:80`). Additionally, 4 of 10 singletons (`DayManager:256`, `SanityEffects:154`, `InteractionSystem:164`, `ObjectiveHUD:88`) overwrite `Instance = this` in `Awake()` without checking for duplicate instances.
- **Evidence:** `Assets/Scripts/Core/DayManager.cs:256, 304-327`; `Assets/Scripts/Effects/SanityEffects.cs:154`; `Assets/Scripts/Interaction/InteractionSystem.cs:164`; `Assets/Scripts/UI/ObjectiveHUD.cs:88`; `Assets/Scripts/UI/MainMenuUI.cs:124`; `Assets/Scripts/UI/DocumentJournalUI.cs:84`; `Assets/Scripts/UI/InventoryInspectorUI.cs:80`.
- **Current vs Expected:** Currently `DayManager.Start()` must query `MainMenuUI.ShouldDeferDayStartToMainMenu()` statically because `MainMenuUI.Instance` does not exist yet during `Start()`. Any duplicate component left in a test or scene silently hijacks `Instance` without warning. Expected: explicit bootstrap coordinator (or `[DefaultExecutionOrder]`) and consistent duplicate-instance guards across all singletons.
- **Root Cause:** UI managers were added as self-bootstrapping runtime scripts rather than scene-wired components on `GameManagers`.
- **Impact & Priority:** **P2 (Medium)** — Fragile initialization coupling in PlayMode tests (requiring `SuppressAutoBootstrapForTests` workarounds) and risk of subtle race conditions when adding new campaign UI modules.
- **Confidence:** **High**.
- **Implementation Risk:** **Low**.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Add duplicate-instance guards (`if (Instance != null && Instance != this) { Destroy(this); return; }`) to the 4 unprotected singletons; consolidate the 3 `AfterSceneLoad` bootstraps into a single deterministic `RuntimeBootstrap` method in exact order (`DocumentJournalUI` → `InventoryInspectorUI` → `MainMenuUI`).
  - *Alternative:* Place all 3 UI scripts directly onto `GameManagers` via `Canal420GreyboxBuilder`.
- **Dependencies / Affected Systems:** `DayManager`, `MainMenuUI`, `DocumentJournalUI`, `InventoryInspectorUI`, `SanityEffects`, `InteractionSystem`, `ObjectiveHUD`, `Canal420PlayModeTests`.
- **Implementation / Validation / Rollback:** Apply guards + ordered bootstrap; run all 7 PlayMode tests (`PlayMode_MainMenu...`, `PlayMode_ModalConcurrency...`). Rollback via revert.
- **Status:** Confirmed Active Architectural Debt.

#### `ARCH-006` — Static Mutable State Unsafe for Enter Play Mode Without Domain Reload
- **ID:** `ARCH-006`
- **Title:** Static Mutable State Lacks `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` Resets
- **Domain:** Domain 01 — Software Architecture
- **Description:** Multiple runtime classes maintain mutable static fields (`InventoryState.ownedItems`, `MainMenuUI.sceneLoadedSubscribed` / `hasBootstrappedSceneHandle` / `pendingSkip*`, `DocumentJournalUI.sceneLoadedSubscribed` / `hasBootstrappedSceneHandle`, `InventoryInspectorUI.sceneLoadedSubscribed` / `hasBootstrappedSceneHandle`) without `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` reset hooks.
- **Evidence:** `Assets/Scripts/Core/InventoryState.cs:29, 148`; `Assets/Scripts/UI/MainMenuUI.cs:24, 104-109, 124-142`; `Assets/Scripts/UI/DocumentJournalUI.cs:103-104`; `Assets/Scripts/UI/InventoryInspectorUI.cs:99-100`; contrast with `DayManager.cs:3651` which already uses `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` for shader globals.
- **Current vs Expected:** Currently disabling Domain Reload in Unity Editor breaks `MainMenuUI`/`DocumentJournalUI`/`InventoryInspectorUI` bootstrapping on the second Play run (stale `hasBootstrappedSceneHandle` or `pendingSkip*` flags) and can leak static event delegates or inventory items. Expected: deterministic static reset on `SubsystemRegistration`.
- **Root Cause:** Domain Reload remained enabled by default, hiding static persistence bugs.
- **Impact & Priority:** **P2 (Medium)** — Prevents using Unity's Fast Enter Play Mode (major solo-dev productivity loss) and risks cross-test state contamination in PlayMode test suites.
- **Confidence:** **High**.
- **Implementation Risk:** **Low**.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Add `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` static resetters to `InventoryState`, `MainMenuUI`, `DocumentJournalUI`, `InventoryInspectorUI`, `ObjectiveHUD`, `SafeBoxPuzzle`, and `DayManager` (clearing static caches/flags and unsubscribing `SceneManager.sceneLoaded`).
  - *Alternative:* Keep Domain Reload permanently enabled (slower Editor iteration, still vulnerable in multi-test PlayMode runs).
- **Dependencies / Affected Systems:** `InventoryState`, `MainMenuUI`, `DocumentJournalUI`, `InventoryInspectorUI`, `ObjectiveHUD`, `DayManager`, `SafeBoxPuzzle`.
- **Implementation / Validation / Rollback:** Add `SubsystemRegistration` resetters; test 3 consecutive Play/Stop cycles with Domain Reload disabled + run PlayMode test suite. Rollback via revert.
- **Status:** Confirmed Active Defect (under Fast Enter Play Mode).

#### `ARCH-007` — Runtime/Editor Responsibility Leakage (`AutoAssignImportedClips` & EditMode Probe Queue) and Fragmented `PlayerPrefs` Readers
- **ID:** `ARCH-007`
- **Title:** Runtime/Editor Leakage in `Canal420AudioManager`/`DayManager` and Scattered `PlayerPrefs` Ownership
- **Domain:** Domain 01 — Software Architecture
- **Description:** (1) `Canal420AudioManager.Awake()` (`L392-394, 1104-1228`) invokes `#if UNITY_EDITOR` `AutoAssignImportedClips()` using `AssetDatabase.LoadAssetAtPath` and `EditorUtility.SetDirty(this)` during Play Mode startup (which also masks missing serialized clips in standalone builds, as flagged in `BUILD-007`). (2) `DayManager.cs:4282-4362` embeds an `#if UNITY_EDITOR` `EditorApplication.update` probe-refresh scheduler inside the runtime orchestrator. (3) 17 `PlayerPrefs` keys are read with duplicated literal key strings and fallback defaults across 6 separate runtime scripts instead of a single `SettingsStore`.
- **Evidence:** `Assets/Scripts/Audio/Canal420AudioManager.cs:392-394, 400, 1104-1228`; `Assets/Scripts/Core/DayManager.cs:257-259, 4282-4362`; `Assets/Scripts/Effects/SanityEffects.cs:172-173`; `Assets/Scripts/Interaction/InteractionSystem.cs:187-188`; `Assets/Scripts/Player/PlayerController.cs:243-246`; `Assets/Scripts/UI/GameSettingsUI.cs:425-451`.
- **Current vs Expected:** Currently runtime `Awake()` mutates Editor dirty flags, risks Editor-vs-Player parity bugs, and duplicates settings schema across 6 files. Expected: move `AutoAssignImportedClips` to `Canal420GreyboxBuilder` / an Editor inspector tool, isolate EditMode probe refresh into an Editor helper, and centralize settings reads/writes in a single `SettingsStore` class.
- **Root Cause:** Convenience shortcuts during rapid greybox iteration.
- **Impact & Priority:** **P2 (Medium)** — Masks standalone audio wiring defects (`BUILD-007`), bloats runtime scripts with Editor logic, and risks default-value drift across settings keys.
- **Confidence:** **High**.
- **Implementation Risk:** **Low**.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Extract `SettingsStore` (single source of truth for all 16 settings keys + defaults); invoke audio clip wiring strictly at scene-build time in `Canal420GreyboxBuilder` + assert serialized clip presence in `Canal420SceneValidator` (never auto-load via `AssetDatabase` in runtime `Awake()`).
  - *Alternative:* Keep `AutoAssignImportedClips` as `[ContextMenu]` only and remove the `Awake()` call.
- **Dependencies / Affected Systems:** `Canal420AudioManager`, `DayManager`, `GameSettingsUI`, `SanityEffects`, `InteractionSystem`, `PlayerController`, `Canal420GreyboxBuilder`, `Canal420SceneValidator`.
- **Implementation / Validation / Rollback:** Remove `Awake()` `AutoAssignImportedClips` call, verify `Canal420SceneValidator` confirms all serialized clips non-null in `SampleScene.unity`, centralize `SettingsStore`, run all 33 tests. Rollback via revert.
- **Status:** Confirmed Active Architectural Debt.

#### `ARCH-008` — Dead Static Event Hooks & Unreferenced Fields in Runtime Classes
- **ID:** `ARCH-008`
- **Title:** Unsubscribed Static Events (`AnimatedContainerInteractable`) and Dead Fields (`PsychologicalHorrorDirector`)
- **Domain:** Domain 01 — Software Architecture
- **Description:** `AnimatedContainerInteractable.OnContainerFirstOpened` (`L18`) and `OnLockedContainerAttempted` (`L19`) are invoked on container interactions with **0 subscribers** across the entire codebase; `PsychologicalHorrorDirector.cs:99-106` declares `ceilingLights`, `eastCorridor`, and `activeHauntedLight` which are never assigned; and 8 serialized `UnityEvent` hooks across 4 runtime classes have 0 listeners in `SampleScene.unity`.
- **Evidence:** `Assets/Scripts/Interaction/AnimatedContainerInteractable.cs:18-19`; `Assets/Scripts/Events/PsychologicalHorrorDirector.cs:99-106`; `Assets/Scripts/Interaction/DoorInteractable.cs:30-33`; `Assets/Scripts/Interaction/InspectableObject.cs:73-74`; `Assets/Scripts/Puzzles/FallingPictureFrame.cs:31`; `Assets/Scripts/Puzzles/SafeBoxPuzzle.cs:45`.
- **Current vs Expected:** Dead events and unassigned fields create misleading extension points for developers and static analyzers. Expected: remove dead fields (`L99-106`) and either wire or prune unused static container events.
- **Root Cause:** Refactoring removed earlier callers without pruning event declarations or legacy fields.
- **Impact & Priority:** **P3 (Low)** — Maintenance clutter only; zero runtime defect.
- **Confidence:** **High**.
- **Implementation Risk:** **Very Low**.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Delete unassigned fields in `PsychologicalHorrorDirector.cs:99-106`; keep `AnimatedContainerInteractable` events only if wired into the 12-day `ProgressionSystem` / `DocumentJournalUI`, otherwise remove.
  - *Alternative:* Document them explicitly as intentional hooks for Days 5–12.
- **Dependencies / Affected Systems:** `AnimatedContainerInteractable`, `PsychologicalHorrorDirector`.
- **Implementation / Validation / Rollback:** Prune dead fields, run `dotnet build` (0 warnings) and lighting/playmode tests. Rollback via revert.
- **Status:** Confirmed Active Minor Debt.

#### `ARCH-009` — Per-Lighting-Pass String Allocations (`DayManager.GetLampIdentifier`) & Orphan Printed Envelope Asset
- **ID:** `ARCH-009`
- **Title:** String Allocation in `DayManager.GetLampIdentifier` and Unused `Tex_Envelope_Carta` / `M_Print_Envelope` Generation
- **Domain:** Domain 01 — Software Architecture (cross-cutting Editor tooling)
- **Description:** `DayManager.GetLampIdentifier(Light)` (`L383-389`) allocates `$"{parent.name}_{l.name}".ToLowerInvariant()` strings on every lighting/emissive sync pass instead of caching lamp roles/identifiers once in `CacheRoomLights()`. Separately, `Canal420PrintDetailsGenerator.cs:136, 184, 1182-1201` still generates `Tex_Envelope_Carta.png` & `M_Print_Envelope` (`"RUA DAS ACACIAS, 420"` / `"VENCIDO"`) even though v53 uses plain envelopes (`roteiro_completo_canal_420.md:975`).
- **Evidence:** `Assets/Scripts/Core/DayManager.cs:383-389`; `Assets/Scripts/Editor/Canal420PrintDetailsGenerator.cs:136, 184, 1182-1201`; `Assets/Scripts/Editor/Canal420PropDetailBuilders.cs:2782-2793`.
- **Current vs Expected:** Unnecessary GC allocations during day/flicker lighting passes and unused generated texture assets on disk. Expected: cache light roles (`enum RoomLightRole`) once in `InteriorLightingController`; remove or gate unused `BuildEnvelopeTexture()` generation.
- **Root Cause:** Incremental v53 prop simplification left generator code behind; string matching was convenient during greybox lighting iteration.
- **Impact & Priority:** **P3 (Low)** — Minor GC pressure and disk/asset clutter.
- **Confidence:** **High**.
- **Implementation Risk:** **Very Low**.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Cache `Dictionary<Light, RoomLightRole>` once on initialization inside `InteriorLightingController`; verify whether `M_Print_Envelope` is intended for future days or can be removed cleanly.
- **Dependencies / Affected Systems:** `DayManager` / `InteriorLightingController`, `Canal420PrintDetailsGenerator`.
- **Implementation / Validation / Rollback:** Cache light IDs/roles, run `Canal420LightingTests` (all 26 tests). Rollback via revert.
- **Status:** Confirmed Active Minor Debt.

---

### Domain 09 Findings (`GAMEPLAY-001` .. `GAMEPLAY-008`)

#### `GAMEPLAY-001` — Cross-Wall Horror Trigger: Master Bedroom Alarm Clock Click Fires From Inside Bathroom
- **ID:** `GAMEPLAY-001`
- **Title:** Cross-Wall Horror Trigger: Bedroom Nightstand Alarm Clock Click Fires From Inside Bathroom
- **Domain:** Domain 09 — Gameplay & Narrative Systems (§12 Historical Risk Verification)
- **Description:** In `PsychologicalHorrorDirector.cs:483-491` (Beat D — Bedroom Nightstand Clock Click), the proximity check uses raw Euclidean distance `Vector3.Distance(p, alarmClockWorldPos) < 2.6f` with **no room-bounds guard** (`DayManager.InteriorRoom(p) == "Casal"`). Because `Despertador_CriadoMudo` sits at `(-2.10, 0.56, 5.80)` — only `1.34 m` east of the Bathroom/Master Bedroom dividing wall (`X = -3.44`) — a player standing inside the Bathroom near the east wall (e.g., `(-3.65, y, 5.40)`, distance `1.69 m < 2.60 m`) triggers the Master Bedroom alarm clock anomaly through a solid wall. Similarly, Beat C (`Box_Chuveiro` at `(-5.97, 1.25, 5.47)`, radius `2.25 m`, `L467-480`) lacks an explicit `InteriorRoom(p) == "Banheiro"` check (currently barely contained horizontally because `5.97 - 3.44 = 2.53 m > 2.25 m`, but fragile to any prop reposition).
- **Evidence:** `Assets/Scripts/Events/PsychologicalHorrorDirector.cs:467-491` (contrast with `L494-508` where `IsInCorridorForLockedDoor` & `IsInLivingRoomForTvAnomaly` properly check `DayManager.InteriorRoom(p)`); `Assets/Scripts/Editor/Canal420GreyboxBuilder.cs:2927` (`Box_Chuveiro` pos), `L3167` (`Despertador_CriadoMudo` pos `(-2.10, 0.56, 5.80)`).
- **Current vs Expected:** Currently standing in the Bathroom consumes and fires a Master Bedroom horror beat through an opaque wall. Expected: Beat D requires `DayManager.InteriorRoom(p) == "Casal"` AND distance `< 2.6f`; Beat C defensively requires `DayManager.InteriorRoom(p) == "Banheiro"` AND distance `< 2.25f`.
- **Root Cause:** Room-bounds guards were added for corridor/living-room anomalies (`L494-508`) but omitted on proximity Beats C and D.
- **Impact & Priority:** **P2 (Medium)** — Breaks diegetic horror immersion and wastes a one-shot/cooldown spatial beat where the player cannot see the source prop.
- **Confidence:** **High** (mathematically proven from exact scene coordinates and C# radius).
- **Implementation Risk:** **Very Low** — 2-line room-id check.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Guard Beat C with `DayManager.InteriorRoom(p) == "Banheiro"` and Beat D with `DayManager.InteriorRoom(p) == "Casal"` (using the existing `DayManager.InteriorRoom` helper).
  - *Alternative:* Perform a physics line-of-sight raycast from player camera to prop (heavier and redundant given exact axis-aligned `RoomBounds`).
- **Dependencies / Affected Systems:** `PsychologicalHorrorDirector`, `DayManager.InteriorRoom`.
- **Implementation / Validation / Rollback:** Add 2 room guards; add EditMode/PlayMode test placing player at `(-3.65, 0.02, 5.40)` verifying Beat D does NOT fire, and at `(-2.50, 0.02, 4.80)` verifying Beat D DOES fire. Rollback via revert.
- **Status:** Confirmed Active Defect (reproducible; queued for `@unityqa` verification #1).

#### `GAMEPLAY-002` — Unpausable Long Narrative Sequences (`ESC` Blocked on Day 4 Epilogue, Day 2 News Bulletin & Day 1 420 Lock)
- **ID:** `GAMEPLAY-002`
- **Title:** `ESC` / Options Menu Blocked During Entire Day 4 Epilogue (~45s), Day 2 News (~28s), and Day 1 420 Lock (6.4s)
- **Domain:** Domain 09 — Gameplay & Narrative Systems (§12 Historical Risk Verification)
- **Description:** (1) `GameSettingsUI.Update()` (`L456-470`) sets `inDayTransitionOrEnd = ... || DayManager.Instance.CurrentDay == GameDay.Day4_Prelude`, hard-blocking and force-closing the pause/options menu for the entire ~45-second interactive Day 4 epilogue — directly contradicting `DayManager.WaitForDay4GazeBeatRoutine()` (`L5277`), which explicitly handles pause suppression during Day 4 gaze beats! (2) `GameSettingsUI.OpenSettingsMenuAtTab()` (`L578`) passes `allowTvTuning: true`, which permits pausing *only* in `TVState.Day1_SeatedSurfing` — blocking `ESC` during `TVState.Day2_PlayingNewsSequence` (~28s) and `TVState.Day1_LockedOn420` (6.4s).
- **Evidence:** `Assets/Scripts/UI/GameSettingsUI.cs:456-470, 578`; `Assets/Scripts/UI/ObjectiveHUD.cs:139-146`; `Assets/Scripts/Core/DayManager.cs:5277-5285` (Day 4 pause handling already implemented!); `Assets/Scripts/Interaction/TVController.cs:166-190`.
- **Current vs Expected:** Currently players cannot pause the game, lower volume, resize subtitles, or exit during up to 45 seconds of continuous narrative audio/text. Expected: `ESC` pauses cleanly during Day 4 interactive gaze beats (`!IsTransitioning && !IsDemoEnded`) and during Day 2 News Bulletin (freezing `Time.timeScale = 0`, `AudioListener.pause = true`, and `NarrativeTime.Wait` coroutines cleanly).
- **Root Cause:** Over-broad `CurrentDay == GameDay.Day4_Prelude` exclusion in `GameSettingsUI.Update()` and narrow `allowTvTuning` whitelist in `ObjectiveHUD.CanOpenGameplayModal()`.
- **Impact & Priority:** **P2 (Medium)** — Accessibility, usability, and commercial certification (Steam/console pause compliance) defect.
- **Confidence:** **High** (verified exact conditionals in `GameSettingsUI.cs` and `ObjectiveHUD.cs`).
- **Implementation Risk:** **Low–Medium** — Requires confirming `TVController` Day 2 News coroutines use `NarrativeTime.Wait` / scaled `Time.deltaTime` (not `WaitForSecondsRealtime`) so subtitles and audio stay synchronized across pause/resume.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Remove `DayManager.Instance.CurrentDay == GameDay.Day4_Prelude` from `GameSettingsUI.cs:459` (keep only `IsTransitioning || IsDemoEnded`); extend `allowTvTuning` / `ModalCoordinator` to permit `GameSettingsUI` during `TVState.Day2_PlayingNewsSequence` and `Day1_LockedOn420` after auditing all `WaitForSecondsRealtime` calls inside `TVController` to use scaled `WaitForSeconds`/`NarrativeTime.Wait`.
  - *Alternative:* Keep Day 1 6.4s hypnosis lock unpausable, but allow pause on Day 2 News (~28s) and Day 4 (~45s).
- **Dependencies / Affected Systems:** `GameSettingsUI`, `ObjectiveHUD` / `ModalCoordinator`, `TVController`, `DayManager` (Day 4 routine).
- **Implementation / Validation / Rollback:** Audit `TVController` waits, relax `GameSettingsUI` guard, run new PlayMode pause-during-Day2-News and pause-during-Day4 tests + existing `PlayMode_ModalConcurrency...`. Rollback via revert.
- **Status:** Confirmed Active Defect (queued for `@unityqa` verification #2).

#### `GAMEPLAY-003` — Non-Reload `Return to Main Menu` / `Continue` Leaks Door & Restricted-Look State and Wipes Journal Records
- **ID:** `GAMEPLAY-003`
- **Title:** Non-Reload `Return to Main Menu` & `Continue` Flow Leaks Open Doors / Sofa Restricted Look and Wipes `[J]` Journal
- **Domain:** Domain 09 — Gameplay & Narrative Systems (§12 Historical Risk Verification)
- **Description:** `GameSettingsUI.ReturnToMainMenuFromSettings()` (`L2310-2338`) transitions to `MainMenuUI.ShowMainMenu()` without reloading the scene, and `MainMenuUI.OnContinueClicked()` (`L627-648`) launches `targetDay` with `reloadScene: false`. Three concrete defects result:
  1. `DayManager.EnterMainMenuShowcase()` (`L599`) calls `ResetFreeInteriorDoors()` (`L2173`), which **explicitly skips `officeDoor` and `corridorLockedDoor`**. If the player unlocked/opened either door before returning to Main Menu, those doors stay physically open during the live 3D showcase, and because `ApplyDaySetupImmediate` passes `forceCloseImmediately: false` for `officeDoor` on Day 2 (`L2806`) and Day 3 (`L2863`), `officeDoor` remains standing open after clicking `Continuar`.
  2. `EnterMainMenuShowcase()` (`L558-567`) omits `player.DisableRestrictedLook()` and `SetSofaCollisionEnabled(true)`, leaving sofa restricted-look dirty if returning to menu from Day 1 TV.
  3. `MainMenuUI.OnContinueClicked()` (`L642`) executes `DocumentJournalUI.Instance?.ClearRecords()` (and `PlayerPrefs` persists only `Canal420_SavedDay`), erasing all Day 1–2 documents and clues whenever a player resumes Day 2 or Day 3.
- **Evidence:** `Assets/Scripts/UI/GameSettingsUI.cs:2310-2338`; `Assets/Scripts/UI/MainMenuUI.cs:627-648`; `Assets/Scripts/Core/DayManager.cs:518-621, 2166-2177, 2806, 2863`.
- **Current vs Expected:** Returning to Main Menu should restore a 100% clean showcase (all doors closed, restricted look off, sofa colliders restored); continuing Day 2/3 should close `officeDoor` cleanly and preserve previously discovered Journal documents and clues.
- **Root Cause:** Non-reload showcase/continue paths manually reset subsets of scene state instead of using a full reset or scene reload, and `DocumentJournalUI` has no persistence layer.
- **Impact & Priority:** **P2 (Medium)** — Visible world-state corruption in menu showcase and loss of narrative investigation records on `Continue` (worsens severely in a 12-day campaign).
- **Confidence:** **High** (verified line-by-line across all 3 scripts).
- **Implementation Risk:** **Low** (door/look fixes are 5 lines; journal persistence pairs with JSON `SaveSystem`).
- **Recommended Solution & Alternatives:**
  - *Recommended (Immediate Fix):* In `DayManager.EnterMainMenuShowcase()`, explicitly force-close `officeDoor` and `corridorLockedDoor` (`ConfigureLockState(..., forceCloseImmediately: true)`), call `player.DisableRestrictedLook()`, and call `SetSofaCollisionEnabled(true)`. In `ApplyDaySetupImmediate` Day 2/3, pass `forceCloseImmediately: true` for `officeDoor` (or reload scene on `OnContinueClicked` using `pendingStartDayOnNextSceneLoad`!).
  - *Recommended (Campaign Fix):* Persist discovered document/clue IDs in JSON `SaveSlotData` (Section 7.3) and hydrate `DocumentJournalUI` on `Continue` instead of calling `ClearRecords()`.
  - *Alternative:* Always pass `reloadScene: true` in `ReturnToMainMenuFromSettings()` and `OnContinueClicked()` for guaranteed clean state (adds ~0.3s load).
- **Dependencies / Affected Systems:** `DayManager`, `MainMenuUI`, `GameSettingsUI`, `DoorInteractable`, `DocumentJournalUI`, `PlayerController`.
- **Implementation / Validation / Rollback:** Patch `EnterMainMenuShowcase` + `ApplyDaySetupImmediate` (or enable scene reload) + add PlayMode regression test (`Open officeDoor & corridorLockedDoor -> ReturnToMainMenu -> assert doors closed -> Continue Day 3`). Rollback via revert.
- **Status:** Confirmed Active Defect (queued for `@unityqa` verification #3 & #4).

#### `GAMEPLAY-004` — Premature `OnTaskCompleted` Fires Before Document Reading and Overlaps Audio During Day 2 Haunted Tape
- **ID:** `GAMEPLAY-004`
- **Title:** Premature `OnTaskCompleted` Fires Before Document Opens and Causes Corridor Beckon SFX to Overlap Day 2 Cassette Playback
- **Domain:** Domain 09 — Gameplay & Narrative Systems (§12 Historical Risk Verification)
- **Description:** `InspectableObject.Interact()` invokes `OnTaskCompleted?.Invoke(normalizedTaskId)` **before** calling `InteractionSystem.Instance.ShowDocument(...)` (`L439` vs `L468`) and **at the very start** of the 6.2-second continuous Day 2 cassette playback (`L366`). Concrete runtime effects:
  1. On Day 2 (`secretaria_fita_dia2`), `DayManager.HandleTaskCompleted()` immediately launches `PlayEastCorridorBeckonCueRoutine()` (`DayManager.cs:909, 1560-1573`), which fires `BulbFlickerBuzz` and `DistantFloorCreak` after `1.35 s` — **directly overlapping** the 6.2-second haunted cassette recording (`CassetteTapeHauntD2`) while Cian is still listening!
  2. For mandatory/clue documents (`olhar_papeis`, `frascos_calmantes_dia2`, `arquivo_metalico_opc`), `ObjectiveStepTick` plays and `PsychologicalHorrorDirector` / `DayManager` register completion *before* the player has read a single word (mitigated visually for Day 3 reactions only because `DrainDay3ClueReactions` waits on `NarrativeTime.Wait`).
- **Evidence:** `Assets/Scripts/Interaction/InspectableObject.cs:366, 439, 468`; `Assets/Scripts/Core/DayManager.cs:909, 1560-1573` (`WaitForSeconds(1.35f)` — note also uses unpaused `WaitForSeconds` instead of `NarrativeTime.Wait`).
- **Current vs Expected:** Currently the Day 2 cassette audio is stepped on by corridor scare SFX at `t = 1.35s`, and document completion ticks fire while opening the document. Expected: defer `OnTaskCompleted` for readable documents until `CloseDocument()` completes (via callback/event `OnDocumentClosed(string taskId)`), and defer `PlayEastCorridorBeckonCueRoutine()` until tape playback completes (or `>= 6.5s` via `NarrativeTime.Wait`).
- **Root Cause:** Single synchronous `OnTaskCompleted` invocation inside `InspectableObject.Interact()` without distinguishing instant tasks from modal-document reads or timed tape playback.
- **Impact & Priority:** **P2 (Medium)** — Degrades audio clarity of a pivotal Day 2 horror reveal (the crying/breathing microcassette) and causes premature objective chime feedback.
- **Confidence:** **High** (verified exact execution order and timing constants).
- **Implementation Risk:** **Low–Medium** — Must ensure `PlayMode_Day1ToDay4...` and `Canal420LightingTests` still observe task completion cleanly after closing a document or finishing playback.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Pass an optional `Action onClosed` callback into `InteractionSystem.ShowDocument(...)` so `InspectableObject` fires `OnTaskCompleted` when the player closes the document (first read only); for `secretaria_fita_dia2`, start `PlayEastCorridorBeckonCueRoutine()` from tape-completion callback (or wait `6.4f` via `NarrativeTime.Wait` while checking `!IsTapePlaying`).
  - *Alternative (Minimal):* Keep `OnTaskCompleted` immediate for documents (avoiding test changes) and strictly fix `PlayEastCorridorBeckonCueRoutine()` delay + `NarrativeTime.Wait` so it waits for tape playback to finish before playing corridor beckon SFX.
- **Dependencies / Affected Systems:** `InspectableObject`, `InteractionSystem`, `DayManager`, `DocumentJournalUI`, `Canal420PlayModeTests`.
- **Implementation / Validation / Rollback:** Implement deferred callback + `NarrativeTime.Wait`; verify via PlayMode test that `secretaria_fita_dia2` audio plays cleanly before `BulbFlickerBuzz`, and doc completion fires on close. Rollback via revert.
- **Status:** Confirmed Active Defect (queued for `@unityqa` verification #5).

#### `GAMEPLAY-005` — Latent Scripted Camera-Lock Recovery Bug in `HallucinationTrigger`
- **ID:** `GAMEPLAY-005`
- **Title:** Latent Control-Lock Leak in `HallucinationTrigger` When `scriptCameraLook` Is Interrupted or Overlaps a Modal
- **Domain:** Domain 09 — Gameplay & Narrative Systems (§12 Historical Risk Verification)
- **Description:** In `HallucinationTrigger.cs:446-533` and `L836-845`, when `scriptCameraLook` is active, the coroutine calls `player.SetControlsEnabled(moveEnabled: false, lookEnabled: false, lockCursor: true)` and restores controls inline at `L529` / `L841` only `if (!ObjectiveHUD.IsBlockingModalOpen)`. Neither `OnDisable()` (`L899-909`) nor `ResetHallucinationState()` restores player controls or calls `ResetPostureAndFovOffsets()` if `activeSequenceCoroutine` is aborted mid-flight. Currently **dormant/mitigated in v53** solely because `Canal420GreyboxBuilder.cs` sets `enableCameraLook: false` on `Trigger_1` (`L4742`) and `Trigger_2` (`L4769`), and `lookPoint = Vector3.zero` (`scriptCameraLook = false`) on `Trigger_3` (`L4780`).
- **Evidence:** `Assets/Scripts/Events/HallucinationTrigger.cs:446-533, 836-845, 899-909`; `Assets/Scripts/Editor/Canal420GreyboxBuilder.cs:4742, 4769, 4780`.
- **Current vs Expected:** Safe today only because no v53 trigger enables `scriptCameraLook`. If any Day 5–12 trigger enables `scriptCameraLook`, opening a modal or transitioning mid-sequence can permanently lock WASD/mouse look. Expected: track `bool ownsPlayerControlLock` and restore unconditionally inside `try/finally` + `OnDisable()` / `ResetHallucinationState()` (or via a `CameraControlLease` token).
- **Root Cause:** Coroutine cancellation in Unity (`StopCoroutine` / `SetActive(false)`) skips code after `yield return` unless wrapped in `try/finally` or cleaned up in `OnDisable()`.
- **Impact & Priority:** **P2 (Medium — Latent Softlock Hazard for Days 5–12)** — Zero player impact on v53 today, high softlock risk the moment camera-look triggers are reused.
- **Confidence:** **High**.
- **Implementation Risk:** **Very Low**.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Wrap camera-lock section in `try/finally`, track `ownsPlayerControlLock`, and call `ReleasePlayerControlLock()` from `finally`, `OnDisable()`, and `ResetHallucinationState()` (deferring restoration to `ModalCoordinator` if a modal is open instead of discarding the restore permanently!).
  - *Alternative:* Remove the unused `scriptCameraLook` code path entirely if Canal 420 chooses never to hijack camera in triggers (aligning with v53's non-intrusive philosophy).
- **Dependencies / Affected Systems:** `HallucinationTrigger`, `PlayerController`, `ModalCoordinator`.
- **Implementation / Validation / Rollback:** Add `try/finally` + `OnDisable` cleanup (or prune dead path); verify with EditMode/PlayMode test interrupting an armed trigger mid-sequence. Rollback via revert.
- **Status:** Confirmed Latent Defect (dormant in v53).

#### `GAMEPLAY-006` — Hardcoded 4-Day Architecture Blocks 12-Day Campaign Expansion
- **ID:** `GAMEPLAY-006`
- **Title:** Hardcoded 4-Day Enum, `switch` Branches, `PlayerPrefs` `1..3` Clamp, and Scene Prop Groups Block 12-Day Campaign
- **Domain:** Domain 09 — Gameplay & Narrative Systems (cross-cutting Domain 01)
- **Description:** Campaign length is hardcoded across `GameDay` enum (`Day1..Day4_Prelude`), `MainMenuUI` checkpoint clamping (`Mathf.Clamp(saved, 1, 3)` at `MainMenuUI.cs:186-210`), `DayManager` per-day `switch` statements (`L2757-2909`, `3050-3950`), 4 static `Props_DiaN` hierarchies inside `SampleScene.unity`, and inline C# strings for all 9 documents and 8 items.
- **Evidence:** `Assets/Scripts/Core/DayManager.cs:18-24, 43-47, 2757-2909`; `Assets/Scripts/UI/MainMenuUI.cs:184-216`; `Assets/Scripts/Core/InventoryState.cs:31-145`; `Assets/Scripts/Editor/Canal420GreyboxBuilder.cs:595-649`.
- **Current vs Expected:** Scaling to 12 days under the current architecture would triple `DayManager.cs` (~18k LOC), triple `SampleScene.unity` inactive object count (>15k GOs), and make save continuity and localization unmaintainable. Expected: data-driven `CampaignCatalogSO` + `DayDefinitionSO` + `DocumentDefinitionSO` + `ItemDefinitionSO` + per-day instantiated `Props_Dia{N}` prefabs + JSON `SaveSlotData` (Section 7).
- **Root Cause:** Architecture was originally scoped as a 4-day vertical slice / demo.
- **Impact & Priority:** **P1 (High — Commercial Campaign Blocker)** — Must be implemented before authoring Day 5.
- **Confidence:** **High**.
- **Implementation Risk:** **Medium** — Phased migration preserves Days 1–4 untouched while introducing `ScriptableObject` schemas.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Adopt the lean 5-SO data schema + JSON `SaveSlotData` + per-day prop prefab lifecycle outlined in Section 7; migrate Days 1–4 as proof-of-concept before Day 5.
  - *Alternative:* Keep hardcoded C# switches and add `Day5..Day12` enum entries (high maintenance debt, unscalable scene bloat).
- **Dependencies / Affected Systems:** `DayManager`, `MainMenuUI`, `InventoryState`, `DocumentJournalUI`, `InventoryInspectorUI`, `InteriorLightingController`, `Canal420GreyboxBuilder`.
- **Implementation / Validation / Rollback:** Execute as Phase 3 of restructuring plan after `InteriorLightingController` and `ModalCoordinator` land; validate 100% behavioral parity on Days 1–4 across all 33 tests. Rollback via branch/commit revert.
- **Status:** Confirmed Active Strategic Limitation.

#### `GAMEPLAY-007` — Stale Narrative & Risk Claims in `MAPA_MENTAL_OPERACIONAL.md`
- **ID:** `GAMEPLAY-007`
- **Title:** Stale Claims in `MAPA_MENTAL_OPERACIONAL.md` Contradict Verified Runtime (`SafeBoxPuzzle` Hint & Modal Guards)
- **Domain:** Domain 09 — Gameplay & Narrative Systems (Operational Documentation Sync)
- **Description:** While `roteiro_completo_canal_420.md` is 100% synchronized with runtime code, `MAPA_MENTAL_OPERACIONAL.md` contains two stale gameplay/narrative claims: (1) `L604` still reports programmatic UI modal opens as an active High risk bypassing `CanOpenGameplayModal()`, and (2) `L611` still reports `SafeBoxPuzzle` displaying `"Dia e mês"` (violating anti-hint narrative tone), whereas runtime displays `"Não. De novo."`.
- **Evidence:** `MAPA_MENTAL_OPERACIONAL.md:604, 611` vs `Assets/Scripts/Puzzles/SafeBoxPuzzle.cs:726-730`, `Assets/Scripts/UI/ObjectiveHUD.cs:139-146`, `Assets/Scripts/UI/DocumentJournalUI.cs:452`, `Assets/Scripts/UI/InventoryInspectorUI.cs:269`, `Assets/Scripts/UI/GameSettingsUI.cs:578`, `roteiro_completo_canal_420.md:851`.
- **Current vs Expected:** Stale risk records cause agents and developers to re-audit or "fix" already-resolved issues. Expected: `MAPA_MENTAL_OPERACIONAL.md` accurately reflects commit `5c74d55` (updated by `@systems` in Wave 2 Doc 06!).
- **Root Cause:** Operational map was not refreshed after the v51–v53 modal guard and safe-hint fixes landed.
- **Impact & Priority:** **P2 (Medium)** — Causes false-positive engineering work and undermines institutional memory.
- **Confidence:** **High**.
- **Implementation Risk:** **Very Low** (documentation update in Wave 2).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Rewrite `MAPA_MENTAL_OPERACIONAL.md` in Wave 2 (Doc 06) citing exact verified `file:line` facts and replacing resolved historical risks with the confirmed active defects from this audit.
- **Dependencies / Affected Systems:** `MAPA_MENTAL_OPERACIONAL.md` (Wave 2 Doc 06).
- **Implementation / Validation / Rollback:** Update Doc 06 in Wave 2; verify every claim against source. Rollback via Git revert.
- **Status:** Confirmed Active Documentation Defect (scheduled for Wave 2 Doc 06).

#### `GAMEPLAY-008` — Minor Coroutine/Rendering Inconsistencies (sRGB `_EmissionColor`, Unpaused `WaitForSeconds`, Dead Code, Fallback Restart)
- **ID:** `GAMEPLAY-008`
- **Title:** Minor Gameplay Polish Defects: sRGB `_EmissionColor` in VCR Tear, Unpaused `WaitForSeconds`, Dead Safe Validation Branch & Fallback Restart
- **Domain:** Domain 09 — Gameplay & Narrative Systems
- **Description:** Four low-severity code defects verified in runtime gameplay scripts:
  1. `DayManager.RunDay2VcrMangledTapeTearRoutine()` (`L6369, 6383, 6401`) accesses `screenRenderer.material` directly and writes `_EmissionColor` using sRGB `SetColor` instead of linear `SetVector` (inconsistent with `TVController.cs:1209` and `DayManager.cs:3843`), and uses raw `WaitForSeconds(0.36f)` (`L6393`).
  2. `FallingPictureFrame.cs:255` (`WaitForSeconds(0.62f)` for wall thud) and `DayManager.cs:1608` (`RestoreDay3CorridorCircuitLightsRoutine`, `WaitForSeconds(0.11f)`) bypass `NarrativeTime.Wait`, allowing delayed SFX/light steps to fire over an open Journal/Inventory/Document modal.
  3. `SafeBoxPuzzle.cs:537` (`if (restoreControls && isUnlocked && validateCoroutine != null)`) is unreachable dead code because `isUnlocked` only becomes `true` in `CompleteSafeKeyPickup()` (`L799`) long after `validateCoroutine` ends.
  4. `DayManager.cs:705-715` (legacy `demoEnded` `R` restart fallback if `MainMenuUI` is absent) omits `DocumentJournalUI.Instance?.ClearRecords()`.
- **Evidence:** `Assets/Scripts/Core/DayManager.cs:705-715, 1608, 6369-6408`; `Assets/Scripts/Puzzles/FallingPictureFrame.cs:255`; `Assets/Scripts/Puzzles/SafeBoxPuzzle.cs:537, 799`.
- **Current vs Expected:** Minor visual/audio inconsistency and dead code. Expected: delegate VCR screen flash through `TVController`, convert delayed gameplay coroutines to `NarrativeTime.Wait`, delete unreachable branch at `SafeBoxPuzzle.cs:537`, and clear journal records in fallback restart (or remove dead fallback).
- **Root Cause:** Incremental feature additions predating `NarrativeTime.Wait` and `TVController` linear emission standardization.
- **Impact & Priority:** **P3 (Low)** — Minimal player impact in v53; clean hygiene fix during Stage 2.
- **Confidence:** **High**.
- **Implementation Risk:** **Very Low**.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Batch all 4 cleanups into a single Stage 2 polish commit.
- **Dependencies / Affected Systems:** `DayManager`, `TVController`, `FallingPictureFrame`, `SafeBoxPuzzle`.
- **Implementation / Validation / Rollback:** Apply 4 small fixes; run `dotnet build` + all 33 tests. Rollback via revert.
- **Status:** Confirmed Active Minor Defect.

---

## 9. Falsifiable Checks & Runtime Verification Queue for `@unityqa`

The following concrete, falsifiable runtime scenarios should be executed by `@unityqa` (in isolated copy / Stage 3 verification) to confirm active findings at runtime and serve as future PlayMode regression tests:

| Check ID | Related Finding | Reproducible Runtime Scenario & Expected Observation |
|---|---|---|
| `QA-SYS-01` | `GAMEPLAY-001` | **Cross-Wall Bedroom Clock Beat:** Enter Day 1/2/3, teleport `Player` inside Bathroom at `(-3.65, 0.02, 5.40)` (verify `DayManager.InteriorRoom(pos) == "Banheiro"`, distance to `Despertador_CriadoMudo` `(-2.10, 0.56, 5.80)` = `1.69 m < 2.60 m`), advance `PsychologicalHorrorDirector` cooldown. **Current Bug:** Beat D (`ClockTickQuartz` bedroom alarm anomaly) fires through the Bathroom wall. **Post-Fix Expected:** Zero triggers from `"Banheiro"`; triggers only inside `"Casal"`. |
| `QA-SYS-02` | `GAMEPLAY-002` | **Unpausable Day 4 Epilogue & Day 2 News:** Transition to `GameDay.Day4_Prelude` (after fade completes, `!IsTransitioning`) and press `ESC` / call `GameSettingsUI.Instance.OpenSettingsMenu()`. Repeat during `TVState.Day2_PlayingNewsSequence`. **Current Bug:** Menu refuses to open (or closes immediately next frame on Day 4), `Time.timeScale` stays `1f`. **Post-Fix Expected:** Options opens cleanly, `Time.timeScale == 0f`, `AudioListener.pause == true`, and closing resumes subtitles/gaze beat seamlessly. |
| `QA-SYS-03` | `GAMEPLAY-003` | **Non-Reload Door Leak on Return to Main Menu → Continue:** On Day 1 or Day 3, unlock and open `officeDoor` (and on Day 3 open `corridorLockedDoor`), press `ESC → Jogo → Voltar ao menu principal`. Inspect door hinge angles in live showcase, then click `Continuar`. **Current Bug:** `officeDoor` (and `corridorLockedDoor`) stay open in showcase, and `officeDoor` remains open at the start of Day 2/3. **Post-Fix Expected:** Both doors snap closed (`0°`) on entering showcase and starting Day 2/3. |
| `QA-SYS-04` | `GAMEPLAY-003` | **Journal Wipe on Continue:** Read Doc #1 (`olhar_papeis`) on Day 1, advance to Day 2 (verify `Canal420_SavedDay == 2`), return to Main Menu, click `Continuar`, press `[J]`. **Current Bug:** `DocumentJournalUI` shows `0` documents and `0` clues (`ClearRecords()` wiped history). **Post-Fix Expected (Phase 3 JSON Save):** Day 1 documents and clues persist across `Continuar` and across application restarts. |
| `QA-SYS-05` | `GAMEPLAY-004` | **Day 2 Cassette Playback vs 1.35s Corridor Beckon Overlap:** On Day 2, collect `fita_secretaria` and insert it into `secretaria_fita_dia2`. Record `AudioSource` playback timestamps over the next 7 seconds. **Current Bug:** `BulbFlickerBuzz` / `DistantFloorCreak` triggers at `t = 1.35s` directly over the `6.2s` `CassetteTapeHauntD2` clip. **Post-Fix Expected:** Corridor beckon SFX waits until cassette playback finishes. |
| `QA-SYS-06` | `ARCH-006` | **Fast Enter Play Mode (No Domain Reload):** Disable Domain Reload in Editor Play Mode Settings and enter/exit Play Mode twice consecutively. **Current Bug:** `MainMenuUI`/`DocumentJournalUI`/`InventoryInspectorUI` static bootstrap flags (`hasBootstrappedSceneHandle`, `sceneLoadedSubscribed`) cause skipped or duplicate initialization on run #2. **Post-Fix Expected:** Clean identical bootstrap across repeated runs. |
