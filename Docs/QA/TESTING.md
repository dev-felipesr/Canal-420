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

Canal 420 currently contains **33 automated tests** (`1,188` assertions across `4,990` LOC) and **3 static scene validators** (`2,297` LOC), all compiled inside `Assembly-CSharp-Editor` (`0` `.asmdef` files):

| File | Entries | LOC | Asserts | `BindingFlags.NonPublic` | Runner Platform | Key Caveat |
|---|---:|---:|---:|---:|---|---|
| `Assets/Scripts/Editor/Canal420LightingTests.cs` | `26` `[Test]` | `4,217` | `997` | `109` | `-testPlatform EditMode` | Has undocumented `[InitializeOnLoad]` auto-runner (`QA-007`); Test #23 fails in cold batchmode (`QA-003`); Test #25 writes host `PlayerPrefs` (`QA-004`). |
| `Assets/Scripts/Editor/Canal420PlayModeTests.cs` | `7` `[UnityTest]` | `773` | `191` | `15` | **`-testPlatform EditMode`** *(NOT PlayMode!)* | Lives in Editor assembly (`QA-006`); `-testPlatform PlayMode` discovers **`0` tests**! Always writes host `PlayerPrefs` in `[UnityTearDown]` (`QA-004`); heavy state-injection bypasses (`QA-002`). |
| `Assets/Scripts/Editor/Canal420SceneValidator.cs` | `3` static methods | `2,297` | N/A | `1` | `-executeMethod` / MenuItem | `ValidateOpenScene` & `AuditSceneGeometry` are pure read-only `void` (exit `0` even on errors!); use `ValidateAllBatch` for CI exit gating (`QA-009`). |

> **CRITICAL SAFETY WARNINGS (Current `v53` Baseline):**
> 1. **OS `PlayerPrefs` Pollution (`QA-004`):** Running `M3VerbsInventoryModalsSettingsAndMainMenuInvariants` or any of the 7 `Canal420PlayModeTests` writes directly to host OS `~/Library/Preferences/unity.KENOMA.Canal 420.plist` (macOS) or `HKCU\Software\KENOMA\Canal 420` (Windows). Snapshot and restore the `.plist`/Registry key until Block `B0-03` lands!
> 2. **Silent `[InitializeOnLoad]` Hooks (`GRAYBOX-001`, `QA-007`):** Exiting Play Mode or reloading scripts fires `Canal420GreyboxBuilder.TryAutoBuildOnceOnLoad()` (which can silently overwrite `SampleScene.unity`) and `Canal420LightingTests.TryRunDeferredEditorCheck()` (which runs all 26 EditMode tests once per Editor session). Always back up unsaved scene edits outside `Assets/` until Block `B0-01` lands.
> 3. **Serialized `dotnet build` Only:** Never run concurrent `dotnet build` commands — both `.csproj` files share `Temp/bin/Debug/`. Always serialize via `${TMPDIR:-/tmp}/canal420_build.lock`.

---

## 2. Executable Commands & Side-Effect Classification

### 2.1. Verified Commands (Run Against Isolated Disposable Copy Until `B0-01`/`B0-03` Land)

```bash
# 1. Serialized C# Compilation Check (0 errors, 0 warnings — safe on workspace; writes only Temp/)
LOCK="${TMPDIR:-/tmp}/canal420_build.lock"
while ! mkdir "$LOCK" 2>/dev/null; do sleep 0.5; done
trap 'rmdir "$LOCK"' EXIT
dotnet build "Assembly-CSharp.csproj" --no-incremental -v minimal && \
dotnet build "Assembly-CSharp-Editor.csproj" --no-incremental -v minimal

# 2. Headless Scene & Geometry Validation Gate (Category B1: opens SampleScene if not active; 0 disk writes)
/Applications/Unity/Hub/Editor/6000.5.0f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit -projectPath "<disposable_copy>" \
  -executeMethod Canal420.EditorTools.Canal420SceneValidator.ValidateAllBatch \
  -logFile /tmp/c420_validate.log

# 3. EditMode Tests (26 tests — NOTE: #23 M1 fails in cold batchmode until B0-02; #25 writes PlayerPrefs until B0-03!)
/Applications/Unity/Hub/Editor/6000.5.0f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath "<disposable_copy>" \
  -runTests -testPlatform EditMode \
  -testFilter Canal420.EditorTools.Canal420LightingTests \
  -testResults /tmp/c420_editmode.xml -logFile /tmp/c420_editmode.log

# 4. PlayMode Tests (7 [UnityTest] — MUST use -testPlatform EditMode until B2-03 creates PlayMode .asmdef!)
# WARNING: Snapshot/restore ~/Library/Preferences/unity.KENOMA.Canal 420.plist until B0-03!
/Applications/Unity/Hub/Editor/6000.5.0f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -projectPath "<disposable_copy>" \
  -runTests -testPlatform EditMode \
  -testFilter Canal420.EditorTools.Canal420PlayModeTests \
  -testResults /tmp/c420_playmode.xml -logFile /tmp/c420_playmode.log
```

