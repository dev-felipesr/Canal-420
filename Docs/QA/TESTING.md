# Canal 420 — Testing, QA Infrastructure & Regression Matrix (`TESTING.md`)

- **Document ID:** Doc 09 (`Docs/QA/TESTING.md`)
- **Audit Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Repository Revision:** Branch `experimental/nova-versao`, HEAD `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`main` untouched at `a585949`)
- **Engine / Test Stack:** Unity `6000.5.0f1 (88b47c5e7076)` · Unity Test Framework `1.7.0` · `com.unity.test-framework.performance` *(installed, currently unused)* · .NET SDK `10.0.301`
- **Primary Evidence Sources:**
  - [WAVE1_UNITYQA_D10.md](../Audit/Evidence/WAVE1_UNITYQA_D10.md)
  - [UNITY_PREFLIGHT.json](../Audit/Evidence/UNITY_PREFLIGHT.json)
  - [DOTNET_BUILD_RESULT.json](../Audit/Evidence/DOTNET_BUILD_RESULT.json)
  - [EDITMODE_ISOLATED_RUN_RESULTS.json](../Audit/Evidence/EDITMODE_ISOLATED_RUN_RESULTS.json)
  - [GRAYBOX_PERSISTENCE_EXPERIMENT.json](../Audit/Evidence/GRAYBOX_PERSISTENCE_EXPERIMENT.json)
  - [RENDER_TELEMETRY_AND_CAPTURES.json](../Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json)

---

## 1. Test Infrastructure Overview & Critical Warnings

Canal 420 currently contains **72 automated tests** (`33` baseline tests + `39` Stage 2 tests across 6 EditMode domain fixtures + `Canal420PlayModeTests.cs`) and **3 static scene validators** (`2,625` LOC), compiled across **4 `.asmdef` assemblies** (`Canal420.Runtime`, `Canal420.Editor`, `Canal420.Tests.EditMode`, `Canal420.Tests.PlayMode`, `B2-03`):

| File | Entries | LOC | Asserts | `BindingFlags.NonPublic` | Runner Platform | Key Caveat |
|---|---:|---:|---:|---:|---|---|
| `Assets/Tests/EditMode/{Lighting,Geometry,Shader,Audio,UIModal,Narrative}*.cs` + `Canal420TestHelpers.cs` + `Canal420LightingTests.cs` | `26` `[Test]` + `27` Stage 2 tests | `~7,525` | `1,685+` | `7` *(invariant scans only)* | `-testPlatform EditMode` | Split from monolithic `Canal420LightingTests.cs` into 6 domain fixtures + thin runner (`B2-03`); `[InitializeOnLoad]` gated behind `Canal420_EnableAutoTests` (`B0-01`); `M1` cold-CI resolved (`B0-02`); isolated via `PreferenceStore`/`InMemoryPreferencesBackend` (`B0-03`) & `SaveStorageService.OverrideSaveRootForTests` (`B2-04`); includes `B0_04`..`B4_03` Stage 2 tests (`B4_03_*` audits all `30` clip bindings across the 5 scene `Animator`s for `0` unbound curves and verifies `replacementPrefab` graduation slot survival + `DayManager` ref remap across `2×` full rebuilds). |
| `Assets/Tests/PlayMode/Canal420PlayModeTests.cs` | `19` `[UnityTest]` | `~2,115` | `406+` | `1` *(`SubsystemRegistration` scan)* | **`-testPlatform PlayMode`** | Migrated to `Canal420.Tests.PlayMode.asmdef` using `SceneManager.LoadSceneAsync` (`B2-03` resolved `QA-006`; `0` `EnterPlayMode`/`EditorSceneManager`); isolated via `PreferenceStore` + `SaveStorageService.OverrideSaveRootForTests`; requires Metal GPU (not `-nographics`). Includes `P8`..`P19` (`P19` verifies `0` `Canal420AnchorId`, `0` `PropSelectionRoot`, `0` `PropSelectionOptOut`, and intact `Lote_*` room batches in PlayMode). |
| `Assets/Scripts/Editor/Canal420SceneValidator.cs` | `3` static methods | `2,625` | N/A | `1` | `-executeMethod` / MenuItem | `ValidateOpenScene` & `AuditSceneGeometry` are pure read-only `void` (exit `0` even on errors!); use `ValidateAllBatch` for CI exit gating (`QA-009`). |

> **CRITICAL SAFETY WARNINGS (Updated Post-`B0-03`):**
> 1. **OS `PlayerPrefs` Isolation (`QA-004` — Resolved in `B0-03`):** All runtime & test preference calls now route through `Canal420.Core.PreferenceStore` (`IPreferencesBackend`). EditMode (`31/31` incl. `M3`) leaves host `.plist` 100% byte-identical; `Canal420PlayModeTests` (`7/7`) isolates all `Canal420_*` keys across `EnterPlayMode` Domain Reload via `SessionState` + `SubsystemRegistration`, though on macOS `EnterPlayMode` still updates engine-internal `PT_Run` (`com.unity.test-framework.performance`) and `unity.player_session_count` via `cfprefsd` (`getpwuid`).
> 2. **Silent `[InitializeOnLoad]` Hooks (`GRAYBOX-001`, `QA-007` — Disarmed in `B0-01`):** Gated behind `!Application.isBatchMode && EditorPrefs.GetBool("Canal420_EnableAutoRebuild" / "Canal420_EnableAutoTests", false)` (default `false`); `MenuBuildResidence()` / `BuildAndFixCompleteResidence()` enforce 5 guards + durable backups outside `Assets/`/`Temp/`/`/tmp/`.
> 3. **Serialized `dotnet build` Only:** Never run concurrent `dotnet build` commands — both `.csproj` files share `Temp/bin/Debug/`. Always serialize via `${TMPDIR:-/tmp}/canal420_build.lock`.

---

## 2. Executable Commands, Isolation Status & Side-Effect Classification

> **Command Classification Discipline (Stage 1.5):** Commands below are strictly separated into **(A) Executed & Verified** during Stage 1, **(B) Reconstructed Safe Selection (`UNRUN`)** statically derived from Stage 1 evidence, and **(C) Blocked / Proposed** commands that must NOT run against the host until their prerequisites land.

### 2.1.A. Executed & Verified Commands (Stage 1 Baseline `C420-AUDIT-20261216-5c74d55`)

All Unity commands below were executed strictly against an isolated disposable copy outside the production workspace:

```bash
# 1. [EXECUTED — PASS, Check A] Serialized C# Compilation Check (0E/0W, 4.409 s; writes only Temp/)
LOCK="${TMPDIR:-/tmp}/canal420_build.lock"
while ! mkdir "$LOCK" 2>/dev/null; do sleep 0.5; done
trap 'rmdir "$LOCK"' EXIT
dotnet build "Assembly-CSharp.csproj" --no-incremental -v minimal && \
dotnet build "Assembly-CSharp-Editor.csproj" --no-incremental -v minimal

# 2. [EXECUTED — PASS, Check B1] Headless Scene & Geometry Validation Gate (Cat B1: opens SampleScene if not active; 0 disk writes; 56.09 s cold)
/Applications/Unity/Hub/Editor/6000.5.0f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit -projectPath "<disposable_copy>" \
  -executeMethod Canal420.EditorTools.Canal420SceneValidator.ValidateAllBatch \
  -logFile /tmp/c420_validate.log

