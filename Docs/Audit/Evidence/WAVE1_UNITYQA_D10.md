# Canal 420 — Wave 1 Audit Evidence: Domain 10 (QA & Regression) & Isolated Verification Results

- **Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Branch / Revision:** `experimental/nova-versao` @ `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`main` untouched @ `a585949`)
- **Audit Stage / Wave:** Stage 1 (Audit, Analysis, Evidence & Documentation Only) — Wave 1
- **Owner Agent:** `@unityqa`
- **Date (UTC):** `2026-12-16`
- **Host / Engine Environment:** macOS `27.0.1` (`26A434`), Apple M5 (10 CPU cores, 8 GPU cores, Metal 4, 16 GB unified RAM, `2560x1664` Retina), Unity `6000.5.0f1 (88b47c5e7076)`, .NET SDK `10.0.301`

---

## 1. Executive Summary & Epistemic Separation

### 1.1. Access Boundaries & Safeguards Compliance
- **Live Unity MCP Status:** Coordinator directly verified `mcpforunity://instances` returned `instance_count: 0` (live Unity MCP bridge offline/unattached despite `Temp/UnityLockfile` present on disk), and `@unityqa` worker context has no ACL permission for `unity-mcp_unity-mcp-editor`. Updated in [UNITY_PREFLIGHT.json](UNITY_PREFLIGHT.json).
- **Zero Production Mutation Guarantee:** Zero files modified in `Assets/`, `Packages/`, `ProjectSettings/`, `roteiro_completo_canal_420.md`, or Git state. All Unity batchmode checks ran exclusively inside a scratch disposable copy outside the repository (`/Users/felipemacbook/.gemini/antigravity/brain/0054b0ec-fe1c-4686-985c-88dfefbed3cc/scratch/c420_disposable`, deleted after verification).
- **Host `PlayerPrefs` Immutability Proof:** `~/Library/Preferences/unity.KENOMA.Canal 420.plist` SHA-256 remained byte-identical before and after every single Wave 1 run (`70d7907606eb9ce3cbb970f995d73ba790a70e6c8fea568f1195798dbff54d53`, `4,862` bytes). All 8 tests that write OS `PlayerPrefs` (1 EditMode test + 7 PlayMode tests) were intentionally excluded from execution and audited statically.