> **Note on Clean Clones:** `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` are gitignored (`*.csproj`). On a fresh clone, Unity Editor must generate project files once before `dotnet build` can run. After Block `B2-03` introduces `.asmdef`, build commands update to `Canal420.Runtime.csproj` / `Canal420.Editor.csproj` / `Canal 420.slnx` and PlayMode tests move to `-testPlatform PlayMode`.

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
| 1 | `ZeroExternalLightAndZeroSkyboxInScene` | A | PASS (`1.1ms`) | `42 / 18` | Overlaps validator skybox/sun checks |
| 2 | `TwoSidedWallsAndNonOccludingLampShades` | A | PASS (`5.4ms`) | `47 / 6` | Prefix-based name scan (`Parede_*`, `Cupula_*`) |
| 3 | `AllMotivatedLightsCastContainedShadowsAndLowSaturation` | A | PASS (`4.1ms`) | `149 / 62` | Reflects 5 private fields |
| 4 | `InternalBoxProjectedReflectionProbesConfigured` | A | PASS (`1.9ms`) | `45 / 17` | Clean box-blend overlap check |
| 5 | `AllDaysPreserveIndoorRulesAndBlackoutProgression` | B1 | PASS (`28.9ms`) | `208 / 59` | Heavy reflection; brittle exact floats (`QA-009`) |
| 6 | `SanityEffectsPreventsCrushedBlacksAndProfileIsValid` | A | PASS (`1.0ms`) | `103 / 54` | Reflects 13 private `SanityEffects` fields |
| 7 | `SafeVisorLightOnlyLitWhenRevealedAndPowered` | B1 | PASS (`0.4ms`) | `42 / 12` | Injects `energia_corredor_ativa` |
| 8 | `GeometryAnchorsAndDoorsRemainUntouched` | A | PASS (`5.2ms`) | `12 / 7` | Hardcoded world coords for 7 anchors (`QA-009`) |
| 9 | `BrightShadowsAndFullBrightnessSettingsWorkSelectively` | B1 | PASS (`1.6ms`) | `73 / 14` | Mutates live `DayManager`/`SanityEffects`/lights |
| 10 | `ResolutionAndVSyncDefaultsAndNotchClamping` | B1 | PASS (`2.0ms`) | `84 / 25` | Mutates `QualitySettings.renderPipeline` |
| 11 | `FaucetSplashParticleSystemBuildsWithoutDurationWarning` | B1 | PASS (`4.6ms`) | `36 / 5` | Clean targeted regression test |
| 12 | `ProceduralCRTFeedHoistedSamplersPreserveExactPixels` | B1 | PASS (`8.2ms`) | `98 / 12` | Reflects 4 private CRT sampler methods |
| 13 | `HorrorScreenOverlayFlashStaysVisibleForMinFrames` | B1 | PASS (`191.8ms`) | `146 / 40` | Mixes 3 subsystems; swaps `DayManager.objectiveHUD` |
| 14 | `AudioAssetsAllHavePreloadAudioDataEnabled` | A | PASS (`11.6ms`) | `24 / 3` | Clean read-only disk `.meta` invariant |
| 15 | `ProceduralCRTFeedSingleRenderBurstAndTVDay3MinFrames` | B1 | PASS (`21.1ms`) | `74 / 13` | Mutates private CRT timers via reflection |
| 16 | `Phase3StimulantWatchersDomesticHorrorAndTrapIntegrity` | B1 | PASS (`21.0ms`) | **`584 / 146`** | Worst mega-test (33 private members, 6+ subsystems, `QA-008`) |
| 17 | `Phase4VisualBugFixesAndWholeHouse3DModelOverhaul` | A | PASS (`33.4ms`) | `249 / 56` | Bundled v4x/v5x visual checks; brittle strings/coords |
| 18 | `GameplayFlowSequencingAndLightRecoveryInvariants` | B1 | PASS (`634.2ms`) | `149 / 29` | Synthetic private state injection across 6 components |
| 19 | `Phase2RetroSurfacesArtworksAndHudSuppressionInvariants` | B1 | PASS (`44.2ms`) | `184 / 47` | Asset inspection + 1 temp `ObjectiveHUD` GO |
| 20 | `Phase3SkinnedRigPsychologicalEventsAndClimaxInvariants` | B1 | PASS (`22.5ms`) | **`483 / 107`** | 2nd largest mega-test; mixes rig, mirror, LED, flashlight (`QA-008`) |
| 21 | `P0StabilityAudioPerformanceAndUiInvariants` | B1 | PASS (`29.2ms`) | `107 / 27` | Bundles audio, mirror culling, UI font size |
| 22 | `P1PauseProjectorDoorAndAudioMixInvariants` | B1 | PASS (`3.5ms`) | `133 / 30` | Clean multi-invariant test with 2 temp GOs |
| 23 | `M1VisualShadersCookiesWindowsAndParticlesInvariants` | B1 | **FAIL (`235.6ms`)** | `123 / 34` | **Cold-CI Blocker (`QA-003`):** lazy `GetSRPBatcherCompatibilityCode` |
| 24 | `M2AudioBusesLimiterRainDesyncSpectrumAndSilenceInvariants` | B1 | PASS (`42.7ms`) | `280 / 69` | Strong Goertzel spectral & rolloff audit |
| 25 | `M3VerbsInventoryModalsSettingsAndMainMenuInvariants` | **B2** | **SKIPPED (`PlayerPrefs`)** | `195 / 52` | Writes OS `Canal420_SavedDay` + `PlayerPrefs.Save()` (`QA-004`) |
| 26 | `M4NarrativeCohesionDay3VertigoEnvironmentalLoreAndClocksInvariants` | B1 | PASS (`8.1ms`) | `214 / 55` | `17` private `.Invoke` calls on `DayManager` |