# 3. [EXECUTED — FAIL (Expected Cold-CI Evidence QA-003), Check B2b] Isolated M1VisualShaders Metal GPU Check (43.30 s; srp_code=1 pre-render)
/Applications/Unity/Hub/Editor/6000.5.0f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -projectPath "<disposable_copy>" \
  -runTests -testPlatform EditMode \
  -testFilter Canal420.EditorTools.Canal420LightingTests.M1VisualShadersCookiesWindowsAndParticlesInvariants \
  -testResults /tmp/c420_m1_metal.xml -logFile /tmp/c420_m1_metal.log
```

*(Note: Check B2 also executed the `25` non-`PlayerPrefs` EditMode tests in `Canal420LightingTests`, yielding **`24` PASS, `1` FAIL** [`M1VisualShaders`, preserved as `QA-003` evidence] and `8` skipped for `PlayerPrefs` isolation; see [EDITMODE_ISOLATED_RUN_RESULTS.json](../Audit/Evidence/EDITMODE_ISOLATED_RUN_RESULTS.json).)*

### 2.1.B. Safe Explicit 25-Test EditMode Selection (`EXECUTED & VERIFIED` in `B0-02`)

> **Status: `EXECUTED & VERIFIED` (`B0-02`, 2026-12-16).** Derived from `runs[1].per_test_results` in [EDITMODE_ISOLATED_RUN_RESULTS.json](../Audit/Evidence/EDITMODE_ISOLATED_RUN_RESULTS.json) and statically cross-checked against `Assets/Scripts/Editor/Canal420LightingTests.cs`: **explicitly excludes `M3VerbsInventoryModalsSettingsAndMainMenuInvariants`** (still gated until `B0-03` isolates host `PlayerPrefs`). Verified **`25/25` PASS** in both `-nographics` (static HLSL `UnityPerMaterial` CBUFFER audit) and Metal GPU (offscreen `cam.Render()` warmup + `ShaderUtil.GetSRPBatcherCompatibilityCode == 0`), plus `8/8` `[Category("ReadOnly")]` and `4/4` `B0_01_*`/`B0_02_*` tests. Use this explicit filter until `B0-03` unlocks full `26/26` + `7/7`.

```bash
# [EXECUTED & VERIFIED — B0-02] Explicit 25-test non-PlayerPrefs EditMode selection (excludes M3 and all PlayMode tests)
SAFE_25_FILTER="\
Canal420.EditorTools.Canal420LightingTests.AllDaysPreserveIndoorRulesAndBlackoutProgression;\
Canal420.EditorTools.Canal420LightingTests.AllMotivatedLightsCastContainedShadowsAndLowSaturation;\
Canal420.EditorTools.Canal420LightingTests.AudioAssetsAllHavePreloadAudioDataEnabled;\
Canal420.EditorTools.Canal420LightingTests.BrightShadowsAndFullBrightnessSettingsWorkSelectively;\
Canal420.EditorTools.Canal420LightingTests.FaucetSplashParticleSystemBuildsWithoutDurationWarning;\
Canal420.EditorTools.Canal420LightingTests.GameplayFlowSequencingAndLightRecoveryInvariants;\
Canal420.EditorTools.Canal420LightingTests.GeometryAnchorsAndDoorsRemainUntouched;\
Canal420.EditorTools.Canal420LightingTests.HorrorScreenOverlayFlashStaysVisibleForMinFrames;\
Canal420.EditorTools.Canal420LightingTests.InternalBoxProjectedReflectionProbesConfigured;\
Canal420.EditorTools.Canal420LightingTests.M1VisualShadersCookiesWindowsAndParticlesInvariants;\
Canal420.EditorTools.Canal420LightingTests.M2AudioBusesLimiterRainDesyncSpectrumAndSilenceInvariants;\
Canal420.EditorTools.Canal420LightingTests.M4NarrativeCohesionDay3VertigoEnvironmentalLoreAndClocksInvariants;\
Canal420.EditorTools.Canal420LightingTests.P0StabilityAudioPerformanceAndUiInvariants;\
Canal420.EditorTools.Canal420LightingTests.P1PauseProjectorDoorAndAudioMixInvariants;\
Canal420.EditorTools.Canal420LightingTests.Phase2RetroSurfacesArtworksAndHudSuppressionInvariants;\
Canal420.EditorTools.Canal420LightingTests.Phase3SkinnedRigPsychologicalEventsAndClimaxInvariants;\
Canal420.EditorTools.Canal420LightingTests.Phase3StimulantWatchersDomesticHorrorAndTrapIntegrity;\
Canal420.EditorTools.Canal420LightingTests.Phase4VisualBugFixesAndWholeHouse3DModelOverhaul;\
Canal420.EditorTools.Canal420LightingTests.ProceduralCRTFeedHoistedSamplersPreserveExactPixels;\
Canal420.EditorTools.Canal420LightingTests.ProceduralCRTFeedSingleRenderBurstAndTVDay3MinFrames;\
Canal420.EditorTools.Canal420LightingTests.ResolutionAndVSyncDefaultsAndNotchClamping;\
Canal420.EditorTools.Canal420LightingTests.SafeVisorLightOnlyLitWhenRevealedAndPowered;\
Canal420.EditorTools.Canal420LightingTests.SanityEffectsPreventsCrushedBlacksAndProfileIsValid;\
Canal420.EditorTools.Canal420LightingTests.TwoSidedWallsAndNonOccludingLampShades;\
Canal420.EditorTools.Canal420LightingTests.ZeroExternalLightAndZeroSkyboxInScene"

/Applications/Unity/Hub/Editor/6000.5.0f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath "<disposable_copy>" \
  -runTests -testPlatform EditMode \
  -testFilter "$SAFE_25_FILTER" \
  -testResults /tmp/c420_editmode_safe25.xml -logFile /tmp/c420_editmode_safe25.log