### 1.2. Epistemic Classification Summary
| Category | Key Verified Facts |
|---|---|
| **Verified Current Implementation (Empirical Runs)** | (1) Serialized `dotnet build` of `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` passed (`0` errors, `0` warnings, `4.41s`). (2) Headless `Canal420SceneValidator.ValidateAllBatch` passed (`Validation=0E/0W`, `SpatialAudit=0E/0W`, `Total=0E/0W`, `0` Unity C# compile errors/warnings). (3) Isolated 25 non-`PlayerPrefs` EditMode tests executed: **`24/25` Passed, `1/25` Failed** (`M1VisualShadersCookiesWindowsAndParticlesInvariants`, exit code `2`). (4) Offscreen Metal 4 capture rendered **10/10** genuine 1920x1080 PNGs (`VIS-01`..`VIS-10`), measured exact scene geometry before/after `Canal420ProcessGameScene` (`4,732 -> 2,942` enabled `MeshRenderer`s across `126` `Lote_*` batches), and measured `98.30 MB` loaded project asset runtime memory. (5) Graybox persistence experiment empirically mapped all 12 manual edit types across save/reopen, regen #1, regen #2, and game-scene processing. |
| **Confirmed Active Defects** | `QA-001` (124 `BindingFlags.NonPublic` reflection couplings across 33 tests), `QA-002` (PlayMode tests rely heavily on state injection/bypasses; 0% genuine input/locomotion/raycast/Day 1/Day 4 coverage), `QA-003` (deterministic cold-batchmode CI failure in `M1VisualShaders` due to lazy shader evaluation in `ShaderUtil.GetSRPBatcherCompatibilityCode`), `QA-004` (host `PlayerPrefs` pollution + unguarded `Canal420_FOV` leak outside `try/finally`), `QA-005` (silent wipe of all manual edits under `Greybox_Arquitetura_v53` + silent object duplication on reparented props + leaked `PropSelectionRoot`), `QA-006` (`Canal420PlayModeTests` in Editor assembly gives 0 tests under `-testPlatform PlayMode`), `QA-007` (undocumented `[InitializeOnLoad]` auto-test runner mutating live Editor state), `QA-008` (monolithic mega-tests up to 584 LOC / 146 asserts + redundant double validator run in `RunAllSuiteBatch`), `QA-009` (void menu runners swallow errors + brittle hardcoded coordinate checks), `QA-010` (`23` simultaneous shadow maps force 2x shadow atlas resolution downgrade on Metal + `ProfilerRecorder` zero-sample limitation outside `PlayerLoop`). |
| **Historical Claims (Unverified / Missing Artifacts)** | `AGENTS.md` and `Logs/Editor.log` report `26/26` EditMode passing in a warm GUI Editor `[AutoCheck]` session, and `AGENTS.md` cites 7 PlayMode tests; however, neither cold CI `-batchmode` compatibility nor genuine end-to-end player walkthrough coverage was verified in CI, and the 8 `PlayerPrefs`-writing tests were not executed here to preserve §4 host isolation. |
| **Hypotheses Requiring Stage 2/3 Verification** | Whether all 7 `Canal420PlayModeTests` pass cleanly in Unity `6000.5.0f1` batchmode once `PlayerPrefs` is refactored behind an injectable `ISaveStore` / `ISettingsStore` abstraction; whether `Canal420/VolumetricLightCone` and `Canal420/PlanarMirror` also return `srp_code = 0` once rendered in a live PlayMode frame. |

---

## 2. Artifact Index (Wave 0 & Wave 1 Evidence)

| Artifact | Path | Contents |
|---|---|---|
| Unity Preflight & Side-Effect Catalog | [UNITY_PREFLIGHT.json](UNITY_PREFLIGHT.json) | Updated MCP status (`instance_count: 0`), 48 MCP schemas catalog, 9 Editor scripts, 4 auto-hooks, Category A/B/C side-effect classification |
| Compilation Check A | [DOTNET_BUILD_RESULT.json](DOTNET_BUILD_RESULT.json) | Serialized `dotnet build` results for `Assembly-CSharp.csproj` & `Assembly-CSharp-Editor.csproj` (`0E/0W`, `4.409s`) |
| Isolated Batch Validators & EditMode Runs | [EDITMODE_ISOLATED_RUN_RESULTS.json](EDITMODE_ISOLATED_RUN_RESULTS.json) | `ValidateAllBatch` (`0E/0W`), 25 non-`PlayerPrefs` EditMode test results (`24P/1F`), Metal GPU rerun of `M1VisualShaders` (`0P/1F`), plist SHA-256 proof |
| §11 Graybox Persistence Experiment | [GRAYBOX_PERSISTENCE_EXPERIMENT.json](GRAYBOX_PERSISTENCE_EXPERIMENT.json) | Empirical before/after diffs across Baseline -> Save/Reopen -> Regen #1 -> Regen #2 -> `Canal420ProcessGameScene` preview |
| §9 Visual Captures & Render Telemetry | [RENDER_TELEMETRY_AND_CAPTURES.json](../../Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json) | Hardware/Metal specs, SRP Batcher before/after render table, scene batching stats, `Profiler.GetRuntimeMemorySizeLong` asset breakdown, 10 capture metadata & luminance histograms, shadow atlas warning |
| §9 Visual Baseline Captures (10 PNGs) | `Docs/Performance/Evidence/Captures/VIS-01..VIS-10*.png` | 10 genuine 1920x1080 URP Metal 4 captures across Main Menu, Living Room/Kitchen, Corridor W->E, East Wing, Master Bedroom, Bathroom, Office, Day 3 Blackout, Day 3 Restored, Day 4 Daughters' Room |

---

## 3. Isolated Execution Results Summary (Checks A, B1–B4)

### 3.1. Check A — Serialized `dotnet build`
- **Lock:** `${TMPDIR:-/tmp}/canal420_build.lock` (POSIX `mkdir` lockdir).
- **Output Path Verification:** Both `.csproj` files target `Temp/obj/$(MSBuildProjectName)` and `Temp/bin/Debug/` — zero tracked files touched.
- **`Assembly-CSharp.csproj`:** Exit `0` | `0` warnings | `0` errors | MSBuild `1.61s` (`1.895s` wall).
- **`Assembly-CSharp-Editor.csproj`:** Exit `0` | `0` warnings | `0` errors | MSBuild `2.39s` (`2.515s` wall).
- **Total:** `4.409s` — **PASS**.

### 3.2. Check B1 — Headless `Canal420SceneValidator.ValidateAllBatch` (Disposable Copy)
- **Command:** `Unity -batchmode -nographics -quit -projectPath <disposable> -executeMethod Canal420.EditorTools.Canal420SceneValidator.ValidateAllBatch`
- **Duration:** `56.09s` (includes clean cold `Library/` import of 853 assets + UPM resolution).
- **Result:** Exit `0` — **PASS** (`Validation=0E/0W`, `SpatialAudit=0E/0W`, `Total=0E/0W`, `0` Unity C# compile errors/warnings, `AutoCheck=false`, `AutoBuild=false`, user `PlayerPrefs` SHA-256 unchanged).

### 3.3. Check B2 & B2b — Filtered 25 Non-`PlayerPrefs` EditMode Tests + Metal GPU Rerun (Disposable Copy)
- **Executed:** 25 of 26 `[Test]` methods in `Canal420.EditorTools.Canal420LightingTests` via `-runTests -testPlatform EditMode -testFilter <25 explicit names>`.
- **Intentionally Skipped (8 of 33 tests) for §4 `PlayerPrefs` Isolation:**
  - `Canal420LightingTests.M3VerbsInventoryModalsSettingsAndMainMenuInvariants` (writes/saves `Canal420_SavedDay` to host `~/Library/Preferences/unity.KENOMA.Canal 420.plist`).
  - All 7 `[UnityTest]` methods in `Canal420PlayModeTests` (`[UnityTearDown]` unconditionally writes `Canal420_MasterVolume` + `PlayerPrefs.Save()`, Test #1 leaks `Canal420_FOV` if aborted, Test #3 writes `Canal420_SavedDay`).
- **Result (`-nographics`):** Exit `2` — **`24` Passed, `1` Failed** (`2.077s` NUnit duration, `68.17s` process).
  - **Failure:** `M1VisualShadersCookiesWindowsAndParticlesInvariants` at `Canal420LightingTests.cs:3350` — `Canal420/LowPolyDirtyLit is not SRP Batcher compatible. Expected: 0 But was: 1`.
- **Metal GPU Diagnostic Rerun (`-batchmode` without `-nographics`, Apple M5 Metal active):** Exit `2` — **STILL Failed** with identical `Expected: 0 But was: 1` (`0.720s` NUnit, `43.30s` process).
- **Definitive Root-Cause Proof (from Check B4 `RENDER_TELEMETRY_AND_CAPTURES.json`):**
  - Before any camera render in cold batchmode, `ShaderUtil.GetSRPBatcherCompatibilityCode(sh, 0)` returned **`1` for EVERY shader**, including Unity's built-in `Universal Render Pipeline/Lit`.
  - After rendering the 10 room captures on Metal, `LowPolyDirtyLit`, `CRTPhosphorDisplay`, `RainyWindowGlass`, `NightWindowBackdrop`, and `Universal Render Pipeline/Lit` ALL flipped to **`0` (SRP Batcher Compatible)**. `VolumetricLightCone` and `PlanarMirror` stayed `1` solely because neither is instantiated/rendered in EditMode.
  - Thus, this is a **confirmed CI test-harness defect (`QA-003`)**, not an actual CBUFFER bug in `LowPolyDirtyLit.shader`.

### 3.4. Check B3 — §11 Graybox Persistence Experiment (Disposable Copy)
Executed via temporary harness inside `c420_disposable` (deleted afterward) testing 12 manual edits across 5 lifecycle states ([GRAYBOX_PERSISTENCE_EXPERIMENT.json](GRAYBOX_PERSISTENCE_EXPERIMENT.json), `20.15s`, Exit `0`):

| Manual Edit Tested | Baseline | Phase 1: Save & Reopen | Phase 2: Regen #1 (`MenuBuildResidence`) | Phase 3: Regen #2 (Repeated) | Persistence Verdict |
|---|---|---|---|---|---|
| Transform shift on `Guarda_Chuva` (`+0.12, 0, -0.05`) | `[-0.081, 1.567, -0.0524]` | `[0.039, 1.567, -0.1024]` (**Preserved**) | `[-0.081, 1.567, -0.0524]` (**WIPED**) | `[-0.081, 1.567, -0.0524]` (**WIPED**) | **Lost silently on rebuild** |
| Transform shift on `Sofa_Sala` (`+0.05, 0, +0.05`) | `[-0.84, 0, -2.08]` | `[-0.79, 0, -2.03]` (**Preserved**) | `[-0.84, 0, -2.08]` (**WIPED**) | `[-0.84, 0, -2.08]` (**WIPED**) | **Lost silently on rebuild** |
| Material override on `Guarda_Chuva/Cabo_J_Curvo` | `M_Wood_Mahogany` | `M_Metal_Dark` (**Preserved**) | `M_Wood_Mahogany` (**WIPED**) | `M_Wood_Mahogany` (**WIPED**) | **Lost silently on rebuild** |
| Mesh swap on `Guarda_Chuva/Ponteira_Guarda_Chuva` | `Mesh_Ponteira_GuardaChuva` | `Mesh_LowPoly_Icosphere1` (**Preserved**) | `Mesh_Ponteira_GuardaChuva` (**WIPED**) | `Mesh_Ponteira_GuardaChuva` (**WIPED**) | **Lost silently on rebuild** |
| Reparent `Cinzeiro_MesaCentro` (`Arch -> Casa_Base`) | Under `Arch` only | Under `Casa_Base` only (**Preserved**) | **BOTH** under `Arch` AND `Casa_Base` (**DUPLICATED!**) | **BOTH** exist (**DUPLICATED!**) | **Orphaned & silently duplicated** |
| New object under `Greybox_Arquitetura_v53` | Absent | Exists (**Preserved**) | Absent (**DESTROYED**) | Absent (**DESTROYED**) | **Destroyed silently on rebuild** |
| New object directly under `Casa_Base` | Absent | Exists (**Preserved**) | Exists (**Preserved**) | Exists (**Preserved**) | **Survives rebuild** (outside arch subtree) |
| New object at scene root (`Manual_Audit_Root_Object`) | Absent | Exists (**Preserved**) | Exists (**Preserved**) | Exists (**Preserved**) | **Survives rebuild** |
| Delete generated prop `Livro_Aberto_Poltrona` | Exists | Deleted (**Preserved**) | Exists (**RESURRECTED**) | Exists (**RESURRECTED**) | **Resurrected silently on rebuild** |
| Added component test (`AudioReverbFilter` without `AudioSource`) | Absent | Rejected by Unity `[RequireComponent(AudioSource)]` | N/A | N/A | Inconclusive for `AudioReverbFilter`; code inspection proves `Greybox_Arquitetura_v53` subtree components are destroyed on rebuild while `Casa_Base`/`SpawnPoints` roots persist (`GetOrCreateRoot`). |

- **Phase 4 (`Canal420ProcessGameScene.OnProcessScene` on PreviewScene):**
  - `PropSelectionRoot` count dropped from **`275 -> 2`** — proving that `PrepareGameGeometry` only strips `PropSelectionRoot` inside `Greybox_Arquitetura_v53` and `Quarto_Filhas/Ambiente_QuartoFilhas_Greybox`, **leaking `PropSelectionRoot` onto reparented/external objects** (the orphaned `Casa_Base/Cinzeiro_MesaCentro` kept its markers).
  - Created `126` `Lote_*` room batches, disabling `1,916` source `MeshRenderer`s (`Guarda_Chuva`: `6/7` parts batched, `1/7` kept enabled). Editable scene on disk remained intact.

### 3.5. Check B4 — §9 Offscreen Metal 4 Visual Captures & Telemetry (Disposable Copy)
Executed on Apple M5 (`Metal`, `12,124 MB` GPU memory reported, `16,384 MB` RAM, `60.89s`, Exit `0`, [RENDER_TELEMETRY_AND_CAPTURES.json](../../Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json)):
- **Scene Geometry Before vs After `Canal420ProcessGameScene`:**
  - Editable scene: `5,414` GOs (`4,522` active), `4,732` enabled `MeshRenderer`s, `0` `Lote_*`, `273` `PropSelectionRoot`s, `5` `SkinnedMeshRenderer`s, `105` unique materials, `372` unique enabled meshes, `139,690` enabled triangles, `213,460` vertices, `26` lights (`15` Spot, `11` Point, `0` Directional, `16` shadow-casting), `8` ReflectionProbes, `292` colliders (`3` triggers, `0` `MeshCollider`s).
  - Processed game copy: `5,540` GOs (`+126`), `2,942` enabled `MeshRenderer`s (**`-1,790` / `-37.8%`**), `126` `Lote_*` batches, `0` `PropSelectionRoot`s, identical `139,690` triangles / `213,460` vertices.
- **Measured Project Asset Runtime Memory (`Profiler.GetRuntimeMemorySizeLong`):**
  - `Texture2D` (67): `77,056,573 B` (`73.49 MB`) | `Mesh` (513): `12,359,544 B` (`11.79 MB`) | `AudioClip` (76): `11,357,476 B` (`10.83 MB`) | `Shader` (6): `1,675,002 B` (`1.60 MB`) | `Cubemap` (3): `539,808 B` (`0.51 MB`) | `Material` (127): `86,008 B` (`0.08 MB`) | **Total: `103,074,411 B` (`98.30 MB`)**.
- **Critical URP Shadow Atlas Warning Captured Live on Metal:**
  > `Reduced additional punctual light shadows resolution by 2 to make 23 shadow maps fit in the 4096x4096 shadow atlas. To avoid this, increase shadow atlas size, decrease big shadow resolutions, or reduce the number of shadow maps active in the same frame`
- **10 Verified 1920x1080 Visual Captures (`Docs/Performance/Evidence/Captures/`):** All 10 PNGs verified non-zero (`2,073,600/2,073,600` pixels rendered; `VIS-01` & `VIS-03` visually inspected for crisp lighting, composition, and orientation):

| ID | Room & Lighting State | FOV | CPU `cam.Render()` ms | Mean Luma | P50 Luma | P95 Luma | `<0.02` Black % | `>0.98` Clip % |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| `VIS-01` | Sala de Estar (Main Menu Showcase, Day 1) | 45° | `124.971` *(first-frame shader compile)* | 0.0748 | 0.0437 | 0.2729 | 2.19% | 0.00% |
| `VIS-02` | Sala de Estar -> Cozinha (Day 1) | 60° | `1.789` | 0.1012 | 0.0722 | 0.2667 | 0.45% | 0.00% |
| `VIS-03` | Corredor Principal W->E toward Margaret Portrait (Day 1) | 60° | `3.738` | 0.1760 | 0.1780 | 0.3418 | 1.40% | 0.00% |
| `VIS-04` | Corredor Ala Leste S->N (Day 1) | 60° | `1.749` | 0.0744 | 0.0524 | 0.1831 | 0.51% | 0.00% |
| `VIS-05` | Quarto_Casal v50 (Day 1) | 60° | `1.807` | 0.0920 | 0.0843 | 0.1915 | 0.86% | 0.00% |
| `VIS-06` | Banheiro (Day 1) | 60° | `1.603` | 0.1470 | 0.1471 | 0.2471 | 0.22% | 0.00% |
| `VIS-07` | Escritório (Day 1) | 60° | `1.650` | 0.0743 | 0.0504 | 0.1794 | 0.66% | 0.00% |
| `VIS-08` | Corredor Principal (Day 3 Total Blackout) | 60° | `2.235` | 0.0329 | 0.0353 | 0.0412 | 3.07% | 0.00% |
| `VIS-09` | Corredor Principal (Day 3 Circuit Restored) | 60° | `2.183` | 0.0649 | 0.0510 | 0.1842 | 2.16% | 0.00% |
| `VIS-10` | Quarto_Filhas (Day 4 Prelude, DawnFactor=1) | 60° | `0.990` | 0.0989 | 0.0722 | 0.2048 | 0.10% | 0.00% |

*(Measurement caveat: `ProfilerRecorder` per-frame render/memory counters read `0` because synchronous `cam.Render()` inside `-executeMethod` does not advance Unity's main `PlayerLoop` frame boundary. Those per-frame draw-call/batch/GPU-frame-time counters are honestly marked `N/A` in batchmode and require a PlayMode `PlayerLoop` profiling pass in Stage 2/3.)*

---

## 4. Complete Static Audit of Test Suites & Validators (33 Tests + 3 Validators)

### 4.1. Quantitative Reflection & Coupling Summary
| File | Tests | Total LOC | Asserts | `BindingFlags.NonPublic` | `GetPrivateField<T>` | `.SetValue(...)` | `.Invoke(...)` | `InventoryState.AddItem` | `PlayerPrefs` Calls | Temp `GameObject`s |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `Assets/Scripts/Editor/Canal420LightingTests.cs` | 26 `[Test]` | 4,217 | 997 | **109** | **99** | **80** | **87** | 3 | 5 | 33 |
| `Assets/Scripts/Editor/Canal420PlayModeTests.cs` | 7 `[UnityTest]` | 773 | 191 | **15** | **30** | **6** | **15** | 6 *(incl. T7)* | 12 *(incl. SetUp/TearDown)* | 0 |
| `Assets/Scripts/Editor/Canal420SceneValidator.cs` | 3 static validators | 2,297 | N/A | 1 | 0 | 0 | 0 | 0 | 0 | 0 |
| **Combined Total** | **33 tests + 3 validators** | **7,287** | **1,188** | **125** | **129** | **86** | **102** | **9** | **17** | **33** |

### 4.2. Per-Test Audit — `Canal420LightingTests.cs` (26 `[Test]` Methods)
| # | Test Name (`Line Range`) | LOC | Asserts | NonPub / GetPriv / SetVal / Invoke | Side-Effect Tier | Isolated Run | Audit Diagnosis (Fragility / Redundancy / Bypasses) |
|---|---|---:|---:|---|---|---|---|
| 1 | `ZeroExternalLightAndZeroSkyboxInScene` (`L231-272`) | 42 | 18 | `0/0/0/0` | **Cat A** | **PASS** (`1.1ms`) | Clean read-only; partially overlaps `ValidateOpenSceneInternal` L107-125 (skybox/sun/directional checks). |
| 2 | `TwoSidedWallsAndNonOccludingLampShades` (`L273-319`) | 47 | 6 | `0/0/0/0` | **Cat A** | **PASS** (`5.4ms`) | Clean read-only; name-prefix matching (`Parede_*`, `Cupula_*`). |
| 3 | `AllMotivatedLightsCastContainedShadowsAndLowSaturation` (`L320-468`) | 149 | 62 | `0/5/0/0` | **Cat A** | **PASS** (`4.1ms`) | Read-only; reflects 5 private fields on `DayManager`/`TVController`; overlaps validator light-array checks. |
| 4 | `InternalBoxProjectedReflectionProbesConfigured` (`L469-513`) | 45 | 17 | `0/1/0/0` | **Cat A** | **PASS** (`1.9ms`) | Read-only; validates 8 probes + doorway blend overlap math; overlaps validator L176-190. |
| 5 | `AllDaysPreserveIndoorRulesAndBlackoutProgression` (`L514-721`) | 208 | 59 | `8/6/7/8` | **Cat B1** | **PASS** (`28.9ms`) | Heavy reflection (12 private members); mutates live scene lights/RenderSettings/fields + injects `energia_corredor_ativa`; hardcodes exact brightness floats (`0.76f * 0.28f`, etc.) — brittle to lighting re-tuning. |
| 6 | `SanityEffectsPreventsCrushedBlacksAndProfileIsValid` (`L722-824`) | 103 | 54 | `0/14/0/0` | **Cat A** | **PASS** (`1.0ms`) | Read-only; reflects 13 private `SanityEffects` fields; hardcodes exact `bloom=1.28f`, `grain=0.16f`. |
| 7 | `SafeVisorLightOnlyLitWhenRevealedAndPowered` (`L825-866`) | 42 | 12 | `1/1/0/2` | **Cat B1** | **PASS** (`0.4ms`) | Mutates live `SafeBoxPuzzle` + injects `energia_corredor_ativa` + invokes private `Refresh3DVisorGlow`. |
| 8 | `GeometryAnchorsAndDoorsRemainUntouched` (`L867-878`) | 12 | 7* | `0/0/0/0` | **Cat A** | **PASS** (`5.2ms`) | Fragile hardcoded exact world coordinates for 7 anchors (breaks on any deliberate layout revision). |
| 9 | `BrightShadowsAndFullBrightnessSettingsWorkSelectively` (`L879-951`) | 73 | 14 | `2/5/0/3` | **Cat B1** | **PASS** (`1.6ms`) | Mutates live `DayManager`, `SanityEffects`, `RenderSettings`, scene lights; restores Day1/50% in `finally`. |
| 10 | `ResolutionAndVSyncDefaultsAndNotchClamping` (`L952-1035`) | 84 | 25 | `4/0/1/1` | **Cat B1** | **PASS** (`2.0ms`) | Mutates global `QualitySettings.renderPipeline` via private `ApplyQualitySetting` on temp GO; restores in `finally`. |
| 11 | `FaucetSplashParticleSystemBuildsWithoutDurationWarning` (`L1036-1071`) | 36 | 5 | `1/0/0/1` | **Cat B1** | **PASS** (`4.6ms`) | Creates/destroys temp GO, calls private `BuildSplashParticleSystem`; clean targeted regression test. |
| 12 | `ProceduralCRTFeedHoistedSamplersPreserveExactPixels` (`L1072-1169`) | 98 | 12 | `4/0/0/4` | **Cat B1** | **PASS** (`8.2ms`) | Invokes 4 private CRT methods via reflection on temp GO; fragile if sampler methods are refactored. |
| 13 | `HorrorScreenOverlayFlashStaysVisibleForMinFrames` (`L1170-1315`) | 146 | 40 | `7/12/3/7` | **Cat B1** | **PASS** (`191.8ms`) | Mixes 3 unrelated subsystems (overlay flash, Margaret chiaroscuro lights, Day 3 objective visibility) in one test; reflects 14 private members and swaps `DayManager.objectiveHUD`. |
| 14 | `AudioAssetsAllHavePreloadAudioDataEnabled` (`L1316-1339`) | 24 | 3 | `0/0/0/0` | **Cat A** | **PASS** (`11.6ms`) | Excellent focused read-only disk invariant (`>= 60` clips, `preloadAudioData: 1`). |
| 15 | `ProceduralCRTFeedSingleRenderBurstAndTVDay3MinFrames` (`L1340-1413`) | 74 | 13 | `5/2/4/2` | **Cat B1** | **PASS** (`21.1ms`) | Creates 4 temp GOs; mutates private `day3ShockFlashTimer`/`rngState` via reflection. |
| 16 | `Phase3StimulantWatchersDomesticHorrorAndTrapIntegrity` (`L1414-1997`) | **584** | **146** | **`22/15/21/16`** | **Cat B1** | **PASS** (`21.0ms`) | **Worst monolithic mega-test:** spans 33 private members across 6+ subsystems (stimulants, labels, speeds, sanity volume, mirror, watchers, front door, Day 3 trap); injects `lanterna_dia3` and mutates live `VolumeProfile`. |
| 17 | `Phase4VisualBugFixesAndWholeHouse3DModelOverhaul` (`L1998-2246`) | 249 | 56 | `0/3/0/0` | **Cat A** | **PASS** (`33.4ms`) | Read-only mega-test bundling dozens of v4x/v5x visual bug checks (hardcoded exact strings & local positions). |
| 18 | `GameplayFlowSequencingAndLightRecoveryInvariants` (`L2247-2395`) | 149 | 29 | `14/0/12/3` | **Cat B1** | **PASS** (`634.2ms`) | Reflects 14 private fields/methods across 6 components (`SafeBoxPuzzle`, `Watcher`, `HorrorDirector`, `MirrorHaunt`, `HallucinationTrigger`) via synthetic private state injection. |
| 19 | `Phase2RetroSurfacesArtworksAndHudSuppressionInvariants` (`L2396-2579`) | 184 | 47 | `0/4/0/0` | **Cat B1** | **PASS** (`44.2ms`) | Mostly read-only asset inspection + 1 temp GO for `ObjectiveHUD` suppression. |
| 20 | `Phase3SkinnedRigPsychologicalEventsAndClimaxInvariants` (`L2580-3062`) | **483** | **107** | **`20/1/12/12`** | **Cat B1** | **PASS** (`22.5ms`) | **Second-largest mega-test:** mixes 17-bone rig checks, bathroom door mirror discrepancy, `HandleTaskCompleted` bypass, `LED_Mensagens` material swap, `ConfigureStaticFlagsAndBatching` reflection, Margaret spawn math, and live `FlashlightController` mutation. |
| 21 | `P0StabilityAudioPerformanceAndUiInvariants` (`L3063-3169`) | 107 | 27 | `2/9/0/5` | **Cat B1** | **PASS** (`29.2ms`) | Bundles audio clip refs, mirror portal culling, HUD/Settings UI font size checks; creates 3 temp GOs. |
| 22 | `P1PauseProjectorDoorAndAudioMixInvariants` (`L3170-3302`) | 133 | 30 | `1/3/0/1` | **Cat B1** | **PASS** (`3.5ms`) | Clean multi-invariant test; creates 2 temp GOs (`DoorInteractable`, `SafeBoxPuzzle` keypad UI). |
| 23 | `M1VisualShadersCookiesWindowsAndParticlesInvariants` (`L3303-3425`) | 123 | 34 | `2/0/0/1` | **Cat B1** | **FAIL** (`235.6ms`) | **CI Blocker (`QA-003`):** calls undocumented `ShaderUtil.GetSRPBatcherCompatibilityCode(sh, 0)` without warming shaders; deterministically fails in cold batchmode (`-nographics` & Metal). Also opens `EditorPreviewScene` + runs `Canal420ProcessGameScene`. |
| 24 | `M2AudioBusesLimiterRainDesyncSpectrumAndSilenceInvariants` (`L3426-3705`) | 280 | 69 | `1/4/0/1` | **Cat B1** | **PASS** (`42.7ms`) | Strong DSP/Goertzel spectral + rolloff audit; invokes private `CreateRainWindowLoop`, creates temp `AudioClip` + GO. |
| 25 | `M3VerbsInventoryModalsSettingsAndMainMenuInvariants` (`L3706-3900`) | 195 | 52 | `5/3/8/3` | **Cat B2** | **SKIPPED** (`PlayerPrefs`) | **Pollutes host `PlayerPrefs`** (`Canal420_SavedDay` + `PlayerPrefs.Save()`); mutates live `GameSettingsUI` & `Camera.main` FOV via reflection. |
| 26 | `M4NarrativeCohesionDay3VertigoEnvironmentalLoreAndClocksInvariants` (`L3901-4114`) | 214 | 55 | `9/5/12/17` | **Cat B1** | **PASS** (`8.1ms`) | Directly invokes private `HandleTaskCompleted` & `HandleTaskCompletedForClue` via reflection (`17` `.Invoke` calls) and mutates `DayManager.Instance` & `PlayerController` crouch fields. |

*(Note: Test #8 `GeometryAnchorsAndDoorsRemainUntouched` delegates its 7 assertions to helper `AssertWorldPosApprox`.)*

### 4.3. Per-Test Audit — `Canal420PlayModeTests.cs` (7 `[UnityTest]` Methods — All Skipped in Wave 1 for §4 `PlayerPrefs` Safety)
| # | Test Name (`Line Range`) | LOC | Asserts | NonPub / GetPriv / SetVal / Invoke | State Injections & Gameplay Bypasses | `PlayerPrefs` Risk & Real-Gameplay Gap |
|---|---|---:|---:|---|---|---|
| 1 | `PlayMode_MainMenuLiveShowcaseInputIsolationAndSettingsRoundTrip` (`L74-195`) | 123 | 45 | `1/5/0/1` | Calls `MainMenuUI.ShowMainMenu()` / `HideMainMenu()` and reflects private `OnFovSliderChanged(74f)`. Never clicks UI buttons or sends `InputSystem` input. | **Unguarded leak (`QA-004`):** writes `Canal420_FOV=74` + `PlayerPrefs.Save()`, restored at L192–194 **outside `try/finally`**. Does not test `Jogar`, `Continuar`, `Sair`, Audio/Quality/Resolution/Brightness sliders, or gameplay-entry transition. |
| 2 | `PlayMode_AudioRainDesyncOcclusionSilenceAndPausedVolumeUpdates` (`L197-274`) | 79 | 20 | `0/4/0/0` | Calls `AbortOpeningTransitionForTest(dm)` (stops coroutines + resets 5 private `DayManager` fields). | `[UnityTearDown]` unconditionally writes `Canal420_MasterVolume`. Never tests dynamic door-dependent occlusion raycasts or room reverb transitions while walking. |
| 3 | `PlayMode_Day1ToDay4ProgressionContainersVertigoAndEndScreen` (`L276-395`) | 121 | 40 | `3/11/0/7` | **Severe bypass (`QA-002`):** calls `AbortOpeningTransitionForTest`, directly invokes private `ApplyDaySetupImmediate(Day1/2/3/4)`, injects `InventoryState.AddItem("lanterna_dia3")` & `SafeCorridorKeyId`, invokes private `HandleTaskCompleted` & `HandleDay3SafeUnlocked`, manually calls `menu.ShowEndScreen(...)`. Only 1 real `.Interact()` (oven door). | **Misleading name:** skips 100% of Day 1 puzzles/TV tuning, 100% of Day 2 puzzles/hallucinations/news, 95% of Day 3 puzzles/climax, and 100% of Day 4 interactive 3-beat gaze confession! |
| 4 | `PlayMode_Day2DoorBeforeTapeAndLatePrescription` (`L397-436`) | 41 | 8 | `0/2/0/0` | Calls `BeginDayForTest(Day2)` (reflection `ApplyDaySetupImmediate`), calls `.Interact()` directly on 5 objects without moving player or raycasting. | Stops as soon as `tv.IsDay2NewsActive == true`. Never tests sitting on sofa, news broadcast sequence, `[E]` TV resistance, or Day 2 -> Day 3 transition. |
| 5 | `PlayMode_Day3CluesReplayAndProbeRefresh` (`L438-491`) | 55 | 13 | `2/5/1/4` | Never calls `.Interact()`! Directly invokes private `HandleTaskCompleted` for 4 clues, opens fake `ShowDocument("JORNAL", ...)`, sets private `WatcherHallucination.hasTriggered = true` via reflection, calls `RecordDay2EndPose` directly. | Does not test physical coat -> `chave_arquivo_pessoal` -> filing cabinet drawer -> 1994 newspaper pickup, nor real watcher gaze detection. |
| 6 | `PlayMode_Day3PortraitBeforePowerSafeAndRoomModal` (`L493-565`) | 74 | 21 | `0/1/0/0` | Strongest interaction test (10 `.Interact()` calls), **but** bypasses container lids via `SetContainerAccessBlocked(false)` (L517, L521), calls `safe.PressDigit(...)` directly, uses `player.TeleportTo(...)`, and stops at `dm.IsTransitioning == true`. | Never verifies container opening for breaker/toolbox, keypad UI input, `Quarto_Filhas` door slam animation, flashlight blackout flicker, Margaret spawn/turn-around/attack, or Day 4 transition. |
| 7 | `PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup` (`L567-698`) | 133 | 39 | `2/0/0/2` | Calls `AbortOpeningTransitionForTest`, private `ApplyDaySetupImmediate(Day1)`, injects 4 `InventoryState.AddItem` calls, invokes private `ReturnToMainMenuFromSettings`. Only 1 `.Interact()` (`rackDoor`). | Never tests keyboard shortcut concurrency (`[TAB]`/`[J]`/`[I]`/`[ESC]`/`[E]`), pause during TV tuning, pause during Safe keypad, or `Continue` after returning to Main Menu. |

### 4.4. Validator Audit — `Canal420SceneValidator.cs`
- `ValidateOpenScene()` (`L49-53`, `MenuItem` priority `10`): **100% pure read-only**, checks `v53` marker, skybox/sun/lights, 36+ `DayManager` serialized fields, 8 probes, `InventoryState` IDs, progression tasks, audio clips, M1–M4A interactables, and `BatchingStatic` exclusions. Returns `void` (logs to Console only — no exception/exit code).
- `AuditSceneGeometry()` (`L925-929`, `MenuItem` priority `11`): **100% pure read-only**, audits player capsule (`1.80m / r=0.30m / eye=1.65m`), perimeter envelope, orthogonal Z-fighting (`< 1.9mm`), furniture grounding, watertight custom meshes, spawn clearance, window shadow boxes, safe niche, glass separation, 17-bone rigged silhouettes (`1200..2500` tris), and M4 bounds + `Quarto_Filhas` climax clear zone. Returns `void`.
- `ValidateAllBatch()` (`L25-47`): Conditionally calls `OpenScene("SampleScene.unity", Single)` only if active scene differs; executes both validators and throws `InvalidOperationException` if `totalErrors > 0` (proper batchmode exit gate). Verified `0E/0W` in Check B1.

---

## 5. Standardized Findings (§8 Format — `QA-001`..`QA-010`)

### `QA-001` — Pervasive `BindingFlags.NonPublic` Reflection Coupling Across Automated Tests
- **Domain:** Domain 10 (QA & Regression Engineering)
- **Description:** Both test suites depend heavily on reflection against private fields and methods (`124` `BindingFlags.NonPublic` flags, `129` `GetPrivateField<T>`, `86` `.SetValue`, `102` `.Invoke` across 33 tests; over 100 private member names hardcoded as string literals).
- **Evidence:** `Assets/Scripts/Editor/Canal420LightingTests.cs` (`109` `NonPublic`, `99` `GetPrivateField`, `80` `SetValue`, `87` `Invoke`; e.g., L520–522, L1480–1997 touching 33 private members); `Assets/Scripts/Editor/Canal420PlayModeTests.cs` (`15` `NonPublic`, `30` `GetPrivateField`, `6` `SetValue`, `15` `Invoke`; e.g., L291, L360, L479, L676, L738–742).
- **Current vs Expected:** Tests bind to internal implementation details (field names, coroutine handles, private helpers) instead of stable public/internal contracts (`InternalsVisibleTo` or read-only inspection APIs). Any safe refactoring (such as Stage 2 `DayManager` decomposition) will break dozens of string-reflected assertions even when gameplay behavior is unchanged.
- **Root Cause:** Production classes lack explicit internal test seams/interfaces (`internal` properties/methods) and tests were written retroactively against monolithic private state.
- **Impact & Priority:** **P1 (High)** — Directly threatens Stage 2 refactoring velocity and creates high false-failure maintenance drag for a solo developer scaling to 12 days.
- **Confidence:** **High** (100% statically quantified across all 33 tests).
- **Implementation Risk:** **Medium** — Replacing reflection with `internal` test seams requires careful scoping so runtime encapsulation isn't weakened.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Introduce narrow `internal` read-only state snapshots and test seams (exposed cleanly via `.asmdef` + `InternalsVisibleTo("Canal420.Tests.Editor")`) during Stage 2 refactoring, starting with `DayManager`, `SanityEffects`, `GameSettingsUI`, and `MainMenuUI`.
  - *Alternative:* Keep reflection with compile-time `nameof(...)` where possible (only works for `internal`/`public` members, not `private`).
- **Dependencies / Affected Systems:** `DayManager`, `SanityEffects`, `GameSettingsUI`, `MainMenuUI`, `SafeBoxPuzzle`, `PlayerController`, `Canal420AudioManager`, `Canal420LightingTests`, `Canal420PlayModeTests`, future `.asmdef` split.
- **Implementation / Validation / Rollback:** Migrate one subsystem's assertions per Stage 2 block; validate via serialized `dotnet build` + isolated batchmode test run; revert commit cleanly if any assertion semantics diverge.
- **Status:** **Confirmed Active Defect**.

---

### `QA-002` — PlayMode Tests Rely on State Injection & Bypasses, Leaving Core Gameplay Loops Unverified
- **Domain:** Domain 10 (QA & Regression Engineering)
- **Description:** The 7 `[UnityTest]` methods in `Canal420PlayModeTests.cs` bypass opening transitions, skip day transitions via private `ApplyDaySetupImmediate`, inject inventory items directly, bypass container locks via `SetContainerAccessBlocked(false)`, teleport the player, invoke private `HandleTaskCompleted`/`HandleDay3SafeUnlocked`, and never exercise the New Input System, `PlayerController` locomotion/collision, or `InteractionSystem` raycast/spherecast targeting.
- **Evidence:** `Assets/Scripts/Editor/Canal420PlayModeTests.cs:276-395` (`PlayMode_Day1ToDay4ProgressionContainersVertigoAndEndScreen` invokes `ApplyDaySetupImmediate`, `InventoryState.AddItem`, `HandleTaskCompleted`, `HandleDay3SafeUnlocked`, manual `ShowEndScreen`), `L446-491` (0 `.Interact()` calls), `L517-558` (`SetContainerAccessBlocked(false)`, `PressDigit`, `TeleportTo`, stops at `dm.IsTransitioning`), `L734-751` (`AbortOpeningTransitionForTest`).
- **Current vs Expected:** Test names suggest full Day 1–4 PlayMode regression coverage, yet **0%** of Day 1 puzzles/TV tuning, **0%** of Day 2 broadcast/`[E]` resistance/hallucination walks, **0%** of Day 3 climax/Margaret attack, **0%** of Day 4 3-beat gaze confession (`RunDay4PreludeEndingRoutine`), and **0%** of real `InteractionSystem` raycast targeting are exercised.
- **Root Cause:** Heavy coupling to coroutine timing, lack of headless-friendly input injection (`InputTestFixture`), and absence of an end-to-end automated smoke suite separated from unit/invariant tests.
- **Impact & Priority:** **P1 (High)** — Regressions in core gameplay (unreachable interactables, broken Day 1 TV tuning, softlocks in Day 2 news or Day 3 climax, broken Day 4 ending) will pass the entire automated suite undetected.
- **Confidence:** **High** (verified line-by-line across all 7 `[UnityTest]` methods).
- **Implementation Risk:** **Medium** — Adding genuine walkthrough integration tests increases PlayMode run duration and requires deterministic time/input control.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Keep fast contract tests clearly named as `Contract_*`, and add genuine end-to-end PlayMode walkthrough tests (using real `InteractionSystem` raycasts from walkable player poses + `InputTestFixture` for `[E]`, `[F]`, `[TAB]`, `[J]`, `[I]`, `[ESC]`, TV tuning `A/D`, and Day 4 gaze beats) covering Days 1–4 + Continue + Pause.
  - *Alternative:* Maintain a formal manual playthrough checklist alongside current state-injection tests (insufficient alone for a 12-day commercial campaign).
- **Dependencies / Affected Systems:** `DayManager`, `InteractionSystem`, `PlayerController`, `TVController`, `SafeBoxPuzzle`, `MainMenuUI`, `GameSettingsUI`, `Canal420PlayModeTests`.
- **Implementation / Validation / Rollback:** Build 4 dedicated PlayMode walkthrough fixtures (1 per Day) in a proper PlayMode test assembly during Stage 2; verify zero state injections (`InventoryState.AddItem` / `HandleTaskCompleted` reflection forbidden in walkthrough suite); rollback by removing the new test fixture files without touching gameplay code.
- **Status:** **Confirmed Active Defect**.

---

### `QA-003` — Deterministic Cold-Batchmode CI Failure in `M1VisualShadersCookiesWindowsAndParticlesInvariants`
- **Domain:** Domain 10 (QA & Regression Engineering) & Domain 04/06 (Rendering)
- **Description:** `M1VisualShadersCookiesWindowsAndParticlesInvariants` deterministically fails in cold Unity `-batchmode` runs (both `-nographics` and Apple M5 Metal GPU) with `Canal420/LowPolyDirtyLit is not SRP Batcher compatible. Expected: 0 But was: 1`, causing automated EditMode batch runs to exit with code `2` (`24/25` passed).
- **Evidence:** `Assets/Scripts/Editor/Canal420LightingTests.cs:3333-3351`; empirical runs in [EDITMODE_ISOLATED_RUN_RESULTS.json](EDITMODE_ISOLATED_RUN_RESULTS.json) (`CHECK-B2` `-nographics`: Failed `0.2356s`; `CHECK-B2B` Metal GPU: Failed `0.2046s`); root-cause proof in [RENDER_TELEMETRY_AND_CAPTURES.json](../../Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json) L13–21 (`srp_code = 1` for ALL 7 shaders including built-in `Universal Render Pipeline/Lit` before render) vs L177–185 (`srp_code = 0` for `LowPolyDirtyLit`, `CRTPhosphorDisplay`, `RainyWindowGlass`, `NightWindowBackdrop`, and `URP/Lit` immediately after rendering frames on Metal).
- **Current vs Expected:** Test expects `ShaderUtil.GetSRPBatcherCompatibilityCode(sh, 0) == 0` without first compiling/evaluating shader passes, so it passes only in a warm GUI Editor where Scene View already rendered the shaders, and fails 100% of cold CI batchmode runs.
- **Root Cause:** Undocumented Unity internal `ShaderUtil.GetSRPBatcherCompatibilityCode` evaluates compiled pass reflection lazily on first GPU render/pass compilation; in cold batchmode (or `-nographics`), unrendered shaders report code `1`.
- **Impact & Priority:** **P1 (High)** — Blocks reliable headless CI/CD gating (`-runTests -testPlatform EditMode` always fails with exit code 2).
- **Confidence:** **High** (100% empirically reproduced and proven via before/after Metal render comparison).
- **Implementation Risk:** **Low** — Test-only change in `Canal420LightingTests.cs`.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Replace reliance on un-warmed internal `GetSRPBatcherCompatibilityCode` with either: (a) explicit static HLSL `CBUFFER_START(UnityPerMaterial)` consistency verification across all passes in `-nographics` mode plus GPU-guarded runtime SRP Batcher check when `!SystemInfo.graphicsDeviceType.Equals(GraphicsDeviceType.Null)` after compiling shader variants (`ShaderUtil.CompilePass` / warmup), OR (b) skip/inconclusive guard when `URP/Lit` itself returns code `1` due to uncompiled batchmode state so real shader regressions still fail while batchmode lazy-init does not false-fail.
  - *Alternative:* Force a GPU offscreen warmup render of all 6 shaders in the test fixture (requires GPU runner, fails on `-nographics` Linux CI).
- **Dependencies / Affected Systems:** `Assets/Scripts/Editor/Canal420LightingTests.cs`, `Assets/Shaders/*.shader`, CI pipeline.
- **Implementation / Validation / Rollback:** Update L3333–3351 in Stage 2; validate both `-batchmode -nographics` and Metal `-batchmode` return `26/26` (or `25/25` non-prefs) green; single-method revert for rollback.
- **Status:** **Confirmed Active Defect**.

---

### `QA-004` — Host OS `PlayerPrefs` Pollution & Unguarded `Canal420_FOV` Leak Across Tests
- **Domain:** Domain 10 (QA & Regression Engineering) & Domain 11 (Persistence)
- **Description:** Automated tests mutate real OS-persistent `PlayerPrefs` (`~/Library/Preferences/unity.KENOMA.Canal 420.plist` on macOS / Windows Registry) directly: (1) `Canal420PlayModeTests.PlayMode_MainMenuLiveShowcaseInputIsolationAndSettingsRoundTrip` writes `Canal420_FOV = 74f` + `PlayerPrefs.Save()` and restores it at L192–194 **outside `try/finally`** (leaking permanently on mid-test failure); (2) `Canal420PlayModeTests.TearDown` (L70–71) unconditionally writes `Canal420_MasterVolume` + `PlayerPrefs.Save()` even if absent prior to the run; (3) `Canal420LightingTests.M3VerbsInventoryModalsSettingsAndMainMenuInvariants` (L3752–3827) writes & saves `Canal420_SavedDay` in an EditMode test that also auto-runs on Editor startup!
- **Evidence:** `Assets/Scripts/Editor/Canal420PlayModeTests.cs:37-39,62-71,135-194`; `Assets/Scripts/Editor/Canal420LightingTests.cs:3752-3827`; `Assets/Scripts/UI/GameSettingsUI.cs:646,814`; `Assets/Scripts/UI/MainMenuUI.cs:188-215`.
- **Current vs Expected:** Running automated tests must be hermetically isolated from the developer's or QA machine's OS user preferences and save checkpoints.
- **Root Cause:** `MainMenuUI` and `GameSettingsUI` couple directly to Unity's static `PlayerPrefs` API with no injectable in-memory storage interface (`IPersistenceStore` / `ISettingsStore`) for tests.
- **Impact & Priority:** **P1 (High)** — Corrupts developer settings/checkpoints, forces test exclusion in strict audit environments (8/33 tests had to be skipped in Wave 1), and causes flaky cross-test order dependencies.
- **Confidence:** **High** (verified directly in C# source).
- **Implementation Risk:** **Low** — Introducing an `internal` in-memory override or `ISettingsStore` / `ICheckpointStore` is non-breaking and simultaneously prepares for Steam Cloud save files (`BUILD-002`).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Extract a minimal `ISaveStorage` / `IPreferencesStorage` interface (production backed by JSON save file / `PlayerPrefs`; tests inject an in-memory dictionary in `[SetUp]`), and wrap all remaining restoration blocks in `try/finally` immediately.
  - *Alternative (short-term):* Snapshot/restore every touched `PlayerPrefs` key with `HasKey` guards inside `[UnityTearDown]`/`finally` (still writes to OS disk and fails on hard crash).
- **Dependencies / Affected Systems:** `MainMenuUI`, `GameSettingsUI`, `PlayerController`, `Canal420AudioManager`, `Canal420LightingTests`, `Canal420PlayModeTests`, `BUILD-002`.
- **Implementation / Validation / Rollback:** Inject in-memory store in Stage 2; validate host `.plist` SHA-256 remains unchanged before and after running all 33 tests; revert store wiring if regressions appear.
- **Status:** **Confirmed Active Defect**.

---

### `QA-005` — Empirically Confirmed Silent Loss & Duplication Under `MenuBuildResidence()` Regeneration + Leaked `PropSelectionRoot`
- **Domain:** Domain 10 (QA & Regression) & Domain 05 (Graybox Persistence)
- **Description:** Controlled isolated execution (`GRAYBOX_PERSISTENCE_EXPERIMENT.json`) empirically confirmed that while manual scene edits survive Save & Reopen, invoking `Canal420GreyboxBuilder.MenuBuildResidence()` silently wipes ALL transform edits, material overrides, mesh swaps, new child objects, and deletions under `Greybox_Arquitetura_v53`, **silently duplicates** any generated prop reparented directly under `Casa_Base` (`Cinzeiro_MesaCentro` existed in BOTH `Arch` and `Casa_Base` after rebuild), and `Canal420ProcessGameScene.OnProcessScene` fails to strip `PropSelectionRoot` from reparented/external objects (`2` markers leaked into game copy).
- **Evidence:** [GRAYBOX_PERSISTENCE_EXPERIMENT.json](GRAYBOX_PERSISTENCE_EXPERIMENT.json) (Phases 0–4); `Assets/Scripts/Editor/Canal420GreyboxBuilder.cs:430-695,1150-1162`.
- **Current vs Expected:** Developers performing manual artistic passes in `SampleScene.unity` have zero automated divergence detection, zero persistence ledger, and zero guard against accidental `MenuBuildResidence()` or `[InitializeOnLoad]` auto-rebuild wiping manual work or duplicating reparented objects.
- **Root Cause:** `BuildAndFixCompleteResidence` destroys and recreates the `Greybox_Arquitetura_v53` hierarchy wholesale without checking for uncaptured manual diffs or scanning `Casa_Base` siblings for orphaned reparented props, while `PrepareGameGeometry` only strips `PropSelectionRoot` inside two hardcoded subtrees.
- **Impact & Priority:** **P1 (High)** — Direct data-loss risk for manual art/lighting passes (`ADR-003` requires preserving manual modifications) and subtle runtime duplication/marker leaks.
- **Confidence:** **High** (100% empirically reproduced in isolated Unity `6000.5.0f1` batchmode).
- **Implementation Risk:** **Medium** — Requires coordination with Domain 05's chosen persistence architecture (override ledger / divergence detector / prefab variants).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Add an automated pre-rebuild divergence check + regression test (verifying zero silent loss of declared overrides, zero duplicate prop names across `Casa_Base` and `Greybox_Arquitetura_v53`, and `0` `PropSelectionRoot` components remaining anywhere in the scene after `Canal420ProcessGameScene.OnProcessScene`).
  - *Alternative:* Make `PrepareGameGeometry` strip `PropSelectionRoot` across all scene roots immediately as a P1 quick-fix, paired with a confirmation/diff report before `MenuBuildResidence`.
- **Dependencies / Affected Systems:** `Canal420GreyboxBuilder`, `Canal420ProcessGameScene`, `PropSelectionRoot`, `Canal420SceneValidator`, Domain 05 persistence architecture.
- **Implementation / Validation / Rollback:** Add automated persistence & zero-duplication regression tests inside a preview/disposable scene during Stage 2; validate via isolated batchmode run; rollback via Git.
- **Status:** **Confirmed Active Defect**.

---

### `QA-006` — `Canal420PlayModeTests` Resides in Editor Assembly, Breaking Standard `-testPlatform PlayMode` Discovery
- **Domain:** Domain 10 (QA & Regression Engineering)
- **Description:** `Canal420PlayModeTests.cs` lives in `Assets/Scripts/Editor/` (compiled into `Assembly-CSharp-Editor`, with 0 `.asmdef` files in the project) and uses `EnterPlayMode`/`ExitPlayMode` coroutines under the **EditMode** test runner (`-testPlatform EditMode`). Running Unity Test Runner with `-testPlatform PlayMode` discovers **0 tests**.
- **Evidence:** `Assets/Scripts/Editor/Canal420PlayModeTests.cs:1-23`; `AGENTS.md:271` (explicitly documents workaround `-testPlatform EditMode -testFilter Canal420.EditorTools.Canal420PlayModeTests`); `find Assets -name "*.asmdef"` returned `0` files.
- **Current vs Expected:** PlayMode integration tests should live in a dedicated PlayMode test assembly (`Tests/PlayMode/` `.asmdef`) discoverable by `-testPlatform PlayMode`, avoiding repeated full Editor domain reloads and Editor `[InitializeOnLoad]` `EnteredEditMode` callbacks (`Canal420GreyboxBuilder.TryAutoBuildOnceOnLoad` & `Canal420LightingTests.TryRunDeferredEditorCheck`) after every single test!
- **Root Cause:** Absence of `.asmdef` modularization forced all tests into `Assets/Scripts/Editor/` where Unity restricts them to EditMode test execution.
- **Impact & Priority:** **P2 (Medium)** — Misleads CI tooling (`-testPlatform PlayMode` reports vacuous 0-test pass), slows PlayMode tests with 7 full domain-reload cycles, and triggers Editor `[InitializeOnLoad]` side effects on every `ExitPlayMode`.
- **Confidence:** **High** (verified in code and project layout).
- **Implementation Risk:** **Medium** — Moving tests to PlayMode `.asmdef` requires establishing runtime `.asmdef` (`Canal420.Runtime`) first (coordinated with Domain 01).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Once Domain 01 establishes `Canal420.Runtime.asmdef` and `Canal420.Editor.asmdef`, create `Canal420.Tests.EditMode.asmdef` and `Canal420.Tests.PlayMode.asmdef` so PlayMode tests run natively via `-testPlatform PlayMode` using `SceneManager.LoadScene` (no `EnterPlayMode` domain reloads).
  - *Alternative:* Keep in Editor assembly temporarily, but enforce explicit CI scripts with minimum expected test-count assertions (`total >= 7` for PlayMode filter, `total >= 26` for EditMode filter) to prevent vacuous 0-test green builds.
- **Dependencies / Affected Systems:** `.asmdef` architecture (Domain 01), `Canal420PlayModeTests.cs`, `Canal420LightingTests.cs`, CI scripts.
- **Implementation / Validation / Rollback:** Migrate in Stage 2 after `.asmdef` creation; verify `-testPlatform PlayMode` discovers and executes all PlayMode tests and `-testPlatform EditMode` executes all EditMode tests; rollback via Git move.
- **Status:** **Confirmed Active Defect**.

---

### `QA-007` — Undocumented `[InitializeOnLoad]` Auto-Test Runner Mutates Live Editor State
- **Domain:** Domain 10 (QA & Regression Engineering)
- **Description:** `Canal420LightingTests` is decorated with `[InitializeOnLoad]` (`L26-126`) and registers `EditorApplication.delayCall` + `EditorApplication.playModeStateChanged` (`EnteredEditMode`) to automatically run `RunAllSuiteAndValidators(fromAutoHook: true)` — executing all 26 tests (including live scene lighting mutations, `QualitySettings.renderPipeline` swap, temp GOs, and OS `PlayerPrefs` write/restore on `Canal420_SavedDay`) + both scene validators automatically once per Editor session (`SessionState` key `Canal420_LightingTests_Verified_v71`). This auto-runner is completely undocumented in `AGENTS.md` and `MAPA_MENTAL_OPERACIONAL.md`.
- **Evidence:** `Assets/Scripts/Editor/Canal420LightingTests.cs:26-126`; `Logs/Editor.log:467-509` (confirms `[AutoCheck]` executed automatically on Editor launch).
- **Current vs Expected:** Opening Unity Editor or exiting Play Mode should NOT silently execute mutating test suites against the developer's active scene or host `PlayerPrefs`. Verification should be explicit (menu item, Test Runner, or CI) or strictly read-only.
- **Root Cause:** Convenience auto-check added during iterative lighting passes and never gated behind an opt-in Editor preference or restricted to read-only validators.
- **Impact & Priority:** **P2 (Medium)** — Risks dirtying an artist's unsaved scene, interfering with active Editor work, mutating host `PlayerPrefs`, and adding surprise latency on Editor launch / PlayMode exit.
- **Confidence:** **High** (verified in code and `Logs/Editor.log`).
- **Implementation Risk:** **Low** — Removing `[InitializeOnLoad]` or gating behind an off-by-default `EditorPrefs` opt-in has zero runtime impact.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Remove `[InitializeOnLoad]` auto-execution from `Canal420LightingTests` (or gate behind an opt-in `Canal 420/Auto-Run Checks on Load` toggle defaulting to `false`, restricting any auto-check strictly to Category A read-only validators).
  - *Alternative:* Keep opt-in auto-check for `ValidateOpenScene` only (zero scene/PlayerPrefs mutations).
- **Dependencies / Affected Systems:** `Canal420LightingTests.cs`, `AGENTS.md`, `MAPA_MENTAL_OPERACIONAL.md`.
- **Implementation / Validation / Rollback:** Gate/remove L26–126 in Stage 2; validate Editor launch & PlayMode exit do not fire mutating tests; trivial single-block revert.
- **Status:** **Confirmed Active Defect**.

---

### `QA-008` — Monolithic "Mega-Tests" Mask Downstream Failures & `RunAllSuiteBatch` Runs Scene Validators Twice
- **Domain:** Domain 10 (QA & Regression Engineering)
- **Description:** Two architectural test-structure defects degrade defect localization and CI efficiency: (1) `Canal420LightingTests` packs 997 assertions into 26 mega-tests — up to `584 LOC / 146 assertions` (`Phase3StimulantWatchersDomesticHorrorAndTrapIntegrity`) and `483 LOC / 107 assertions` (`Phase3SkinnedRigPsychologicalEventsAndClimaxInvariants`) — so NUnit aborts at the first failing assertion, hiding dozens of unrelated subsystem regressions; (2) `RunAllSuiteBatch()` (L157–166) calls `RunAllSuiteAndValidators` (which ALREADY calls `ValidateOpenScene()` + `AuditSceneGeometry()` at L226–227) AND THEN calls `Canal420SceneValidator.ValidateAllBatch()` (which runs both validators a second time redundantly).
- **Evidence:** `Assets/Scripts/Editor/Canal420LightingTests.cs:157-166,226-227,1414-1997,2580-3062`.
- **Current vs Expected:** Tests should be cohesive per subsystem/invariant (fast failure pinpointing, clean categorization between Category A pure read-only vs Category B mutating tests), and batch runners should execute each validator once.
- **Root Cause:** Incremental milestone tests (`Phase2`, `Phase3`, `Phase4`, `P0`, `P1`, `M1..M4`) were appended chronologically into single methods inside `Canal420LightingTests.cs` (which grew to 4,217 LOC) instead of organizing fixtures by domain.
- **Impact & Priority:** **P2 (Medium)** — Masks concurrent defects, blocks selective filtering (cannot run read-only checks separately from `PlayerPrefs`/lighting mutations without listing 25 names), and wastes CI time.
- **Confidence:** **High** (verified statically and during batchmode runs).
- **Implementation Risk:** **Low** — Splitting fixtures preserves exact assertion semantics while improving diagnostics.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Split `Canal420LightingTests.cs` by domain fixture (`LightingInvariantTests`, `AudioInvariantTests`, `UIModalInvariantTests`, `NarrativeProgressionTests`, `ShaderBatchingTests`, `GeometryAnchorTests`), tag Category A tests with `[Category("ReadOnly")]`, and eliminate duplicate validator calls in `RunAllSuiteBatch()`.
  - *Alternative:* Keep single file temporarily but fix `RunAllSuiteBatch()` double-validation and add `[Category]` attributes.
- **Dependencies / Affected Systems:** `Canal420LightingTests.cs`, `Canal420SceneValidator.cs`, CI test filter scripts.
- **Implementation / Validation / Rollback:** Refactor into domain fixtures in Stage 2; verify assertion count parity (`>= 997` assertions) and zero duplicate validator executions; Git rollback.
- **Status:** **Confirmed Active Defect**.

---

### `QA-009` — Brittle Hardcoded Position/Float Assertions & Non-Failing Void Menu Runners
- **Domain:** Domain 10 (QA & Regression Engineering)
- **Description:** (1) `GeometryAnchorsAndDoorsRemainUntouched` (L867–877) and lighting/phase tests (`L552-682`, `L761-775`, `L1998-2246`) hardcode exact world coordinates, exact lighting multipliers (`0.76f * 0.28f`), and exact PT-BR document substrings — creating brittle coupling where intentional art, lighting, or copy edits fail tests; (2) `Canal420SceneValidator.ValidateOpenScene()`, `AuditSceneGeometry()`, and `Canal420LightingTests.MenuRunAllSuite()` swallow errors into `Debug.LogError` and return `void`, so invoking them via `-executeMethod` or MCP exits `0` even when errors occur (only `ValidateAllBatch` and `RunAllSuiteBatch` throw).
- **Evidence:** `Assets/Scripts/Editor/Canal420LightingTests.cs:137-145,205-215,552-682,761-775,867-877`; `Assets/Scripts/Editor/Canal420SceneValidator.cs:49-53,925-929`.
- **Current vs Expected:** Tests should assert invariants/ranges/contracts (e.g., clearance bounds, non-overlap, room containment, saturation cap `<= 0.45f`, key presence) rather than brittle magic floats where artistic tuning is expected; and CLI/automation runners must consistently propagate non-zero exit codes / structured JSON reports.
- **Root Cause:** Tightly coupled regression snapshots written during single-developer iteration without separating artistic calibration values from structural invariants.
- **Impact & Priority:** **P2 (Medium)** — Discourages safe visual/narrative tuning and creates risk of silent false-green automation if `ValidateOpenScene`/`MenuRunAllSuite` is called in batchmode instead of `*Batch` methods.
- **Confidence:** **High** (verified in C# source).
- **Implementation Risk:** **Low**.
- **Recommended Solution & Alternatives:**
  - *Recommended:* Keep structural/spatial invariants strict (perimeter, clearance zone, saturation budget, ID catalog), move artistic tuning numbers (light intensities, anchor coordinates) into data-driven definitions/tolerances, and document/enforce `*Batch` throwing wrappers with machine-readable JSON/NUnit XML reports.
  - *Alternative:* Document clearly in `Docs/QA/TESTING.md` which methods throw vs log-only and update tests whenever intentional artistic passes occur.
- **Dependencies / Affected Systems:** `Canal420LightingTests.cs`, `Canal420SceneValidator.cs`, `Docs/QA/TESTING.md`.
- **Implementation / Validation / Rollback:** Adjust tolerances and add JSON summary output in Stage 2; validate fail-fast behavior on injected test defect; Git rollback.
- **Status:** **Confirmed Active Defect**.

---

### `QA-010` — Empirical URP Additional Lights Shadow Atlas Downgrade (23 Shadow Maps) & Missing PlayMode Frame/Memory Profiler Gate
- **Domain:** Domain 10 (QA & Regression) & Domain 04/06 (Rendering / Lighting)
- **Description:** During isolated Metal 4 offscreen rendering on `SampleScene.unity`, Unity logged a live URP shadow atlas warning: `Reduced additional punctual light shadows resolution by 2 to make 23 shadow maps fit in the 4096x4096 shadow atlas` (driven by 16 active shadow-casting lights including 2 omnidirectional Point lights contributing 6 shadow maps each = 12 faces + 11 Spot shadow maps). Simultaneously, the project has **zero automated runtime performance/memory/shadow-atlas regression tests** (and batchmode synchronous `cam.Render()` outside `PlayerLoop` cannot populate `ProfilerRecorder` per-frame counters).
- **Evidence:** [RENDER_TELEMETRY_AND_CAPTURES.json](../../Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json) L186–188 (`captured_engine_logs`), L22–24 (`16` shadow-casting lights, `11` Point + `15` Spot, `98.30 MB` loaded assets); `m1_with_gpu.log:567` (same 23-shadow-map warning logged during Unity Test Runner Metal pass).
- **Current vs Expected:** No test catches shadow atlas overflow/downgrades, excessive simultaneous active shadow casters across closed rooms, or frame-time/GC allocation regressions across repeated Day 1–4 transitions.
- **Root Cause:** All interior lights remain shadow-casting simultaneously across rooms regardless of player room occlusion/visibility, and `com.unity.test-framework.performance` (already installed in `Packages/`!) is completely unused by any test in `Assets/`.
- **Impact & Priority:** **P2 (Medium)** — Causes 2x shadow sharpness degradation across the entire house every frame on PC (`4096x4096`) and likely 4x+ degradation on Low/Medium tiers (`2048x2048` additional shadow atlas), with zero QA alarm.
- **Confidence:** **High** (100% empirically observed on Apple M5 Metal 4 across two independent runs).
- **Implementation Risk:** **Low** (for adding QA gate; shadow-culling optimization itself belongs to Domain 04/06).
- **Recommended Solution & Alternatives:**
  - *Recommended:* Add a dedicated PlayMode performance benchmark fixture using the already-installed `Unity.PerformanceTesting` package (`Measure.Frames()`, `ProfilerRecorder` for `SetPass Calls Count`, `Draw Calls Count`, `GC Allocated In Frame`, `Main Thread`, plus `LogAssert.NoUnexpectedReceived` flagging shadow atlas downgrade warnings) across `VIS-01`..`VIS-10` and a repeated Day 1->4->Menu->Day 1 soak loop.
  - *Alternative:* Keep manual Unity Profiler captures per milestone (prone to silent regressions).
- **Dependencies / Affected Systems:** `DayManager` lighting / URP `PC_RPAsset` (`Domain 04/06`), `com.unity.test-framework.performance`, PlayMode `.asmdef`.
- **Implementation / Validation / Rollback:** Implement PlayMode performance benchmark in Stage 2 after PlayMode `.asmdef` exists; validate non-zero `ProfilerRecorder` samples and shadow-atlas warning capture; rollback by removing benchmark fixture.
- **Status:** **Confirmed Active Defect**.

---

## 6. Replayable Regression Matrix (§7 Domain 10)

**Verification Level Taxonomy (strictly enforced):**
- `Unverified`: No test or run executes this path.
- `Source Inspection`: Verified only by static C# / YAML code reading.
- `Compilation`: Verified only that code compiles cleanly (`dotnet build` / Unity C# import).
- `State Injection`: Automated test sets private fields, injects items (`InventoryState.AddItem`), or calls private handlers (`ApplyDaySetupImmediate` / `HandleTaskCompleted`) bypassing real gameplay.
- `Automated Interaction`: Automated PlayMode test calls `.Interact()` or public UI methods directly (still bypassing physical movement, `InputSystem`, and `InteractionSystem` raycast/spherecast).
- `Genuine Gameplay`: Exercised end-to-end via real player input, locomotion, camera raycast, UI interaction, and runtime state transitions (**currently `0` rows reach this level in automation!**).

| Flow / Scenario ID | System / Day | Step / Exact Path & Symbols | Current Verification Method | Existing Test(s) Covering It | Critical Gaps & Required Stage 2 Test |
|---|---|---|---|---|---|
| `REG-01` | Main Menu | Cold launch -> Studio logo (`KENOMA.png`) -> Live 3D Showcase (`MainMenuUI.EnterMainMenuShowcase`, `CRTFeedMode.MainMenuStandby`, `Time.timeScale=1`) | `Automated Interaction` *(logo skipped via `SuppressAutoBootstrapForTests`)* | `PlayMode_MainMenuLiveShowcase...` *(skipped Wave 1)* | Logo splash (`showStudioLogoOnStart`) never tested; real mouse/gamepad UI navigation untested. |
| `REG-02` | Main Menu | Click `Jogar` / `Novo jogo` -> reset checkpoint -> Day 1 opening fade & spawn (`Spawn_Dia1`) | `Source Inspection` | None (PlayMode #1 only calls `HideMainMenu()`) | Full `New Game` button click -> opening transition -> player control unlock untested. |
| `REG-03` | Main Menu | `Continuar` (`Dia X` badge) -> loads Day 2 or Day 3 from saved checkpoint (`Canal420_SavedDay`) into live gameplay | `State Injection` (checkpoint read/write only in EditMode M3) | `M3Verbs...` *(skipped Wave 1)* | Actual `Continue` button click restoring Day 2/3 state, inventory, lights, and objectives untested. |
| `REG-04` | Day 1 | Walk to Bathroom -> `lavar_rosto` (`FaucetWaterController` water/steam/audio) | `Source Inspection` | `FaucetSplashParticleSystem...` (EditMode particle build only) | Real player walk + raycast + `[E]` wash face + objective completion untested. |
| `REG-05` | Day 1 | Corridor -> `checar_secretaria` (`Secretaria_Eletronica_D1`, Tavares audio playback & subtitle queue) | `Source Inspection` | None | Answering machine continuous playback, subtitle tag `[TAVARES]`, and objective update untested. |
| `REG-06` | Day 1 | Locked office door attempt -> `Pratinho_Chaves_Copa` (`pegar_chave_escritorio` -> `chave_escritorio`) -> unlock `Porta_Escritorio_Pivot` (`destrancar_escritorio_dia1`) | `Source Inspection` | Validator checks IDs only; PlayMode #3 only checks `officeDoor.IsLocked == true` | Full locked-attempt prompt -> pickup toast -> door unlock + swing + clearance untested. |
| `REG-07` | Day 1 | Office -> `olhar_papeis` (Doc #1 `CorporateMemo` modal + Journal record) & `checar_calendario` (Oct/95) | `Source Inspection` | Validator checks `olhar_papeis` doc exists | Real document reader open/close, Journal logging, and `NotifyDay1OfficePapersRead` untested. |
| `REG-08` | Day 1 | TV attempt without batteries (`OnMissingRemoteBatteriesAttempted`) -> Kitchen drawer (`Gaveta_Utilitaria_Cozinha`) -> `pilhas_controle_task` (`pilhas_controle`) | `Source Inspection` | Validator checks task/item wiring only | Drawer open animation + interior access gating + pickup + missing-battery prompt untested. |
| `REG-09` | Day 1 | Sit on `Sofa_Sala` (`SofaTVProxy` -> `Spawn_Sofa_Sentado`, restricted look `38°`) -> manual TV tuning (`CH 04->09->17->420` via `A/D`, `Q/E`, `Scroll`, `LMB`) -> Day 1 -> Day 2 transition | `Source Inspection` | `ProceduralCRTFeed*` (EditMode pixel/burst only) | **Major blind spot:** 0% automated coverage of `SofaTVProxy`, `TVController` tuning inputs, camera lock, and Day 1->2 transition! |
| `REG-10` | Day 2 | Wake on `Spawn_Dia2` (Depressant mode: `1.242 m/s`, look smooth `0.16s`, camera drop `0.11m`, sprint disabled) | `State Injection` | `PlayMode_Day1ToDay4...` (`ApplyDaySetupImmediate(Day2)`, checks `IsDepressantActive`) | Actual movement speed/sprint block/camera drop under real input untested. |
| `REG-11` | Day 2 | Read mandatory prescription `frascos_calmantes_dia2` (Doc #2 `MedicalPrescription`) — both early and late orderings | `Automated Interaction` *(late ordering only)* | `PlayMode_Day2DoorBeforeTapeAndLatePrescription` *(skipped Wave 1)* | Early-prescription ordering & document content/journal persistence untested in PlayMode. |
| `REG-12` | Day 2 | Answering machine missing tape -> Bathroom sink `Fita_Cassete_D2` (`pegar_fita_banheiro_dia2` -> `fita_secretaria`) -> `secretaria_fita_dia2` playback (`LADO A REC 10/09`) | `Automated Interaction` | `PlayMode_Day2DoorBeforeTapeAndLatePrescription` *(skipped Wave 1)* | Physical walk/raycast, `MirrorHauntController` bathroom doorway apparition on tape pickup, and cassette audio playback untested. |
| `REG-13` | Day 2 | Corridor linear hallucinations: `vulto_corredor`, `quadros_familia_alterados`, `Trigger_3_SussurrosPorta` (`pre_sussurros_corredor` + `SubliminalType.OpenDoorway`) | `Source Inspection` | Validator checks trigger count/config; EditMode #18 checks light restore via reflection | **Major blind spot:** 0% PlayMode coverage of player walking through trigger colliders, shadow dash, portrait swap, or subliminal flash! |
| `REG-14` | Day 2 | Optional VHS `NÃO APAGAR / 94` (`vhs_nao_apagar_94_opc` -> `vcr_visor_opc`, static flash `Date1009`) | `State Injection` | EditMode M4 #26 (`HandleTaskCompleted` reflection only) | Real VCR tape insertion, `Fita_VHS_2_Grp` visibility sync, and subliminal static tear untested in PlayMode. |
| `REG-15` | Day 2 | Locked corridor door after tape (`sussurros_porta_trancada`) -> News Bulletin unlock (`CanStartDay2News`) -> Sit & watch Sep/94 News + `[E]` Power resistance -> Canal 420 takeover -> Day 3 transition | `Automated Interaction` *(stops at `tv.IsDay2NewsActive == true`)* | `PlayMode_Day2DoorBeforeTapeAndLatePrescription` *(stops before sofa/news)* | **Major blind spot:** News broadcast coroutine, `[E]` TV power resistance, `RecordDay2EndPose`, and Day 2->3 transition untested! |
| `REG-16` | Day 3 | Blackout start (`03:12:00` frozen alarm clock, no hard pre-pill lock, systemic vertigo + 2 stimulant doses in `Capsulas_Estimulante_Dia3`, zero phone ringing) | `State Injection` | `PlayMode_Day1ToDay4...` (`HandleTaskCompleted("engolir_capsula_dia3")` via reflection) | Real 2-dose physical capsule pickup, vertigo escalation over time without pills, and zero-phone-ring runtime confirmation untested. |
| `REG-17` | Day 3 | Kitchen drawer -> `lanterna_dia3` (`FlashlightController` `[F]` toggle, `[V]`/RMB focus beam, wall pullback, anomaly flicker) | `State Injection` | `PlayMode_Day1ToDay4...` (`InventoryState.AddItem` + `HandleTaskCompleted` reflection) | Real drawer open -> pickup -> `[F]`/`[V]` input -> wall pullback raycast -> indirect bounce untested. |
| `REG-18` | Day 3 | Bathroom toolbox -> `fusivel_reserva` -> Kitchen `Quadro_Forca` -> `restaurar_energia_dia3` (`energia_corredor_ativa`, circuit lights & fridge hum restart) | `Automated Interaction` *(container lids bypassed via `SetContainerAccessBlocked(false)`)* | `PlayMode_Day3PortraitBeforePowerSafeAndRoomModal` *(skipped Wave 1)* | Real container lid opening animations (`Caixa_Ferramentas_Banheiro`, `Quadro_Forca`) and circuit light flicker restore coroutine untested. |
| `REG-19` | Day 3 | 10/09 Clues (Docs #3–#9): Planner, Note, Sep/94 Calendar (`calendario_d3_opc` / `calendario_folha_anterior_opc`), Master Bedroom coat (`Guarda_Roupa_Casacos_D3` -> `chave_arquivo_pessoal`) -> `Arquivo_Metalico` -> 1994 Newspaper (`arquivo_metalico_opc` + Crash/Phase 2 Vertigo) | `State Injection` | `PlayMode_Day3CluesReplayAndProbeRefresh` (reflection `HandleTaskCompleted` only) | Real wardrobe/filing-cabinet unlocking, physical document reads for all 7 Day 3 docs, and `NotifyDay3NewspaperRead` horror escalation untested. |
| `REG-20` | Day 3 | Margaret's portrait fall (`FallingPictureFrame`) -> `Cofre_Parede_1009` (`SafeBoxPuzzle`: no-power examine, wrong codes `1992/1994/1995` `Date1009` flash, `1009` unlock, `[E]` Turn latch, `[E]` Take `chave_porta_corredor`) | `Automated Interaction` *(calls `PressDigit` directly)* | `PlayMode_Day3PortraitBeforePowerSafeAndRoomModal` *(skipped Wave 1)* | Wrong-code subliminal flash (`1992/1994/1995`), keypad UI click/gamepad navigation, 3D `Tecla_Cofre_*` press animation, and `SmoothLookAtRoutine` camera handoff untested. |
| `REG-21` | Day 3 | Unlock `Porta_Quarto_Pivot` -> enter `Quarto_Filhas` -> explore 5 optional props (`qf_cama_filha_1/2`, `qf_boneca_mesa`, `qf_desenho_parede_2`, `qf_caixinha_musica`) -> door slam (`X>=4.45m` / `18s` / prop delay) -> blackout -> turn around -> Margaret attack -> Day 4 transition | `Automated Interaction` *(stops at `dm.IsTransitioning == true`)* | `PlayMode_Day3PortraitBeforePowerSafeAndRoomModal` *(teleports to `X=4.55`, stops on transition start)* | **Major blind spot:** All 5 prop interactions, 18s timer trigger, door slam physics, blackout flicker, `ComputeSafeMargaretClimaxPosition` live spawn, player turn-around gaze check, jumpscare attack, and Day 3->4 cut untested! |
| `REG-22` | Day 4 | `Spawn_Dia4_QuartoFilhas` restricted look (`130°`, `eye=1.30m`) -> 3 interactive gaze/`[E]` confession beats (`desenho_parede_2`, `caixinha_musica`, `porta_quarto`, `janela_lacrada`) -> `MainMenuUI.ShowEndScreen` -> `Jogar novamente` / `Menu principal` / `Sair` | `State Injection` *(only checks `IsRestrictedLook` + manually calls `ShowEndScreen`)* | `PlayMode_Day1ToDay4...` *(never starts `RunDay4PreludeEndingRoutine`!)* | **Critical 0% gap:** Entire Day 4 ending routine (`WaitForDay4GazeBeatRoutine`, gaze prompt pill, `SetDay4MelancholicBed`, end screen buttons) has ZERO PlayMode execution! |
| `REG-23` | UI / Settings | `GameSettingsUI` (`[ESC/O/F1]`): 4 tabs (`Vídeo`, `Áudio`, `Controles`, `Jogo`), URP quality presets (`0..3`), AA, resolutions, brightness (`0..1.00`), brighter shadows, VSync, volume, subtitle scale/instant, sensitivity, invert Y, FOV (`50..85`), headbob (`0..1.5x`) | `State Injection` + partial `Automated Interaction` (FOV on Menu + Volume paused) | EditMode #9/#10/#21/#25; PlayMode #1/#2/#7 | Runtime UI slider/dropdown/toggle clicks, quality tier live URP clone swap during gameplay, subtitle scaling, invert Y, headbob, and `Reiniciar do Dia 1` button untested. |
| `REG-24` | UI / Pause | Pause (`ESC`/`O`/`F1`) during active gameplay, during Day 1 TV tuning, during Day 2 News, during Safe 1009 keypad, during Document Reader, during Day 4 ending | `Automated Interaction` *(free Day 1 gameplay & Main Menu only)* | `PlayMode_ModalConcurrency...`, `PlayMode_MainMenu...` | **High-risk gap:** Pausing during TV tuning (`TVController`), Safe keypad (`SafeBoxPuzzle`), Document Reader, or Day 4 ending is completely untested in PlayMode! |
| `REG-25` | UI / Modals | Document Reader, Journal `[J]` (2 tabs, 9 docs + clues), 3D Inventory Inspector `[I]` (Layer 31 `640x640` RT rotation/zoom), Objective HUD `[TAB]` (must never close active modals), Modal Overlap & Control/Cursor/`Time.timeScale` Restoration | `Automated Interaction` | `PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup` *(skipped Wave 1)* | `[TAB]` non-interference with active modals untested via input; 3D Inventory Layer 31 render texture & rotation/zoom untested; Document Reader closing via `E/Q/Space/Enter/ESC/RMB/Gamepad` untested. |
| `REG-26` | Lifecycle | `ReturnToMainMenuFromSettings` cleanup (closes containers, clears stimulant rebound, resets `Time.timeScale=1`, unpauses audio, restores live 3D showcase) + repeated Day 1->4->Menu->Day 1 soak | `Automated Interaction` *(single transition from Day 1 only)* | `PlayMode_ModalConcurrency...` *(skipped Wave 1)* | Return to Menu from Day 2/3/4 (mid-climax, mid-vertigo, mid-TV, mid-safe) and repeated cycle memory-leak soak untested. |
| `REG-27` | Environmental Lore | Optional inspectables (`fogao_opc`, `prato_forno_opc` behind `Porta_Forno_Pivot`, `geladeira_bilhetes_opc`, `relogio_estante_parado_opc`, `despertador_quarto_opc`, `vhs_natal_93_opc`, `vhs_aniv_94_opc`) | `Automated Interaction` (`ovenDoor` + `ovenPlate` only) + `State Injection` (EditMode M4) | PlayMode #3 (`ovenDoor` only); EditMode #26 (reflection) | Physical interaction with stove, fridge handwritten note, clocks, and VHS tapes untested in PlayMode. |

---

## 7. Recommendations & Stage 2 QA Roadmap Inputs

1. **Immediate Stage 2 Quick Wins (Phase 0–1):**
   - Fix `QA-003` (`M1VisualShadersCookiesWindowsAndParticlesInvariants`) so cold `-batchmode -nographics` CI runs achieve **100% deterministic pass** (zero false failures).
   - Decouple `PlayerPrefs` behind an injectable `IPreferencesStore` / `ICheckpointStore` (`QA-004`, aligned with `BUILD-002`) and wrap all restoration logic in `try/finally` so **all 33 tests** can run hermetically with zero host `.plist` / Registry mutation.
   - Disable or opt-in gate `[InitializeOnLoad]` auto-execution in `Canal420LightingTests` (`QA-007`) and remove the duplicate validator execution in `RunAllSuiteBatch()` (`QA-008`).
   - Patch `Canal420GreyboxBuilder.PrepareGameGeometry` to strip `PropSelectionRoot` across all scene roots and add a pre-rebuild divergence/duplication guard (`QA-005`).
2. **Structural Stage 2 QA Upgrades (Phase 2–4):**
   - After `.asmdef` creation (`Domain 01`), move `Canal420PlayModeTests` into a true PlayMode test assembly (`Canal420.Tests.PlayMode.asmdef`) (`QA-006`) and split `Canal420LightingTests` into domain-scoped fixtures (`QA-008`) replacing `BindingFlags.NonPublic` reflection with narrow `internal` test seams (`QA-001`).
   - Build genuine PlayMode end-to-end walkthrough tests covering the 6 highest-risk `0%` coverage blind spots (`REG-09` Day 1 TV tuning, `REG-13/15` Day 2 hallucinations/news/`[E]` resistance, `REG-21` Day 3 climax/Margaret attack, `REG-22` Day 4 3-beat gaze confession -> end screen, `REG-24` Pause during active devices/modals, and `REG-03` Continue checkpoint load) (`QA-002`).
   - Add a `Unity.PerformanceTesting` PlayMode benchmark suite across `VIS-01..VIS-10` + repeated Day 1->4->Menu->Day 1 soak asserting zero shadow-atlas downgrade warnings (`QA-010`) and tracking `ProfilerRecorder` draw calls, batches, GC alloc/frame, and asset memory.