### 4.3. `Canal420PlayModeTests.cs` (7 `[UnityTest]` Methods — All Cat B2, Skipped in Stage 1 for `PlayerPrefs` Isolation)
| # | Test Method | LOC / Asserts | State Injections & Real-Gameplay Blind Spots |
|---|---|---:|---|
| P1 | `PlayMode_MainMenuLiveShowcaseInputIsolationAndSettingsRoundTrip` | `123 / 45` | **Unguarded `Canal420_FOV=74` leak outside `try/finally` (`QA-004`).** Never clicks buttons or sends real input; skips logo splash. |
| P2 | `PlayMode_AudioRainDesyncOcclusionSilenceAndPausedVolumeUpdates` | `79 / 20` | Unconditionally writes `Canal420_MasterVolume` in TearDown; never tests door-open/close occlusion delta or 7-room reverb (`AUDIO-008`). |
| P3 | `PlayMode_Day1ToDay4ProgressionContainersVertigoAndEndScreen` | `121 / 40` | **Severe bypass (`QA-002`):** calls private `ApplyDaySetupImmediate`, injects inventory items, skips 100% of Day 1/2/4 gameplay & 95% of Day 3. |
| P4 | `PlayMode_Day2DoorBeforeTapeAndLatePrescription` | `41 / 8` | Calls `.Interact()` directly without moving/raycasting; stops as soon as `tv.IsDay2NewsActive == true` (never tests sofa/news/`[E]`/transition). |
| P5 | `PlayMode_Day3CluesReplayAndProbeRefresh` | `55 / 13` | `0` `.Interact()` calls; invokes private `HandleTaskCompleted` and sets `WatcherHallucination.hasTriggered` via reflection. |
| P6 | `PlayMode_Day3PortraitBeforePowerSafeAndRoomModal` | `74 / 21` | Strongest interaction test (10 `.Interact()`), but bypasses container lids via `SetContainerAccessBlocked(false)`, teleports, stops before climax attack. |
| P7 | `PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup` | `133 / 39` | Only tests from Day 1; skips keyboard shortcut tests, pause during TV/Safe/Day 4, and `Continue` after returning to Menu. |

---

## 5. QA Findings Summary (`QA-001`..`QA-010`) & Concrete Stage 2 Additions