```

### 2.1.C. Unlocked (`B0-03` .. `B2-03`) Commands

- **`[UNLOCKED & VERIFIED IN B2-03]` Unfiltered EditMode Suite (`43` tests across 6 domain fixtures under `Canal420.Tests.EditMode`):**
  - `-runTests -testPlatform EditMode` — Verified **`43/43` PASS** in both `-nographics` and Metal GPU with host `~/Library/Preferences/unity.KENOMA.Canal 420.plist` SHA-256 **100% byte-identical**.
- **`[UNLOCKED & VERIFIED IN B2-03]` Native PlayMode Suite (`10` `[UnityTest]` in `Canal420.Tests.PlayMode`, Metal GPU):**
  - `-runTests -testPlatform PlayMode` — Verified **`10/10` PASS** (`0` `Canal420_*` preference keys altered; requires Metal GPU, not `-nographics`, because PlayMode `TickRealtimeProbes` renders `RenderTexture`s).
- **`[CAUTION — CAT C]` `Canal420LightingTests.RunBatchBuildAndAudit()`:**
  - Invokes `MenuBuildResidence()` (gated by 5 pre-rebuild guards + durable backup as of `B0-01`) + `RunAllSuiteBatch()`.
- **`[ACTIVE AS OF B2-03]` Native `.asmdef` Builds (`0E/0W`):**
  - `dotnet build "Canal420.Runtime.csproj" && dotnet build "Canal420.Editor.csproj" && dotnet build "Canal420.Tests.EditMode.csproj" && dotnet build "Canal420.Tests.PlayMode.csproj"` (serialized via `${TMPDIR:-/tmp}/canal420_build.lock`).

> **Note on Clean Clones:** `*.csproj` files are gitignored. On a fresh clone, Unity Editor must generate project files once before `dotnet build` can run.

### 2.1.D. Progressive Per-Block Test Gates (Never Apply `33/33` Prematurely)

| Stage 2 Milestone | Mandatory Automated Test Gate | Host `PlayerPrefs` Rule |
|---|---|---|
| **`B0-01`** | Serialized `dotnet build` (`0E/0W`) + `ValidateAllBatch` (`0E/0W`) + **Safe 25-test filter (§2.1.B)** (`24/25` PASS, ONLY known `M1` cold-CI failure `QA-003` allowed; `0` new failures) + **`B0-01` negative, cancellation, real-hook, durable-backup & `QA-005` marker checks** | `M3` & PlayMode **EXCLUDED**; host `.plist`/Registry SHA-256 unchanged |
| **`B0-02`** | Serialized `dotnet build` (`0E/0W`) + `ValidateAllBatch` (`0E/0W`) + **Safe 25-test filter** (**`25/25` PASS** in `-nographics` AND Metal) + **warmed GPU verification** (rendering a real GPU frame proving `ShaderUtil.GetSRPBatcherCompatibilityCode == 0` on active shaders — static HLSL parsing alone does **NOT** count as GPU proof!) + **negative control** (injected `UnityPerMaterial` mismatch MUST fail both static parser and warmed GPU check) + prior `B0-01` tests | `M3` & PlayMode **EXCLUDED**; host `.plist`/Registry SHA-256 unchanged |
| **`B0-03`** | Serialized `dotnet build` (`0E/0W`) + `ValidateAllBatch` (`0E/0W`) + **Full `26/26` EditMode** (incl. `M3`) + **Full `7/7` PlayMode** (`-testPlatform EditMode -testFilter Canal420PlayModeTests`) + **new `B0-03` isolation tests** + all `B0-01`/`B0-02` tests | **First gate permitting `M3` & `P1`–`P7`:** host `.plist`/Registry SHA-256 MUST remain **100% byte-identical** before & after |
| **`B0-04` .. `B6-02`** | **Cumulative Gate:** Serialized `dotnet build` (`0E/0W`) + `ValidateAllBatch` (`0E/0W`) + **`33/33` baseline tests + EVERY test added in all earlier blocks** (`B0-01`..previous block), plus any block-specific visual/profiling/negative checks (`-testPlatform PlayMode` activates after `B2-03`) | Host `.plist`/Registry & user save dirs strictly untouched |

### 2.2. Side-Effect Categories (Verified in [UNITY_PREFLIGHT.json](../Audit/Evidence/UNITY_PREFLIGHT.json))
- **Category A — Pure Read-Only on Open `SampleScene.unity` (`0` mutations, `0` disk writes):** `Canal420SceneValidator.ValidateOpenScene()`, `Canal420SceneValidator.AuditSceneGeometry()`, and `8` individual EditMode tests (#1, #2, #3, #4, #6, #8, #14, #17 — strictly when `SampleScene.unity` is already open and run via explicit filter).
- **Category B1 — In-Memory Scene / Global / Preview Mutations (`0` OS `PlayerPrefs` writes):** `Canal420SceneValidator.ValidateAllBatch()` (conditionally calls `OpenScene`) and `17` EditMode tests (#5, #7, #9–#13, #15–#16, #18–#24, #26) that mutate live lights/RenderSettings/QualitySettings/VolumeProfile or spawn temp GameObjects (restored in `finally`, can dirty open scene).
- **Category B2 — OS `PlayerPrefs` Writes + PlayMode Transitions (Requires Isolation):** EditMode #25 (`M3VerbsInventoryModalsSettingsAndMainMenuInvariants`), `MenuRunAllSuite()`, `RunAllSuiteBatch()`, and all `7` `Canal420PlayModeTests`.
- **Category C — Destructive Disk Overwrites / Interactive Dialogs (Never Run Unbacked):** `MenuBuildResidence()`, `BuildAndFixCompleteResidence()`, `MenuBakeOcclusionCulling()`, `RunBatchBuildAndAudit()`, `BuildWindowsStandalone()`, `BuildMacOSStandalone()`, `BuildMacOSStandaloneBatch()`.

---

## 3. Stage 1 Isolated Baseline Results (`C420-AUDIT-20261216-5c74d55`)

All runs executed strictly inside a scratch disposable copy outside the production workspace; host `~/Library/Preferences/unity.KENOMA.Canal 420.plist` SHA-256 remained byte-identical (`70d7907606eb9ce3cbb970f995d73ba790a70e6c8fea568f1195798dbff54d53`):

| Check ID | Scope | Duration | Result | Key Verified Outcome |
|---|---|---:|---|---|
| **Check A** | Serialized `dotnet build` (`Runtime` + `Editor`) | `4.409 s` | **PASS** | `0` errors, `0` warnings; `0` tracked files modified |
| **Check B1** | Cold import + `Canal420SceneValidator.ValidateAllBatch` | `56.09 s` | **PASS** | `Validation=0E/0W`, `SpatialAudit=0E/0W`, exit `0` |
| **Check B2** | `25` non-`PlayerPrefs` EditMode tests (`-nographics`) | `68.17 s` (`2.077 s` NUnit) | **`24/25` PASS, `1` FAIL** | Failed: `M1VisualShaders` (`L3350`, `LowPolyDirtyLit` `srp_code=1`); `8` `PlayerPrefs` tests intentionally skipped |
| **Check B2b** | Isolated `M1VisualShaders` rerun with Metal GPU | `43.30 s` (`0.720 s` NUnit) | **FAIL** | Same `srp_code=1` before first render; Check B4 proved all 5 rendered shaders flip to `srp_code=0` post-render (`QA-003`) |
| **Check B3** | §11 Graybox Persistence Experiment (`12` edits, `5` phases) | `20.15 s` | **PASS (Empirical Proof)** | Confirmed Save/Reopen preserves edits; `MenuBuildResidence` wipes subtree edits, duplicates reparented `Cinzeiro_MesaCentro`, and `PrepareGameGeometry` leaks `2` `PropSelectionRoot` markers (`QA-005`) |
| **Check B4** | Apple M5 Metal 4 Telemetry & `VIS-01..10` Captures | `60.89 s` | **PASS (Empirical Proof)** | `10/10` PNGs rendered; `4,732->2,942` renderers (`126` `Lote_*`); `98.30 MB` assets; **captured live URP warning: `23` shadow maps downgraded in `4096²` atlas** (`QA-010`) |

---

## 4. Complete Catalog of All 33 Tests & 3 Validators

### 4.1. `Canal420SceneValidator.cs` (3 Validators)
| Method | MenuItem / CLI | Category | Coverage & Limitations |
|---|---|---|---|
| `ValidateOpenScene()` (`L49`) | `Canal 420/Validar Referências da Cena Aberta` (prio 10) | **Cat A** | Checks `v53` marker, skybox/sun/lights, 36+ `DayManager` refs, 8 probes, `InventoryState` IDs, audio clips, M1–M4A interactables, `BatchingStatic` exclusions. Returns `void` (does not throw on error). |
| `AuditSceneGeometry()` (`L925`) | `Canal 420/Auditoria Espacial (Z-Fighting, Frestas e Ancoragem)` (prio 11) | **Cat A** | Checks capsule `1.80/0.30/1.65`, perimeter, Z-fighting (`<1.9mm`), grounding, watertight meshes, 5/6 spawns (omits `Spawn_Sofa_Levantar` & real `0.33m` capsule clearance — `PHYSICS-008`), safe niche, climax clear zone (only `quartoFilhas` subtree), rigged silhouettes. Returns `void`. |
| `ValidateAllBatch()` (`L25`) | `-executeMethod ...ValidateAllBatch` | **Cat B1** | Opens `SampleScene.unity` if needed, runs both validators, throws `InvalidOperationException` if errors > 0. Verified `0E/0W` in Check B1. |

### 4.2. `Canal420LightingTests.cs` (26 `[Test]` Methods)
| # | Test Method | Cat | Baseline Run | LOC / Asserts | Key Limitations / Findings |
|---|---|---|---:|---:|---|
| 1 | `ZeroExternalLightAndZeroSkyboxInScene` | A (`[Category("ReadOnly")]`) | PASS (`1.1ms`) | `42 / 18` | Overlaps validator skybox/sun checks |
| 2 | `TwoSidedWallsAndNonOccludingLampShades` | A (`[Category("ReadOnly")]`) | PASS (`5.4ms`) | `47 / 6` | Prefix-based name scan (`Parede_*`, `Cupula_*`) |
| 3 | `AllMotivatedLightsCastContainedShadowsAndLowSaturation` | A (`[Category("ReadOnly")]`) | PASS (`4.1ms`) | `149 / 62` | Reflects 5 private fields |
| 4 | `InternalBoxProjectedReflectionProbesConfigured` | A (`[Category("ReadOnly")]`) | PASS (`1.9ms`) | `45 / 17` | Clean box-blend overlap check |
| 5 | `AllDaysPreserveIndoorRulesAndBlackoutProgression` | B1 | PASS (`28.9ms`) | `208 / 59` | Heavy reflection; brittle exact floats (`QA-009`) |
| 6 | `SanityEffectsPreventsCrushedBlacksAndProfileIsValid` | A (`[Category("ReadOnly")]`) | PASS (`1.0ms`) | `103 / 54` | Reflects 13 private `SanityEffects` fields |
| 7 | `SafeVisorLightOnlyLitWhenRevealedAndPowered` | B1 | PASS (`0.4ms`) | `42 / 12` | Injects `energia_corredor_ativa` |
| 8 | `GeometryAnchorsAndDoorsRemainUntouched` | A (`[Category("ReadOnly")]`) | PASS (`5.2ms`) | `12 / 7` | Hardcoded world coords for 7 anchors (`QA-009`) |
| 9 | `BrightShadowsAndFullBrightnessSettingsWorkSelectively` | B1 | PASS (`1.6ms`) | `73 / 14` | Mutates live `DayManager`/`SanityEffects`/lights |
| 10 | `ResolutionAndVSyncDefaultsAndNotchClamping` | B1 | PASS (`2.0ms`) | `84 / 25` | Mutates `QualitySettings.renderPipeline` |
| 11 | `FaucetSplashParticleSystemBuildsWithoutDurationWarning` | B1 | PASS (`4.6ms`) | `36 / 5` | Clean targeted regression test |
| 12 | `ProceduralCRTFeedHoistedSamplersPreserveExactPixels` | B1 | PASS (`8.2ms`) | `98 / 12` | Reflects 4 private CRT sampler methods |
| 13 | `HorrorScreenOverlayFlashStaysVisibleForMinFrames` | B1 | PASS (`191.8ms`) | `146 / 40` | Mixes 3 subsystems; swaps `DayManager.objectiveHUD` |
| 14 | `AudioAssetsAllHavePreloadAudioDataEnabled` | A (`[Category("ReadOnly")]`) | PASS (`11.6ms`) | `24 / 3` | Clean read-only disk `.meta` invariant |
| 15 | `ProceduralCRTFeedSingleRenderBurstAndTVDay3MinFrames` | B1 | PASS (`21.1ms`) | `74 / 13` | Mutates private CRT timers via reflection |
| 16 | `Phase3StimulantWatchersDomesticHorrorAndTrapIntegrity` | B1 | PASS (`21.0ms`) | **`584 / 146`** | Worst mega-test (33 private members, 6+ subsystems, `QA-008`) |
| 17 | `Phase4VisualBugFixesAndWholeHouse3DModelOverhaul` | A (`[Category("ReadOnly")]`) | PASS (`33.4ms`) | `249 / 56` | Bundled v4x/v5x visual checks; brittle strings/coords |
| 18 | `GameplayFlowSequencingAndLightRecoveryInvariants` | B1 | PASS (`634.2ms`) | `149 / 29` | Synthetic private state injection across 6 components |
| 19 | `Phase2RetroSurfacesArtworksAndHudSuppressionInvariants` | B1 | PASS (`44.2ms`) | `184 / 47` | Asset inspection + 1 temp `ObjectiveHUD` GO |
| 20 | `Phase3SkinnedRigPsychologicalEventsAndClimaxInvariants` | B1 | PASS (`22.5ms`) | **`483 / 107`** | 2nd largest mega-test; mixes rig, mirror, LED, flashlight (`QA-008`) |
| 21 | `P0StabilityAudioPerformanceAndUiInvariants` | B1 | PASS (`29.2ms`) | `107 / 27` | Bundles audio, mirror culling, UI font size |
| 22 | `P1PauseProjectorDoorAndAudioMixInvariants` | B1 | PASS (`3.5ms`) | `133 / 30` | Clean multi-invariant test with 2 temp GOs |
| 23 | `M1VisualShadersCookiesWindowsAndParticlesInvariants` | B1 | **Stage 1 FAIL -> `B0-02` PASS (`-nographics` & Metal)** | `123+ / 34+` | **`QA-003` Resolved in `B0-02`:** `-nographics` static HLSL `UnityPerMaterial` audit (not GPU proof) + warmed Metal GPU `GetSRPBatcherCompatibilityCode == 0` |
| 24 | `M2AudioBusesLimiterRainDesyncSpectrumAndSilenceInvariants` | B1 | PASS (`42.7ms`) | `280 / 69` | Strong Goertzel spectral & rolloff audit |
| 25 | `M3VerbsInventoryModalsSettingsAndMainMenuInvariants` | B1 *(Isolated `B0-03`)* | **Stage 1 SKIPPED -> `B0-03` PASS** | `195 / 52` | Isolated via `PreferenceStore` + `InMemoryPreferencesBackend` (`B0-03`; 0 OS writes) |
| 26 | `M4NarrativeCohesionDay3VertigoEnvironmentalLoreAndClocksInvariants` | B1 | PASS (`8.1ms`) | `214 / 55` | `17` private `.Invoke` calls on `DayManager` |

### 4.3. `Canal420PlayModeTests.cs` (19 `[UnityTest]` Methods — Native `-testPlatform PlayMode`, `PreferenceStore` & `SaveStorageService` Isolated)
| # | Test Method | LOC / Asserts | State Injections & Real-Gameplay Blind Spots |
|---|---|---:|---|
| P1 | `PlayMode_MainMenuLiveShowcaseInputIsolationAndSettingsRoundTrip` | `123 / 45` | `Canal420_FOV=74` wrapped in `try/finally` via `InMemoryPreferencesBackend` (`B0-03`); never clicks buttons or sends real input; skips logo splash. |
| P2 | `PlayMode_AudioRainDesyncOcclusionSilenceAndPausedVolumeUpdates` | `79 / 20` | Unconditional `PlayerPrefs.SetFloat` TearDown removed (`B0-03`); never tests door-open/close occlusion delta or 7-room reverb (`AUDIO-008`). |
| P3 | `PlayMode_Day1ToDay4ProgressionContainersVertigoAndEndScreen` | `121 / 40` | **Severe bypass (`QA-002`):** calls private `ApplyDaySetupImmediate`, injects inventory items, skips 100% of Day 1/2/4 gameplay & 95% of Day 3. |
| P4 | `PlayMode_Day2DoorBeforeTapeAndLatePrescription` | `41 / 8` | Calls `.Interact()` directly without moving/raycasting; stops as soon as `tv.IsDay2NewsActive == true` (never tests sofa/news/`[E]`/transition). |
| P5 | `PlayMode_Day3CluesReplayAndProbeRefresh` | `55 / 13` | `0` `.Interact()` calls; invokes private `HandleTaskCompleted` and sets `WatcherHallucination.hasTriggered` via reflection. |
| P6 | `PlayMode_Day3PortraitBeforePowerSafeAndRoomModal` | `74 / 21` | Strongest interaction test (10 `.Interact()`), but bypasses container lids via `SetContainerAccessBlocked(false)`, teleports, stops before climax attack. |
| P7 | `PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup` | `133 / 39` | Only tests from Day 1; skips keyboard shortcut tests, pause during TV/Safe/Day 4, and `Continue` after returning to Menu. |
| P8 | `PlayMode_B1_04_GameplayPauseMenuResetCassetteAndAudioParity` | `140+ / 20+` | Verifies `QA-SYS-01..05` & `GAMEPLAY-005`: Bathroom Beat D suppression, Day 2 News + Day 4 pause/resume synchronization, menu return door/look reset, Day 2 cassette beckon deferral + doc close tick, `HallucinationTrigger` `OnDisable` camera restore, and runtime audio parity (`B1-04`). |
| P9 | `PlayMode_B1_05_AntiEntrapmentVhsReachabilityAndAudioOcclusionParity` | `200+ / 30+` | Verifies `TEST-PHYS-01` (door/oven/drawer anti-entrapment via `IsOverlappingPlayerCapsule`), `TEST-PHYS-02` (`VHS_AnivMeninas94_Interagir` standing & crouching reachability via `PerformSmartInteractionSearch`), and `TEST-AUD-01` (`ComputeOcclusionWeight` closed/ajar/open + 81-pair 9-room parity `±0.0001f` with `AcousticOccluder` mask) (`B1-05`). |
| P10 | `PlayMode_B2_02_AllSevenInventoryPreviewsAndDomainReloadDisabledThreeCycleReset` | `120+ / 20+` | Verifies all 7 `[I]` 3D item previews instantiate non-batched renderers without `Resources.FindObjectsOfTypeAll` and simulates `QA-SYS-06` (3 consecutive `SubsystemRegistration` + `SceneManager.LoadSceneAsync` cycles with Domain Reload OFF, 0 duplicate `DayManager`/`PlayerController`) (`B2-02`). |
| P11 | `PlayMode_B2_04_ContinueHydratesJournalAndFlagsAcrossSceneReload` | `85+ / 15+` | Verifies `QA-SYS-04`: Day 1->2 journal doc/clue + flag discovery persists via isolated `SaveStorageService`, `Continue` hydrates `[J]` Journal + flags after `SceneManager.LoadSceneAsync("SampleScene")`, and `Novo jogo` cleanly resets save slot, flags & journal (`B2-04`). |
| P12 | `PlayMode_B2_05_AccessibilityReducedFlashingBusSlidersHoldToggleRebindAndLanguage` | `200+ / 40+` | Uses `InputTestFixture` (`AllDeviceInputAlwaysGoesToGameView`) to verify `InputFacade` rebinding (`F -> G` flashlight toggle), `Esc` cancel rebind keeping `GameSettingsUI.IsOpen`, Hold/Toggle Crouch/Sprint/Zoom, `Reduced Flashing` ON (`HorrorScreenOverlay` `<= 0.14f`, `ProceduralCRTFeed` `DeadGlassResidualPulse`, `InteriorLightingController` Day 3 corridor sputter `>= 0.72f`, `FlashlightController` anomaly `>= 0.72f`), `1.35x` subtitles, 4 `AudioBus` sliders, and live `pt-BR <-> en-US` rendered `Text` switching across all 4 settings tabs & `MainMenuUI` (`B2-05`). |
| P13 | `PlayMode_B3_01_ZeroShadowAtlasDowngradesAndGpuPassOptimizations` | `145+ / 24+` | Verifies `0` URP shadow-atlas downgrade warnings across Day 1..3 + all 4 quality tiers (`Baixo..Ultra`) + flashlight ON, lazy `[I]` `640×640` `antiAliasing=1` RT creation on `OpenInspector`, `MirrorHauntController` & `[I]` `NoSSAO` (`SetRenderer(1)`) + `renderShadows=false`, stationary armed-only mirror 20 Hz throttle, and `AtmosphericParticlesController` closed-room & `>10m` cone culling (`B3-01`). |
| P14 | `PlayMode_B3_02_MemoryCookiePortalAndDepthPrimingInvariants` | `63 / 10+` | Verifies `farClipPlane=28m`, `_CanalPortalCount=3`, `shadowDistance` (`12/14/16/18m`), and project runtime `Texture2D` footprint `<= 35 MB` (`B3-02`). |
| P15 | `PlayMode_B3_04_ProfCpu01_IdleHoverZeroCanvasRebuilds` | `82 / 8` | Verifies `PROF-CPU-01`: `0` `Canvas.BuildBatch` rebuilds and clean `CanvasUpdateRegistry` across 120 idle gaze frames and 120 steady hover frames (`B3-04`). |
| P16 | `PlayMode_B3_04_ProfCpu03_CrtAndProbeCullingAndReentry` | `54 / 6` | Verifies `PROF-CPU-03`: `0` `ProceduralCRTFeed` renders and `0` `Probe_Sala` `RenderProbe()` calls while occluded in closed `Banheiro`, plus immediate refresh within `<= 2` frames upon Living Room re-entry (`B3-04`). |
| P17 | `PlayMode_B3_04_ProfCpu04_Day3PeakCorridorMirrorFlashlight` | `46 / 4` | Verifies `PROF-CPU-04`: Day 3 corridor + `energia_corredor_ativa` + flashlight ON + bathroom mirror reflection run with `0` console error/exception logs (`B3-04`). |
| P18 | `PlayMode_B3_05_TestAud01_PoolsReverbDoorOcclusionAndDoppler` | `101 / 20+` | Verifies `TEST-AUD-01` (`Corredor_Oeste -> Banheiro` closed/ajar/open door occlusion + all 7 `CurrentRoomAcousticId` rooms), `AUDIO-002` (`0` converged reverb/LPF writes & stopped silent `dreadProximitySource`), `AUDIO-004` (`RefreshLiveBusVolumesImmediate()` on `foley2DPool`/`foley3DPool`), and `AUDIO-005` (`tvSpatialSource.dopplerLevel == 0f`) (`B3-05`). |
| P19 | `PlayMode_B4_01_ZeroAnchorIdsInPlayMode` | `26 / 4` | Verifies `PrepareGameGeometry` strips all `Canal420AnchorId` and `PropSelectionRoot` markers before PlayMode while preserving `Lote_*` room batches (`>= 125`) (`B4-01`). |

---

## 5. QA Findings Summary (`QA-001`..`QA-010`) & Concrete Stage 2 Additions

| Finding | Priority | Defect Summary | Stage 2 Block | Concrete Fix / Test Addition |
|---|---|---|---|---|
| `QA-001` | **P1** | `149` `BindingFlags.NonPublic` reflection couplings | `B2-03` *(Resolved)* | Replaced with narrow `internal` test seams via `AssemblyInfo.cs` & `EditorAssemblyInfo.cs` (`149 -> 9`, `-94.0%`; only invariant scans remain) |
| `QA-002` | **P1** | PlayMode state-injection bypasses (`0/27` genuine gameplay) | `B6-01` | Add 4 genuine PlayMode walkthrough fixtures (1 per Day) using `InputTestFixture` + real raycasts |
| `QA-003` | **P1** | Cold-batchmode deterministic failure in `M1VisualShaders` | `B0-02` *(Resolved)* | Static HLSL CBUFFER audit in `-nographics` + mandatory warmed GPU `GetSRPBatcherCompatibilityCode == 0` check + negative control (`25/25` PASS) |
| `QA-004` | **P1** | Host OS `PlayerPrefs` pollution + unguarded `Canal420_FOV` leak | `B0-03` *(Resolved)* | Routed all 9 scripts through `PreferenceStore` (`IPreferencesBackend` + `InMemoryPreferencesBackend` surviving `EnterPlayMode` via `SessionState` + `SubsystemRegistration`) + `try/finally` (`31/31` EditMode + `7/7` PlayMode PASS, `0` `Canal420_*` host key diffs) |
| `QA-005` | **P1** | Rebuild wipes manual edits, duplicates reparented props, leaks `PropSelectionRoot` | `B0-01` *(Leak fixed)*, `B4-01`, `B4-02` | Strip `PropSelectionRoot` across all roots (`B0-01` done) + add automated persistence & zero-duplication test (`B4-01`/`B4-02`) |
| `QA-006` | **P2** | `Canal420PlayModeTests` in Editor assembly (`0` `-testPlatform PlayMode` tests) | `B2-03` *(Resolved)* | Moved to `Assets/Tests/PlayMode/` (`Canal420.Tests.PlayMode.asmdef`) via `AssetDatabase.MoveAsset`, migrated to `SceneManager.LoadSceneAsync`, `10/10` PASS under `-testPlatform PlayMode` |
| `QA-007` | **P2** | Undocumented `[InitializeOnLoad]` auto-test runner mutating live Editor state | `B0-01` *(Resolved)* | Gate behind off-by-default `EditorPrefs` opt-in (`Canal420_EnableAutoTests`) |
| `QA-008` | **P2** | Monolithic mega-tests (`584` LOC) & redundant double validator run in `RunAllSuiteBatch` | `B0-02` + `B2-03` *(Resolved)* | Removed duplicate validator call in `RunAllSuiteBatch` & added `[Category("ReadOnly")]` (`B0-02`); split `Canal420LightingTests` (`6,194` LOC) into 6 cohesive domain fixtures (`B2-03`) |
| `QA-009` | **P2** | Brittle hardcoded float/coord assertions & `void` non-failing menu runners | `B0-02` *(Partial)*, `B2-03` | `RunAllSuiteBatch` runs `ValidateAllBatch` once & throws (`B0-02`); use range/invariant contracts (`B2-03`) |
| `QA-010` | **P2** | No PlayMode performance/memory/shadow-atlas regression gate (`23`-map overflow) | `B3-01` *(Shadow-atlas gate done)*, `B6-01` | `PlayMode_B3_01` enforces `0` URP shadow-atlas downgrades across Day 1..3 + `Baixo..Ultra` (`Stage2_Post_B3_01.json`); full `Unity.PerformanceTesting` `PROF-CPU-01..04` gate completes in `B3-04`/`B6-01` |

---

## 6. Complete 27-Row Replayable Regression Matrix (`REG-01`..`REG-27`)

> **Verification Level Taxonomy:** `Unverified` · `Source Inspection` · `Compilation` · `State Injection` · `Automated Interaction` · `Genuine Gameplay` (**currently `0/27` automated flows reach `Genuine Gameplay`**).

| ID | System / Day | Exact Gameplay Path & Runtime Symbols | Current Level | Existing Test(s) | Critical Gap & Required Stage 2 Test |
|---|---|---|---|---|---|
| `REG-01` | Main Menu | Cold launch -> `KENOMA.png` intro -> `MainMenuUI.EnterMainMenuShowcase` (`CRTFeedMode.MainMenuStandby`, `timeScale=1`) | `Automated Interaction` | `P1` *(skipped W1)* | Logo splash & mouse/gamepad UI focus untested (`B6-01`) |
| `REG-02` | Main Menu | Click `Jogar` / `Novo jogo` -> reset checkpoint -> Day 1 fade & `Spawn_Dia1` | `Source Inspection` | None | Full button click -> opening fade -> control unlock (`B6-01`) |
| `REG-03` | Main Menu | Click `Continuar` (`Dia X`) -> load Day 2/3 checkpoint (`Canal420_SavedDay` / JSON save) | `State Injection` | `M3` *(skipped W1)* | Actual `Continue` click + Journal/door integrity (`B1-04`, `B2-04`, `B6-01`) |
| `REG-04` | Day 1 | Walk to Bathroom -> raycast `[E]` `lavar_rosto` (`FaucetWaterController`) | `Source Inspection` | EditMode #11 (build only) | Real walk + raycast + wash face + objective (`B6-01`) |
| `REG-05` | Day 1 | Corridor -> `checar_secretaria` (`Secretaria_Eletronica_D1`, `[TAVARES]` subtitle queue) | `Source Inspection` | None | Playback, subtitles, objective progression (`B6-01`) |
| `REG-06` | Day 1 | Locked office attempt -> `Pratinho_Chaves_Copa` (`chave_escritorio`) -> unlock `Porta_Escritorio_Pivot` | `Source Inspection` | Validator / `P3` lock only | Locked prompt -> pickup toast -> unlock + swing (`B6-01`) |
| `REG-07` | Day 1 | Office -> `olhar_papeis` (Doc #1 + Journal) & `checar_calendario` (Oct/95) | `Source Inspection` | Validator only | Document reader open/close, Journal entry, deferred completion (`B1-04`, `B6-01`) |
| `REG-08` | Day 1 | TV without batteries -> `Gaveta_Utilitaria_Cozinha` -> `pilhas_controle` | `Source Inspection` | Validator only | Drawer animation + interior gating + battery pickup (`B6-01`) |
| `REG-09` | Day 1 | Sit `Sofa_Sala` (`SofaTVProxy`, `38°` look) -> tune `CH 04->09->17->420` -> Day 1->2 transition | `Source Inspection` | EditMode CRT pixel only | **Major blind spot:** 0% automated TV tuning & Day 1->2 transition (`B6-01`) |
| `REG-10` | Day 2 | Wake `Spawn_Dia2` (Depressant `1.242 m/s`, smooth `0.16s`, drop `0.11m`, sprint disabled) | `State Injection` | `P3` (`ApplyDaySetupImmediate`) | Real input speed/sprint block/camera drop (`B6-01`) |
| `REG-11` | Day 2 | Read mandatory `frascos_calmantes_dia2` (Doc #2) — early & late orderings | `Automated Interaction` | `P4` *(late only)* | Early-prescription route & Journal persistence (`B6-01`) |
| `REG-12` | Day 2 | Answering machine -> Bathroom `Fita_Cassete_D2` (`fita_secretaria`) -> `secretaria_fita_dia2` playback | `Automated Interaction` | `P4` *(skipped W1)* | Raycast, mirror doorway apparition, non-overlapping beckon SFX (`B1-04`, `B6-01`) |
| `REG-13` | Day 2 | Corridor triggers: `vulto_corredor`, `quadros_familia_alterados`, `Trigger_3_SussurrosPorta` | `Source Inspection` | Validator / EditMode #18 | **Major blind spot:** 0% PlayMode collider trigger walk-through (`B6-01`) |
| `REG-14` | Day 2 | Optional VHS `NÃO APAGAR / 94` -> `vcr_visor_opc` (`Date1009` flash) | `State Injection` | EditMode M4 | Real VCR insert + `Fita_VHS_2_Grp` sync + `PHYSICS-004` LOS (`B1-05`, `B6-01`) |
| `REG-15` | Day 2 | Locked corridor door after tape -> `CanStartDay2News` -> Sit + News + `[E]` resistance -> Day 3 | `Automated Interaction` *(partial)* | `P4` *(stops at news active)* | **Major blind spot:** News broadcast, `[E]` resistance, end pose, Day 2->3 cut (`B6-01`) |
| `REG-16` | Day 3 | Blackout (`03:12:00` clock, no pre-pill lock, systemic vertigo + 2 stimulant doses, zero phone ring) | `State Injection` | `P3` (reflection) | Physical 2-dose swallow, vertigo escalation, zero phone ring runtime (`B6-01`) |
| `REG-17` | Day 3 | Kitchen drawer -> `lanterna_dia3` (`[F]` toggle, `[V]` focus, wall pullback, anomaly flicker) | `State Injection` | `P3` (item injection) | Real drawer pickup + `[F]`/`[V]` input + pullback (`B6-01`) |
| `REG-18` | Day 3 | Bathroom toolbox -> `fusivel_reserva` -> Kitchen `Quadro_Forca` -> `energia_corredor_ativa` | `Automated Interaction` *(bypassed lids)* | `P6` *(skipped W1)* | Real toolbox/breaker lid animations & circuit flicker restore (`B6-01`) |
| `REG-19` | Day 3 | 10/09 Clues (Docs #3–#9): Planner, Note, Sep/94 Cal., Coat -> `chave_arquivo_pessoal` -> 1994 Newspaper | `State Injection` | `P5` (0 `.Interact()`) | Physical coat/file-drawer unlock, doc reads, chemical crash (`B6-01`) |
| `REG-20` | Day 3 | Portrait fall (`FallingPictureFrame`) -> `Cofre_Parede_1009` (no-power, wrong years, `1009`, latch, brass key) | `Automated Interaction` | `P6` (`PressDigit` direct) | Wrong-year flash, keypad UI/gamepad, 3D keys, camera handoff (`B6-01`) |
| `REG-21` | Day 3 | Unlock `Porta_Quarto_Pivot` -> `Quarto_Filhas` (5 props) -> door slam -> blackout -> turn around -> Margaret attack | `Automated Interaction` *(partial)* | `P6` *(stops at transition)* | **Major blind spot:** All 5 props, 18s timer, slam, Margaret spawn/lunge, Day 3->4 cut (`B6-01`) |
| `REG-22` | Day 4 | `Spawn_Dia4_QuartoFilhas` (`130°`, `Y=1.30m`) -> 3 gaze/`[E]` confession beats -> `MainMenuUI.ShowEndScreen` | `State Injection` | `P3` *(skips routine!)* | **Critical 0% gap:** Entire `RunDay4PreludeEndingRoutine` & end screen buttons (`B6-01`) |
| `REG-23` | UI / Settings | `GameSettingsUI` (`[ESC/O/F1]`): 4 tabs, quality presets, AA, res, brightness, VSync, volume, subtitles, FOV, headbob | `State Injection` / Partial | EditMode #9/#10/#25; `P1`/`P2`/`P7` | UI click round-trips, live quality swap, bus sliders, reduced flashing (`B2-05`, `B6-01`) |
| `REG-24` | UI / Pause | Pause during gameplay, Day 1 TV tuning, **Day 2 News**, Safe `1009`, Document Reader, **Day 4 epilogue** | `Automated Interaction` *(partial)* | `P7`, `P1` | Pause during Day 2 News, Safe keypad, Doc Reader & Day 4 (`B1-04`, `B6-01`) |
| `REG-25` | UI / Modals | Doc Reader, Journal `[J]`, 3D Inventory `[I]` (Layer 31), Objective HUD `[TAB]` (never closes modals), restore guarantees | `Automated Interaction` | `P7` *(skipped W1)* | Input shortcut overlap, `[TAB]` isolation, Layer 31 RT lazy alloc (`B2-01`, `B3-04`, `B6-01`) |
| `REG-26` | Lifecycle | `ReturnToMainMenuFromSettings` cleanup + `Continue` + 3-cycle Day 1->4->Menu->Day 1 memory soak | `Automated Interaction` *(Day 1 only)* | `P7` *(skipped W1)* | Return from Day 2/3/4, closed doors (`GAMEPLAY-003`), 3-cycle soak (`PROF-CPU-02`, `B6-01`) |
| `REG-27` | Env Lore | Optional inspectables (`fogao_opc`, `prato_forno_opc`, `geladeira_bilhetes_opc`, clocks, 3 VHS tapes) | `Automated Interaction` *(oven only)* | `P3` (oven); EditMode M4 | Standing/crouching raycast reachability across all optional props (`B1-05`, `B6-01`) |

---

## 7. Targeted Verification Probes (`PROF-CPU`, `TEST-PHYS`, `TEST-AUD`, `QA-SYS`) — Currently Unrun

> **Status Notice & Pre-Change Baseline Rule:** Every procedure below is **DEFINED & UNRUN** in Stage 1. Before landing any optimization block (`B2-02`, `B3-01`..`B3-05`), run the applicable runtime `PROF-CPU`/`VIS-11..12` probes on an **isolated, equivalent pre-change baseline** and store the output separately from the immutable Stage 1 EditMode captures (`C420-AUDIT-20261216-5c74d55`). If runtime telemetry is unavailable, retain `N/A` and make zero unsupported speedup claims.

### 7.1. CPU & Memory Profiling Probes (`PROF-CPU-01`..`04`)
- **`PROF-CPU-01` (Steady Idle & Hover — `PERF-CPU-001`, `PERF-CPU-005`):** 300 frames in Day 1 Living Room (`Spawn_Dia2` looking at wall vs hovering `TV_Sala`). Target: `0` idle `Canvas.BuildBatch` calls/frame, `0 B/frame` steady `GC.Alloc` in `InteractionSystem.Update`.
- **`PROF-CPU-02` (3-Cycle Transition & Memory Soak — `PERF-CPU-002`, `PERF-CPU-009`):** `3× (MainMenu -> Day 1 -> Day 2 -> Day 3 -> Day 4 -> EndScreen -> Play Again)`. Target: reduced `ApplyDaySetupImmediate` spike, `0` monotonic growth in live `Material`/`Texture2D`/`RenderTexture`/`AudioClip` counts.
- **`PROF-CPU-03` (Off-Room CRT Culling — `PERF-CPU-003`):** Day 2 Autonomous News active while player stands inside closed `Banheiro`. Target: `0` `RenderFrameNow` calls and `0` `Probe_Sala.RenderProbe` calls while occluded.
- **`PROF-CPU-04` (Day 3 Peak Load & Audio DSP — `PERF-CPU-007`, `AUDIO-002`):** Day 3 Corridor restored + flashlight `[F]`/`[V]` + vertigo + sputter + mirror visible. Measure `SanityEffects.Update`, `MirrorHauntController.LateUpdate`, and `Audio.DSPLoad %`.

### 7.2. Physics, Audio & Gameplay Regression Probes (`TEST-PHYS`, `TEST-AUD`, `QA-SYS`)
- **`TEST-PHYS-01` (`PHYSICS-001`):** Stand inside `Porta_Banheiro_Pivot`, `Porta_Forno_Pivot`, and `Gaveta_Utilitaria_Cozinha` swing/slide footprint, close/open until settled, apply WASD `CharacterController.Move` -> assert non-zero displacement (not wedged).
- **`TEST-PHYS-02` (`PHYSICS-004`):** From `Z = -4.60` standing (`Y = 1.65`) and crouching (`Y = 0.96`), raycast all 5 `Rack_TV` interactables -> assert `VHS_AnivMeninas94_Interagir` unobstructed.
- **`TEST-AUD-01` (`AUDIO-001`, `AUDIO-008`):** Measure `ComputeOcclusionWeight()` from `Corredor_Oeste` to `Banheiro` with `Porta_Banheiro_Pivot` closed (`>= 1.0`), ajar (`~0.45`), and open (`~0.0`), plus `CurrentRoomAcousticId` across all 7 rooms.
- **`TEST-AUD-02` (`AUDIO-003`):** Feed identical overdrive impulses into `Canal420MasterLimiter.ProcessBuffer()` at `44.1 kHz`, `48 kHz`, and `96 kHz` -> assert ceiling `<= 0.98`, `0` NaN/Inf, and equivalent millisecond decay curves.
- **`QA-SYS-01`..`06` (`GAMEPLAY-001..004`, `ARCH-006`):** Cross-wall Beat D check from Bathroom `(-3.65, 0.02, 5.40)`; Pause on Day 4 & Day 2 News; Door closed check after `ReturnToMainMenu` -> `Continue`; Journal persistence across `Continue`; Day 2 cassette non-overlap (`> 6.2s` before `BulbFlickerBuzz`); 2 consecutive Fast Enter Play Mode cycles with Domain Reload OFF.

---

## 8. 12-Domain Validation Map & Persistence/Visual Procedures

| Domain | Automated Gate(s) | Visual / Manual / Profiling Procedure |
|---|---|---|
| 01 Architecture | `dotnet build` (`0E/0W`), `.asmdef` build, `B2-03` EditMode/PlayMode | `QA-SYS-06` Fast Enter Play Mode; verify 0 missing scripts in `SampleScene.unity` |
| 02 Hygiene | `ValidateAllBatch`, GUID/meta parity check, `M1` | Verify `0` missing scripts in `DefaultVolumeProfile.asset` & `0` broken links across 15 docs |
| 03 CPU/Memory | `PROF-CPU-01..04` (`Unity.PerformanceTesting`) | 3-cycle soak heap/object count check (`B6-01`) |
| 04 GPU/URP | `M1VisualShaders` (cold CI + Metal), `LogAssert.NoUnexpectedReceived` | `VIS-01..12` Metal/DX11 capture + `ProfilerRecorder` counters + `Texture2D` memory check |
| 05 Graybox/Persistence | `ValidateAllBatch`, `AuditSceneGeometry`, Check B3 automated replay | Save/Reopen -> Capture to `Canal420SceneOverrides.asset` -> 2× `MenuBuildResidence` -> `PrepareGameGeometry` (`0` lost overrides, `0` duplicates, `0` leaked `PropSelectionRoot`) |
| 06 Lighting/Shaders | `Canal420LightingTests` (lighting/probe/sanity invariants) | `VIS-01..12` luminance/clipping/blackout & `VIS-12c` PlayMode Static Batching window verification |
| 07 Physics | `AuditSceneGeometry` (expanded 6-spawn + swing + collider checks) | `TEST-PHYS-01..02` + manual walk-around Dining Table, Fridge, Valet Chair |
| 08 Audio | `M2Audio...`, `AudioAssetsAllHavePreloadAudioDataEnabled`, `P2` | `TEST-AUD-01..02` + SHA-256 check proving `76/76` audio binaries byte-identical (`ADR-005`) |
| 09 Gameplay/Narrative | `M4`, `P3`–`P7`, new Day 1–4 walkthrough tests (`B6-01`) | Full `REG-01..27` verification + `roteiro_completo_canal_420.md` parity |
| 10 QA/Regression | All EditMode + PlayMode tests in cold `-batchmode` | Host `.plist`/Registry SHA-256 unchanged before/after full suite (`QA-004`) |
| 11 Build/Release | Standalone macOS ARM64 + Windows64 build scripts (`B5-01`) | Launch built players on clean user profiles; inspect `Player.log` (`0` errors/null shaders) |
| 12 Independent Review | Stage 3 fresh independent non-Swarm full replay against `C420-AUDIT-20261216-5c74d55` | Independent sign-off per Section 9 below |

---

## 9. Stage 3 Independent Replay Scenarios & Fixed Acceptance Criteria

A fresh, independent Stage 3 reviewer (having written **zero** Stage 2 code and using **no Swarm** per `ADR-009`) MUST execute the following replay package against `C420-AUDIT-20261216-5c74d55`:

1. **Replay 1 — Clean Compilation & Cold-CI Full Test Suite (Hermetic):**
   - *Criteria:* Serialized `dotnet build` = `0E/0W`; `ValidateAllBatch` = `0E/0W`; `100%` of EditMode (`-testPlatform EditMode`) and PlayMode (`-testPlatform PlayMode`) tests (including all newly added Stage 2 tests) PASS in cold `-batchmode`, plus warmed GPU shader verification (`QA-003`), with host `PlayerPrefs` SHA-256 **byte-identical**.
2. **Replay 2 — Manual Edit Persistence & Zero-Duplication Replay:**
   - *Criteria:* Edit `Cabo_J_Curvo` transform, swap a material, delete a prop, capture via `Canal 420/Capturar Edições Manuais`, run `MenuBuildResidence()` twice -> `100%` overrides persist, `0` duplicate objects, `0` `PropSelectionRoot` remaining after `Canal420ProcessGameScene`.
3. **Replay 3 — End-to-End Genuine Gameplay Playthrough (`REG-01`..`REG-27`):**
   - *Criteria:* Complete Days 1–4 via real player controls (including out-of-order routes: prescription last, portrait before power, skipping stimulants, pausing during Day 2 News & Day 4, `Return to Main Menu` -> `Continue` preserving `[J]` Journal and closed doors) with `0` softlocks, `0` door entrapments, `0` cross-wall triggers, and `0` console errors.
4. **Replay 4 — Visual, Photometric & PlayMode Performance Delta (`VIS-01`..`VIS-12` + `PROF-CPU-01..04`):**
   - *Criteria:* `0` URP shadow-atlas downgrade warnings; `VIS-12c` PlayMode windows free of full-pane frost/parallax bugs (`LIGHT-001`); `Texture2D` memory `<= 35 MB`; Cookie Atlas `<= 2 MB`; `0` idle `Canvas.BuildBatch` & `0 B/frame` idle `GC.Alloc`; `0` CRT work while occluded in Bathroom; `0` monotonic leak across 3-cycle soak; `ADR-006` chiaroscuro preserved (`0.00%` unwanted clipping, non-crushed blackout).
5. **Replay 5 — Standalone Player Smoke & Inviolable Governance Audit:**
   - *Criteria:* Built macOS & Windows standalone players launch cleanly with `0` shader/audio/script errors in `Player.log`; `main` untouched at `a585949`; all `76/76` audio binaries byte-identical to `PREFLIGHT_MANIFEST.json` (`ADR-005`); `0` broken relative links across all 15 canonical docs.
