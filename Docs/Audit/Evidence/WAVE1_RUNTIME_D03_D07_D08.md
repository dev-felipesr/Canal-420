# Wave 1 Runtime Technical Audit Evidence — Domains 03, 07, and 08

- **Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Repository Revision:** `experimental/nova-versao` @ `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`main` untouched @ `a585949`)
- **Audit Scope:** Domain 03 (CPU & Memory Performance), Domain 07 (Physics & Interaction), Domain 08 (Audio Systems), §10.3 Project Settings (`DynamicsManager.asset`, `TimeManager.asset`, `AudioManager.asset`, `TagManager.asset`), and §12 Runtime/Geometry/Physics/Audio Invariants
- **Owner Agent:** `@runtime`
- **Safeguard Compliance (§4):** 100% read-only audit against production workspace (`Assets/`, `Packages/`, `ProjectSettings/`, `roteiro_completo_canal_420.md`, Git state, user `PlayerPrefs`, and all 76 audio clips untouched; zero Unity MCP tool invocations).

---

## 0. Epistemic Boundaries & Measurement Provenance

To preserve audit integrity, every claim in this report is explicitly classified into one of four evidence categories:

1. **Verified Current Implementation (Static + YAML + Importer):** Directly verified via line-by-line inspection of all 33 runtime C# scripts (`Assets/Scripts/`, excluding Editor-only except PlayMode/domain-reload hooks), `Assets/Scenes/SampleScene.unity` (21,050 YAML objects, 5,414 GameObjects), `ProjectSettings/*.asset`, and all 76 audio binaries + `.meta` importers under `Assets/Audio/`.
2. **Cross-Verified Runtime Telemetry (`@unityqa` `#17`):** Isolated disposable-copy Unity `6000.5.0f1` batchmode Metal 4 measurements from `Docs/Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json` (specifically runtime loaded asset memory: `98.30 MB` total, including `AudioClip` `10.83 MB`, `Texture2D` `73.49 MB`, `Mesh` `11.79 MB`, `Material` `0.08 MB`), which independently cross-validates our static audio memory calculation (`9.69 MB` `DecompressOnLoad` PCM16 + 3 `CompressedInMemory` clips).
3. **Confirmed Active Defects:** Concrete bugs, invariant/ergonomic defects, or unconditional per-frame/transition overhead proven directly from code or scene geometry (e.g., `Corpo_Lixeira_Cozinha` 4× undersized double-scaled collider, `Porta_Quarto_Pivot` `92°` wall penetration, unconditional per-frame UGUI canvas dirtying, unculled 20 FPS CRT pixel synthesis, full 5,414-Transform scene sorts on every day transition).
4. **Unmeasured Runtime Profiling & Listening Gaps (Explicitly `N/A` Here):** Live PlayMode CPU frame-time breakdowns (ms/frame), GC `B/frame` `ProfilerRecorder` captures inside an active `PlayerLoop`, FMOD DSP thread CPU %, and subjective A/B audio listening tests were **not** executed in this headless/static worker pass. Exact profiling scenarios and probes are specified in Section 6 for `@unityqa` and Stage 3 verification.

---

## 1. Domain 03 — CPU & Memory Performance Audit

### 1.1. Complete Runtime Script Per-Frame & Lifecycle Matrix (All 33 Runtime Scripts)

Zero runtime scripts use `System.Linq`, zero use `FixedUpdate()`, and zero use allocating `Physics.*All` queries. However, significant CPU/GC/memory inefficiencies exist in per-frame UGUI dirtying, day-transition hierarchy scans, unculled 20 FPS CPU CRT rendering, and static procedural texture read/write retention.

| Script (`Assets/Scripts/`) | LOC | Per-Frame Loops | Native/Unmanaged Resources Created | Cleanup (`OnDestroy` / `OnDisable`) | Hot-Path / Lifecycle Risk Summary |
|---|---:|---|---|---|---|
| `Audio/Canal420AudioManager.cs` | 4,267 | `Update`, `OnAudioFilterRead` | 18 `_Tight` + 9 synth `AudioClip`s (~2.38 MB), 36 `AudioSource`s, 22 `AudioLowPassFilter`s, 1 `AudioReverbZone` | `OnDestroy` destroys all `runtimeCreatedClips` | Unconditional 13-prop `AudioReverbZone` write & `Exp`/`Log` LPF writes per frame (`PERF-CPU-005`, `AUDIO-002`); startup `GetData` + synth (`PERF-CPU-006`). |
| `Core/DayManager.cs` | 6,685 | `Update` | Bounded `fixtureMaterials` (`Dictionary<Renderer,(source,live)>`), `transitionCanvasObject` | `OnDestroy` restores `sharedMaterial` & destroys all `live` mats + canvas, clears `lampVisualCache` | Heavy day-transition scans: 7+ `FindDescendant` DFS over 5,414 nodes + `GetComponentsInChildren` + `FindObjectsByType` (`PERF-CPU-002`); per-frame `InventoryState.HasItem` string normalize on Day 3 (`PERF-CPU-007`); 16 uncached `WaitForSeconds` (`PERF-CPU-008`). |
| `Core/DayProgressionRules.cs` | 85 | None | None | Stateless/value helper | Clean. |
| `Core/InventoryState.cs` | 259 | None | Static catalog + sets | `ClearAll()` on day setup | `Normalize()` runs `Trim().ToLowerInvariant()` on every `HasItem()` call (called per-frame from `DayManager.cs:1207` on Day 3). |
| `Core/NarrativeTime.cs` | 22 | None | None | Coroutine helper | Clean (`yield return null` loop). |
| `Core/PropSelectionRoot.cs` | 9 | None | None | Stripped on PlayMode/Build | Clean (Editor marker; see `GRAYBOX-001`/`QA-005` for reparent leak). |
| `Effects/AtmosphericParticlesController.cs` | 934 | `Update`, `LateUpdate` | 1 `Texture2D` (32×32, `Apply(false,false)`), `particleMaterial`, ~15 scatter `Material`s (`HideFlags.DontSave`) | `OnDestroy` destroys `volumes` mats/GOs, `particleMaterial`, `softParticleTex` | `softParticleTex` keeps CPU copy (`PERF-CPU-004`). `LateUpdate` loops ~15 volumes cleanly with delta dirty-check. |
| `Effects/FaucetWaterController.cs` | 708 | `Update` | 4 `Texture2D`, 5 `Material`, 1 `Mesh` | `OnDestroy` destroys all 10 resources | All 4 procedural textures call `Apply(false,false)` retaining CPU copies (`PERF-CPU-004`). `Update` early-exits when off. |
| `Effects/HorrorScreenOverlay.cs` | 673 | `Update` | 6 `Texture2D` (5×256×256 + 128×128, `Apply(false,false)`) | `OnDestroy` destroys all 6 textures | `Awake()` CPU-rasterizes 6 textures (`PERF-CPU-006`) and retains 1.375 MB CPU duplicate (`PERF-CPU-004`). `Update` clean when idle. |
| `Effects/MirrorHauntController.cs` | 852 | `LateUpdate` | 1 HDR `RenderTexture` (352×380×24d), 1 `Material`, 1 `Camera` | `OnDestroy` releases & destroys RT, mat, cam; `OnDisable` unsubscribes SRP callbacks | `LateUpdate` calls `Camera.main` (`PERF-CPU-008`); `FindSceneObjectByName` (`L841`) sorts all 5,414 transforms if refs missing (`PERF-CPU-006`). Mirror throttled to 20 Hz when stationary. |
| `Effects/ProceduralCRTFeed.cs` | 1,762 | `Update` | 1 `Texture2D` (240×180 RGBA32), 3 `float[43200]` + 1 `Color32[43200]` buffers | `OnDestroy` destroys `texture` | **Major:** 20 FPS 43,200-px dual-pass CPU synthesis + 172.8 KB `SetPixels32`/`Apply` + `Probe_Sala.RenderProbe()` with **zero frustum/room culling** (`PERF-CPU-003`). |
| `Effects/SanityEffects.cs` | 944 | `Update` | 1 cloned `VolumeProfile` (`runtimeClonedProfile`) | `OnDestroy` destroys `runtimeClonedProfile` | On Day 3 (`Day3_Hallucinogen`), `volumeDirty` remains permanently `true` every frame, rewriting 10 URP Volume overrides per frame (`PERF-CPU-007`). |
| `Events/HallucinationTrigger.cs` | 999 | None | 1 `runtimeGlassShardMaterial` + transient glass debris GOs | `OnDestroy` & `ResetHallucinationState` destroy debris & mat | Clean resource lifecycle; check `Shader.Find("Standard")` fallback (`BUILD-001`). |
| `Events/HumanoidSpasmAnimator.cs` | 502 | `LateUpdate` | None | None | Early-outs when `Idle` or Animator inactive; clean FK bone sync. |
| `Events/PsychologicalHorrorDirector.cs` | 990 | `Update` | 1 `runtimeUnpluggedLedMaterial` | `OnDestroy` restores mat & destroys runtime mat | **Major:** `ConfigureForDay()` -> `CacheSceneInteractiveProps()` (`L144,L886`) runs `FindObjectsByType<Transform>(FindObjectsInactive.Include)` sorting **5,414** transforms on EVERY day transition (`PERF-CPU-002`); `Update` calls `Camera.main`. |
| `Events/WatcherHallucination.cs` | 393 | `Update` | None | `OnDisable` stops coroutines | Early-outs when disarmed; `Update` calls `Camera.main` + up to 2 `RaycastNonAlloc` when armed (`PERF-CPU-008`). |
| `Interaction/AnalogClockController.cs` | 179 | `Update` | None | `OnDisable` clean | Lightweight hand rotation only when running. |
| `Interaction/AnimatedContainerInteractable.cs` | 693 | `Update` | None | `OnDisable` clears `IgnoreCollision` | Early-outs when idle; `NormalizedId` allocates on access; missing `SyncTransforms` (`PHYSICS-006`). |
| `Interaction/DoorInteractable.cs` | 600 | `Update` | None | Settled idle fast-path | Early-outs when `isSettledIdle` (`L139`); missing `SyncTransforms` (`PHYSICS-006`). |
| `Interaction/IInteractable.cs` | 13 | None | None | Interface | Clean. |
| `Interaction/InspectableObject.cs` | 806 | `Update` | None | `OnDisable` stops tape | `NormalizedTaskId` (`L102–107`) executes `Trim().ToLowerInvariant()` (and `gameObject.name` fallback) on every property get — invoked per-frame by `InteractionSystem.ClassifyReticleState` (`PERF-CPU-001`). |
| `Interaction/InteractionSystem.cs` | 2,150 | `Update` | 5 `Texture2D` (24×24, `Apply(false,false)`), 5 `Sprite`, `runtimeCanvasObject` | `OnDestroy` destroys sprites, textures, canvas & unsubscribes `InventoryState.OnItemAdded` | **Major:** Unconditional per-frame `crosshairImage.rectTransform.sizeDelta`/`color` writes & `promptText.text` writes dirtying the entire HUD `Canvas` every frame + `col.gameObject.name` in raycast loop + subtitle typewriter string allocations (`PERF-CPU-001`). |
| `Interaction/SofaTVProxy.cs` | 36 | None | None | None | Clean delegate. |
| `Interaction/TVController.cs` | 1,230 | `Update` | `runtimeScreenMat` (`screenRenderer.material`) | `OnDestroy` destroys `runtimeScreenMat` | 5 uncached `WaitForSeconds` (`PERF-CPU-008`); minor `ConfigureTV` rebind edge case (`PERF-CPU-009`). |
| `Player/FlashlightController.cs` | 1,062 | `Update` | Runtime `Lanterna_Rebote_Indireto` Light + `hintCanvasObj` | `OnDestroy` destroys both | 8 uncached `WaitForSeconds` (`PERF-CPU-008`); 3 zero-GC physics casts when flashlight is on. |
| `Player/PlayerController.cs` | 1,507 | `Update` | None | None | Writes `characterController.height` and `.center` every frame unconditionally (`PERF-CPU-005`). `CacheFloorSlabsIfNeeded()` runs once cleanly. |
| `Puzzles/FallingPictureFrame.cs` | 334 | None | None | None | 1 uncached `WaitForSeconds`; calls `Physics.SyncTransforms()`. |
| `Puzzles/SafeBoxPuzzle.cs` | 1,091 | `Update` | `keypadCanvasRoot` | `OnDestroy` destroys canvas; `OnDisable` unsubscribes `InventoryState.OnItemAdded` | 3 uncached `WaitForSeconds`; `Update` clean when closed. |
| `UI/DocumentJournalUI.cs` | 1,077 | `Update` | `canvasRoot`, dynamic row GOs | `OnDestroy` destroys canvas & unsubscribes events | `SceneManager.sceneLoaded` static hook guarded (`PERF-CPU-009`); rows recreated on open (acceptable modal cost). |
| `UI/GameSettingsUI.cs` | 2,579 | `Update` | `runtimeUrpClone`, `canvasRoot`, static 16×16 `cachedBorderTex`/`Sprite` | `OnDestroy` restores `QualitySettings.renderPipeline` & destroys clone + canvas | `cachedBorderTex` calls `Apply(false,false)` (1 KB, static singleton); 1 `WaitForSecondsRealtime`. |
| `UI/InventoryInspectorUI.cs` | 1,163 | `Update` | 640×640 `RenderTexture` (`antiAliasing=2`), `previewRigRoot`, `canvasRoot`, bounded `previewTints` | `OnDestroy` releases/destroys RT, rig, canvas, tints | Allocates 640×640 2× MSAA RT unconditionally in `Awake()` despite `allowMSAA = false` (`PERF-CPU-004`). |
| `UI/MainMenuUI.cs` | 1,409 | `Update`, `LateUpdate` | 3 `Texture2D` (`crtFallbackTex`, `scrimGradTex`, `vignetteTex`), `canvasRoot` | `OnDestroy` destroys all 3 textures & canvas | `scrimGradTex`/`vignetteTex` call `Apply(false,false)` (`PERF-CPU-004`); `UpdateCrtFallbackAnimation` properly skipped when `isLive3DShowcaseActive`. |
| `UI/ObjectiveHUD.cs` | 698 | `Update` | `canvasRoot` | `OnDestroy` destroys canvas | 1 uncached `WaitForSeconds`; `Update` clean. |

### 1.2. Repeated Day Transition & Scene-Reload Memory Stability Analysis

We traced the full cycle **Main Menu → Day 1 → Day 2 → Day 3 → Day 4 → End Screen → Play Again (`SceneManager.LoadScene`) → Day 1**:

- **Verified Bounded / Properly Cleaned Up (No Confirmed Unbounded Leaks):**
  - `DayManager.SetFixtureColors` (`Assets/Scripts/Core/DayManager.cs:3838–3877`): Properly caches at most **1** `live` `Material` per `Renderer` in `fixtureMaterials` (bounded to ~20–30 lamps/LEDs/visors, never growing across flickers or day transitions) and restores `sharedMaterial` + calls `Destroy(live)` in `OnDestroy()` (`L370–377`).
  - `DayManager.RefreshProbePasses` (`L4184–4209`): Coalesces overlapping probe refresh requests via `probeRefreshPending` instead of spawning unbounded concurrent coroutines; cancels active coroutines in `OnDisable()` (`L356`) and clears `inFlightProbe` in `OnDestroy()`.
  - `InventoryInspectorUI.previewTints`, `HallucinationTrigger.spawnedGlassDebris`/`runtimeGlassShardMaterial`, `PsychologicalHorrorDirector.runtimeUnpluggedLedMaterial`, `MirrorHauntController.reflectionRT`/`runtimeMirrorMaterial`, `FaucetWaterController` (10 resources), `GameSettingsUI.runtimeUrpClone`, `SanityEffects.runtimeClonedProfile`, and `Canal420AudioManager.runtimeCreatedClips` all execute deterministic cleanup in `OnDestroy()` / reset hooks.
  - `SceneManager.sceneLoaded` registrations in `DocumentJournalUI.cs:87–91`, `InventoryInspectorUI.cs:83–87`, and `MainMenuUI.cs:127–131` are guarded by `private static bool sceneLoadedSubscribed` so scene reloads do **not** duplicate handlers.
- **Confirmed Multi-Transition Friction / Edge-Case Leaks:**
  - **Day Transition Hitch Accumulation (`PERF-CPU-002`):** Every `ApplyDaySetupImmediate()` (Main Menu showcase + Days 1–4) triggers full 5,414-Transform scene scans + sorted `FindObjectsByType` + recursive `FindDescendant` string-allocating walks + 8-probe `IndividualFaces` reflection refreshes (48 probe faces).
  - **No-Domain-Reload Static State (`PERF-CPU-009`):** Because static caches (`sceneLoadedSubscribed`, `RetroUIStyle.cachedBorderTex`, `InventoryState` collections, `ObjectiveHUD.IsBlockingModalOpen`, `DayManager.lampVisualCache`) lack `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` resets, enabling Unity's Fast Enter Play Mode (without Domain Reload) would carry stale static flags/references.

### 1.3. Domain 03 Standardized Findings (§8 Format)

#### `PERF-CPU-001` — Unconditional Per-Frame UGUI Canvas Dirtying & String Allocation in `InteractionSystem`
- **ID:** `PERF-CPU-001`
- **Title:** Unconditional per-frame UGUI layout/mesh rebuilds and managed string allocations in `InteractionSystem`
- **Domain:** Domain 03 — CPU & Memory Performance
- **Description:** `InteractionSystem.Update()` unconditionally mutates UGUI `RectTransform.sizeDelta`, `Graphic.color`, `CanvasGroup.alpha`, and `Text.text` every frame even when no interactable is hovered or values have already converged, while its raycast obstacle filter and reticle classifier allocate managed strings on every frame (`col.gameObject.name`, `InspectableObject.NormalizedTaskId`).
- **Evidence:**
  - `Assets/Scripts/Interaction/InteractionSystem.cs:789–790` (`ApplyCrosshairVisual`): `crosshairImage.rectTransform.sizeDelta = Vector2.Lerp(...)` and `crosshairImage.color = Color.Lerp(...)` execute every frame with no epsilon guard.
  - `Assets/Scripts/Interaction/InteractionSystem.cs:818–823` (`ClearCurrentInteractableImmediate`): writes `promptText.text = string.Empty; promptText.enabled = false;` every frame while idle (`alpha <= 0.01f`).
  - `Assets/Scripts/Interaction/InteractionSystem.cs:1278` (`UpdateSubtitleTypewriterAndFade`): writes `subtitleCanvasGroup.alpha = 0f;` every idle frame; `L1303` rebuilds substring/concatenated rich text during typewriter ticks on the same HUD canvas.
  - `Assets/Scripts/Interaction/InteractionSystem.cs:484` (`IsArchitecturalWallOrRoomDoor`): reads `col.gameObject.name` (native-to-managed string allocation per hit) inside `IsBlockedByWallOrObstacle` during per-frame `PerformSmartInteractionSearch`.
  - `Assets/Scripts/Interaction/InteractionSystem.cs:681` + `Assets/Scripts/Interaction/InspectableObject.cs:102–107`: `NormalizedTaskId` executes `raw.Trim().ToLowerInvariant()` (and `gameObject.name` if blank) on every hover frame.
- **Current vs Expected:** Current code dirties the shared `HUD_Interacao_Auto` UGUI `Canvas` every single gameplay frame (causing full `Canvas.BuildBatch` / `Canvas.SendWillRenderCanvases` work) and allocates per-frame strings. Expected behavior: zero UGUI property writes when converged, separated static/dynamic sub-canvases, cached `normalizedTaskId` in `InspectableObject.Awake()`/`Configure*()`, and cached collider classification (or layer mask) in `InteractionSystem`.
- **Root Cause:** Missing convergence epsilon checks on `Lerp`/`MoveTowards` UI setters, uncached property normalization on `InspectableObject`, and name-based wall detection instead of layer/component caching.
- **Impact & Priority:** **P1 (High)** — Continuous per-frame main-thread CPU overhead and managed GC pressure during 100% of active gameplay; directly scales into steady GC spikes during longer 12-day sessions. *(Classification: Confirmed static defect; exact ms/frame & B/frame awaiting PlayMode profiler capture.)*
- **Confidence:** High (100% verified in C# source).
- **Implementation Risk:** Low (isolated internal caching and equality guards; zero visual or behavioral change).
- **Recommended Solution & Alternatives:**
  - *Recommended:* (1) Guard `sizeDelta`, `color`, `alpha`, and `promptText.text`/`enabled` assignments with delta thresholds (`sqrMagnitude > 1e-6f`, `enabled != false`); (2) cache `normalizedTaskId` on `InspectableObject` whenever `taskId` is configured/awakened; (3) cache `EntityId -> bool isWallOrDoor` dictionary (matching `Canal420AudioManager.colliderOccluderClass`) or move structural walls to a dedicated layer (`PHYSICS-007`); (4) place rapidly updating elements (crosshair, typewriter subtitle) on nested `Canvas` components so document/toast panels do not rebuild together.
  - *Alternative:* Move wall classification exclusively to Physics layers (coupled with `PHYSICS-007`).
- **Dependencies / Affected Systems:** `InteractionSystem.cs`, `InspectableObject.cs`, `HUD_Interacao_Auto` hierarchy.
- **Implementation / Validation / Rollback:** Add guards & caches -> compile (`dotnet build` 0E/0W) -> verify PlayMode `P1`, `P3`, `P4` + live Profiler (`Canvas.BuildBatch` calls drop to 0 during steady gaze; `GC.Alloc` drops to 0 B/frame during idle/hover). Rollback: revert isolated script hunks.
- **Status:** Open (Audit Stage 1).

#### `PERF-CPU-002` — Repeated Full-Scene 5,414-Transform Scans & Sorts on Every Day Transition
- **ID:** `PERF-CPU-002`
- **Title:** Uncached full-scene `FindObjectsByType<Transform>` sorts and repeated recursive `FindDescendant` DFS traversals on every day transition
- **Domain:** Domain 03 — CPU & Memory Performance
- **Description:** Every call to `DayManager.ApplyDaySetupImmediate()` (Main Menu showcase and every day transition) triggers multiple full-hierarchy scans over the 5,414-GameObject scene, including a Unity `FindObjectsByType<Transform>(FindObjectsInactive.Include)` call using default `FindObjectsSortMode.InstanceID` (which sorts all 5,414+ transforms) and 7+ recursive `FindDescendant` walks over `Casa_Base` that marshal `Transform.name` strings on every visited node.
- **Evidence:**
  - `Assets/Scripts/Events/PsychologicalHorrorDirector.cs:144, 873, 886`: `ConfigureForDay()` calls `CacheSceneInteractiveProps()` unconditionally on every day transition, invoking `FindObjectsByType<WatcherHallucination>(FindObjectsInactive.Include)` and `FindObjectsByType<Transform>(FindObjectsInactive.Include)` (default sorted by `InstanceID`).
  - `Assets/Scripts/Core/DayManager.cs:4003–4038, 4049, 4069, 4108, 6094`: `SyncSecondaryEmissivePropsForDay`, `SyncClocksForDay`, and `SyncRackVcrAndTapesForDay` invoke recursive `FindDescendant(casaBase.transform, ...)` (calling `child.name` on every node) on every day setup and power toggle.
  - `Assets/Scripts/Core/DayManager.cs:2143, 2156, 2169, 2188, 2751, 2849, 2855, 2945`: uncached `FindAnyObjectByType<FaucetWaterController>`, `FindObjectsByType<WatcherHallucination>`, and `GetComponentsInChildren<T>(true)` sweeps across `Casa_Base` / `Props_Dia*` run on every day setup.
- **Current vs Expected:** Current code repeats full-scene discovery on every day load/power state change, causing multi-millisecond transition hitches and transient GC arrays. Expected behavior: serialize references in `Canal420GreyboxBuilder` or cache once in `Awake()` (single-pass dictionary/fields), and use `FindObjectsSortMode.None` wherever fallback search is needed.
- **Root Cause:** Defensive fallback discovery methods (`CacheSceneInteractiveProps`, `FindDescendant`) were invoked from per-day reset routines without one-time initialization guards or serialized scene bindings.
- **Impact & Priority:** **P1 (High)** — Directly causes noticeable CPU/GC stalls during day transitions and Day 3 power restoration; scales poorly as a 12-day campaign adds more props/days. *(Classification: Confirmed static defect; exact transition ms spike awaiting PlayMode profiling.)*
- **Confidence:** High (100% verified in C# source + `SampleScene.unity` 5,414-GO count).
- **Implementation Risk:** Low (pure caching of static scene references that never get destroyed between days).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Guard `CacheSceneInteractiveProps()` with a `bool scenePropsCached` flag (reseting only dynamic state per day), cache `DayManager` references (`tvLed`, `vcrVisor`, `alarmTr`, `alarmSpotTr`, `shelfClockTr`, `rackTr`, `bathroomFaucet`, doors, containers, watchers) once in `Awake()` or serialize them in `Canal420GreyboxBuilder`, and pass `FindObjectsSortMode.None` on all remaining `FindObjectsByType` calls.
  - *Alternative:* Build a single `Dictionary<string, Transform>` index of `Casa_Base` once in `DayManager.Awake()` (eliminating all O(N) DFS scans without modifying scene serialization).
- **Dependencies / Affected Systems:** `DayManager.cs`, `PsychologicalHorrorDirector.cs`, `Canal420GreyboxBuilder.cs` (optional serialization).
- **Implementation / Validation / Rollback:** Add one-time cache flags & cached fields -> verify all EditMode (`E`) & PlayMode (`P3`, `P5`–`P7`) tests + profile `ApplyDaySetupImmediate()` before/after. Rollback: revert script diffs.
- **Status:** Open (Audit Stage 1).

#### `PERF-CPU-003` — Unculled 20 FPS CPU Software Framebuffer Synthesis & Realtime Probe Renders in `ProceduralCRTFeed`
- **ID:** `PERF-CPU-003`
- **Title:** `ProceduralCRTFeed` runs 43,200-pixel dual-pass CPU synthesis, GPU texture uploads, and `Probe_Sala.RenderProbe()` without visibility or room culling
- **Domain:** Domain 03 — CPU & Memory Performance (cross-domain with Domain 04 GPU)
- **Description:** Whenever `ActiveMode != CRTFeedMode.Off` (Main Menu showcase, Day 1 TV sequence, Day 2 autonomous news waiting/broadcast across the entire house), `ProceduralCRTFeed.RenderFrameNow()` executes 20 times per second on the main thread: Pass 1 iterates `240 × 180 = 43,200` pixels executing procedural trigonometry (`Sin`/`Cos`/`Exp`) into three `float[43200]` arrays, Pass 2 draws OSD, and Pass 3 iterates `43,200` pixels again to pack `Color32[]` and upload `172.8 KB` via `SetPixels32` + `Apply(false, false)` (~`3.45 MB/s`), while `UpdateLivingRoomProbeBounce()` periodically invokes `livingRoomProbe.RenderProbe()` (6-face Realtime ReflectionProbe). None of this checks `Renderer.isVisible` or player room proximity.
- **Evidence:**
  - `Assets/Scripts/Effects/ProceduralCRTFeed.cs:27–29, 252–270, 305–315, 437–576`: `Width = 240`, `Height = 180`, `TargetFrameRate = 20f`, `RenderFrameNow()` loops `43,200` pixels twice (`L454–503` and `L530–561`), uploads via `texture.SetPixels32(pixels); texture.Apply(false, false);` (`L574–575`), and triggers `livingRoomProbe.RenderProbe()` (`L309`) with zero visibility or distance check.
- **Current vs Expected:** Current code burns main-thread CPU + PCIe/Metal texture upload bandwidth + 6-face ReflectionProbe GPU renders even while the player is inside the Bathroom, Master Bedroom, or East Corridor on Day 2 with the TV completely occluded behind multiple walls. Expected behavior: suspend or throttle (`2–4 Hz`) pixel synthesis and suppress `Probe_Sala.RenderProbe()` whenever `screenRenderer` is not visible (`!isVisible`) and the player is outside the Living Room/Kitchen arch sightline (keeping `DominantFrameColor` frozen or smoothly decayed until re-entry).
- **Root Cause:** `ProceduralCRTFeed.Update()` only gates on `ActiveMode == CRTFeedMode.Off`, without spatial/visibility culling or `Texture2D.GetRawTextureData<Color32>()` direct-write optimization.
- **Impact & Priority:** **P1 (High)** — Significant sustained main-thread CPU + GPU probe overhead during Day 2 exploration and Main Menu idle. *(Classification: Confirmed static defect; exact CPU ms/frame awaiting PlayMode profiling.)*
- **Confidence:** High (100% verified in C# source).
- **Implementation Risk:** Low-Medium (must ensure immediate `RenderFrameNow()` on room re-entry or Main Menu camera activation so the player never sees a stale CRT frame, and keep `Probe_Sala` updated when standing near the Living Room arch).
- **Recommended Solution & Alternatives:**
  - *Recommended:* (1) Gate `RenderFrameNow()` and `UpdateLivingRoomProbeBounce()` on Living Room/Kitchen visibility (`screenRenderer.isVisible` OR player XZ inside Living Room / arch spill bounds `X∈[-4.5, 2.0], Z∈[-6.0, 1.5]` OR `MainMenuUI.IsAnyOpen`), triggering an immediate refresh upon visibility transition; (2) write directly into `texture.GetRawTextureData<Color32>()` (eliminating the `Color32[]` marshaling copy in `SetPixels32`) and merge Pass 1 + Pass 3 into a single pass when `usesGpuPhosphorShader == true` (halving the loop count from 86,400 to 43,200 iterations per tick!).
  - *Alternative:* Move procedural broadcast synthesis to a lightweight URP Custom Render Texture / fragment shader on GPU (higher refactor effort; defer unless profiling shows CPU > 1.5 ms/tick after culling & single-pass fusion).
- **Dependencies / Affected Systems:** `ProceduralCRTFeed.cs`, `TVController.cs`, `Probe_Sala`, `Canal420LightingTests` CRT invariants.
- **Implementation / Validation / Rollback:** Implement visibility gate + single-pass `GetRawTextureData` -> verify `ProceduralCRTFeed` EditMode tests, `P1` Main Menu showcase, Day 1/2 TV sequences, and compare Profiler `ProceduralCRTFeed.Update` CPU ms. Rollback: revert `ProceduralCRTFeed.cs`.
- **Status:** Open (Audit Stage 1).

#### `PERF-CPU-004` — Redundant CPU Memory on Static Procedural Textures (`Apply(false, false)`) & Oversized Unused MSAA Preview `RenderTexture`
- **ID:** `PERF-CPU-004`
- **Title:** 19 write-once procedural `Texture2D` assets retain permanent CPU shadow copies (`makeNoLongerReadable: false`) and `InventoryInspectorUI` allocates an unused 2× MSAA `640×640` `RenderTexture` at startup
- **Domain:** Domain 03 — CPU & Memory Performance
- **Description:** Every static procedural `Texture2D` generated at runtime passes `Apply(false, false)` (`makeNoLongerReadable = false`), forcing Unity to keep an uncompressed RGBA32 copy in system RAM permanently alongside the GPU upload despite never reading or modifying pixels again. Separately, `InventoryInspectorUI.BuildPreviewRigIfNeeded()` allocates a `640×640` `ARGB32` `RenderTexture` with `antiAliasing = 2` unconditionally in `Awake()` (even if `[I]` is never opened), while setting `previewCamera.allowMSAA = false`.
- **Evidence:**
  - `Assets/Scripts/Effects/HorrorScreenOverlay.cs:279–285, 408, 483, 542, 620, 644, 669`: 5 × `256×256` RGBA32 (`1.25 MB`) + 1 × `128×128` (`0.06 MB`) = `1.31 MB` redundant CPU shadow RAM (`Apply(false, false)`).
  - `Assets/Scripts/Effects/FaucetWaterController.cs:614, 646, 676, 704`: 4 procedural water textures (`Apply(false, false)`).
  - `Assets/Scripts/Interaction/InteractionSystem.cs:1654`: 5 × `24×24` reticle textures (`Apply(false, false)`).
  - `Assets/Scripts/UI/MainMenuUI.cs:1074, 1101`: `scrimGradTex` (`256×1`) and `vignetteTex` (`128×128`) (`Apply(false, false)`).
  - `Assets/Scripts/Effects/AtmosphericParticlesController.cs:930`: `softParticleTex` (`32×32`) (`Apply(false, false)`).
  - `Assets/Scripts/UI/GameSettingsUI.cs:108`: `cachedBorderTex` (`16×16`) (`Apply(false, false)`).
  - `Assets/Scripts/UI/InventoryInspectorUI.cs:145, 826–831, 846`: `new RenderTexture(640, 640, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 }` allocated in `Awake()`, paired with `previewCamera.allowMSAA = false` (~`3.2+ MB` VRAM wasted whenever `[I]` is closed, plus unused 2× MSAA backing buffer).
- **Current vs Expected:** Static procedural textures keep unnecessary CPU shadow buffers (`~1.5–2.0 MB`), and `InventoryPreview_RT` allocates an MSAA RenderTexture at startup that cannot use MSAA. Expected: `Apply(false, true)` on all write-once procedural textures (keeping `Apply(false, false)` ONLY on `ProceduralCRTFeed.texture` and `MainMenuUI.crtFallbackTex` which stream pixels), set `InventoryPreview_RT.antiAliasing = 1`, and lazily create/release `previewRenderTexture` when `[I]` opens/closes.
- **Root Cause:** Default copy-paste of `Apply(false, false)` across procedural texture builders and eager `BuildPreviewRigIfNeeded()` in `InventoryInspectorUI.Awake()`.
- **Impact & Priority:** **P2 (Medium)** — Saves ~`1.5–2.0 MB` CPU RAM and ~`3.2–4.8 MB` VRAM continuously, and eliminates an unnecessary startup RT allocation. *(Note: Verify whether any EditMode/PlayMode test calls `GetPixel()` on `HorrorScreenOverlay` textures before flipping `makeNoLongerReadable: true`!)*
- **Confidence:** High (100% verified in C# source).
- **Implementation Risk:** Low (check `Canal420LightingTests` for any `GetPixel` calls on procedural textures first).
- **Recommended Solution & Alternatives:** Pass `makeNoLongerReadable: true` on the 19 write-once textures; set `antiAliasing = 1` and lazily create `previewRenderTexture` in `OpenInspector()` (releasing on `CloseInspector()`).
- **Dependencies / Affected Systems:** `HorrorScreenOverlay.cs`, `FaucetWaterController.cs`, `InteractionSystem.cs`, `MainMenuUI.cs`, `AtmosphericParticlesController.cs`, `GameSettingsUI.cs`, `InventoryInspectorUI.cs`, `Canal420LightingTests`.
- **Implementation / Validation / Rollback:** Apply flag changes -> run `dotnet build` + `E` + `P1`–`P4` -> inspect `Profiler.GetRuntimeMemorySizeLong`. Rollback: single-line reverts.
- **Status:** Open (Audit Stage 1).

#### `PERF-CPU-005` — Redundant Per-Frame Native Engine Writes in Audio Acoustics & Player Crouch
- **ID:** `PERF-CPU-005`
- **Title:** Unconditional per-frame native property writes in `Canal420AudioManager` (`AudioReverbZone` & `AudioLowPassFilter`) and `PlayerController` (`CharacterController`)
- **Domain:** Domain 03 — CPU & Memory Performance (cross-domain with Domains 07 & 08)
- **Description:** Three per-frame loops write native C++/FMOD/PhysX component properties on every frame even when target values have already converged:
  1. `Canal420AudioManager.UpdateRoomAcoustics()` writes all 13 `AudioReverbZone` properties + `reverbPreset = AudioReverbPreset.User` every single frame regardless of whether `activeReverbValues` changed.
  2. `Canal420AudioManager.SmoothOcclusionSlots()` runs `Mathf.Exp(Mathf.Lerp(Mathf.Log(curC), Mathf.Log(tgtC), tCut))` and writes `slot.LowPass.cutoffFrequency` every frame for every playing occlusion slot even when `|curC - tgtC| < 0.5 Hz`.
  3. `PlayerController.HandleActionVerbInputs()` writes `characterController.height` and `characterController.center` every frame even while standing upright and stationary.
- **Evidence:**
  - `Assets/Scripts/Audio/Canal420AudioManager.cs:2396–2431` (`UpdateRoomAcoustics` + `ApplyReverbProfileToZone`).
  - `Assets/Scripts/Audio/Canal420AudioManager.cs:2357–2369` (`SmoothOcclusionSlots`).
  - `Assets/Scripts/Player/PlayerController.cs:314–324` (`HandleActionVerbInputs`).
- **Current vs Expected:** Unnecessary native marshaling, FMOD DSP parameter pushes, and PhysX capsule property touches every frame. Expected: early-out / dirty-flag guards whenever `|current - target| <= epsilon`.
- **Root Cause:** Continuous `Lerp`/`MoveTowards` loops lacking convergence snap-and-skip checks.
- **Impact & Priority:** **P2 (Medium)** — Steady avoidable main-thread native-bridge and FMOD parameter churn every frame. *(Classification: Confirmed static defect.)*
- **Confidence:** High.
- **Implementation Risk:** Very Low (pure epsilon guards with snap-to-target on convergence).
- **Recommended Solution & Alternatives:** Add `bool reverbSettled` dirty-check in `UpdateRoomAcoustics` (re-arming on room change); skip `Mathf.Exp`/`Log` and `cutoffFrequency` write in `SmoothOcclusionSlots` when `|curC - tgtC| < 0.5f && |curAtten - tgtAtten| < 0.0005f`; guard `characterController.height`/`center` assignment with `Mathf.Abs(newHeight - prevHeight) > 0.0001f`.
- **Dependencies / Affected Systems:** `Canal420AudioManager.cs`, `PlayerController.cs`.
- **Implementation / Validation / Rollback:** Add epsilon checks -> verify `P2`, `P3`, and room reverb/crouch transitions. Rollback: trivial revert.
- **Status:** Open (Audit Stage 1).

#### `PERF-CPU-006` — Synchronous PlayMode Entry & Scene Load Initialization Spikes
- **ID:** `PERF-CPU-006`
- **Title:** Heavy synchronous scene load & PlayMode startup work (`BatchRoomDetails`, 18 footstep `GetData` clones + 9 audio synths, 6 CPU textures, and fallback 5,414-Transform sort)
- **Domain:** Domain 03 — CPU & Memory Performance
- **Description:** Cold startup and Editor PlayMode entry aggregate several synchronous CPU/memory operations on the main thread:
  1. `Canal420ProcessGameScene.OnProcessScene()` runs `BatchRoomDetails()` synchronously over 5,414 objects (`4,732` MeshFilters -> `126` `Lote_*` batches) on every PlayMode enter and build (`Canal420GreyboxBuilder.cs:20, 1160`).
  2. `Canal420AudioManager.Awake()` runs `TrimLeadingSilenceIfPossible()` (`src.GetData` + `AudioClip.Create` + `SetData`) on 22 footsteps (cloning 18 clips, allocating ~`1.01 MB` float32 PCM) and synthesizes 9 procedural `AudioClip`s (~`343,539` float samples, ~`1.37 MB` PCM, including unused `PhoneHalfRingAborted`).
  3. `HorrorScreenOverlay.Awake()` synchronously rasterizes 6 procedural textures (`344,064` pixels of SDF/Perlin math on main thread).
  4. `MirrorHauntController.FindSceneObjectByName()` (`L841`) executes `FindObjectsByType<Transform>(FindObjectsInactive.Include)` (sorting 5,414 transforms) whenever `doorwayApparitionObject` or `bathroomDoor` is unserialized.
- **Evidence:** `Canal420GreyboxBuilder.cs:20,1160–1168`; `Canal420AudioManager.cs:396–397,1030–1102,2548–2660`; `HorrorScreenOverlay.cs:64,277–285`; `MirrorHauntController.cs:75,212,463,839–850`.
- **Current vs Expected:** Noticeable cold scene load & Editor PlayMode iteration delay (Editor `[InitializeOnLoad]` in `Canal420LightingTests` also auto-runs all 26 tests + validators once per session, compounding domain-reload latency). Expected: lazy-generate `HorrorScreenOverlay` textures on first flash or bake static PNG assets in Editor; skip dead `PhoneHalfRingAborted` synthesis; serialize `MirrorHauntController` references in `Canal420GreyboxBuilder` and pass `FindObjectsSortMode.None`.
- **Root Cause:** Eager runtime synthesis in `Awake()` designed during early graybox prototyping when fewer assets existed.
- **Impact & Priority:** **P2 (Medium)** — Increases initial launch hitch and developer iteration latency; zero steady-state FPS impact after first frame. *(Classification: Confirmed static initialization load; exact startup ms breakdown awaiting profiling.)*
- **Confidence:** High.
- **Implementation Risk:** Low-Medium (must preserve exact auditory identity of all active sounds — do NOT alter footstep `.wav` files without approval; only skip dead `PhoneHalfRingAborted` and lazy-build/bake non-audio textures if desired).
- **Recommended Solution & Alternatives:** (1) Remove `PhoneHalfRingAborted` synthesis call from `Awake()` (keep enum/method if test checks reflection, or synthesize lazily on demand); (2) serialize `doorwayApparitionObject` and `bathroomDoor` on `MirrorHauntController` and switch `FindSceneObjectByName` to `FindObjectsSortMode.None`; (3) lazily build each `SubliminalType` texture on first use or spread generation across menu frames (preserving identical output).
- **Dependencies / Affected Systems:** `Canal420AudioManager.cs`, `HorrorScreenOverlay.cs`, `MirrorHauntController.cs`, `Canal420GreyboxBuilder.cs`, `Canal420LightingTests.cs:1828`.
- **Implementation / Validation / Rollback:** Apply targeted changes -> verify `E` (`Canal420LightingTests` L1828 checks `CreatePhoneHalfRingAborted` symbol!) and `P1`–`P4`. Rollback: trivial revert.
- **Status:** Open (Audit Stage 1).

#### `PERF-CPU-007` — Continuous Day 3 Volume Override Churn & Per-Frame Inventory String Normalization
- **ID:** `PERF-CPU-007`
- **Title:** `SanityEffects` rewrites all 10 URP Volume overrides every frame throughout Day 3 while `DayManager` normalizes inventory strings every frame
- **Domain:** Domain 03 — CPU & Memory Performance
- **Description:** On Day 3 (`PsychologicalState.Day3_Hallucinogen`), `SanityEffects.Update()` forces `isHallucinogenWaveActive = true` and `volumeDirty = true` on every frame unconditionally, calling `ApplyEffectsToVolume()` to rewrite `ColorAdjustments`, `Vignette`, `FilmGrain`, `ChromaticAberration`, `LensDistortion`, `LiftGammaGain`, `Bloom`, `MotionBlur`, `SplitToning`, and `WhiteBalance` every frame — even when only sinusoidal chromatic aberration and lens distortion actually animate. Concurrently, `DayManager.UpdateDay3SystemicVertigo()` calls `InventoryState.HasItem("energia_corredor_ativa")` (`Trim().ToLowerInvariant()`) every frame on Day 3.
- **Evidence:**
  - `Assets/Scripts/Effects/SanityEffects.cs:323, 431–440` (`Update` + `ApplyEffectsToVolume`).
  - `Assets/Scripts/Core/DayManager.cs:1207` (`UpdateDay3SystemicVertigo`) -> `Assets/Scripts/Core/InventoryState.cs:150–153` (`Normalize`).
- **Current vs Expected:** Writing static color-grading parameters (`ColorAdjustments`, `LiftGammaGain`, `SplitToning`, `WhiteBalance`) every frame can trigger unnecessary URP LUT/Volume parameter re-evaluation; `InventoryState.HasItem` should avoid `Trim().ToLowerInvariant()` when the input is already canonical or `DayManager` should read a cached `bool day3CorridorPowerActive`.
- **Root Cause:** Monolithic `ApplyEffectsToVolume()` combines slow/static color-grading state with continuously oscillating `ChromaticAberration`/`LensDistortion` wave terms.
- **Impact & Priority:** **P2 (Medium)** — Day 3 is already the most demanding scene state (flashlight + volumetric cones + anomaly flicker + vertigo); separating static Volume updates from wave-only updates reduces per-frame Volume overhead. *(Classification: Static code analysis / theoretical optimization pending Day 3 GPU/CPU profiling.)*
- **Confidence:** High on code behavior; Medium on frame-time delta magnitude until profiled.
- **Implementation Risk:** Low.
- **Recommended Solution & Alternatives:** Split `ApplyEffectsToVolume()` into `ApplyStaticGradingOverrides()` (only when `transitionSettled == false` or brightness/spike changes) and `ApplyContinuousWaveOverrides()` (only `ChromaticAberration` & `LensDistortion`), and cache `day3PowerActive` boolean in `DayManager` (or fast-path `InventoryState.Normalize` when string is already lowercase/trimmed).
- **Dependencies / Affected Systems:** `SanityEffects.cs`, `DayManager.cs`, `InventoryState.cs`, `Canal420LightingTests` (`SanityEffectsPreventsCrushedBlacksAndProfileIsValid`).
- **Implementation / Validation / Rollback:** Refactor Volume update split -> verify `E` + `P3`/`P6`/`P7` + visual parity on Day 3. Rollback: revert script hunks.
- **Status:** Open (Audit Stage 1).

#### `PERF-CPU-008` — Uncached `WaitForSeconds` Allocations & Repeated `Camera.main` Native Lookups
- **ID:** `PERF-CPU-008`
- **Title:** 34 uncached `new WaitForSeconds` / `new WaitForSecondsRealtime` allocations in coroutines and per-frame `Camera.main` native calls
- **Domain:** Domain 03 — CPU & Memory Performance
- **Description:** Across 7 runtime scripts, 34 `yield return new WaitForSeconds(...)` / `WaitForSecondsRealtime(...)` calls allocate small managed objects during cutscenes, flashlight flickers, and day transitions. Additionally, `MirrorHauntController.LateUpdate()` (`L263, L281`), `PsychologicalHorrorDirector.Update()` (`L388`), and `WatcherHallucination.Update()` (`L182`) invoke `Camera.main` per frame. *(Technical accuracy note: In Unity 6, `Camera.main` is internally cached in C++ and no longer executes `FindGameObjectsWithTag`, so cost is limited to a native-to-managed property call rather than a scene scan, though caching the `Camera` field avoids repeated native marshaling.)*
- **Evidence:** `DayManager.cs` (16 sites: `L1608, 2472, 2498, 2510, 2527, 2531, 2605, 4818, 4841, 4998, 5055, 5108, 5444, 5469, 5700, 6393`), `FlashlightController.cs` (8 sites: `L362–407`), `TVController.cs` (5 sites: `L524–848`), `SafeBoxPuzzle.cs` (3 sites), `FallingPictureFrame.cs` (1), `ObjectiveHUD.cs` (1), `GameSettingsUI.cs` (1 `WaitForSecondsRealtime`); `MirrorHauntController.cs:263,281`, `PsychologicalHorrorDirector.cs:388`, `WatcherHallucination.cs:182`.
- **Current vs Expected:** Minor transient GC allocations during scripted sequences (`FlashlightController` flicker bursts allocate 7 `WaitForSeconds` per flicker burst) and avoidable per-frame `Camera.main` calls. Expected: zero-GC elapsed-time `while (t < dur) { t += Time.deltaTime; yield return null; }` (already used in `NarrativeTime.Wait`) or cached `WaitForSeconds` dictionary, plus cached `Camera` references.
- **Root Cause:** Standard Unity coroutine idioms used during narrative scripting.
- **Impact & Priority:** **P3 (Low)** — Negligible per-frame impact (non-looping cutscenes/events), worthwhile hygiene polish during Stage 2 refactoring. *(Classification: Static code analysis / micro-optimization.)*
- **Confidence:** High.
- **Implementation Risk:** Very Low.
- **Recommended Solution & Alternatives:** Replace short `WaitForSeconds` yields with `NarrativeTime.Wait()` (where modal-pausing is desired) or a shared `WaitCache.Get(float)` helper; cache `mainCam` in `MirrorHauntController`, `PsychologicalHorrorDirector`, and `WatcherHallucination`.
- **Dependencies / Affected Systems:** Narrative coroutines across `DayManager`, `FlashlightController`, `TVController`, `SafeBoxPuzzle`, `MirrorHauntController`, `PsychologicalHorrorDirector`, `WatcherHallucination`.
- **Implementation / Validation / Rollback:** Replace yields & cache camera -> run `E` + `P1`–`P7`. Rollback: trivial revert.
- **Status:** Open (Audit Stage 1).

#### `PERF-CPU-009` — Static State Hygiene for No-Domain-Reload & `TVController.ConfigureTV` Rebind Guard
- **ID:** `PERF-CPU-009`
- **Title:** Static caches lack `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` resets and `TVController.ConfigureTV` drops prior `runtimeScreenMat` reference
- **Domain:** Domain 03 — CPU & Memory Performance
- **Description:** While normal scene reloads (`SceneManager.LoadScene`) properly destroy scene-owned resources (`fixtureMaterials`, `previewTints`, `runtimeCreatedClips`, `reflectionRT`, `runtimeUrpClone`), static flags/caches across `MainMenuUI`, `DocumentJournalUI`, `InventoryInspectorUI`, `ObjectiveHUD`, `DayManager`, `InventoryState`, and `RetroUIStyle` are never reset on `SubsystemRegistration`. Additionally, `TVController.ConfigureTV()` (`L1042`) sets `runtimeScreenMat = null;` without destroying a previously created runtime instance if called twice at runtime.
- **Evidence:** `MainMenuUI.cs:41–45,127–131`; `DocumentJournalUI.cs:80–82,87–91`; `InventoryInspectorUI.cs:76–78,83–87`; `DayManager.cs:3808`; `GameSettingsUI.cs:53–54`; `TVController.cs:1042`.
- **Current vs Expected:** Safe under default full Domain Reload, but incompatible with Unity's Fast Enter Play Mode (`Enter Play Mode Options -> Reload Domain = OFF`), which would speed up solo-dev Editor iteration dramatically.
- **Root Cause:** Static singletons/caches written assuming default Domain Reload on PlayMode entry.
- **Impact & Priority:** **P3 (Low)** — Zero player impact in standalone builds; enables faster Editor iteration and prevents subtle test leakage.
- **Confidence:** High.
- **Implementation Risk:** Low.
- **Recommended Solution & Alternatives:** Add a single `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` static reset hook per static-owning class; destroy prior `runtimeScreenMat` in `TVController.ConfigureTV()` if `Application.isPlaying`.
- **Dependencies / Affected Systems:** UI singletons, `DayManager`, `InventoryState`, `TVController`.
- **Implementation / Validation / Rollback:** Add reset hooks -> verify PlayMode tests under both Domain Reload ON and OFF. Rollback: trivial revert.
- **Status:** Open (Audit Stage 1).

---

## 2. Domain 07 — Physics & Interaction Audit

### 2.1. `SampleScene.unity` Complete Collider & Physics Inventory (Direct YAML Extraction)

Parsed all 21,050 YAML objects in `Assets/Scenes/SampleScene.unity` (`13,290,762` bytes, `Greybox_Arquitetura_v53`):

| Component / Category | Scene Count | Verified Details |
|---|---:|---|
| `GameObject` / `Transform` | 5,414 | **100% (5,414/5,414) on Layer `0` (`Default`)**. Layers `30` (volumetric cones) & `31` (3D inventory stage) are assigned dynamically at runtime and **unnamed** in `TagManager.asset`. |
| `BoxCollider` (Total) | **289** | Structural (Walls/Floors/Ceilings): `52`; Doors: `16`; Containers: `28`; Triggers: `3`; Interactable Proxies: `79`; Furniture/Other: `111`. |
| `CapsuleCollider` | **2** | **Accidental leftovers** on 3–7 mm pearl earring pins: `Criado_Mudo_Margaret/Brinco_Perola_Margaret/Cylinder` & `(1)/Cylinder` (`PHYSICS-002`). |
| `MeshCollider` | **0** | Excellent for indoor collision stability and broadphase speed (zero non-convex mesh collision cost). |
| `SphereCollider` | **0** | None serialized. |
| `Rigidbody` | **0** | Zero dynamic/kinematic rigidbodies in scene. Triggers fire via `Player`'s `CharacterController` internal kinematic PhysX actor. |
| `CharacterController` | **1** | On `Player`: `height = 1.80`, `radius = 0.30`, `center = (0, 0.90, 0)`, `slopeLimit = 45`, `stepOffset = 0.25`, `skinWidth = 0.03`, `minMoveDistance = 0.001`. Camera local `Y = 1.65`. |
| Trigger Colliders (`m_IsTrigger: 1`) | **3** | `Props_Dia2/Eventos_Dia2_Greybox/Trigger_1_VultoCorredor`, `Trigger_2_QuadrosFamilia`, `Trigger_3_SussurrosPorta` (all `BoxCollider`, enabled, inactive until Day 2). |
| `DoorInteractable` | **4** | `Porta_Quarto_Cian_Pivot` (`-86°`, `0.934m`), `Porta_Banheiro_Pivot` (`-86°`, `0.894m`), `Porta_Escritorio_Pivot` (`+86°`, `0.914m`), `Porta_Quarto_Pivot` (`+92°`, `0.914m`, locked). |
| `AnimatedContainerInteractable` | **18** | 9 `SlideDrawer`, 9 `SwingHinge` (including `Porta_Forno_Pivot` `68°` downward, `gaveta_margaret_trancada` permanently locked, `guarda_roupa_cian` ajar on Day 2). |
| Other Interactables | **68** | 64 `InspectableObject`, 1 `SafeBoxPuzzle`, 1 `FallingPictureFrame`, 1 `TVController`, 1 `SofaTVProxy` (4 compound colliders). |

### 2.2. Spawn Points, 2D Capsule Navigation Connectivity & Reachability Verification

We evaluated a full 2D walkable BFS grid (`0.05 m` resolution) across `Casa_Base` + `Quarto_Filhas` (with open door leaves modeled as solid obstacles) at both bare capsule radius (`r = 0.30 m`) and effective PhysX capsule + skin radius (`r = 0.33 m`, diameter `0.66 m`):

- **Full-House Connectivity (`r = 0.33 m`, doors open):** **ALL 9 rooms/zones are 100% mutually reachable** from `Spawn_Dia1` (`Banheiro` `3.58 m²`, `Quarto_Casal_Oeste` `1.28 m²`, `Quarto_Casal_Leste_Margaret` `0.51 m²`, `Corredor_Oeste` `5.62 m²`, `Corredor_Leste` `4.47 m²`, `Cozinha_Copa` `10.51 m²`, `Sala` `10.13 m²`, `Escritorio` `19.19 m²`, `Quarto_Filhas` `7.47 m²`).
- **All 68 Interactables Distance Reachability:** **68/68** have at least one reachable `r = 0.33 m` standing/crouching point within `maxInteractDistance - 0.50 m` (`3.25 m`, or `1.48 m` for `Fita_Cassete_D2`). **No hard-unreachable interactables exist.** *(However, standing LOS to `VHS_AnivMeninas94_Interagir` is obstructed up close by `Tampo_Rack` — see `PHYSICS-004`.)*
- **All 6 Spawn Points Grounding & Clearance:**

| Spawn Point | World Position | Floor Y | Nearest Solid Collider (Body `Y:0.15..1.80`) | Clearance vs `0.33 m` Capsule+Skin | Status |
|---|---|---:|---|---|---|
| `Spawn_Dia1` | `(-2.220, 0.020, 4.200)` | `0.000` | `0.526 m` (`Folha_Porta_Norte_Sul`) | `+0.196 m` margin | **PASS** |
| `Spawn_Dia2` | `(0.220, 0.020, -3.320)` | `0.000` | `0.500 m` (`Tampo_MesaCentro`) | `+0.170 m` margin | **PASS** |
| `Spawn_Dia3` | `(-0.840, 0.020, -4.600)` | `0.000` | `0.510 m` (`TV_Sala`) | `+0.180 m` margin | **PASS** |
| `Spawn_Sofa_Levantar` | `(-0.840, 0.020, -2.920)` | `0.000` | `0.390 m` (`Sofa_Sala`) | `+0.060 m` margin *(tight!)* | **PASS (Tight)** |
| `Spawn_Dia4_QuartoFilhas` | `(3.180, 0.020, 3.290)` | `0.000` | `0.500 m` (`Parede_Corredor_Filhas_1`) | `+0.170 m` margin (`X=3.18 <= 3.30`) | **PASS** |
| `Spawn_Sofa_Sentado` | `(-0.840, 0.020, -2.140)` | `0.000` | `0.000 m` (`Sofa_Sala` seat collider) | Intentional ONLY while `SetSofaCollisionEnabled(false)` & CC disabled | **CONDITIONAL PASS** |

### 2.3. Domain 07 Standardized Findings (§8 Format)

#### `PHYSICS-001` — Door & Container Collision Re-Enable Without Overlap Check & Unignored Sliding Drawers
- **ID:** `PHYSICS-001`
- **Title:** Doors and hinged containers re-enable player collision immediately upon settling without overlap verification; sliding drawers never ignore player collision
- **Domain:** Domain 07 — Physics & Interaction
- **Description:** `DoorInteractable.Update()` and `AnimatedContainerInteractable.Update()` (`SwingHinge`) call `Physics.IgnoreCollision(col, playerCC, true)` while animating to avoid pushing the player, then immediately call `Physics.IgnoreCollision(..., false)` on the exact frame the animation finishes — **without checking if the player's `CharacterController` capsule currently overlaps the door leaf or hinged panel**. Furthermore, `AnimatedContainerInteractable` only invokes `SetIgnorePlayerCollision(true)` for `ContainerMotionType.SwingHinge` (`L213`), never for `SlideDrawer`, allowing drawers (`0.24–0.35 m` extension) to translate directly into a closely standing player capsule.
- **Evidence:**
  - `Assets/Scripts/Interaction/DoorInteractable.cs:155–169, 223–259`: `SetIgnorePlayerCollision(false)` runs unconditionally as soon as `delta <= 0.05f`.
  - `Assets/Scripts/Interaction/AnimatedContainerInteractable.cs:211–236, 342–366`: `if (motionType == ContainerMotionType.SwingHinge) SetIgnorePlayerCollision(true);` omits `SlideDrawer`, and `else if (ignoringPlayerCollision) SetIgnorePlayerCollision(false);` performs zero overlap test.
- **Current vs Expected:** If a player triggers a door or cabinet/oven door while standing inside its closed or open footprint and stays still until it settles, PhysX instantaneously re-enables solid collision while the capsule intersects the door/panel, snagging or wedging the player until they re-interact. Expected: keep `IgnoreCollision(true)` active after settling until `Physics.ComputePenetration` (or capsule bounds separation) confirms the player has stepped clear of the leaf, and apply the same non-snagging clearance guard to `SlideDrawer` motion.
- **Root Cause:** Missing post-animation separation check before restoring `Physics.IgnoreCollision(..., false)`.
- **Impact & Priority:** **P1 (High)** — Classic first-person indoor horror soft-snag/clip hazard (especially in tight spaces like `Banheiro`, `Quarto_Casal` wardrobe, and `Porta_Forno_Pivot` in the kitchen). *(Classification: Confirmed active defect in code logic; needs PlayMode reproduction.)*
- **Confidence:** High.
- **Implementation Risk:** Low (small bounded polling check only while `ignoringPlayerCollision == true`).
- **Recommended Solution & Alternatives:**
  - *Recommended:* When `delta <= 0.05f` (or `!isAnimatingTransition`), only call `SetIgnorePlayerCollision(false)` once `!IsOverlappingPlayerCapsule()` (checked via `Physics.ComputePenetration` against `cachedPlayer.Controller` or padded world bounds check). Extend `SetIgnorePlayerCollision` to `SlideDrawer` containers during motion as well.
  - *Alternative:* Smoothly push the player capsule outward along the door/drawer normal using `CharacterController.Move` during animation (riskier in tight rooms like the bathroom).
- **Dependencies / Affected Systems:** `DoorInteractable.cs`, `AnimatedContainerInteractable.cs`, `PlayerController.cs`.
- **Implementation / Validation / Rollback:** Add overlap check before restoring collision -> add PlayMode test opening/closing a door and oven door while player stands inside the swing arc and verifying free movement. Rollback: revert script hunks.
- **Status:** Open (Audit Stage 1).

#### `PHYSICS-002` — Double-Scaled Kitchen Trash Bin Collider & Unstripped Pearl Earring `CapsuleCollider`s
- **ID:** `PHYSICS-002`
- **Title:** `Lixeira_Cozinha` `BoxCollider` is 4× undersized due to double-scaling; `Brinco_Perola_Margaret` leaves two primitive `CapsuleCollider`s in scene
- **Domain:** Domain 07 — Physics & Interaction
- **Description:** Direct YAML geometry extraction exposed two procedural collider authoring bugs in `Canal420PropDetailBuilders.cs`:
  1. `BuildKitchenPedalBin` sets `binCol.size = new Vector3(0.255f, 0.380f, 0.255f)` directly on `Corpo_Lixeira_Cozinha`, whose `localScale` is `(0.252, 0.182, 0.252)`. Unity multiplies `BoxCollider.size` by `localScale`, producing a tiny floating `0.064 × 0.069 × 0.064 m` world collider inside the `0.252 × 0.396 × 0.252 m` pedal bin — letting the player walk straight through it.
  2. `AddPearl` creates earring pins via `GameObject.CreatePrimitive(PrimitiveType.Cylinder)` without removing the default `CapsuleCollider`, leaving the **only two `CapsuleCollider`s in the entire scene** (`3–7 mm` wide) on decorative jewelry on Margaret's nightstand.
- **Evidence:**
  - `Assets/Scripts/Editor/Canal420PropDetailBuilders.cs:5717–5719` + `SampleScene.unity`: `Casa_Base/Greybox_Arquitetura_v53/Lixeira_Cozinha/Corpo_Lixeira_Cozinha` world collider size `(0.064, 0.069, 0.064)`.
  - `Assets/Scripts/Editor/Canal420PropDetailBuilders.cs:3319–3324` + `SampleScene.unity`: `Criado_Mudo_Margaret/Brinco_Perola_Margaret/Cylinder` (`AABB (0.281,0.567,5.902)..(0.284,0.570,5.911)`) & `(1)/Cylinder` (`(0.288,0.569,5.911)..(0.295,0.571,5.918)`).
- **Current vs Expected:** Kitchen trash bin has broken collision (walk-through) and tiny jewelry pins pollute the PhysX broadphase with 2 solid `CapsuleCollider`s. Expected: place `binCol` on the unit-scaled `bin` parent (`center = (0, 0.20, 0)`, `size = (0.26, 0.40, 0.26)`) and strip the `Collider` component from `pin` in `AddPearl`.
- **Root Cause:** Adding `BoxCollider` with world-meter dimensions onto a non-unit-scaled child primitive; raw `CreatePrimitive` bypassing `CreateDetailCylinder`'s collider removal.
- **Impact & Priority:** **P2 (Medium)** — Physical walk-through visual bug on a floor prop in the Kitchen plus unnecessary primitive collider debris. *(Classification: Confirmed active defect in both C# builder and serialized `SampleScene.unity`.)*
- **Confidence:** High (100% verified in builder code & `SampleScene.unity` YAML).
- **Implementation Risk:** Very Low (requires builder edit + scene rebuild + Umbra rebake per `AGENTS.md`).
- **Recommended Solution & Alternatives:** Move `BoxCollider` to `bin` container in `BuildKitchenPedalBin`; call `DestroyImmediate(pin.GetComponent<Collider>())` in `AddPearl` (or reuse `CreateDetailCylinder`). Add a validator check flagging non-interactable colliders `< 0.08 m`.
- **Dependencies / Affected Systems:** `Canal420PropDetailBuilders.cs`, `SampleScene.unity` rebuild.
- **Implementation / Validation / Rollback:** Fix builder -> rebuild scene -> run `ValidateAllBatch` + `AuditSceneGeometry` + `E`. Rollback: revert builder & scene.
- **Status:** Open (Audit Stage 1).

#### `PHYSICS-003` — `Porta_Quarto_Pivot` Open Swing (`92°`) Penetrates Adjacent Corridor Wall
- **ID:** `PHYSICS-003`
- **Title:** Daughters' room door (`Porta_Quarto_Pivot`) penetrates `Parede_Corredor_Filhas_1` by `9.1 cm × 4.7 cm` when opened to `92°`
- **Domain:** Domain 07 — Physics & Interaction
- **Description:** Whereas the other three interior doors (`Porta_Quarto_Cian_Pivot`, `Porta_Banheiro_Pivot`, `Porta_Escritorio_Pivot`) use `openAngle = ±86°` with zero wall intersection, `Porta_Quarto_Pivot` is configured with `openAngle = 92°`. At `92°`, its `Folha_Porta` collider (`X[2.589, 3.525], Z[4.053, 4.201]`) intersects `Parede_Corredor_Filhas_1` (`X[2.520, 2.680], Z[1.520, 4.100]`) by `0.091 m × 0.047 m` across the full `2.09 m` door height.
- **Evidence:** `SampleScene.unity` (`Casa_Base/Porta_Quarto_Pivot`: `openAngle: 92`, pivot `(2.600, 0.000, 4.143)`, `Folha_Porta` open AABB vs `Parede_Corredor_Filhas_1` AABB).
- **Current vs Expected:** Open door leaf clips into the drywall/casing on the south side of the Daughters' Room doorway on Day 3. Expected: `openAngle = 86°` (matching the other 3 doors and clearing `Parede_Corredor_Filhas_1`).
- **Root Cause:** `openAngle` set past `90°` on a hinge pivot centered inside the wall plane (`X = 2.600`).
- **Impact & Priority:** **P2 (Medium)** — Visible hinge-side wall clipping during the pivotal Day 3 entry into `Quarto_Filhas`. *(Classification: Confirmed active geometric defect.)*
- **Confidence:** High (mathematically proven from scene YAML TRS matrices).
- **Implementation Risk:** Very Low (verify `86°` leaves full doorway passage clear — at `86°`, leaf sits along `Z≈4.14..4.25` leaving `~0.85 m` clear opening vs `0.66 m` player diameter, and stays outside the `X:[3.08, 4.78], Z:[2.15, 4.48]` climax clear zone? Wait: at `86°`, the tip extends to `X ≈ 3.51, Z ≈ 4.21`, which enters the climax clear zone *only when open*, whereas the door slams shut to `0°` before Margaret spawns! Still verify in `Canal420LightingTests` / `P7`!).
- **Recommended Solution & Alternatives:** Clamp `Porta_Quarto_Pivot.openAngle` to `86°` (or `88°`) in `Canal420GreyboxBuilder.cs` after checking zero overlap with `Parede_Corredor_Filhas_1` and doorway stop alignment.
- **Dependencies / Affected Systems:** `Canal420GreyboxBuilder.cs`, `SampleScene.unity`, `Porta_Quarto_Pivot`, `Quarto_Filhas` entry.
- **Implementation / Validation / Rollback:** Update `openAngle` -> rebuild -> verify `AuditSceneGeometry`, `E`, `P3`, `P7`. Rollback: restore `92f`.
- **Status:** Open (Audit Stage 1).

#### `PHYSICS-004` — Standing LOS Obstruction on Recessed `Rack_TV` VHS Tape & Close-Proximity Aim-Assist Crowding
- **ID:** `PHYSICS-004`
- **Title:** Standing players close to `Rack_TV` have line-of-sight to `VHS_AnivMeninas94_Interagir` blocked by `Tampo_Rack`, and closely spaced items compete under `0.24 m` spherecast assist
- **Domain:** Domain 07 — Physics & Interaction
- **Description:** Analytical ray-AABB line-of-sight testing against `SampleScene.unity` shows:
  1. The three VHS interactables inside `Rack_TV` (`VHS_Natal93_Interagir`, `VHS_AnivMeninas94_Interagir`, `VHS_NaoApagar94_Interagir`) are only `3.5 cm` tall (`Y:[0.075, 0.110]`). `VHS_AnivMeninas94_Interagir` (`X[-1.20,-1.00], Z[-5.61,-5.49]`) sits `2 cm` directly behind `VHS_Natal93_Interagir` (`X[-1.21,-1.01], Z[-5.46,-5.34]`) beneath `Tampo_Rack` (`Y[0.530, 0.560], Z[-5.76,-5.22]`). From a natural standing position in front of the rack (`Z = -4.60, Y = 1.65`), a ray to `VHS_AnivMeninas94_Interagir` is **blocked by `Tampo_Rack`** (`t = 1.279 m < 1.807 m`). Reaching it requires either crouching (`Y = 0.96`) or backing up to `Z >= -4.00` (where `Mesa_Centro` sits directly behind the player at `Z[-4.06, -3.48]`).
  2. On Day 3's coffee table, `Capsulas_Estimulante_Dia3` (`X[-0.72,-0.54]`) and `Frasco_Estimulante_Dia3` (`X[-0.92,-0.73]`) have only a `1 cm` gap, while `InteractionSystem.assistSphereRadius = 0.24 m` (`48 cm` diameter sweep!). Similarly, `Calendario_Dia3_Interagir` and `Calendario_FolhaAnterior_Interagir` have only a `3 cm` vertical gap.
- **Evidence:** `SampleScene.unity` `Rack_TV` colliders & `Props_Dia3` colliders; `Assets/Scripts/Interaction/InteractionSystem.cs:342–461` (`assistSphereRadius = 0.24f`, `IsBlockedByWallOrObstacle` testing `center`, `closestInward`, `upperSample`).
- **Current vs Expected:** Direct raycast prioritizes the closest hit, so pixel-accurate aiming works when unobstructed, but standing close to `Rack_TV` blocks `VHS_AnivMeninas94_Interagir` entirely unless the player discovers crouching (`Ctrl/C`), and slight misses near closely spaced props can snap to the neighboring item via the `0.24 m` spherecast. Expected: comfortable standing/crouching targetability for all Rack_TV tapes without hidden crouch dependency (or slight forward/staggered offset of `VHS_AnivMeninas94_Interagir` + modest `6–7 cm` collider height while maintaining `> 1 mm` non-overlap invariant).
- **Root Cause:** Physically tiny (`3.5 cm`) colliders placed deep under an overhanging shelf (`Tampo_Rack`), coupled with a wide `0.24 m` aim-assist sphere radius.
- **Impact & Priority:** **P2 (Medium)** — UX friction when inspecting optional VHS lore and picking up Day 3 stimulant capsules vs reading the bottle label. *(Classification: Confirmed geometrically via exact ray-AABB simulation; subjective playfeel to verify in live PlayMode.)*
- **Confidence:** High.
- **Implementation Risk:** Low-Medium (must preserve the §12 `Rack_TV` 5-volume zero-overlap invariant `> 0.001 m`).
- **Recommended Solution & Alternatives:** Slightly stagger `VHS_AnivMeninas94_Interagir` laterally (`+X` or `-X` clear of `VHS_Natal93`) and pull forward `~5–6 cm` (or increase collider height slightly to `0.06 m` within shelf clearance); consider reducing `assistSphereRadius` from `0.24 m` to `0.14–0.16 m` (and prioritizing direct raycast hits cleanly, which already runs first).
- **Dependencies / Affected Systems:** `Canal420GreyboxBuilder.cs`, `InteractionSystem.cs`, `AuditM4InteractiveBoundsAndClearance`.
- **Implementation / Validation / Rollback:** Adjust VHS placement/dimensions -> rebuild -> run `AuditSceneGeometry` (5-volume non-overlap check) + manual standing & crouching interaction check. Rollback: revert coordinates.
- **Status:** Open (Audit Stage 1).

#### `PHYSICS-005` — Oversized Solid Non-Trigger `*_Interagir` Proxies & Tight Room Choke Margins
- **ID:** `PHYSICS-005`
- **Title:** Solid non-trigger `*_Interagir` volumes protrude past visual furniture bounds, creating invisible collision buffers and tightening room margins
- **Domain:** Domain 07 — Physics & Interaction
- **Description:** Because `InteractionSystem` passes `QueryTriggerInteraction.Ignore` (`L347, L405`), every `*_Interagir` interaction volume is built as a **solid non-trigger `BoxCollider`** (`m_IsTrigger: 0`). Several proxies extend substantially past the underlying furniture geometry, physically blocking the `CharacterController` in empty air:
  - `Mesa_Jantar_Interagir` (`X[-5.40,-4.08] Z[-3.55,-2.35]`) extends `14–17 cm` beyond `Tampo_Jantar` (`X[-5.26,-4.22] Z[-3.38,-2.52]`) on all four sides (`Y[0.00, 1.00]`).
  - `Geladeira_Bilhetes_Interagir` (`Z[-5.20,-4.98]`) protrudes `23 cm` into the kitchen walkway in front of `Corpo_Geladeira` (`Z[-5.81,-5.21]`).
  - `Cabideiro_Interagir` (`X[-5.83,-5.37] Z[1.60,2.06]`) sits within `7 mm` of `Porta_Banheiro_Pivot` (`X = -5.377, Z = 2.100`).
  - Tightest navigable choke points verified at `r = 0.33 m` (`0.66 m` diameter): Margaret's corner in `Quarto_Casal` between `Cama_Casal_Cian` (`X = -0.10, Z = 3.82`) and `Cadeira_Valet_Quarto` (`X = 0.48, Z = 3.41`) has a diagonal gap of `~0.71 m` (**only `5 cm` clearance**), and `Spawn_Sofa_Levantar` (`-0.84, 0.02, -2.92`) has **only `6 cm` margin** (`0.390 m` vs `0.330 m`) to `Sofa_Sala`.
- **Evidence:** `SampleScene.unity` collider AABBs extracted in §2.1–2.2; `InteractionSystem.cs:347,405`.
- **Current vs Expected:** Walking around the dining table or past the refrigerator bumps into invisible air margins; squeezing past the valet chair to Margaret's nightstand feels tight. Expected: interaction-only proxy volumes should live on a dedicated `InteractableProxy` layer that **does not collide with the `Player` layer** in `DynamicsManager.m_LayerCollisionMatrix` (while still being raycast by `InteractionSystem`!), OR be fitted tightly to visual geometry.
- **Root Cause:** All 5,414 GameObjects share Layer `0` (`Default`) with an all-1s `m_LayerCollisionMatrix`, forcing interaction hitboxes to double as physical player blockers.
- **Impact & Priority:** **P2 (Medium)** — Tactile movement polish issue (invisible bump walls around dining table/fridge) and tight navigation around `Cadeira_Valet_Quarto`. *(Classification: Confirmed geometric fact from `SampleScene.unity` YAML.)*
- **Confidence:** High.
- **Implementation Risk:** Low-Medium (creating a `Player` + `InteractableProxy` layer pair in `TagManager` & `DynamicsManager` cleanly decouples physical movement collision from generous interaction hitboxes without shrinking interaction targetability!).
- **Recommended Solution & Alternatives:**
  - *Recommended (Cleanest):* Assign `Player` to a dedicated layer (e.g., Layer 6) and generous `*_Interagir` proxy-only volumes (that already sit over furniture colliders like `Mesa_Jantar_Interagir`, `Geladeira_Bilhetes_Interagir`) to an `InteractableProxy` layer (Layer 7) disabled against `Player` in `m_LayerCollisionMatrix`, while included in `InteractionSystem.interactableLayers`. Nudge `Cadeira_Valet_Quarto` `+8–10 cm` south/east if art allows.
  - *Alternative:* Tighten `Mesa_Jantar_Interagir` and `Geladeira_Bilhetes_Interagir` extents to match visual bounds (reduces aim target tolerance slightly).
- **Dependencies / Affected Systems:** `TagManager.asset`, `DynamicsManager.asset`, `Canal420GreyboxBuilder.cs`, `InteractionSystem.cs`, `AuditM4InteractiveBoundsAndClearance` (keep `Fogao_Interagir`/`Estante_Sala_Interagir`/`Rack_TV` invariants intact).
- **Implementation / Validation / Rollback:** Configure layers -> rebuild -> run `ValidateAllBatch`, `AuditSceneGeometry`, `E`, `P3`, and manual walk-around test of Dining Table, Fridge, and Master Bedroom. Rollback: reset layers to `Default`.
- **Status:** Open (Audit Stage 1).

#### `PHYSICS-006` — Missing `Physics.SyncTransforms()` on Animated Door & Container Motion (`m_AutoSyncTransforms: 0`)
- **ID:** `PHYSICS-006`
- **Title:** `DoorInteractable` and `AnimatedContainerInteractable` mutate collider transforms in `Update()` without `Physics.SyncTransforms()` while `m_AutoSyncTransforms = 0`
- **Domain:** Domain 07 — Physics & Interaction
- **Description:** `ProjectSettings/DynamicsManager.asset` has `m_AutoSyncTransforms: 0` (Unity 6 standard for performance). While `PlayerController.TeleportTo()`, `FallingPictureFrame`, `PsychologicalHorrorDirector`, and `DayManager` correctly invoke `Physics.SyncTransforms()` after programmatic moves, `DoorInteractable.Update()` (`L220`), `DoorInteractable.ConfigureLockState()`/`SlamShutAndLock()`, and `AnimatedContainerInteractable.ApplyPose()` (`L283–318`, including `SyncDynamicItemTransforms()` moving drawer pickups) do **not** call `Physics.SyncTransforms()`.
- **Evidence:** `ProjectSettings/DynamicsManager.asset:22` (`m_AutoSyncTransforms: 0`); `DoorInteractable.cs:148, 220`; `AnimatedContainerInteractable.cs:283, 290, 300, 318`.
- **Current vs Expected:** On frames where `Update()` runs before `FixedUpdate()` (e.g., 120+ Hz displays on Apple Silicon where 2–3 render frames execute per 50 Hz `FixedUpdate`), `InteractionSystem.Update()` raycasts and `Canal420AudioManager.SnapOcclusionImmediate()` query stale PhysX broadphase poses up to `20 ms` behind the rendered door/drawer/item transform. Expected: call `Physics.SyncTransforms()` on instant state snaps (`ConfigureLockState`, `SlamShutAndLock`, `ResetForDay`) and when an animated container finishes opening (`IsContentsAccessible` transitions to `true`) or settles.
- **Root Cause:** Omission of explicit transform sync after migrating to `m_AutoSyncTransforms: 0`.
- **Impact & Priority:** **P2 (Medium)** — Causes momentary raycast/hitbox lag when grabbing fast-opening drawer items on high-refresh monitors and stale occlusion raycasts if a door is forced closed without a subsequent player teleport. *(Classification: Confirmed static behavior.)*
- **Confidence:** High.
- **Implementation Risk:** Low (calling `Physics.SyncTransforms()` on state transitions/completion rather than every frame avoids broadphase rebuild overhead).
- **Recommended Solution & Alternatives:** Call `Physics.SyncTransforms()` at the end of `DayManager.ApplyDaySetupImmediate()` right before `audioManager.SnapOcclusionImmediate()` (`L2928`), on `DoorInteractable` instant close/slam/settle, and on `AnimatedContainerInteractable` settle / `IsContentsAccessible` flip. Keep `m_AutoSyncTransforms: 0` globally!
- **Dependencies / Affected Systems:** `DoorInteractable.cs`, `AnimatedContainerInteractable.cs`, `DayManager.cs`, `Canal420AudioManager.cs`.
- **Implementation / Validation / Rollback:** Add targeted `Physics.SyncTransforms()` calls -> run `P2`, `P3`, `P7`. Rollback: remove calls.
- **Status:** Open (Audit Stage 1).

#### `PHYSICS-007` — Unnamed Runtime Layers 30 & 31, All-Enabled Collision Matrix, `m_QueriesHitTriggers: 1`, and `~0` Raycast Masks
- **ID:** `PHYSICS-007`
- **Title:** Layers 30 & 31 are unnamed in `TagManager.asset`, all 32×32 collision pairs are enabled, `m_QueriesHitTriggers` is `1`, and physics queries use `~0`
- **Domain:** Domain 07 — Physics & Interaction (cross-domain with Domains 03 & 08)
- **Description:** `ProjectSettings/TagManager.asset` defines zero custom layers (slots 6–31 blank), even though `AtmosphericParticlesController` assigns volumetric cones to Layer `30` (`ReflectionMask` excludes `30` & `31`) and `InventoryInspectorUI` assigns its 3D preview rig to Layer `31`. Meanwhile, `DynamicsManager.asset` enables all `32×32` collision pairs (`m_LayerCollisionMatrix` = all `f`), sets `m_QueriesHitTriggers: 1`, and 6 runtime systems (`InteractionSystem` serialized `m_Bits: 4294967295`, `Canal420AudioManager`, `PlayerController`, `PsychologicalHorrorDirector`, `WatcherHallucination`, `TVController`) pass `~0` as the layer mask (meaning even `Ignore Raycast` Layer `2` and Layers `30`/`31` would be queried if any collider existed on them). *(Note: All 13 runtime physics casts currently pass explicit `QueryTriggerInteraction.Ignore`, mitigating `m_QueriesHitTriggers: 1` today, though it remains a trap for future scripts.)*
- **Evidence:** `ProjectSettings/TagManager.asset:7–39`; `ProjectSettings/DynamicsManager.asset:15,20`; `SampleScene.unity` (`InteractionSystem.interactableLayers.m_Bits: 4294967295`); `Canal420AudioManager.cs:2257`, `PlayerController.cs:391,774`, `PsychologicalHorrorDirector.cs:830`, `WatcherHallucination.cs:258`, `TVController.cs:248`.
- **Current vs Expected:** Lack of semantic physics layers prevents isolating walls/doors (for audio occlusion & interaction LOS), player vs interaction proxies, and runtime preview/volume layers. Expected: name Layer `30` (`VolumetricFX`) and Layer `31` (`InventoryPreview3D`), introduce semantic physics layers (`Player`, `InteractableProxy`, `AcousticOccluder`), prune `m_LayerCollisionMatrix`, and set `m_QueriesHitTriggers: 0` (explicitly passing `Collide` only if any future query wants triggers).
- **Root Cause:** Graybox prototype kept all objects on `Default` Layer `0` and relied on runtime `gameObject.name.StartsWith(...)` filtering instead of Unity physics layers.
- **Impact & Priority:** **P2 (Medium)** — Root enabler for fixing `PERF-CPU-001` (string-free wall checks), `PHYSICS-005` (non-blocking proxies), and `AUDIO-001` (overflow-proof acoustic occlusion raycasts).
- **Confidence:** High.
- **Implementation Risk:** Low-Medium (must update `Canal420GreyboxBuilder`, `InteractionSystem`, `Canal420AudioManager`, and `Canal420LightingTests` masks synchronously).
- **Recommended Solution & Alternatives:** Name Layers 30/31 immediately (zero risk); in Stage 2 physics pass, add semantic layers (`Player`, `InteractableProxy`, `WallDoorOccluder`), disable `Player <-> InteractableProxy` and `VolumetricFX`/`InventoryPreview3D` collision bits in `DynamicsManager`, and switch `m_QueriesHitTriggers` to `0` after confirming zero implicit trigger-hitting casts exist (all 13 verified explicit `Ignore`).
- **Dependencies / Affected Systems:** `TagManager.asset`, `DynamicsManager.asset`, `InteractionSystem`, `Canal420AudioManager`, `PlayerController`, `FlashlightController`, `Canal420GreyboxBuilder`.
- **Implementation / Validation / Rollback:** Apply settings + masks -> run `ValidateAllBatch`, `AuditSceneGeometry`, `E`, `P1`–`P7`. Rollback: restore asset files.
- **Status:** Open (Audit Stage 1).

#### `PHYSICS-008` — Scene Validator Spatial Coverage Blind Spots & `Maximum Allowed Timestep` Hitch Bound
- **ID:** `PHYSICS-008`
- **Title:** `AuditWalkwayAndSpawnClearance` omits `Spawn_Sofa_Levantar` and real capsule clearance checks; `TimeManager` allows up to 16.7 FixedUpdates per hitch
- **Domain:** Domain 07 — Physics & Interaction (cross-domain with Domain 10 QA)
- **Description:** `Canal420SceneValidator.AuditWalkwayAndSpawnClearance()` (`L2140–2181`) only checks whether 5 of the 6 spawns (omitting `Spawn_Sofa_Levantar`) fall inside the `13.20 × 2.88 × 12.20 m` house bounding box — it does **not** test capsule clearance (`r = 0.33 m`) against furniture/walls, doorway passability, or door open-swing wall collisions (`PHYSICS-003`), nor does it catch undersized double-scaled colliders (`PHYSICS-002`). Separately, `AuditM4InteractiveBoundsAndClearance()` (`L1211–1245`) only scans `quartoFilhas` (not `Casa_Base` or `Props_Dia3`) for the climax clear zone. Finally, `ProjectSettings/TimeManager.asset` keeps the default `Maximum Allowed Timestep: 0.33333334` (`16.7×` `Fixed Timestep: 0.02`), which can induce a physics-step burst after a shader-compile or loading hitch.
- **Evidence:** `Assets/Scripts/Editor/Canal420SceneValidator.cs:1211–1245, 2140–2181`; `ProjectSettings/TimeManager.asset:6–7`.
- **Current vs Expected:** Validators pass `0E/0W` even with `PHYSICS-002` and `PHYSICS-003` present. Expected: expand `Canal420SceneValidator` to check all 6 spawns' `0.33 m` solid clearance (with explicit exception for `Spawn_Sofa_Sentado`), open-door swing intersections, climax zone across all roots, and zero stray `CapsuleCollider`s; tighten `Maximum Allowed Timestep` to `0.10` (5 substeps max).
- **Root Cause:** Validator grew incrementally around past specific regressions without a general geometric clearance pass; `TimeManager.asset` kept Unity project-template defaults.
- **Impact & Priority:** **P3 (Low)** — Prevents future layout regressions across a 12-day expansion and smooths hitch recovery.
- **Confidence:** High.
- **Implementation Risk:** Very Low.
- **Recommended Solution & Alternatives:** Add the 4 spatial assertions to `Canal420SceneValidator.cs` and reduce `Maximum Allowed Timestep` from `0.33333334` to `0.10`.
- **Dependencies / Affected Systems:** `Canal420SceneValidator.cs`, `ProjectSettings/TimeManager.asset`.
- **Implementation / Validation / Rollback:** Add checks -> run `ValidateAllBatch` + `AuditSceneGeometry`. Rollback: revert file edits.
- **Status:** Open (Audit Stage 1).

---

## 3. Domain 08 — Audio Systems Audit

> **CRITICAL PRESERVATION CONSTRAINT:** Per developer directive (`ADR-005`), the restored original audio clips and artistic sound identity MUST be preserved 100%. Every finding and recommendation below targets **runtime efficiency, deterministic reliability, hardware sample-rate invariance, and QA coverage** without modifying, remastering, or replacing any audio asset.

### 3.1. Complete 76-Clip Asset & Importer Inventory (`Assets/Audio/`)

- **Asset Counts:** **76** audio files total (`60 .wav`, `16 .mp3`) across 4 folders: `Foley/` (`44`), `Footsteps/` (`22`: 9 wood, 9 tile, 4 heavy), `Ambience/` (`7`), `Voice/` (`3`).
- **Integrity & References:** **76/76** `.meta` files have `preloadAudioData: 1` (**§12 PASS**); **76/76** clips are serialized via GUID in `SampleScene.unity` (**0** unused/orphaned audio assets); **0** exact SHA-256 duplicate binaries; **0** `.mixer` (`AudioMixer`) assets.
- **Importer Breakdown:**
  - `loadType`: `73` `DecompressOnLoad`, `3` `CompressedInMemory` (`house_room_tone.mp3` 59.69s, `tv_static_normal.mp3` 15.05s, `tv_420_hypnotic.mp3` 3.12s), `0` `Streaming`.
  - `compressionFormat`: `70` `Vorbis` (all at `quality: 1.0`), `6` `PCM` (`ballast_buzz_loop.wav`, `fridge_hum_loop.wav`, `clock_tick_quartz.wav`, `heavy_door_slam_trap.wav`, `tinnitus_ring.wav`, `visceral_sub_shock.wav`).
  - `forceToMono`: `5` enabled (`tv_420_hypnotic.mp3`, `tv_static_normal.mp3`, `door_close.mp3`, `door_open.mp3`, `frame_crash.mp3`), `71` disabled (`8` stereo clips remain stereo: `house_room_tone.mp3`, `day4_melancholic_bed.wav`, `margaret_jumpscare.mp3`, `answering_machine_empty.mp3`, `answering_machine_play.mp3`, `keypad_beep.mp3`, `keypad_error.mp3`, `paper_close.mp3`).
  - `loadInBackground`: `0/76` (`100%` synchronous load).
  - Source Sample Rates: `64` @ `44,100 Hz`, `11` @ `48,000 Hz`, `1` @ `24,000 Hz` (`keypad_error.mp3`).
- **Memory Budget (Static Estimate vs Live Unity Measurement):**
  - On-disk total: **`10.22 MB`**.
  - `DecompressOnLoad` decoded 16-bit PCM RAM (`73` clips): **`9.69 MB`** (`10.04 MB` saved by keeping `house_room_tone.mp3` as `CompressedInMemory`!).
  - `CompressedInMemory` (`3` clips): ~`1.14–2.43 MB` in RAM.
  - **Cross-Verified Live Measurement (`@unityqa` `#17`, Unity `6000.5.0f1`):** Loaded project `AudioClip` runtime memory = **`10.83 MB`** (exact match with `9.69 MB` PCM16 + ~`1.14 MB` compressed Vorbis in memory!).
  - **Runtime-Created Procedural & Trimmed Clips (`Canal420AudioManager.Awake()`):** **18/22** footsteps (`step_tile_01..09`, `step_wood_01..09`, each with `22.0–37.4 ms` leading silence) are cloned into float32 `_Tight` clips (`+1.01 MB`), plus **9** synthesized float32 clips (`Dread_Proximity_Loop` `4.0 s` = `0.71 MB` + 8 foleys totaling `3.79 s` = `0.67 MB`) = **`+2.38 MB`** runtime RAM (tracked and destroyed cleanly in `OnDestroy()`). Total active audio RAM ≈ **`13.21 MB`** — very lean for desktop PC/macOS.

### 3.2. Runtime Engine Architecture (`Canal420AudioManager.cs` & `Canal420MasterLimiter`)

- **Voice & Component Topology:** Dynamically creates **36 `AudioSource`s** (`4` `foley2DPool`, `1` `uiMenuSource` [`ignoreListenerPause = true`], `1` `speechBlipSource`, `2` `footstepSourceA/B`, `1` `roomToneSource`, `1` `dreadProximitySource`, `3` `binauralPool`, `12` `foley3DPool`, `4` `rainWindowSources`, `1` `exteriorFloorSource` [580 Hz LPF], `1` `fridgeHumSource`, `1` `ballastBuzzSource`, `1` `clockTickSource`, `1` `tapeLoopSource`, `1` `day4BedSource`, `1` `tvSpatialSource`), **22 `AudioLowPassFilter`s** (21 occlusion slots + 1 exterior rain LPF), **1 `AudioReverbZone`** (7 room profiles: `Banheiro`, `Cozinha`, `Corredor`, `Escritorio`, `QuartoFilhas`, `QuartoCasal`, `Sala`), and **1 `Canal420MasterLimiter`** (`OnAudioFilterRead` attached to `Main Camera`'s `AudioListener`). Peak simultaneous playing voices ≈ **15–20** vs `AudioManager.m_RealVoiceCount = 32` (**safe headroom**).
- **Evidence Distinction:**
  - *Source / Importer Inspection:* 100% of this section is verified from C#, YAML, `.meta`, and binary headers.
  - *Listening Evidence:* **None performed** (headless text audit; zero subjective timbre/mix judgments made; original soundscape preserved 100%).
  - *Measured DSP Cost:* **Not yet measured** via live `Audio.DSPLoad` profiler counter. Analytical estimate for `Canal420MasterLimiter.ProcessBuffer()`: at `48 kHz` stereo (`m_DSPBufferSize = 1024`), executes `~46.875` callbacks/sec × `1,024` stereo frames (zero GC, ~15 float ops/sample + 1 `Mathf.Log10`/block ≈ `< 0.1%` single-core CPU, plus Unity's managed `float[]` marshal overhead).

### 3.3. Domain 08 Standardized Findings (§8 Format)

#### `AUDIO-001` — Acoustic Occlusion `RaycastNonAlloc(48)` Uses `~0` Mask Across All 289 Colliders (Buffer Overflow / Dropped Wall Risk)
- **ID:** `AUDIO-001`
- **Title:** `ComputeOcclusionWeight` queries `~0` into a 48-hit unsorted buffer, risking dropped wall/door occlusion hits and wasting raycast tests on non-occluding props
- **Domain:** Domain 08 — Audio Systems (cross-domain with Domains 03 & 07)
- **Description:** `Canal420AudioManager.ComputeOcclusionWeight()` runs `Physics.RaycastNonAlloc(listenerPos, dir, occlusionHitBuffer, rayDist, ~0, QueryTriggerInteraction.Ignore)` every `0.10 s` for every playing 3D occlusion slot (up to 21 slots). Because `occlusionHitBuffer` has length `48` and the mask is `~0`, a long diagonal ray across furnished rooms intersects furniture, drawers, interactable proxies, shelves, and beds (`cls == 0`) alongside structural walls (`cls == 1`) and doors (`cls == 2`). In PhysX, `RaycastNonAlloc` returns hits in **arbitrary (unsorted) order** when capped at buffer capacity — if >48 non-occluding colliders intersect a ray (especially as future 12-day rooms/props grow), a wall or closed door hit can be silently dropped, causing audio to bleed unoccluded through solid walls!
- **Evidence:** `Assets/Scripts/Audio/Canal420AudioManager.cs:314, 787–791, 2182–2217, 2247–2285` (`occlusionHitBuffer = new RaycastHit[48]`, mask `~0`, name-based `GetOrClassifyCollider` caching `Parede_*`, `Teto_Residencia`, `Piso_*`, `Base1`, `DoorInteractable`).
- **Current vs Expected:** Currently works across the 289-collider graybox with moderate margin, but wastes physics ray intersections on ~220 non-occluding furniture/proxy colliders and risks silent occlusion drops as prop density increases. Expected: assign walls/floors/ceilings/doors to a dedicated `AcousticOccluder` physics layer (or compound layer mask) so `ComputeOcclusionWeight` tests ONLY the `~68` structural + door colliders (zero chance of 48-hit overflow, ~4× fewer raycast intersections, and **100% identical auditory occlusion behavior**!).
- **Root Cause:** Reliance on Layer `0` (`Default`) for all scene colliders and post-hit `gameObject.name` classification.
- **Impact & Priority:** **P1 (High)** — Reliability safeguard for the 12-day expansion and immediate physics/CPU efficiency gain with **zero change to the restored audio soundscape**.
- **Confidence:** High.
- **Implementation Risk:** Low (coupled cleanly with `PHYSICS-007` layer assignment; preserve exact `ComputeOcclusionWeight` weights `1.0` for walls / doors `< 8°`, `0.45` for doors `< 35°`).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Assign structural walls/ceilings/floors and door leaves to dedicated layer(s) (`PHYSICS-007`) and pass that exact mask to `Physics.RaycastNonAlloc` in `ComputeOcclusionWeight()`.
  - *Alternative:* Keep `~0` mask and add a warning/fallback if `hitCount == occlusionHitBuffer.Length` (reactive mitigation only; doesn't eliminate wasted ray intersections).
- **Dependencies / Affected Systems:** `Canal420AudioManager.cs`, `TagManager.asset`, `Canal420GreyboxBuilder.cs`.
- **Implementation / Validation / Rollback:** Apply layer mask -> compare `ComputeOcclusionWeight()` before/after across all 9 rooms and open/closed doors (assert exact numerical equivalence to `0.0001f`) + run `P2`. Rollback: restore `~0` mask.
- **Status:** Open (Audit Stage 1).

#### `AUDIO-002` — Continuous Per-Frame FMOD Reverb/LPF Churn & Permanently Playing Silent `dreadProximitySource`
- **ID:** `AUDIO-002`
- **Title:** `AudioReverbZone` (13 properties) and active `AudioLowPassFilter`s update every frame when converged; `dreadProximitySource` plays continuously at volume `0`
- **Domain:** Domain 08 — Audio Systems (cross-domain with Domain 03)
- **Description:**
  1. `UpdateRoomAcoustics()` (`L2396–2431`) re-applies all 13 `AudioReverbZone` properties + `reverbPreset = User` every frame even when the player remains in one room and interpolation has converged.
  2. `SmoothOcclusionSlots()` (`L2352–2370`) evaluates `Mathf.Exp`/`Mathf.Log` and writes `slot.LowPass.cutoffFrequency` every frame for every playing source (rain windows, fridge, TV, etc.) even when `CurrentCutoffHz == TargetCutoffHz`.
  3. `SetupCoreAudioSources()` (`L526–530`) starts `dreadProximitySource.Play()` unconditionally at `volume = 0f` and never calls `Stop()` when `targetDreadWeight == 0f` (which is most of Day 1, Main Menu, and calm exploration), holding 1 FMOD voice permanently active while silent.
- **Evidence:** `Assets/Scripts/Audio/Canal420AudioManager.cs:526–530, 809–816, 2352–2370, 2396–2431`.
- **Current vs Expected:** Avoidable main-thread/FMOD DSP parameter updates every frame and 1 permanently occupied silent voice. Expected: skip `ApplyReverbProfileToZone` and `LowPass.cutoffFrequency` writes once converged within epsilon, and pause/stop `dreadProximitySource` when `volume <= 0.0001f && targetDreadWeight <= 0.0001f` (starting it seamlessly when `targetDreadWeight > 0.001f`), producing **100% bit-identical audible output**.
- **Root Cause:** Continuous smoothing loops without settled-state early-outs; always-on loop convenience for `dreadProximitySource`.
- **Impact & Priority:** **P2 (Medium)** — Reduces steady FMOD bridge overhead and frees 1 real voice during normal play with zero auditory difference.
- **Confidence:** High.
- **Implementation Risk:** Very Low (ensure `dreadProximitySource.Play()` triggers cleanly whenever `targetDreadWeight > 0.001f` with no click, since it ramps from `volume = 0f`).
- **Recommended Solution & Alternatives:** Add convergence guards in `UpdateRoomAcoustics` & `SmoothOcclusionSlots` (`PERF-CPU-005`) and start/stop `dreadProximitySource` on `volume == 0` hysteresis.
- **Dependencies / Affected Systems:** `Canal420AudioManager.cs`, `P2` audio PlayMode test.
- **Implementation / Validation / Rollback:** Add guards -> run `E` (`M2`) + `P2`. Rollback: trivial revert.
- **Status:** Open (Audit Stage 1).

#### `AUDIO-003` — `Canal420MasterLimiter` Hardcoded Per-Sample Attack/Release Coefficients Depend on Host DAC Sample Rate
- **ID:** `AUDIO-003`
- **Title:** `Canal420MasterLimiter` envelope timing shifts on non-48 kHz user audio interfaces because `attackCoeff`/`releaseCoeff` are sample-rate-invariant constants
- **Domain:** Domain 08 — Audio Systems
- **Description:** `ProjectSettings/AudioManager.asset` configures `m_SampleRate: 0` (follow host OS/DAC sample rate: commonly `44.1 kHz`, `48 kHz`, `96 kHz`, or `192 kHz` on Windows/macOS USB DACs). Inside `Canal420MasterLimiter.ProcessBuffer()` (`L123–124`), `const float attackCoeff = 0.03f;` and `const float releaseCoeff = 0.0004f;` are applied per sample frame without normalizing by `AudioSettings.outputSampleRate`. At `48 kHz`, `0.03` ≈ `0.69 ms` attack and `0.0004` ≈ `52 ms` release; on a `96 kHz` DAC they run **2× faster** (`0.35 ms` / `26 ms`), and on `192 kHz` **4× faster**, altering limiting envelope character across player hardware. *(Positive verification: `ProcessBuffer` IS 100% zero-GC, thread-safe via `volatile` telemetry fields, and sanitizes `NaN`/`Infinity` via `float.IsFinite`!)*
- **Evidence:** `ProjectSettings/AudioManager.asset:11` (`m_SampleRate: 0`); `Assets/Scripts/Audio/Canal420AudioManager.cs:102–182` (`Canal420MasterLimiter.ProcessBuffer`).
- **Current vs Expected:** Envelope speed drifts linearly with user hardware sample rate. Expected: compute `attackCoeff = 1f - Mathf.Exp(-1f / (attackSec * sr))` and `releaseCoeff = 1f - Mathf.Exp(-1f / (releaseSec * sr))` calibrated to match the exact current `48 kHz` (`0.03f` / `0.0004f`) behavior on `48 kHz` while staying consistent on `44.1 / 96 / 192 kHz` interfaces!
- **Root Cause:** Constant per-sample filter coefficients written assuming a fixed ~44.1/48 kHz sample rate.
- **Impact & Priority:** **P2 (Medium)** — Prevents pumping/distortion artifacts on high-sample-rate Windows/macOS audio interfaces while preserving exact `48 kHz` sound.
- **Confidence:** High.
- **Implementation Risk:** Very Low (read `AudioSettings.outputSampleRate` on `Awake` and `AudioSettings.OnAudioConfigurationChanged` into `volatile float` coefficients — zero DSP-thread API calls!).
- **Recommended Solution & Alternatives:** Precompute sample-rate-normalized `attackCoeff`/`releaseCoeff` anchored to `48,000 Hz` (`tau_attack = -1 / (48000 * ln(1 - 0.03))`, `tau_release = -1 / (48000 * ln(1 - 0.0004))`) whenever audio config changes. Keep `m_SampleRate: 0` so OS resampling isn't forced.
- **Dependencies / Affected Systems:** `Canal420MasterLimiter` (`Canal420AudioManager.cs`).
- **Implementation / Validation / Rollback:** Update coefficient init -> unit test `ProcessBuffer` at 44.1k/48k/96k + verify `M2` limiter NaN/ceiling tests. Rollback: restore constants.
- **Status:** Open (Audit Stage 1).

#### `AUDIO-004` — Software-Only Bus Mixing, `foley2DPool` `PlayOneShot` Slot Contention & Bus Routing Inconsistencies
- **ID:** `AUDIO-004`
- **Title:** Pure C# software bus mixing has `foley2DPool` `PlayOneShot` mutation hazards, omits pooled sources in paused volume refreshes, and splits `CassetteTapeHauntD2` across two buses
- **Domain:** Domain 08 — Audio Systems
- **Description:** The project contains **0** `AudioMixer` assets and implements all 8 `AudioBus` channels in C# (`Canal420AudioManager.cs`). Static audit identified three concrete reliability gaps:
  1. `PlayFoley2D()` (`L1662–1688`) calls `targetSource.PlayOneShot(clip, finalVol)` while mutating `targetSource.pitch`, `targetSource.ignoreListenerPause`, and `targetSource.bypassReverbZones` on the pooled `AudioSource`. If >4 2D foleys overlap and `AcquirePoolSlot` steals an active slot, mutating `pitch` / `ignoreListenerPause` / `bypassReverbZones` retroactively alters the already-playing one-shot on that source!
  2. `RefreshLiveBusVolumesImmediate()` (`L1837–1879`) updates continuous ambience/TV/tape sources, but omits active `foley3DPool`, `binauralPool`, and `foley2DPool` voices (so changing a bus slider while paused or immediately after `SetBusVolume()` leaves active 3D foley/stingers at stale volumes until `Update()` resumes).
  3. `GetBusForFoley(FoleySoundId.CassetteTapeHauntD2)` (`L1758`) assigns `AudioBus.HorrorStingers`, whereas `tapeLoopSource` (`L886, L1873`) scales `CassetteTapeHauntD2` by `AudioBus.Diegetic3D` — inconsistent if per-bus volume sliders (`Ambience`, `SFX`, `UI`, `Horror`) are later exposed in `GameSettingsUI` (`BUILD-005`).
- **Evidence:** `Assets/Scripts/Audio/Canal420AudioManager.cs:883–888, 1662–1688, 1758, 1837–1879`.
- **Current vs Expected:** Works reliably today because `GameSettingsUI` only exposes Master volume (`AudioListener.volume`) and few 2D sounds overlap, but breaks cleanly if multi-bus volume sliders are added or 5+ 2D sounds trigger simultaneously. Expected: use `source.clip = clip; source.Play();` (instead of `PlayOneShot` on a shared mutable pitch/pause source) OR isolate `AudioBus.UI` strictly to `uiMenuSource` (never mixing `ignoreListenerPause` flags on `foley2DPool`), include `foley3DPool` in `RefreshLiveBusVolumesImmediate()`, and unify `CassetteTapeHauntD2` bus routing.
- **Root Cause:** Incremental evolution of software pooling without an `AudioMixer` group hierarchy.
- **Impact & Priority:** **P2 (Medium)** — Prevents pitch/pause glitches under overlapping cues and unlocks clean multi-bus accessibility sliders in `GameSettingsUI` without altering a single sound asset.
- **Confidence:** High.
- **Implementation Risk:** Low-Medium (keep software bus architecture lean or introduce a minimal 8-group `AudioMixer` strictly for volume/ducking — software fix alone is lowest risk and preserves 100% identical sound!).
- **Recommended Solution & Alternatives:**
  - *Recommended (Lowest Risk, 100% Sound Preservation):* Route all `AudioBus.UI` cues (`ObjectiveStepTick`, `Keypad*`, `TVChannelClick` menu clicks) to a dedicated 2-source UI pool (`ignoreListenerPause = true`, `bypassReverbZones = true`) separate from `foley2DPool` (`ignoreListenerPause = false`), use `src.Stop(); src.clip = clip; src.Play();` on pooled slots with an expanded 6-slot `foley2DPool`, update `foley3DPool` inside `RefreshLiveBusVolumesImmediate()`, and align `tapeLoopSource` bus assignment.
  - *Alternative:* Migrate the 8 `AudioBus` channels to a Unity `AudioMixer` asset (provides native DSP-thread smoothing & submixes, but requires careful gain-curve calibration so zero loudness/tonal drift occurs).
- **Dependencies / Affected Systems:** `Canal420AudioManager.cs`, `GameSettingsUI.cs`, `P2` PlayMode test.
- **Implementation / Validation / Rollback:** Apply pool/bus cleanup -> run `E` (`M2`) + `P1`, `P2`. Rollback: revert script changes.
- **Status:** Open (Audit Stage 1).

#### `AUDIO-005` — Unset `tvSpatialSource.dopplerLevel`, Stereo 3D Clips (`forceToMono: 0`), and Non-Zero-Tail Logarithmic Rolloff on Secondary 3D Sources
- **ID:** `AUDIO-005`
- **Title:** `tvSpatialSource` leaves `dopplerLevel = 1.0` (inconsistent with all other 3D sources at `0.0`), 5 3D/foley clips remain stereo, and non-rain 3D sources use `Logarithmic` rolloff
- **Domain:** Domain 08 — Audio Systems
- **Description:**
  1. `CreateChild3DSource()` (`L734`) and `PlayFoley3DPanned()` (`L1720`) explicitly set `dopplerLevel = 0f` to avoid artificial pitch-bending when walking indoors, whereas `AttachTVAudioSource()` (`L1946–1967`) omits `tvSpatialSource.dopplerLevel = 0f`, leaving Unity's default `1.0f` active under `AudioManager.Doppler Factor: 1`. Sprinting toward/away from the TV shifts TV broadcast pitch slightly.
  2. Five clips played through 3D or single-point foley paths (`answering_machine_play.mp3`, `answering_machine_empty.mp3`, `keypad_beep.mp3`, `keypad_error.mp3` [also `24 kHz`], `paper_close.mp3`) are 2-channel stereo with `forceToMono: 0` (unlike `door_open`/`door_close`/`frame_crash`/`tv_static_normal`/`tv_420_hypnotic` which set `forceToMono: 1`), doubling their decoded PCM RAM (`~0.5 MB` excess) and collapsing stereo width unevenly when spatialized at `spatialBlend = 1.0`.
  3. While `rainWindowSources` and `fridgeHumSource` use `ApplySmoothZeroTailRolloff()` so attenuation reaches true `0.0` at `maxDistance`, `PlayFoley3DPanned`, `ballastBuzzSource`, `clockTickSource`, and `tapeLoopSource` still use `AudioRolloffMode.Logarithmic` (which plateaus above zero at `maxDistance`).
- **Evidence:** `Assets/Scripts/Audio/Canal420AudioManager.cs:624, 660, 677, 686, 693, 734, 1717, 1720, 1946–1967`; `.meta` importer scan in §3.1; `ProjectSettings/AudioManager.asset:9` (`Doppler Factor: 1`).
- **Current vs Expected:** Minor pitch drift on TV audio when moving rapidly, asymmetric mono/stereo import flags on a few foley clips, and non-zero distant floor on logarithmic 3D sources. Expected: explicitly set `tvSpatialSource.dopplerLevel = 0f` (after quick A/B listening check to ensure no intentional effect is lost); **do NOT alter audio importer settings (`forceToMono`, `quality`) or rolloff curves without explicit developer A/B listening sign-off** per `ADR-005`!
- **Root Cause:** Minor inconsistency in `AttachTVAudioSource` vs `CreateChild3DSource`; incremental importer tuning during earlier passes.
- **Impact & Priority:** **P2 (Medium)** for `tvSpatialSource.dopplerLevel` consistency; **P3 (Low)** for stereo/rolloff notes (strictly gated on developer listening approval).
- **Confidence:** High on code/importer state; listening confirmation required before any acoustic-facing tweak.
- **Implementation Risk:** Very Low for `dopplerLevel = 0f`; Medium (artistic) for rolloff/mono changes — keep untouched unless approved.
- **Recommended Solution & Alternatives:** Set `tvSpatialSource.dopplerLevel = 0f` (and optionally set `AudioManager.asset` `Doppler Factor: 0` since an indoor walking horror game never uses supersonic Doppler shifts — confirm via A/B listen!). Leave all 76 audio clips and importer settings untouched unless developer explicitly approves `forceToMono` on the 3D answering-machine clips.
- **Dependencies / Affected Systems:** `Canal420AudioManager.cs`, `ProjectSettings/AudioManager.asset`.
- **Implementation / Validation / Rollback:** Single-line change + A/B check in Living Room while walking toward TV + `P2`. Rollback: restore default.
- **Status:** Open (Audit Stage 1).

#### `AUDIO-006` — Startup `PhoneHalfRingAborted` Dead Synthesis & Importer Compression/Background Notes
- **ID:** `AUDIO-006`
- **Title:** Unused `PhoneHalfRingAborted` clip is synthesized on every `Awake()`, and all 76 clips use `quality: 1.0` / `loadInBackground: 0`
- **Domain:** Domain 08 — Audio Systems (cross-domain with Domain 03)
- **Description:**
  1. In accordance with the Day 3 zero-phone-ringing rule, `FoleySoundId.PhoneHalfRingAborted` has **0** playback calls anywhere in runtime code — yet `SynthesizeMissingProceduralFallbacks()` (`L2655`) synthesizes its `0.19 s` PCM clip on every launch.
  2. All 76 `.meta` files set `quality: 1.0` (maximum Vorbis bitrate) and `loadInBackground: 0` (synchronous main-thread load), and 18 footstep `.wav` files undergo runtime `GetData()` + float32 `_Tight` cloning (`+1.01 MB`) to trim `22–37 ms` of leading silence.
  3. **Preservation Verdict:** Total audio footprint is only `10.22 MB` on disk and `10.83 MB` (`+2.38 MB` runtime) in RAM. **Do NOT lower `quality`, change `preloadAudioData: 1`, or re-edit the 18 footstep `.wav` files** — the RAM/disk cost is already tiny on desktop, and preserving exact original assets strictly honors `ADR-005` and the §12 `preloadAudioData: 1` invariant! Only removing the eager `PhoneHalfRingAborted` synthesis call is recommended (making it lazy-only if ever queried by tests).
- **Evidence:** `Assets/Scripts/Audio/Canal420AudioManager.cs:1030–1102, 2655`; `Canal420LightingTests.cs:1828`; §3.1 importer audit.
- **Current vs Expected:** Tiny dead allocation on startup (`~33 KB`) and documented non-issue on desktop audio RAM (`13.21 MB` total). Expected: defer `PhoneHalfRingAborted` synthesis (never triggered in gameplay) while keeping all 76 imported clips untouched.
- **Root Cause:** Legacy synthesis call retained after Day 3 phone ringing was retired.
- **Impact & Priority:** **P3 (Low)** — Cleanliness only; audio memory footprint is already healthy.
- **Confidence:** High.
- **Implementation Risk:** Very Low (keep `CreatePhoneHalfRingAborted` method/enum if `Canal420LightingTests.cs:1828` reflects on it).
- **Recommended Solution & Alternatives:** Guard or remove `EnsureFoley(FoleySoundId.PhoneHalfRingAborted, ...)` in `Awake()` (checking `Canal420LightingTests.cs:1828`); leave all 76 `.meta` files untouched.
- **Dependencies / Affected Systems:** `Canal420AudioManager.cs`, `Canal420LightingTests.cs`.
- **Implementation / Validation / Rollback:** Update `SynthesizeMissingProceduralFallbacks` -> run `E` (`M2`). Rollback: restore line.
- **Status:** Open (Audit Stage 1).

#### `AUDIO-007` — `#if UNITY_EDITOR` `AutoAssignImportedClips()` Can Mask Missing Serialized Audio Overrides in Standalone Builds
- **ID:** `AUDIO-007`
- **Title:** Editor-only `AutoAssignImportedClips()` in `Awake()` silently heals unserialized clips in PlayMode while standalone builds would silently fall back to procedural synth
- **Domain:** Domain 08 — Audio Systems (cross-referenced with `BUILD-007`)
- **Description:** `Canal420AudioManager.Awake()` (`L392–394`) calls `AutoAssignImportedClips()` inside `#if UNITY_EDITOR`, scanning `Assets/Audio/` via `AssetDatabase.LoadAssetAtPath`. In standalone builds (`!UNITY_EDITOR`), `Canal420AudioManager` depends 100% on serialized scene references in `SampleScene.unity`. Today all **76/76** clips ARE properly serialized in `SampleScene.unity`, so standalone builds are currently intact — **however**, if a future edit adds/renames a clip without saving the scene, Editor PlayMode will still sound correct while standalone builds silently fall back to synthetic procedural audio!
- **Evidence:** `Assets/Scripts/Audio/Canal420AudioManager.cs:392–394, 1104–1206`; verified `76/76` GUIDs serialized in `SampleScene.unity`.
- **Current vs Expected:** Currently safe, but creates an Editor-vs-Build parity blind spot for future 12-day development. Expected: remove `AutoAssignImportedClips()` from runtime `Awake()` (keep it strictly in `Canal420GreyboxBuilder` / `[ContextMenu]`), and fail `Canal420SceneValidator` if any expected `Assets/Audio/` clip is missing from serialized `Canal420AudioManager` fields!
- **Root Cause:** Convenience auto-wiring placed in `Awake()` during early development.
- **Impact & Priority:** **P3 (Low)** today (76/76 serialized), **P2** risk during 12-day expansion.
- **Confidence:** High.
- **Implementation Risk:** Very Low.
- **Recommended Solution & Alternatives:** Log a warning (instead of silently auto-healing) in Editor `Awake()` if a serialized clip is null, and add a 100% serialized-override completeness check in `Canal420SceneValidator`.
- **Dependencies / Affected Systems:** `Canal420AudioManager.cs`, `Canal420SceneValidator.cs`.
- **Implementation / Validation / Rollback:** Gate Editor auto-assign -> run `ValidateAllBatch` + `E` (`M2`) + `P2`. Rollback: restore call.
- **Status:** Open (Audit Stage 1).

#### `AUDIO-008` — Incomplete Automated Regression Coverage for Door-Dependent Occlusion & Room Reverb Profiles
- **ID:** `AUDIO-008`
- **Title:** PlayMode audio test `P2` does not verify open-vs-closed door occlusion attenuation, 7-room reverb switching, or live limiter peak clamping
- **Domain:** Domain 08 — Audio Systems (cross-domain with Domain 10 QA)
- **Description:** As corroborated by `MAPA_MENTAL_OPERACIONAL.md §5.6` and `Canal420PlayModeTests.cs`, `PlayMode_AudioRainDesyncOcclusionSilenceAndPausedVolumeUpdates` verifies rain phase desync, silence ducking, power grid state, and paused volume updates, but never asserts that `ComputeOcclusionWeight()` drops when an intervening `DoorInteractable` opens (`< 8° -> > 35°`), never asserts that `AudioReverbZone` switches profiles across the 7 rooms (`Banheiro` vs `QuartoFilhas`), and never tests live `Canal420MasterLimiter` peak reduction under overlapping stingers.
- **Evidence:** `Assets/Scripts/Editor/Canal420PlayModeTests.cs` (`P2`); `Assets/Scripts/Audio/Canal420AudioManager.cs:2276–2279, 2433–2546`.
- **Current vs Expected:** Regressions in door-dependent occlusion (e.g., after `AUDIO-001` layer refactoring) or room reverb bounds could ship undetected. Expected: add deterministic assertions for closed-door (`weight >= 1.0`), ajar-door (`weight ~ 0.45`), and open-door (`weight ~ 0.0`) occlusion plus room reverb ID switching in Stage 2 tests.
- **Root Cause:** Test suite prioritized early smoke invariants without direct geometry-coupled occlusion assertions.
- **Impact & Priority:** **P3 (Low)** — High-value guardrail before executing `AUDIO-001` and `PHYSICS-007`.
- **Confidence:** High.
- **Implementation Risk:** Very Low.
- **Recommended Solution & Alternatives:** Add door-open/close occlusion assertions and 7-room reverb profile assertions to `Canal420PlayModeTests` (or dedicated Runtime test assembly in Stage 2).
- **Dependencies / Affected Systems:** `Canal420PlayModeTests.cs`, `Canal420AudioManager.cs`, `DoorInteractable.cs`.
- **Implementation / Validation / Rollback:** Add assertions -> run `P2`. Rollback: revert test hunk.
- **Status:** Open (Audit Stage 1).

---

## 4. Project Settings Audit Matrix (§10.3 Format — Physics, Time, Audio, Layers)

| File | Property | Current Value | Runtime Override? | Recommended Value | Justification | Benefit | Risk | Impact (Visual/CPU/GPU/RAM) | Compatibility | Validation | Rollback |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `ProjectSettings/DynamicsManager.asset` | `m_Gravity` | `(0, -9.81, 0)` | `PlayerController` uses own `gravity = -19.62` | **Keep** | Zero dynamic `Rigidbody`s in scene; `PlayerController` handles CC gravity directly. | None | None | Neutral | All | N/A | N/A |
| `ProjectSettings/DynamicsManager.asset` | `m_DefaultSolverIterations` / `VelocityIterations` | `6` / `1` | None | **Keep** | Zero dynamic `Rigidbody`s; solver cost is effectively zero. | None | None | Neutral | All | N/A | N/A |
| `ProjectSettings/DynamicsManager.asset` | `m_DefaultContactOffset` | `0.01` | None | **Keep** | Appropriate `1 cm` contact offset for interior architectural scale. | Stable grounding | None | Neutral | All | `AuditSceneGeometry` | Restore `0.01` |
| `ProjectSettings/DynamicsManager.asset` | `m_QueriesHitBackfaces` | `0` (`false`) | None | **Keep (`0`)** | Standard raycast behavior; prevents inside-out hits if player stands close to surfaces. | Clean raycasts | None | Neutral | All | `P3` | Restore `0` |
| `ProjectSettings/DynamicsManager.asset` | `m_QueriesHitTriggers` | `1` (`true`) | All 13 runtime casts explicitly pass `QueryTriggerInteraction.Ignore` | **`0` (`false`)** | Eliminates accidental trigger-blocking if any future script omits `QueryTriggerInteraction.Ignore` (`PHYSICS-007`). | Safer future raycasts | Very Low (all 13 casts already pass `Ignore`; `OnTriggerEnter` unaffected!) | Neutral | All | Grep all `Physics.*` + `P3`/`P5` | Restore `1` |
| `ProjectSettings/DynamicsManager.asset` | `m_AutoSyncTransforms` | `0` (`false`) | Explicit `Physics.SyncTransforms()` in 8 sites (missing on doors/containers) | **Keep (`0`)** + targeted `SyncTransforms` (`PHYSICS-006`) | Keeping `0` avoids per-transform broadphase rebuilds while targeted syncs fix door/container lag. | Lower CPU overhead + crisp raycasts | Very Low | Minor CPU savings vs `1` | Unity 6 | `P2`, `P3`, `P7` | Toggle `0`/`1` |
| `ProjectSettings/DynamicsManager.asset` | `m_ReuseCollisionCallbacks` | `1` (`true`) | None | **Keep (`1`)** | Zero-GC collision callback reuse enabled. | Avoids GC | None | Neutral | All | N/A | N/A |
| `ProjectSettings/DynamicsManager.asset` | `m_LayerCollisionMatrix` | All `f` (32×32 all enabled) | None | **Prune unused/semantic layers** (`PHYSICS-005`, `PHYSICS-007`) | Disable `Player <-> InteractableProxy` and all collisions on Layers `30` (`VolumetricFX`) & `31` (`InventoryPreview3D`). | Removes invisible proxy bump walls; cleaner broadphase | Low (verify interaction raycasts unaffected) | Slight CPU/Physics improvement | All | `ValidateAllBatch` + `P1`–`P7` | Restore `DynamicsManager.asset` |
| `ProjectSettings/DynamicsManager.asset` | `m_BroadphaseType` / `m_WorldBounds` | `0` (SAP) / `±250m` | None | **Keep (`0`)** | With only 292 colliders inside `13.2×12.2m`, Sweep-and-Prune is optimal and fastest. | Optimal for small indoor scene | None | Optimal | All | N/A | N/A |
| `ProjectSettings/TimeManager.asset` | `Fixed Timestep` | `0.02` (50 Hz) | None | **Keep (`0.02`)** | Standard 50 Hz fixed step; zero `FixedUpdate()` scripts and zero dynamic RBs. | Stable PhysX sync | None | Neutral | All | N/A | N/A |
| `ProjectSettings/TimeManager.asset` | `Maximum Allowed Timestep` | `0.33333334` | None | **`0.10`** (`PHYSICS-008`) | Caps hitch recovery to 5 physics substeps instead of 16.7, preventing frame-spike spirals. | Smoother hitch recovery | Very Low | Reduces hitch-frame CPU spike | All | Manual hitch/transition test | Restore `0.33333334` |
| `ProjectSettings/TimeManager.asset` | `Maximum Particle Timestep` | `0.03` | None | **Keep (`0.03`)** | Keeps dust/steam/smoke particles smooth without multi-step bursts. | Clean particles | None | Neutral | All | N/A | N/A |
| `ProjectSettings/AudioManager.asset` | `m_RealVoiceCount` / `m_VirtualVoiceCount` | `32` / `512` | None | **Keep (`32` / `512`)** | Peak simultaneous voices ≈ 15–20 (36 total `AudioSource`s); 32 real voices gives safe ~60% headroom without excess FMOD mixer cost. | Prevents voice stealing | None | Balanced CPU/DSP | Win/macOS | `P2` + climax stress test | Restore `32`/`512` |
| `ProjectSettings/AudioManager.asset` | `m_SampleRate` | `0` (OS native) | `Canal420MasterLimiter` assumes ~48 kHz (`AUDIO-003`) | **Keep (`0`)** + fix limiter SR math (`AUDIO-003`) | Avoids forced OS software resampling while normalized limiter keeps envelope consistent across 44.1/48/96/192 kHz DACs. | Zero OS resampling + consistent limiting | Very Low | Neutral | Win/macOS | Limiter unit test @ 44.1/48/96 kHz | Restore `0` |
| `ProjectSettings/AudioManager.asset` | `m_DSPBufferSize` / `m_RequestedDSPBufferSize` | `1024` / `0` (Default/Good Latency) | None | **Keep (`1024` / `0`)** | 1024 samples (~21.3 ms @ 48 kHz) is optimal for first-person horror (zero audible latency, crackle-free under CPU spikes & `OnAudioFilterRead`). | Crackle-free audio on mid/low-end PCs | None | Low DSP CPU | Win/macOS | Controlled listening test on target PC | Restore `1024`/`0` |
| `ProjectSettings/AudioManager.asset` | `m_VirtualizeEffects` | `1` (`true`) | 22 `AudioLowPassFilter`s | **Keep (`1`)** | Virtualizes LPF DSP on silent/idle pooled 3D sources automatically. | Saves DSP CPU | None | Lower DSP CPU | All | `P2` | Restore `1` |
| `ProjectSettings/AudioManager.asset` | `Default Speaker Mode` | `2` (Stereo) | None | **Keep (`2`)** | Matches stereo/headphone target & 2-channel `Canal420MasterLimiter` / binaural stingers. | Exact intended mix | None | Neutral | All | N/A | N/A |
| `ProjectSettings/AudioManager.asset` | `Doppler Factor` | `1` | All 3D sources except TV set `dopplerLevel = 0` | **Controlled A/B: `0` or fix TV `dopplerLevel = 0`** (`AUDIO-005`) | Indoor walking horror needs zero Doppler shift; fixing `tvSpatialSource.dopplerLevel = 0` alone achieves parity without touching global project settings. | Eliminates subtle TV pitch bend on sprint | Very Low | Neutral | All | A/B listening check in Living Room | Restore `1` |
| `ProjectSettings/AudioManager.asset` | `m_SpatializerPlugin` | `""` (Unity built-in) | None | **Keep (`""`)** | Preserves 100% restored original spatialization (`ADR-005`) without third-party HRTF/Steam Audio shift. | 100% audio identity preservation | None | Low DSP CPU | Win/macOS | N/A | N/A |
| `ProjectSettings/TagManager.asset` | `layers[30]` / `layers[31]` | `""` / `""` (unnamed!) | Used by `AtmosphericParticlesController` (30), `InventoryInspectorUI` (31), Reflection Probes | **Name `VolumetricFX` (30) & `InventoryPreview3D` (31)** + semantic physics layers (`PHYSICS-007`) | Eliminates undocumented magic layer indices in Inspector, culling masks, and reflection probe exclusion masks. | Maintainability + enables `PHYSICS-005` & `AUDIO-001` | Zero (naming layers does not alter layer index bits!) | Neutral | All | `ValidateAllBatch` + `E` | Clear layer names |

---

## 5. §12 Physics, Spatial, Geometry & Audio Invariant Verification Table

Every §12 invariant within Domains 03, 07, and 08 was directly verified against `SampleScene.unity`, `Assets/Audio/*.meta`, `ProjectSettings/*.asset`, and runtime C# source:

| # | Invariant (§12 / `AGENTS.md`) | Verified Value in Current Repo (`5c74d55`) | Verification Method | Status | Notes / Linked Findings |
|---|---|---|---|---|---|
| 1 | Residence perimeter `13.20m × 12.20m` (`X:[-6.70..+6.50]`, `Z:[-6.00..+6.20]`, `H=2.74m`) | `X:[-6.700, 6.500]` (`13.200m`), `Z:[-6.000, 6.200]` (`12.200m`), walls `Y:[0.00, 2.74]` | `SampleScene.unity` YAML TRS | **PASS** | Exact match. |
| 2 | `Player` `CharacterController`: `height=1.80m`, `radius=0.30m`, camera `Y=1.65m` | `height=1.8`, `radius=0.3`, `center=(0,0.9,0)`, `skinWidth=0.03`, `stepOffset=0.25`, `slopeLimit=45`, `Main Camera` local `Y=1.65` | `SampleScene.unity` YAML + `PlayerController.cs` | **PASS** | Exact match. |
| 3 | Crouch `1.08m` / eye `0.96m` with ceiling `SphereCastNonAlloc` guard | `crouchHeight=1.08f`, `crouchCameraHeight=0.96f`, `CanStandUp()` `SphereCastNonAlloc` `r=0.27m` up to `Y=1.85m` (`QueryTriggerInteraction.Ignore`) | `PlayerController.cs:52–53,377–403` | **PASS** | Minor per-frame height write noted in `PERF-CPU-005`. |
| 4 | `Sofa_Sala`: `>= 4` compound colliders covering `Z:[-2.54, -1.66]` | Exactly **4** `BoxCollider`s on `Sofa_Sala` covering `Z:[-2.540, -1.660]`, `X:[-1.840, 0.160]` | `SampleScene.unity` YAML | **PASS** | Exact match. |
| 5 | `Fogao/Pano_Forno_Frente` direct child of `Fogao` with `Mesh_Pano_Forno` | Path `Casa_Base/Greybox_Arquitetura_v53/Fogao/Pano_Forno_Frente`, mesh `Assets/Meshes/Greybox/Mesh_Pano_Forno.asset` | `SampleScene.unity` YAML | **PASS** | Exact match. |
| 6 | `Fogao_Interagir` `min Y >= 0.83m` & `Porta_Forno_Pivot` (`porta_forno_cozinha`, `SwingHinge`, enabled non-trigger collider) | `Fogao_Interagir` `Y:[0.830, 1.130]`; `Porta_Forno_Pivot` `id='porta_forno_cozinha'`, `SwingHinge` (`68°`), `en=True, trig=False`, `Y:[0.107, 0.682]` | `SampleScene.unity` YAML | **PASS** | Zero overlap between stove top and oven door. |
| 7 | `Estante_Sala_Interagir` `max Y <= 1.66m` | `Estante_Sala_Interagir` `Y:[0.000, 1.660]` (clears `Relogio_Estante_Parado` `Y:[1.69, 1.86]`) | `SampleScene.unity` YAML | **PASS** | Exact match. |
| 8 | `Rack_TV`: 5 interaction volumes, zero 3D overlap `> 0.001m` | 5 volumes verified (`VCR`, `Compartimento`, 3× `VHS_*`), **0** pairwise overlaps `> 0.001 m` | `SampleScene.unity` YAML | **PASS** | Standing close LOS issue on `VHS_AnivMeninas94` noted in `PHYSICS-004`. |
| 9 | `Quarto_Filhas` climax clear zone `X:[3.08, 4.78]`, `Z:[2.15, 4.48]`, `Y:[0.025, 1.80]` | **0** intersecting solid colliders across the entire scene (`Casa_Base` + `Props_Dia*` + `Quarto_Filhas`) | `SampleScene.unity` YAML (all 291 colliders) | **PASS** | Note `AuditM4` only checks `quartoFilhas` subtree (`PHYSICS-008`). |
| 10 | All 6 `SpawnPoints` configured, grounded, `Spawn_Dia4_QuartoFilhas.x <= 3.30` | All 6 present on `floorY=0.0`, `Spawn_Dia4.x=3.180 <= 3.30`, 5 standing spawns clear `>= 0.390 m` (`Spawn_Sofa_Levantar` tight `+6 cm`) | `SampleScene.unity` YAML | **PASS** | `Spawn_Sofa_Sentado` intentionally requires `SetSofaCollisionEnabled(false)`. |
| 11 | `>= 10` containers with valid `movingPart`, `gaveta_margaret_trancada` permanently locked | **18** `AnimatedContainerInteractable` instances, all with valid `movingPart`; `gaveta_margaret_trancada` `isPermanentlyLocked=1` | `SampleScene.unity` YAML | **PASS** | See `PHYSICS-001` for collision re-enable snag. |
| 12 | All `.meta` files under `Assets/Audio/` have `preloadAudioData: 1` | **76 / 76** audio `.meta` files have `preloadAudioData: 1` (`0` violations) | Direct `.meta` parser | **PASS** | Must be preserved in Stage 2. |
| 13 | Day 3 ZERO phone ringing: `PhoneHalfRingAborted` never triggered; Event 5 uses only `LED_Mensagens` + `LightSwitchClick` | **0** runtime playback calls to `PhoneHalfRingAborted` across 42 scripts; `PsychologicalHorrorDirector.cs:690–742` uses only `LED_Mensagens` + `LightSwitchClick` | Full-codebase grep + C# inspection | **PASS** | Dead synthesis in `Awake()` noted in `AUDIO-006`. |
| 14 | `EerieLullabyHum` never maps to `eerie_lullaby_hum.mp3`; `CassetteTapeHauntD2` never maps to `answering_machine_play.mp3`; `ObjectiveStepTick` uses procedural synth | `SampleScene.unity` maps `EerieLullabyHum -> Foley/eerie_lullaby_vocals.wav`, `CassetteTapeHauntD2 -> Foley/cassette_tape_haunt_d2.wav`, `ObjectiveStepTick` unmapped & explicitly skipped in `ApplyImportedOverrides` (`L998`) | `SampleScene.unity` YAML + `Canal420AudioManager.cs` | **PASS** | Exact match (`eerie_lullaby_hum.mp3` absent from disk). |
| 15 | 8 `AudioBus` channels, 21 occlusion slots (`< 8°` full, `< 35°` partial), 4 rain sources (`0.00/0.27/0.53/0.79`) + 580 Hz 2D bed, `Canal420MasterLimiter` NaN/Inf sanitization | All verified verbatim in `Canal420AudioManager.cs:86–182, 304–318, 610–656, 2276–2279` | C# source inspection | **PASS** | Optimization/reliability findings logged as `AUDIO-001`–`005`. |
| 16 | No `MeshCollider` / stray primitive collider defects | `0 MeshCollider`, `0 Rigidbody`, **BUT** 2 stray `CapsuleCollider`s (`Brinco_Perola_Margaret`) & 1 double-scaled `BoxCollider` (`Corpo_Lixeira_Cozinha`) | `SampleScene.unity` YAML + `Canal420PropDetailBuilders.cs` | **DEFECT** | Logged as `PHYSICS-002`; `Porta_Quarto_Pivot` `92°` wall clip logged as `PHYSICS-003`. |

---

## 6. Profiling Probes & Verification Test Requests for `@unityqa` and `@render`

Because batchmode `cam.Render()` outside an active `PlayerLoop` returns `0` for `ProfilerRecorder` per-frame counters (`#17`), the following concrete runtime probes and test cases are queued for **Stage 2 / Stage 3 PlayMode or Standalone Profiler capture**:

### 6.1. CPU & Memory Profiling Probes (for `@unityqa` / Stage 3 Performance Verification)
1. **`PROF-CPU-01` (Steady Gameplay Idle & Hover — validates `PERF-CPU-001` & `PERF-CPU-005`):**
   - *Scenario:* Day 1 Living Room (`Spawn_Dia2` looking at wall vs hovering `TV_Sala` / `Estante_Sala_Interagir`), 300 frames in Standalone/PlayMode.
   - *Metrics to capture:* `Main Thread` ms, `Canvas.BuildBatch` / `Canvas.SendWillRenderCanvases` ms & calls/frame, `InteractionSystem.Update` ms, `GC Reserved/Allocated` & `GC.Alloc B/frame`, `Canal420AudioManager.Update` ms.
   - *Success target post-fix:* `0` `Canvas.BuildBatch` calls/frame when crosshair/prompt/subtitle are settled; `0 B/frame` steady-state `GC.Alloc` in `InteractionSystem.Update`.
2. **`PROF-CPU-02` (Day Transition Hitch & Memory Retention — validates `PERF-CPU-002` & `PERF-CPU-009`):**
   - *Scenario:* Execute 3 full cycles of `MainMenu -> Day 1 -> Day 2 -> Day 3 -> Day 4 -> EndScreen -> Play Again -> Day 1`.
   - *Metrics to capture:* Peak single-frame spike (ms) of `DayManager.ApplyDaySetupImmediate()`, `PsychologicalHorrorDirector.ConfigureForDay()`, `Total Allocated Memory`, `UnityEngine.Material` / `Texture2D` / `RenderTexture` / `AudioClip` live object counts (`Resources.FindObjectsOfTypeAll<T>().Length`) before Cycle 1 vs after Cycle 3.
   - *Success target post-fix:* Zero monotonic object/memory growth across cycles; transition CPU spike reduced by removing `FindObjectsByType<Transform>` & `FindDescendant` scans.
3. **`PROF-CPU-03` (Day 2 Off-Room CRT Cost — validates `PERF-CPU-003`, coordinate with `@render`):**
   - *Scenario:* Day 2 with Autonomous News active (`Day2_AutonomousNewsWaiting`), player standing inside `Banheiro` with door closed vs `Sala de Estar` facing TV.
   - *Metrics to capture:* `ProceduralCRTFeed.Update` CPU ms/frame (peaks every 50 ms at 20 FPS) and `ReflectionProbe.RenderProbe` GPU/CPU triggers per 10 seconds.
   - *Success target post-fix:* `0` `RenderFrameNow` calls and `0` `Probe_Sala.RenderProbe` calls while player is occluded inside `Banheiro`.
4. **`PROF-CPU-04` (Day 3 Peak Load — validates `PERF-CPU-007` & `AUDIO-002`, coordinate with `@render`):**
   - *Scenario:* Day 3 Corridor after breaker restore with flashlight ON (`[F]` + `[V]` focused beam), vertigo active, east corridor light sputtering, and bathroom mirror visible.
   - *Metrics to capture:* `SanityEffects.Update`, `FlashlightController.Update`, `AtmosphericParticlesController.LateUpdate`, `MirrorHauntController.LateUpdate`, `Audio.DSPLoad %` (FMOD mixer + `Canal420MasterLimiter` + 22 LPFs + `AudioReverbZone`).

### 6.2. Physics & Audio Verification Test Cases (for `@unityqa` / Stage 2 Regression Expansion)
1. **`TEST-PHYS-01` (Door/Oven/Drawer Anti-Entrapment — `PHYSICS-001`):** Place player inside `Porta_Banheiro_Pivot` swing arc and in front of `Porta_Forno_Pivot` & `Gaveta_Utilitaria_Cozinha`; open/close container, wait until animation finishes, then apply WASD `CharacterController.Move` and assert non-zero displacement (not wedged).
2. **`TEST-PHYS-02` (Standing & Crouching `Rack_TV` VHS Interaction — `PHYSICS-004`):** Execute genuine `InteractionSystem` raycast checks from `Z = -4.60` (standing `Y = 1.65` and crouching `Y = 0.96`) against all 5 `Rack_TV` interactables with doors open; verify `VHS_AnivMeninas94_Interagir` is cleanly targetable without `Tampo_Rack` obstruction.
3. **`TEST-AUD-01` (Door-State Occlusion Delta & 7-Room Reverb — `AUDIO-001`, `AUDIO-008`):** Measure `ComputeOcclusionWeight()` from `Corredor_Oeste` to `Banheiro` with `Porta_Banheiro_Pivot` closed (`>= 1.0`), ajar (`~0.45`), and open (`~0.0`), and verify `CurrentRoomAcousticId` / `RoomReverbZone.decayTime` transitions across all 7 room profiles.
4. **`TEST-AUD-02` (Limiter Sample-Rate Invariance — `AUDIO-003`):** Feed identical impulse/overdrive test buffers into `Canal420MasterLimiter.ProcessBuffer()` configured at `44,100 Hz`, `48,000 Hz`, and `96,000 Hz`; verify identical ceiling (`<= 0.98`), zero `NaN`/`Inf`, and equivalent millisecond attack/release decay curves.

---

## 7. Summary of All Wave 1 Runtime Findings

| Priority | Count | Finding IDs |
|---|---:|---|
| **P0 (Critical)** | 0 | — *(No P0 crash/data-loss defects found inside Domains 03/07/08; audio identity & §12 invariants intact.)* |
| **P1 (High)** | **5** | `PERF-CPU-001`, `PERF-CPU-002`, `PERF-CPU-003`, `PHYSICS-001`, `AUDIO-001` |
| **P2 (Medium)** | **14** | `PERF-CPU-004`, `PERF-CPU-005`, `PERF-CPU-006`, `PERF-CPU-007`, `PHYSICS-002`, `PHYSICS-003`, `PHYSICS-004`, `PHYSICS-005`, `PHYSICS-006`, `PHYSICS-007`, `AUDIO-002`, `AUDIO-003`, `AUDIO-004`, `AUDIO-005` |
| **P3 (Low)** | **6** | `PERF-CPU-008`, `PERF-CPU-009`, `PHYSICS-008`, `AUDIO-006`, `AUDIO-007`, `AUDIO-008` |
| **Total** | **25** | **9** `PERF-CPU`, **8** `PHYSICS`, **8** `AUDIO` |