| Finding | Priority | Defect Summary | Stage 2 Block | Concrete Fix / Test Addition |
|---|---|---|---|---|
| `QA-001` | **P1** | `125` `BindingFlags.NonPublic` reflection couplings | `B2-03` | Replace with narrow `internal` test seams via `InternalsVisibleTo("Canal420.Tests.EditMode")` |
| `QA-002` | **P1** | PlayMode state-injection bypasses (`0/27` genuine gameplay) | `B6-01` | Add 4 genuine PlayMode walkthrough fixtures (1 per Day) using `InputTestFixture` + real raycasts |
| `QA-003` | **P1** | Cold-batchmode deterministic failure in `M1VisualShaders` | `B0-02` | Static HLSL CBUFFER audit in `-nographics` + GPU warmup check so cold CI exits `0` |
| `QA-004` | **P1** | Host OS `PlayerPrefs` pollution + unguarded `Canal420_FOV` leak | `B0-03` | Inject in-memory `IPreferencesBackend` + `try/finally` on all test restorations |
| `QA-005` | **P1** | Rebuild wipes manual edits, duplicates reparented props, leaks `PropSelectionRoot` | `B0-01`, `B4-01`, `B4-02` | Strip `PropSelectionRoot` across all roots + add automated persistence & zero-duplication test |
| `QA-006` | **P2** | `Canal420PlayModeTests` in Editor assembly (`0` `-testPlatform PlayMode` tests) | `B2-03` | Move into `Canal420.Tests.PlayMode.asmdef` using `SceneManager.LoadScene` |
| `QA-007` | **P2** | Undocumented `[InitializeOnLoad]` auto-test runner mutating live Editor state | `B0-01` | Remove auto-execution or gate behind off-by-default `EditorPrefs` opt-in |
| `QA-008` | **P2** | Monolithic mega-tests (`584` LOC) & redundant double validator run in `RunAllSuiteBatch` | `B0-02`, `B2-03` | Remove duplicate validator call immediately; split into domain fixtures + `[Category("ReadOnly")]` |
| `QA-009` | **P2** | Brittle hardcoded float/coord assertions & `void` non-failing menu runners | `B0-02`, `B2-03` | Enforce `*Batch` throwing wrappers with JSON/XML output; use range/invariant contracts |
| `QA-010` | **P2** | No PlayMode performance/memory/shadow-atlas regression gate (`23`-map overflow) | `B3-01`, `B6-01` | Add `Unity.PerformanceTesting` suite across `VIS-01..12` + `LogAssert.NoUnexpectedReceived` |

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

> **Status Notice:** Every procedure below is **DEFINED & UNRUN** in Stage 1 (awaiting Stage 2 implementation and PlayMode `PlayerLoop` execution in Blocks `B1-04`, `B1-05`, `B3-04`, `B3-05`, `B6-01`).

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
| 12 Independent Review | Stage 3 fresh swarm full replay against `C420-AUDIT-20261216-5c74d55` | Independent sign-off per Section 9 below |

---

## 9. Stage 3 Independent Replay Scenarios & Fixed Acceptance Criteria

A fresh Stage 3 verification swarm (having written **zero** Stage 2 code) MUST execute the following replay package against `C420-AUDIT-20261216-5c74d55`:

1. **Replay 1 — Clean Compilation & Cold-CI Full Test Suite (Hermetic):**
   - *Criteria:* Serialized `dotnet build` = `0E/0W`; `ValidateAllBatch` = `0E/0W`; `100%` of EditMode (`-testPlatform EditMode`) and PlayMode (`-testPlatform PlayMode`) tests PASS in cold `-batchmode` with host `PlayerPrefs` SHA-256 **byte-identical**.
2. **Replay 2 — Manual Edit Persistence & Zero-Duplication Replay:**
   - *Criteria:* Edit `Cabo_J_Curvo` transform, swap a material, delete a prop, capture via `Canal 420/Capturar Edições Manuais`, run `MenuBuildResidence()` twice -> `100%` overrides persist, `0` duplicate objects, `0` `PropSelectionRoot` remaining after `Canal420ProcessGameScene`.
3. **Replay 3 — End-to-End Genuine Gameplay Playthrough (`REG-01`..`REG-27`):**
   - *Criteria:* Complete Days 1–4 via real player controls (including out-of-order routes: prescription last, portrait before power, skipping stimulants, pausing during Day 2 News & Day 4, `Return to Main Menu` -> `Continue` preserving `[J]` Journal and closed doors) with `0` softlocks, `0` door entrapments, `0` cross-wall triggers, and `0` console errors.
4. **Replay 4 — Visual, Photometric & PlayMode Performance Delta (`VIS-01`..`VIS-12` + `PROF-CPU-01..04`):**
   - *Criteria:* `0` URP shadow-atlas downgrade warnings; `VIS-12c` PlayMode windows free of full-pane frost/parallax bugs (`LIGHT-001`); `Texture2D` memory `<= 35 MB`; Cookie Atlas `<= 2 MB`; `0` idle `Canvas.BuildBatch` & `0 B/frame` idle `GC.Alloc`; `0` CRT work while occluded in Bathroom; `0` monotonic leak across 3-cycle soak; `ADR-006` chiaroscuro preserved (`0.00%` unwanted clipping, non-crushed blackout).
5. **Replay 5 — Standalone Player Smoke & Inviolable Governance Audit:**
   - *Criteria:* Built macOS & Windows standalone players launch cleanly with `0` shader/audio/script errors in `Player.log`; `main` untouched at `a585949`; all `76/76` audio binaries byte-identical to `PREFLIGHT_MANIFEST.json` (`ADR-005`); `0` broken relative links across all 15 canonical docs.
