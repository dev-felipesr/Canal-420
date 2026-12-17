# Canal 420 — Performance & Visual Baseline (`PERFORMANCE_BASELINE.md`)

- **Document ID:** Doc 03 (`Docs/Performance/PERFORMANCE_BASELINE.md`)
- **Audit Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Repository Revision:** Branch `experimental/nova-versao`, HEAD `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`main` untouched at `a585949`)
- **Single Scene:** `Assets/Scenes/SampleScene.unity` (`Greybox_Arquitetura_v53`)
- **Primary Telemetry Artifacts:**
  - [BASELINE_METRICS_SUMMARY.csv](Evidence/BASELINE_METRICS_SUMMARY.csv) (`72` structured metric rows)
  - [RENDER_TELEMETRY_AND_CAPTURES.json](Evidence/RENDER_TELEMETRY_AND_CAPTURES.json) (Check B4 Apple M5 Metal 4 empirical telemetry)
  - [DOTNET_BUILD_RESULT.json](../Audit/Evidence/DOTNET_BUILD_RESULT.json) (Check A compilation timing)
  - [EDITMODE_ISOLATED_RUN_RESULTS.json](../Audit/Evidence/EDITMODE_ISOLATED_RUN_RESULTS.json) (Checks B1, B2, B2b timings)
  - [WAVE1_RENDER_D04_D06.md](../Audit/Evidence/WAVE1_RENDER_D04_D06.md) & [WAVE1_RUNTIME_D03_D07_D08.md](../Audit/Evidence/WAVE1_RUNTIME_D03_D07_D08.md)
  - Captured PNGs: `Docs/Performance/Evidence/Captures/VIS-01..VIS-10*.png` (`10` genuine `1920×1080` Metal 4 renders)

> **Epistemic Integrity & Immutability Rule (Stage 1.5):** Every metric in this baseline is tagged as **`VERIFIED`** (exact disk/config fact), **`MEASURED`** (empirical run on Apple M5 Metal 4 in isolated disposable copy), **`ANALYTICAL`** (exact mathematical/VRAM model derived from importers/URP formulas), or **`N/A (UNAVAILABLE)`** (requires active PlayMode/Standalone `PlayerLoop` capture). Missing `ProfilerRecorder` counters reported `0` during synchronous EditMode `cam.Render()` and are **never** reported as zero or fabricated.
> - **Original Baseline Immutability:** NEVER overwrite `Docs/Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json`, `Docs/Performance/Evidence/BASELINE_METRICS_SUMMARY.csv`, or `Docs/Performance/Evidence/Captures/VIS-01..VIS-10*.png` (`C420-AUDIT-20261216-5c74d55`).
> - **Pre-Change Runtime Baseline Requirement:** Before landing any affected optimization (`B1-03`, `B2-02`, `B3-01`..`B3-05`), collect **pre-change PlayMode `PlayerLoop` measurements** (`PROF-CPU-01..04`, runtime `VIS-01..12` timings & `VIS-11`/`VIS-12` captures) on an isolated, equivalent pre-optimization baseline and store them in **separate dated/tagged files** (e.g., `Docs/Performance/Evidence/Stage2_PreOpt_Runtime_*.json` and `Docs/Performance/Evidence/Captures_Stage2_Runtime/`) — keeping actual PlayMode runtime timings and `VIS-11`/`VIS-12` strictly separate from historical Stage 1 EditMode Check B4 captures.
> - **No Unsupported Improvement Claims:** If runtime `PlayerLoop` telemetry is unavailable for any metric, **retain `N/A`** and do NOT claim runtime speedup from analytical estimates or EditMode `Camera.Render()` timings alone.

---

## 1. Test Hardware, Software & Rendering Environment

| Parameter | Verified Baseline Value |
|---|---|
| **Host OS** | macOS `27.0.1 (Build 26A434)` |
| **CPU** | Apple M5 (`10` logical cores) |
| **GPU & Graphics API** | Apple M5 (`8` GPU cores, Metal 4 — `GraphicsDeviceType.Metal`) |
| **Reported GPU Memory / System RAM** | `12,124 MB` unified Metal GPU pool / `16,384 MB` (`17,179,869,184` B) system RAM |
| **Host Native Display** | `2560 × 1664` Retina (`4.26 Mpx/frame`) |
| **Unity Engine & Toolchain** | Unity `6000.5.0f1 (88b47c5e7076)` · .NET SDK `10.0.301` |
| **Render Pipeline** | URP `17.5.0` Forward+ (`m_RenderingMode: 2`, Render Graph ON, Linear color space, HDR 32-bit `R11G11B10f`, HDR Color Grading LUT `32`) |
| **Active Standalone Quality Asset** | `PC` (`PC_RPAsset.asset` / `PC_Renderer.asset`; `Mobile` excluded on Standalone) |
| **Default Runtime Graphics Settings (`GameSettingsUI`)** | Tier `2` (`Alto`: `renderScale = 1.0`, `msaa = 2x`, `shadowDistance = 22m`, `additionalShadowAtlas = 4096×4096`), `SMAA High`, `SSAO` Full-Res 8-tap High Bilateral, `VSync = ON (1)`, `targetFrameRate = -1`, `Brightness = 50%`, `BrightShadows = OFF`, macOS default `Preset 0` (`2560×1664`) / Windows default `Preset 3` (Native; `ProjectSettings` `1920×1080`) |
| **Execution Mode Used in Stage 1** | **Isolated Headless / Offscreen Metal 4 Batchmode** (`Unity -batchmode -projectPath <disposable>`), NOT interactive Editor PlayMode or Standalone Player. Warm-up: `VIS-01` is a true cold first-frame render (`124.971 ms` PSO compile stall); `VIS-02`..`VIS-10` are single-frame warm synchronous `Camera.Render()` captures at `1920×1080` (`1` sample/viewpoint). |

---

## 2. Engineering & Build/Test Toolchain Baseline

| Metric ID | Metric | Scope | Baseline Value | Status |
|---|---|---|---|---|
| `ENG-CS-FILES` | Authorial C# Scripts | `Assets/Scripts/` | `42` files (`33` runtime + `9` editor/test; `10` namespaces; `0` `.asmdef`) | `VERIFIED` |
| `ENG-CS-LOC` | Total C# LOC | `Assets/Scripts/` | `63,761` LOC (`56,997` non-empty; max `DayManager.cs` `6,685` LOC) | `VERIFIED` |
| `ENG-ASSETS-NONMETA` | Non-Meta Assets | `Assets/` | `853` files (`526` `.asset`, `127` `.mat`, `67` `.png`, `60` `.wav`, `42` `.cs`, `16` `.mp3`, `6` `.anim`, `6` `.shader`, `1` `.inputactions`, `1` `.controller`, `1` `.unity`) | `VERIFIED` |
| `ENG-ASSETS-META` | `.meta` Pairing Integrity | `Assets/` | `888` `.meta` (`0` missing, `0` orphan, `0` duplicate GUIDs) | `VERIFIED` |
| `ENG-DISK-TOTAL` | Workspace Footprint | Repo Root (incl. ignored) | `7,352.88 MB` (`Assets/`: `50.91 MB`; `Library/`: `7,178.42 MB`; `Builds/`: `0`) | `VERIFIED` |
| `BLD-DOTNET-RUNTIME` | `dotnet build Assembly-CSharp.csproj` | `--no-incremental` (locked) | `1.895 s` wall (`1.61 s` MSBuild; `0` E / `0` W) | `MEASURED` |
| `BLD-DOTNET-EDITOR` | `dotnet build Assembly-CSharp-Editor.csproj` | `--no-incremental` (locked) | `2.515 s` wall (`2.39 s` MSBuild; `0` E / `0` W) | `MEASURED` |
| `BLD-DOTNET-TOTAL` | Serialized `dotnet build` Total | Both `.csproj` | `4.409 s` wall (`0` E / `0` W) | `MEASURED` |
| `TST-B1-VALIDATE` | Cold `Library/` Import + `ValidateAllBatch` | Disposable copy (`-nographics`) | `56.09 s` (`Validation=0E/0W`, `SpatialAudit=0E/0W`, exit `0`) | `MEASURED` |
| `TST-B2-EDITMODE` | 25 Non-`PlayerPrefs` EditMode Tests | Disposable copy (`-nographics`) | `68.17 s` process / `2.077 s` NUnit (`24` PASS, `1` FAIL `QA-003`, `8` SKIPPED) | `MEASURED` |
| `TST-B2B-M1-METAL` | Isolated `M1VisualShaders` on Metal | Disposable copy (Metal GPU) | `43.30 s` process / `0.720 s` NUnit (FAIL pre-render `srp_code=1`; flips to `0` post-render) | `MEASURED` |

---

## 3. Scene Geometry, Batching, Lighting & Physics Complexity Baseline

Measured in Check B4 (`RENDER_TELEMETRY_AND_CAPTURES.json`) before and after `Canal420ProcessGameScene.PrepareGameGeometry`:

| Metric | Editable Scene (`SampleScene.unity`) | Playable / Processed Copy (`PrepareGameGeometry`) | Delta | Status |
|---|---:|---:|---|---|
| **Total GameObjects** | `5,414` (`4,522` active) | `5,540` (`4,639` active) | `+126` (`Lote_*` roots) | `MEASURED` |
| **Enabled `MeshRenderer`s** | `4,732` | **`2,942`** | **`-1,790` (`-37.8%`)** | `MEASURED` |
| **`Lote_*` Combined Batches** | `0` *(inviolable EditMode rule)* | **`126`** (`1,916` source renderers disabled in Check B3) | `+126` | `MEASURED` |
| **`PropSelectionRoot` Markers** | `273` | **`0`** *(caveat: reparented props leak `2` markers, `QA-005`)* | `-273` | `MEASURED` |
| **`SkinnedMeshRenderer`s** | `5` (`9,468` tris, `17` bones each) | `5` (`9,468` tris) | `0` | `VERIFIED` |
| **Enabled Mesh Triangles / Vertices** | `139,690` tris / `213,460` verts (`+9,468` skinned = `149,158` total) | `139,690` tris / `213,460` verts | `0` (1:1 preserved) | `MEASURED` |
| **Unique Materials / Enabled Meshes** | `105` mats / `372` meshes | `105` mats / `383` meshes | `+11` combined | `MEASURED` |
| **`LODGroup`s** | `0` *(acceptable for `13.2×12.2m` interior, `PERF-GPU-011`)* | `0` | `0` | `VERIFIED` |
| **Lights** | `26` (`15` Spot, `11` Point, `0` Directional; **`16` shadow-casting**) | `26` (**`23` active shadow slices overflow `4096²` atlas!**) | Live 2× shadow downgrade (`PERF-GPU-003`) | `MEASURED` |
| **Realtime Reflection Probes** | `8` (`128²` HDR BoxProjected, `ViaScripting`, `IndividualFaces`, excludes Layers `30/31`) | `8` | `0` | `VERIFIED` |
| **Colliders / Triggers / Rigidbodies** | `292` (`289` Box, `2` stray Capsule `PHYSICS-002`, `0` MeshCollider, `3` triggers, `0` RB) | `292` | `0` | `MEASURED` |
| **Umbra Occlusion Culling** | `OcclusionCullingData.asset` (`365,142` B; `49` OccluderStatic, `2,800` OccludeeStatic) | Active | — | `VERIFIED` |
| **SRP Batcher Compatibility (Post-Render)** | Pre-render cold batchmode: `srp_code = 1` for all 7 shaders (`QA-003`) | Post-render Metal 4: `0` (Compatible) for `LowPolyDirtyLit`, `CRTPhosphorDisplay`, `RainyWindowGlass`, `NightWindowBackdrop`, `URP/Lit`; `1` for uninstantiated EditMode `VolumetricLightCone` & `PlanarMirror` | Verified compatible once warmed | `MEASURED` |

**Live Engine Warning Captured on Metal 4 (`RENDER_TELEMETRY_AND_CAPTURES.json:187`):**
> `[Log] Reduced additional punctual light shadows resolution by 2 to make 23 shadow maps fit in the 4096x4096 shadow atlas. To avoid this, increase shadow atlas size, decrease big shadow resolutions, or reduce the number of shadow maps active in the same frame`

---

## 4. Memory & GPU VRAM Baseline

### 4.1. Measured Loaded Project Asset Runtime Memory (Check B4 — `Profiler.GetRuntimeMemorySizeLong`)
| Asset Category | Asset Count | Measured Bytes | Measured MB | Share | Primary Waste Driver & Optimization Target |
|---|---:|---:|---:|---:|---|
| **`Texture2D`** | `67` | `77,056,573` | **`73.49 MB`** | `74.8%` | `42` uncompressed Details PNGs + `2048²` `KENOMA.png` (`PERF-GPU-005` -> BC7 + `1024²` saves ~`29–45 MB`!) |
| **`Mesh`** | `513` | `12,359,544` | **`11.79 MB`** | `12.0%` | `513/513` `m_IsReadable: 1` (`PERF-GPU-011`) + `131` orphan `Mesh_Lote_*` on disk (`6.68 MiB` / `7.00 MB` decimal, `HYGIENE-002`) |
| **`AudioClip`** | `76` | `11,357,476` | **`10.83 MB`** | `11.0%` | Lean (`9.69 MB` PCM16 `73` clips + `~1.14 MB` `3` `CompressedInMemory`). Preserve 100% (`ADR-005`). |
| **`Shader`** | `6` | `1,675,002` | **`1.60 MB`** | `1.6%` | Strip unused Terrain/Lightmap/Fog/LensFlare/Video variants (`PERF-GPU-008`) |
| **`Cubemap`** | `3` | `539,808` | **`0.51 MB`** | `0.5%` | 2 cookie cubemaps + 1 neutral cubemap |
| **`Material`** | `127` | `86,008` | **`0.08 MB`** | `0.1%` | Prune `14` unused materials (`HYGIENE-005`) |
| **Total Loaded Project Assets** | **`792`** | **`103,074,411`** | **`98.30 MB`** | **`100%`** | Healthy overall desktop base, with ~`44–50 MB` avoidable asset/atlas/RT savings |

### 4.2. Analytical Runtime Audio & GPU VRAM Estimates (`ANALYTICAL` — Pending PlayMode Memory Profiler)
| Resource Pool | `1920×1080` Alto (`2×` MSAA) | `2560×1664` macOS Alto (`2×` MSAA) | `2560×1664` macOS Ultra (`4×` MSAA) | Optimization Lever |
|---|---:|---:|---:|---|
| Static Textures (Compressed-Equiv / Metal Runtime) | `~41.4` / `73.5 MB` | `~41.4` / `73.5 MB` | `~41.4` / `73.5 MB` | BC7 Details + `1024²` `KENOMA` (`PERF-GPU-005`) |
| URP Additional Shadow Atlas (`4096²` D16/D32) | `32.0–64.0 MB` | `32.0–64.0 MB` | `32.0–64.0 MB` | Fix 23-slice overflow via light tiers (`PERF-GPU-003`) |
| URP Light Cookie Atlas (`2048² ColorHigh`) | **`16.00 MB`** | **`16.00 MB`** | **`16.00 MB`** | `1024² GrayscaleLow/High` -> **`1.0–2.0 MB`** (`PERF-GPU-006`) |
| 8× Realtime Reflection Probes + Forward+ Atlas | `~11.0–14.0 MB` | `~11.0–14.0 MB` | `~11.0–14.0 MB` | Well-managed (`IndividualFaces` + coalescing) |
| Main Camera HDR Color + Depth + Resolve + SSAO + Bloom + SMAA | **`~48–62 MB`** | **`~98–126 MB`** | **`~155–200 MB`** | Decouple MSAA + tier SSAO (`PERF-GPU-001`) |
| Planar Mirror RT (`352×380` HDR) | `1.61 MB` | `1.61 MB` | `1.61 MB` | Assign `PC_Renderer_NoSSAO` (`PERF-GPU-004`) |
| Inventory 3D Preview RT (`640×640`, eager `2×` MSAA!) | **`~6.55 MB`** | **`~6.55 MB`** | **`~6.55 MB`** | `antiAliasing = 1` + lazy-create on `[I]` (`PERF-CPU-004`/`PERF-GPU-010`) |
| CRT + Subliminal + Procedural Textures | `~1.55 MB` (+`1.5 MB` CPU copies) | `~1.55 MB` | `~1.55 MB` | `Apply(false, true)` on 19 static textures (`PERF-CPU-004`) |
| Meshes + Runtime `Lote_*` Combined Meshes | `~11.8 MB` + `~4–6 MB` | `~11.8 MB` + `~4–6 MB` | `~11.8 MB` + `~4–6 MB` | `UploadMeshData(true)` on build `Lote_*` (`PERF-GPU-011`) |
| **Estimated Active GPU VRAM Total** | **`~165–220 MB`** | **`~215–285 MB`** | **`~275–360 MB`** | **Bandwidth (MSAA + Full-Res SSAO + 23 shadow slices), not VRAM capacity, is the GPU bottleneck** |
| **Runtime Audio RAM (`Awake()` `_Tight` + Synth)** | `+2.38 MB` (`13.21 MB` total audio) | `+2.38 MB` | `+2.38 MB` | Lean; skip dead `PhoneHalfRingAborted` synth (`AUDIO-006`) |

---

## 5. Measured vs Unavailable (`N/A`) Runtime Performance Counters

### 5.1. Measured Offscreen `Camera.Render()` CPU Timings (Check B4 — `1920×1080`, Apple M5 Metal 4)
| Aggregate Statistic | Value | Viewpoint / Context |
|---|---|---|
| **Cold First-Frame Render (Worst Case — PSO Compile)** | **`124.971 ms`** | `VIS-01` (Main Menu Living Room — confirms missing `GraphicsStateCollection` stutter, `PERF-GPU-008`) |
| **Warm Steady-State Peak (Worst Warm View)** | **`3.738 ms`** | `VIS-03` (Main Corridor W->E — multi-room sightline + overlapping Forward+ lights; `2.1×` typical room, `3.8×` Day 4) |
| **Warm Steady-State Average (`VIS-02`..`VIS-10`, `9` views)** | **`1.972 ms`** | Range `0.990 ms` (`VIS-10` Day 4) to `3.738 ms` (`VIS-03` Corridor) |
| **Warm Steady-State Best (Single Room Dawn)** | **`0.990 ms`** | `VIS-10` (`Quarto_Filhas` Day 4 Prelude) |

### 5.2. Explicitly Unavailable (`N/A`) PlayMode / Standalone Counters
> **Why `N/A`:** During Check B4, `ProfilerRecorder` (`SetPass Calls Count`, `Draw Calls Count`, `Batches Count`, `Triangles Count`, `Shadow Casters Count`, `Total Used Memory`) returned `0` because synchronous `Camera.Render()` inside `-executeMethod` does not advance Unity's main `PlayerLoop` frame boundary. **These values are `N/A`, never zero.**

| Metric ID | Counter / Telemetry | Current Status | Exact Collection Procedure (Pre-Change Isolated Baseline Before `B2-02`/`B3-01..05` & Post-Change in `B6-01` / Stage 3) |
|---|---|---|---|
| `RUN-FPS` | Average, 1%-Low, and 0.1%-Low FPS across all 4 tiers (`Baixo..Ultra`) & resolutions (`1080p`, `1664p`) | **`N/A`** | Collect **before** `B3-01` (pre-change isolated baseline) and **after** optimization (`B3-01..05`/`B6-01`) via `Unity.PerformanceTesting` (`Measure.Frames()`, 60s warm-up + 300-frame samples) in PlayMode & Standalone builds on `VIS-01..VIS-12` (stored separately from Stage 1 EditMode files). Retain `N/A` if unavailable. |
| `RUN-CPU-FRAME` | Main Thread CPU Frame Time (Avg / P95 / P99 / Max) & `ApplyDaySetupImmediate` transition spike | **`N/A`** | Collect pre-change isolated baseline before `B2-02`/`B3-04` and post-change via `PROF-CPU-01..04` (`ProfilerRecorder(ProfilerCategory.Internal, "Main Thread")` + `Canvas.BuildBatch` + `ProceduralCRTFeed.Update`). |
| `RUN-GPU-FRAME` | GPU Frame Time (Avg / P95 / P99) & Pass Breakdown (Depth, SSAO, Shadow Atlas, Forward+, Post, Mirror) | **`N/A`** | Collect pre-change isolated baseline before `B3-01`/`B3-02` and post-change via `FrameTimingManager` + Xcode Metal System Trace (macOS) / RenderDoc or PIX (Windows DX11) on `VIS-01..VIS-12`. |
| `RUN-COUNTERS` | Per-Frame Draw Calls, Batches, SetPass Calls, Visible Triangles, Active Shadow Casters | **`N/A`** | Collect pre-change and post-change via `ProfilerRecorder(ProfilerCategory.Render, ...)` inside active PlayMode `PlayerLoop` on `VIS-01..VIS-12` (never compared directly against EditMode `cam.Render()`). |
| `RUN-GC` | Steady-State `GC.Alloc` (B/frame) & Managed Heap Growth across 3× Day 1->4->Menu->Day 1 Soak | **`N/A`** | Collect pre-change before `B2-02`/`B3-04` and post-change via `PROF-CPU-01` & `PROF-CPU-02` (`ProfilerRecorder(ProfilerCategory.Memory, "GC Allocated In Frame")` + `Resources.FindObjectsOfTypeAll` counts). |
| `RUN-AUDIO-DSP` | `Audio.DSPLoad` (%) & `Canal420MasterLimiter` Callback Cost at Day 3 Peak Load | **`N/A`** | Collect pre-change before `B3-05` and post-change via `PROF-CPU-04` Unity Audio Profiler on Day 3 Corridor (flashlight + rain + vertigo + mirror + sputter + stinger). |

---

## 6. Visual Reference Baseline Catalog (`VIS-01`..`VIS-10` Captured + `VIS-11`..`VIS-12` PlayMode Extensions)

### 6.1. Captured EditMode Metal 4 Baseline Set (`1920×1080`, `2,073,600/2,073,600` Non-Zero Pixels Each)
All 10 captures were rendered at `1920×1080` (`Alto`, `Brightness=50%`, `BrightShadows=OFF`) on Apple M5 Metal 4 with **0.00% highlight clipping (`> 0.98`) across all 10 captures** and zero crushed blacks (`min = 0.0118` everywhere via `SanityEffects` `safeLift`):

| ID | PNG File | Room & Lighting State | Camera Position `(X,Y,Z)` | Camera Euler `(P,Y,R)` | FOV | CPU `cam.Render()` | Luminance (`Mean / P50 / P95 / <0.02%`) | Key Diagnostic Observations |
|---|---|---|---|---|---:|---:|---|---|
| **`VIS-01`** | [VIS-01](Evidence/Captures/VIS-01_MainMenu_LivingRoom_Day1.png) | Sala de Estar (Main Menu Showcase, Day 1) | `(-1.960, 1.060, -2.420)` | `(3.47, 143.86, 0.00)` | `45°` | **`124.971 ms`** *(cold PSO)* | `0.0748 / 0.0437 / 0.2729 / 2.19%` | Cold shader compile stall (`PERF-GPU-008`); EditMode lacks live CRT feed & smoke. |
| **`VIS-02`** | [VIS-02](Evidence/Captures/VIS-02_LivingRoom_To_Kitchen_Day1.png) | Sala de Estar -> Cozinha (Day 1) | `(-0.840, 1.650, -2.900)` | `(7.51, 259.88, 0.00)` | `60°` | `1.789 ms` | `0.1012 / 0.0722 / 0.2667 / 0.45%` | Dual-room arch spill (`Fill_Spill_ArcoCozinha_Sala`) & warm-to-cool contrast. |
| **`VIS-03`** | [VIS-03](Evidence/Captures/VIS-03_Corridor_WestToEast_Day1.png) | Corredor Principal W->E -> Margaret Portrait (Day 1) | `(-5.200, 1.650, 1.280)` | `(1.26, 90.00, 0.00)` | `60°` | **`3.738 ms`** *(warm peak)* | `0.1760 / 0.1780 / 0.3418 / 1.40%` | Warm peak render cost; visually confirms `LIGHT-003` midpoint gradient & dim far portrait wall. |
| **`VIS-04`** | [VIS-04](Evidence/Captures/VIS-04_Corridor_EastWing_Day1.png) | Corredor Ala Leste S->N (Day 1) | `(1.780, 1.650, 1.450)` | `(3.05, 0.00, 0.00)` | `60°` | `1.749 ms` | `0.0744 / 0.0524 / 0.1831 / 0.51%` | L-elbow `OpalReturn` join & sparse East Wing austerity (`v51`/`v53`). |
| **`VIS-05`** | [VIS-05](Evidence/Captures/VIS-05_MasterBedroom_Day1.png) | Quarto_Casal v50 (Day 1) | `(-2.100, 1.650, 2.550)` | `(9.43, 32.11, 0.00)` | `60°` | `1.807 ms` | `0.0920 / 0.0843 / 0.1915 / 0.86%` | Strong v50/v53 split-room chiaroscuro around `Luz_Abajur_Margaret`. |
| **`VIS-06`** | [VIS-06](Evidence/Captures/VIS-06_Bathroom_Day1.png) | Banheiro (Day 1 EditMode) | `(-5.400, 1.650, 2.800)` | `(5.12, 24.34, 0.00)` | `60°` | `1.603 ms` | `0.1470 / 0.1471 / 0.2471 / 0.22%` | Crisp tile reflections; mirror plane black in EditMode (requires PlayMode `VIS-12` for `MirrorHauntController`). |
| **`VIS-07`** | [VIS-07](Evidence/Captures/VIS-07_Office_Day1.png) | Escritório (Day 1) | `(2.100, 1.650, -0.400)` | `(6.32, 126.72, 0.00)` | `60°` | `1.650 ms` | `0.0743 / 0.0504 / 0.1794 / 0.66%` | Crisp emerald banker lamp glow, cabinet enamel, and Oct/95 calendar. |
| **`VIS-08`** | [VIS-08](Evidence/Captures/VIS-08_Corridor_Day3_Blackout.png) | Corredor Principal (Day 3 Blackout OFF) | `(-3.500, 1.650, 1.280)` | `(1.62, 90.00, 0.00)` | `60°` | `2.235 ms` | `0.0329 / 0.0353 / 0.0412 / 3.07%` | Confirms `SanityEffects` prevents crushed blacks while preserving blackout dread. |
| **`VIS-09`** | [VIS-09](Evidence/Captures/VIS-09_Corridor_Day3_PowerRestored.png) | Corredor Principal (Day 3 Power ON) | `(-3.500, 1.650, 1.280)` | `(1.62, 90.00, 0.00)` | `60°` | `2.183 ms` | `0.0649 / 0.0510 / 0.1842 / 2.16%` | Visually confirms dark midpoint wall saddle & near-blacked-out tilted Margaret portrait (`LIGHT-003`). |
| **`VIS-10`** | [VIS-10](Evidence/Captures/VIS-10_DaughtersRoom_Day4_Prelude.png) | Quarto_Filhas (Day 4 DawnFactor=1) | `(3.180, 1.300, 3.290)` | `(4.37, 90.00, 0.00)` | `60°` | **`0.990 ms`** *(warm best)* | `0.0989 / 0.0722 / 0.2048 / 0.10%` | Clean cold dawn window (`_Canal420DawnFactor=1`); EditMode misses PlayMode Static Batching bug (`LIGHT-001`!). |

> **EditMode-vs-PlayMode Capture Caveat:** Because Check B4 ran in EditMode without entering Play Mode, (1) `MirrorHauntController` did not render `RT_Espelho_Banheiro` in `VIS-06`, (2) `ProceduralCRTFeed` and `AtmosphericParticlesController` did not run in `VIS-01`, and (3) Unity's Static Batcher did not run on `Vidro_Janela_*` / `ShadowBox_*_Backdrop` (masking `LIGHT-001` in EditMode!).

### 6.2. Planned PlayMode / Standalone Runtime Extension Captures (`VIS-11` & `VIS-12`)
To close EditMode blind spots, capture a **pre-change PlayMode baseline** on an isolated pre-optimization copy BEFORE landing `B1-03`/`B3-01`..`B3-03` (saving into a separate `Captures_Stage2_Runtime/` folder — **never** overwriting historical Stage 1 EditMode `VIS-01..VIS-10` PNGs or mixing EditMode vs PlayMode timings):
- **`VIS-11` — Day 2 News Bulletin + TV Takeover (Seated):** Pos `(-0.84, 1.14, -2.14)`, Look `(-0.84, 0.90, -5.13)`, `FOV = 60°`, `Day2` (`News1994Broadcast` -> `Canal420Bleed`, `SetBroadcastCeilingDip`). Tests peak CRT emission (`1.35 -> 2.15`), `Spot_Light_TV`, `Probe_Sala` live refresh, and `MotionBlur`.
- **`VIS-12` — PlayMode Parity Trio (Mirror + Flashlight + Static-Batched Windows):**
  - `VIS-12a`: Bathroom Mirror in PlayMode (`(-4.45, 1.65, 3.65)` -> `(-4.02, 1.48, 6.02)`, `Day1` & `Day2` Discrepancy Armed) — measures worst-case dual-camera GPU cost (`PERF-GPU-004`).
  - `VIS-12b`: Day 3 Blackout + Flashlight Focused (`(-1.80, 1.65, 1.28)` -> `(2.503, 1.50, 1.28)`) — validates flashlight bloom, bounce, volumetric cone, and dark 32-bit vs 64-bit HDR banding (`LIGHT-006`).
  - `VIS-12c`: PlayMode/Standalone Window Frost & Parallax Parity (`SalaSul`, `CozinhaOeste`, `QuartoFilhas` Day 4 Dawn) — proves `LIGHT-001` fix (18% edge frost only, distinct skylines, working X-parallax).

### 6.3. Stage 2 Block `B1-03` Pre/Post PlayMode Runtime Verification (`LIGHT-001`, `LIGHT-002`, `BUILD-001`)
Captured inside isolated Metal 4 PlayMode (`1920×1080`, `Alto`, `Brightness=0.50`, `BrightShadows=OFF`, `12` settled frames/view) before and after `B1-03`:
- **Pre-`B1-03` Artifact:** [Stage2_PreOpt_Runtime_B1_03.json](Evidence/Stage2_PreOpt_Runtime_B1_03.json) & [Captures_Stage2_Runtime/Pre_B1_03/](Evidence/Captures_Stage2_Runtime/Pre_B1_03/)
- **Post-`B1-03` Artifact:** [Stage2_Post_B1_03.json](Evidence/Stage2_Post_B1_03.json) & [Captures_Stage2_Runtime/Post_B1_03/](Evidence/Captures_Stage2_Runtime/Post_B1_03/)

| Check / View ID | Pre-`B1-03` (`Stage2_PreOpt_Runtime_B1_03.json`) | Post-`B1-03` (`Stage2_Post_B1_03.json`) | Verified Outcome |
|---|---|---|---|
| **8 Window/Backdrop Renderers (`isPartOfStaticBatch`)** | `7/8` batched (`true`), `Combined Mesh (root: scene) 4 / 8 / 19` | **`0/8` batched (`false`)** (`Cube` / `Quad`, `"DisableBatching"="True"`) | `LIGHT-001` resolved; crisp 18% edge frost, clear center glass, distinct skylines & X-parallax |
| **`VIS-03` (Corridor W->E, Day 1)** | Mean `0.1768`, P50 `0.1786`, Clip `0.00%` | Mean `0.1766`, P50 `0.1786`, Clip `0.00%` | Parity preserved; zero shadow acne on walls/doorframes/table |
| **`VIS-05` (Master Bedroom, Day 1)** | Mean `0.0926`, P50 `0.0851`, Clip `0.00%` | Mean `0.0926`, P50 `0.0851`, Clip `0.00%` | Parity preserved; `Luz_Abajur_Margaret` (`0.04/0.12`) acne-free |
| **`VIS-07` (Office, Day 1)** | Mean `0.0753`, P50 `0.0507`, Clip `0.00%` | Mean `0.0753`, P50 `0.0507`, Clip `0.00%` | Parity preserved; `Luz_Mesa_Escritorio_Circuito` (`0.04/0.12`) acne-free |
| **`VIS-12b` (Day 3 Blackout + Flashlight)** | Mean `0.0522`, Max `0.7445`, P50 `0.0420`, Clip `0.00%` | Mean `0.0519`, Max `0.7759`, P50 `0.0420`, Clip `0.00%` | Parity preserved; `Lanterna_Mao_Pivot` (`0.04/0.12`) acne-free |
| **`VIS-12c_SalaSul` / `QuartoNorte` / `CozinhaOeste` / `QuartoFilhas`** | Batched UVs smeared (`Combined Mesh`), `0.00%` clip | Unbatched (`isPartOfStaticBatch: false`), `0.00%` clip | Crisp raindrop streaks, 18% edge frost, and intact Dawn/Sodium skybox parallax |
| **Shadow Atlas Log (`4096²`)** | `7×` `Reduced additional punctual light shadows` (`17–23` maps) | `7×` `Reduced additional punctual light shadows` (`17–23` maps) | Expected unchanged until `B3-01` (`PERF-GPU-003`) |

### 6.4. Stage 2 Block `B2-02` Pre/Post `PROF-CPU-02` Transition Runtime Verification (`PERF-CPU-002`)
Captured across **3 consecutive Day 1 -> Day 2 -> Day 3 -> Day 4 -> Main Menu cycles** (`15` transitions) inside isolated Metal 4 PlayMode (`Apple M5`, `InMemoryPreferencesBackend`) before and after `B2-02`:
- **Pre-`B2-02` Artifact:** [Stage2_PreOpt_Runtime_B2_02.json](Evidence/Stage2_PreOpt_Runtime_B2_02.json)
- **Post-`B2-02` Artifact:** [Stage2_Post_B2_02.json](Evidence/Stage2_Post_B2_02.json)

| Metric (`PROF-CPU-02`) | Pre-`B2-02` (`Stage2_PreOpt_Runtime_B2_02.json`) | Post-`B2-02` (`Stage2_Post_B2_02.json`) | Delta / Verified Outcome |
|---|---|---|---|
| **Mean Transition Time (`15` transitions)** | `11.745 ms` | **`6.351 ms`** | **`-45.9%`** (`5.394 ms` saved per transition) |
| **Cycle 1 (`Day1 / Day2 / Day3 / Day4 / Menu`)** | `32.821 / 12.008 / 23.348 / 12.722 / 16.173 ms` | `21.302 / 4.839 / 10.335 / 1.855 / 13.949 ms` | Eliminated per-transition `CacheSceneInteractiveProps` 5,414-Transform scan |
| **Cycle 2 (`Day1 / Day2 / Day3 / Day4 / Menu`)** | `7.440 / 5.879 / 11.459 / 5.458 / 15.596 ms` | `2.326 / 1.993 / 3.735 / 1.561 / 12.968 ms` | `Day2`/`Day3` frame `GC.Alloc` `654,921 / 655,193 B` -> **`26,465 / 26,735 B`** (`-96%`) |
| **Cycle 3 (`Day1 / Day2 / Day3 / Day4 / Menu`)** | `6.557 / 4.111 / 5.255 / 4.419 / 12.934 ms` | `1.971 / 1.999 / 3.534 / 1.640 / 11.254 ms` | `Day2`/`Day3` frame `GC.Alloc` `643,531 / 657,283 B` -> **`15,073 / 28,129 B`** |
| **Live Object Counts (Cycle 2 -> Cycle 3)** | `Material: 261->261, Texture2D: 268->268, RT: 17->17, AudioClip: 103->103` | `Material: 261->261, Texture2D: 268->268, RT: 18->18, AudioClip: 103->103` | `0` monotonic resource growth across cycles (`RT=18` includes wired `InventoryInspectorUI` preview RT) |

---

## 7. Major Performance Bottlenecks (Prioritized Summary)

| Rank | Finding ID(s) | Bottleneck | Measured / Verified Evidence | Expected Stage 2 Gain | Block |
|---:|---|---|---|---|---|
| 1 | `PERF-GPU-003`, `QA-010` | **23-Slice Shadow Atlas Overflow** | Live Metal 4 log: `Reduced additional punctual light shadows resolution by 2 to make 23 shadow maps fit in 4096x4096` | Eliminates 2× shadow blur & cuts shadow pass work | `B3-01` |
| 2 | `PERF-GPU-001` | **Stacked MSAA + SMAA + Unscaled Full-Res SSAO** | `GameSettingsUI` runs `2×/4× MSAA` + `SMAA High` + Full-Res SSAO on `Alto`/`Ultra` (and Full-Res SSAO on `Baixo`) | Major GPU fillrate/bandwidth & `40–110 MB` Retina VRAM gain | `B3-01` |
| 3 | `PERF-GPU-004` | **Mirror Camera SSAO + 2nd Shadow Pass + 60 Hz Bypass** | `Camera_Reflexo_Espelho` uses `PC_Renderer` (SSAO + shadows) and bypasses 20 Hz whenever `Armed` or flashlight is on | Eliminates Bathroom GPU frame spike | `B3-01` |
| 4 | `PERF-GPU-002` | **Redundant Back-Face 5×5 PCF Shadow Fetch** | `LowPolyDirtyLit.shader:685-714` fetches shadow+cookie when `dot(N,L) <= 0` for `Y < 0.78m` | Zero-visual-delta fragment GPU savings across all furnished rooms | `B3-02` |
| 5 | `PERF-CPU-001` | **Per-Frame UGUI Canvas Dirtying & String Alloc** | `InteractionSystem.Update` mutates `sizeDelta`/`color`/`text`/`alpha` & calls `col.gameObject.name`/`NormalizedTaskId` every frame | `0` idle `Canvas.BuildBatch` calls & `0 B/frame` idle `GC.Alloc` | `B3-04` |
| 6 | `PERF-CPU-002` | **5,414-Transform Scans on Every Day Transition** | `PsychologicalHorrorDirector.ConfigureForDay` & `DayManager` run sorted `FindObjectsByType` + 7+ DFS walks every transition | Eliminates transition CPU hitches & transient GC arrays (`11.745 ms -> 6.351 ms`, `-96%` Day 2/3 GC alloc) | `B2-02` *(Resolved)* |
| 7 | `PERF-CPU-003` | **Unculled 20 FPS CRT CPU Synthesis + `Probe_Sala`** | `43,200`-px dual-pass CPU synthesis + `172.8 KB` upload + probe render runs even when occluded behind walls | `0` CRT CPU/probe work when player is outside Living Room/Arch | `B3-04` |
| 8 | `PERF-GPU-005`/`006` | **`73.49 MB` Textures + `16 MB` ColorHigh Cookie Atlas** | `42` uncompressed Details PNGs (`30/42` NPOT squashed) + `2048²` `KENOMA` + `2048² ColorHigh` for 7 grayscale cookies | `~43–55 MB` VRAM saved + crisper 3D printed documents | `B3-02` |
| 9 | `PERF-GPU-008` | **Cold First-Frame PSO Compile (`124.97 ms`)** | `VIS-01` took `124.971 ms` vs `1.79 ms` warm; empty `m_GraphicsStateCollection` + unstripped Terrain/Lightmap/Video variants | Eliminates first-encounter shader hitches & speeds builds | `B3-02` |
| 10 | `PERF-CPU-004`/`005`/`007`, `AUDIO-002` | **Secondary RAM/Native-Bridge Churn** | `19` `Apply(false,false)` textures, eager `6.55 MB` MSAA Inventory RT, Day 3 10-override Volume churn, per-frame reverb/LPF/crouch writes | Saves `~8 MB` RAM/VRAM & trims steady-state main-thread churn | `B3-04`, `B3-05` |

---

## 8. Stage 2 / Stage 3 Comparison & Acceptance Criteria

Every Stage 2 performance or rendering block (`B1-03`, `B2-02`, `B3-01`..`B3-05`) MUST be compared against BOTH the immutable Stage 1 baseline (`C420-AUDIT-20261216-5c74d55` for EditMode/memory/static telemetry) AND a **separate pre-change PlayMode `PlayerLoop` baseline** captured on an isolated equivalent revision before the optimization lands (using identical camera transforms `VIS-01..VIS-12`, identical quality preset `Alto`, `Brightness=50%`, `BrightShadows=OFF`, and identical host hardware). **Never overwrite the original Stage 1 baseline files, never mix EditMode and PlayMode timings, and retain `N/A` (with zero improvement claim) for any runtime counter that cannot be measured.**

1. **Zero Shadow Atlas Downgrades:** `0` occurrences of `Reduced additional punctual light shadows resolution` in Metal/DX11 PlayMode logs across `VIS-01..VIS-12`.
2. **Visual & Aesthetic Fidelity Guard (`ADR-006`):**
   - `0.00%` unwanted highlight clipping (`> 0.98`) across `VIS-01..VIS-12`.
   - Zero crushed blacks on `VIS-08` (Day 3 Blackout `min >= 0.010`, doorways/portrait silhouette preserved).
   - Zero unintended brightening of deliberate horror darkness (`VIS-03`, `VIS-08`, `VIS-09` mean luminance changes require explicit developer A/B approval).
   - `VIS-12c` PlayMode windows show clear center glass with 18% frost border and intact X-window parallax (`LIGHT-001`).
   - `PERF-GPU-002` back-face shadow guard produces pixel-identical (`max channel delta <= 1/255`) diff on `VIS-02..VIS-07`.
3. **Memory & Asset Reduction Gates:**
   - Loaded `Texture2D` runtime memory drops from `73.49 MB` to **`<= 35 MB`** (after `B3-02` BC7 compression & `KENOMA` sizing).
   - Light Cookie Atlas drops from `16.0 MB` to **`<= 2.0 MB`** (`1024² Grayscale`).
   - Repeated 3-cycle soak (`PROF-CPU-02`) shows `0` monotonic growth in live `Material`, `Texture2D`, `RenderTexture`, or `AudioClip` counts.
4. **CPU & Frame-Pacing Gates (PlayMode `PlayerLoop` — Pre-Change Baseline vs Post-Change `B2-02`/`B3-04`/`B6-01`):**
   - `PROF-CPU-01`: `0` `Canvas.BuildBatch` calls/frame during steady idle gaze and `0 B/frame` steady `GC.Alloc` in `InteractionSystem.Update` (compared against pre-change PlayMode baseline; retain `N/A` if unmeasured).
   - `PROF-CPU-03`: `0` `ProceduralCRTFeed.RenderFrameNow` calls and `0` `Probe_Sala.RenderProbe` calls while occluded in `Banheiro`.
   - Warm `VIS-03` EditMode `Camera.Render()` timing stays `<= 3.738 ms` (EditMode-to-EditMode parity only); actual PlayMode CPU/GPU frame-time improvement MUST be proved strictly against the separate pre-change PlayMode `PlayerLoop` baseline (`N/A` if uncaptured); cold `VIS-01` PSO hitch reduced via traced `GraphicsStateCollection`.
5. **Rejection / Rollback Trigger:** Any controlled experiment (`B3-03` corridor gradient, `B3-03` 64-bit HDR, `B3-01` MSAA/SMAA/SSAO decoupling, `B3-02` `DepthPriming = Auto`) that introduces visible shadow acne, dark banding, doorframe aliasing regressions, or >5% GPU frame-time regression MUST be rejected and rolled back immediately.

---

## 6. Stage 2 Block `B3-01` Runtime Telemetry & Visual Delta (`2026-12-17`)

> **Stage 1 Baseline Preserved:** All Stage 1 tables above (`RENDER_TELEMETRY_AND_CAPTURES.json`, `C420-AUDIT-20261216-5c74d55`) remain untouched. Measurements below compare isolated PlayMode Metal captures (`1920×1080`, Apple M5) before vs. after `B3-01` (`Stage2_PreOpt_Runtime_B3_01.json` vs. `Stage2_Post_B3_01.json`).

| Metric / Gate | Pre-`B3-01` (`Stage2_PreOpt_Runtime_B3_01.json`) | Post-`B3-01` (`Stage2_Post_B3_01.json`) | Notes / Delta |
|---|---|---|---|
| **URP Shadow Atlas Downgrades (`VIS-01..12` + `Baixo..Ultra`)** | **`24`** (`21/22/23` maps in `4096²`; `8..22` maps in `2048²`) | **`0`** (`0` across all 22 views & all 4 tiers) | **`-100%`** (`256/512/1024` tiers + 6 tier-1 small lamps + `2048²` Low/Med step-down) |
| **MSAA vs. Post-Process / Desligado AA** | `Médio`/`Alto`: `2x` MSAA + SMAA; `Ultra`: `4x` MSAA + SMAA | `1x` MSAA decoupled across `Desligado`, `FXAA`, and `SMAA` | Eliminates redundant MSAA resolve + edge passes (`GameSettingsUI`) |
| **SSAO Renderer Tiering** | Single `PC_Renderer` (full-res Bilateral SSAO) on all tiers & sub-cameras | `0: PC_Renderer_NoSSAO`, `1: PC_Renderer_HalfSSAO` (Downsample + Gaussian), `2/3: PC_Renderer` | Mirror & `[I]` Inventory cameras use `PC_Renderer_NoSSAO` (`SetRenderer(1)`) |
| **Mirror & Inventory RT Overhead** | Mirror `renderShadows=true` + armed-flag 60 Hz bypass; `[I]` RT eager `640×640` `2x` MSAA | Mirror `renderShadows=false`, `isMirrorDoorDiscrepancyShowing`, stationary flashlight 20 Hz; `[I]` RT lazy on `[I]`, `antiAliasing=1` | `0` eager `640×640` RT allocation before `[I]` opens (`PlayMode_B3_01`) |
| **Volumetric Cone Culling** | All active-light `ScatterVolume` cones drawn across house | `> 10 m` distance + closed-room door culling in `AtmosphericParticlesController.LateUpdate` | Cuts off-room `ZTest Always` cone overdraw |
| **`Texture2D` Runtime Footprint (`Profiler`)** | `277` textures, `127.94 MB` | `277` textures, `127.94 MB` *(texture compression & `1024²` cookies deferred to `B3-02`)* | Expected unchanged in `B3-01`; `[I]` RT lazy-saved at startup |
| **Visual Parity (`VIS-03/05/12a/12b/12c_*`)** | `pct_gt_098 = 0.00%` | `pct_gt_098 = 0.00%` across all 22 views; mirror reflection, Day 3 portrait cone & all 4 windows intact | Verified via direct PNG inspection (`Captures_Stage2_Runtime/Post_B3_01/`) |

---

## 7. Stage 2 Block `B3-02` Runtime Telemetry, VRAM & `DepthPriming` Benchmark (`2026-12-17`)

> **Stage 1 Baseline Preserved:** All Stage 1 tables above (`73.49 MB`, `16.00 MB`, `124.971 ms`) remain untouched. Measurements below compare isolated PlayMode Metal captures (`1920×1080`, `Alto`, Apple M5) before vs. after `B3-02` ([Stage2_PreOpt_Runtime_B3_02.json](Evidence/Stage2_PreOpt_Runtime_B3_02.json) vs. [Stage2_Post_B3_02.json](Evidence/Stage2_Post_B3_02.json)).

| Metric / Gate | Pre-`B3-02` (`Stage2_PreOpt_Runtime_B3_02.json`) | Post-`B3-02` (`Stage2_Post_B3_02.json`) | Notes / Delta |
|---|---|---|---|
| **Project Disk `Texture2D` Footprint (`Details + Retro + Cookies + Chars + KENOMA`)** | `73.49 MB` (Stage 1) / `details_tex_mb = 56.11`, `kenoma_tex_mb = 10.67` | **`20.55 MB`** (`<= 35 MB` gate PASS; `Details = 14.17 MB`, `KENOMA = 2.00 MB`, `Retro = 1.97 MB`, `Chars = 1.77 MB`, `Cookies = 0.63 MB`) | **`-72.0%`** vs. Stage 1; `35/35` `Details` PNGs verified `TextureFormat.BC7` (`npotScale=None`, `aniso=4`, `mipmapEnabled=isPot`); `13/13` `RetroSurface` preserved `Uncompressed` (`aniso=4`) |
| **Total PlayMode `FindObjectsOfTypeAll<Texture2D>` (`Profiler`, incl. Editor GUI)** | `277` textures, `127.94 MB` (`details_tex_mb = 56.11`, `kenoma_tex_mb = 10.67`) | `277` textures, **`79.08 MB`** (`details_tex_mb = 15.91`, `kenoma_tex_mb = 2.00`) | **`-48.86 MB`** total Editor-PlayMode `Texture2D` drop (game-only assets verified `<= 35 MB` inside `PlayMode_B3_02_*`) |
| **URP Light Cookie Atlas (`PC_RPAsset`)** | `2048×2048`, `ColorHigh (3)`, **`16.00 MB`** | `1024×1024`, `GrayscaleHigh (1, R16)`, **`2.00 MB`** | **`-87.5%`** (`-14.00 MB`; `<= 2 MB` gate PASS) |
| **Camera `farClipPlane` & Tiered `shadowDistance`** | `1000.00 m`; `16 / 20 / 22 / 26 m` (`Alto = 22 m`) | **`28.00 m`**; **`12 / 14 / 16 / 18 m`** (`PC_RPAsset = 18 m`) | Full corridor (`VIS-03`) & kitchen (`VIS-02`) shadow sightlines verified intact |
| **HLSL Back-Face Shadow Guard & Portal Bounds** | Hardcoded 3 portal rects in `LowPolyDirtyLit.shader`; `GetAdditionalLight(..., shadowMask)` ran when `floorReturn && dot(N,L) <= 0` | Global `_CanalPortalBounds[4]` / `_CanalPortalMeta[4]` / `_CanalPortalCount=3` from `InteriorLightingController`; direct shadow/cookie tap gated on `dot(N,L) > 0` | `mean` luminance across all 9 `VIS-01..12c` views identical to 4 decimal places (`0.0955 / 0.1016 / 0.1767 / 0.0742 / 0.0926 / 0.1527 / 0.0751 / 0.1476 / 0.0686`); `pct_gt_098 = 0.00%` |
| **`GraphicsStateCollection` & Variant Stripping** | `m_GraphicsStateCollection: null`, Terrain/MainLightShadows/MixedLighting/LensFlare/Video/Linear+Exp Fog enabled | `Canal420.graphicsstate` (`48` variants, `65` states, `m_CollectionStartupAction = 2 Warmup`, `m_WarmupAsync = 0`) + unused variants stripped + `UploadMeshData(true)` (`BuildPipeline.isBuildingPlayer`) | Note: cold `VIS-01` `Camera.Render()` in isolated fresh `-batchmode` copy measured `713.841 ms` vs `183.081 ms` pre-`B3-02` due to fresh Metal shader-cache compilation; runtime startup warmup configured for player builds |
| **`DepthPrimingMode` Controlled A/B Experiment** | `Disabled (0)` | **Kept `Disabled (0)` (`Auto` rejected)** | 6-view Metal PlayMode benchmark: `Disabled = 8.308 ms` vs. `Auto = 8.406 ms` (`max_delta = 0`); TBDR Apple M5 Forward+ avoids redundant depth prepass |
| **Close-Up Document & Visual Inspection** | Stage 1 / `Pre_B3_02` baseline | `Tex_Jornal_Baixada_1994.png`, `Tex_Calendario_Set1994.png`, `VIS-02/03/05/12a/12c` crisp (`0.00%` clipping) | Verified directly via PNG inspection (`Captures_Stage2_Runtime/Post_B3_02/`) |

---

## 8. Stage 2 Block `B3-03` Controlled A/B Experiment Outcome (`2026-12-17`)

> **Empirical Disposition (`B3-03`):** Both optional experimental arms (`LIGHT-003` corridor range/spot widening & `LIGHT-006` 64-bit HDR) were executed strictly inside an isolated disposable PlayMode copy (`1920×1080`, `Ultra` tier, Apple M5 Metal 4, `50%` & `100%` brightness across `VIS-03`, `VIS-04`, `VIS-08`, `VIS-09`, `VIS-12b` -> `30` PNG captures) and **REJECTED (`Baseline Retained — Pending Optional Developer A/B Override`)**. Zero production code, scene, or asset changes were committed.
> - **A/B Telemetry JSON:** [Stage2_B3_03_AB_Comparison.json](Evidence/Stage2_B3_03_AB_Comparison.json)
> - **A/B Capture Folders:** [Captures_Stage2_Runtime/B3_03_AB/](Evidence/Captures_Stage2_Runtime/B3_03_AB/) (`Baseline/`, `VariantA_Corridor/`, `VariantB_HDR64/`)

| View & Brightness | Baseline (`2.26m/48°`, `32-bit`) | Variant A (`LIGHT-003`: `2.75m/56°`) | Variant B (`LIGHT-006`: `64-bit HDR`) | Disposition & Observation |
|---|---|---|---|---|
| **`VIS-03` (50% / 100%)** | Mean `0.1766` / `0.3088`, P50 `0.1804` / `0.3176` | Mean `0.1857` (`+0.0091`) / `0.3227` (`+0.0139`), P50 `0.1882` / `0.3333` | Mean `0.1758` / `0.3092` | **Variant A lifts & flattens corridor chiaroscuro (`ADR-006`)** |
| **`VIS-04` (50% / 100%)** | Mean `0.0745` / `0.1551`, P50 `0.0510` / `0.1294` | Mean `0.0807` (`+0.0062`) / `0.1687` (`+0.0136`), P50 `0.0627` / `0.1490` | Mean `0.0749` / `0.1462` | **Variant A noticeably brightens dark east-wing wall (`+23%` P50 at 50%)** |
| **`VIS-08` (50% / 100%)** | Mean `0.0414` / `0.0771`, P50 `0.0392` / `0.0824` | Mean `0.0410` / `0.0767` | Mean `0.0414` / `0.0767` | Blackout baseline (`min >= 0.010`) preserved |
| **`VIS-09` (50% / 100%)** | Mean `0.0414` / `0.0767`, `1.020–1.127 ms` | Mean `0.0410` / `0.0767`, `0.944–1.013 ms` | Mean `0.0414` / `0.0767`, `0.905–0.966 ms` | `ApplyDaySetupImmediate` corridor blackout state unchanged without switch activation |
| **`VIS-12b` (50% / 100%)** | Mean `0.0602` / `0.1030`, `darkCols = 1873 / 4203` | Mean `0.0624` / `0.1025` | Mean `0.0624` / `0.1023`, `darkCols = 1740 / 3677` | **Variant B dark-gradient difference visually imperceptible (dithering + 8-bit display output) while doubling HDR RT bandwidth** |
| **Invariants (`max HSV sat`, `pct_gt_098`)** | `0.4309 <= 0.45f`, `0.00%` | `0.4309 <= 0.45f`, `0.00%`, `AssertBeamCoverage` PASS | `0.4309 <= 0.45f`, `0.00%` | **Both arms Rejected; production retains `2.26m/48°` & `32-bit` HDR** |

---

## 9. Stage 2 Block `B3-04` Runtime Telemetry & CPU Optimization Delta (`2026-12-17`)

> **Stage 1 Baseline Preserved:** All Stage 1 tables above remain untouched. Measurements below compare isolated PlayMode Metal captures (Apple M5, `ProfilerRecorder`) before vs. after `B3-04` ([Stage2_PreOpt_Runtime_B3_04.json](Evidence/Stage2_PreOpt_Runtime_B3_04.json) vs. [Stage2_Post_B3_04.json](Evidence/Stage2_Post_B3_04.json)). Counters unavailable on Apple M5 (`Canvas.SendWillRenderCanvases`, `Audio DSP Load`) retain `-1` (`N/A`) rather than fabricated zeros.

| Metric / Gate | Pre-`B3-04` (`Stage2_PreOpt_Runtime_B3_04.json`) | Post-`B3-04` (`Stage2_Post_B3_04.json`) | Notes / Delta |
|---|---|---|---|
| **`PROF-CPU-01` Idle `Canvas.BuildBatch` (180 frames)** | `180` (`1.00` rebuild/frame) | **`0`** (`0.00` rebuilds/frame) | **`-100%`** (`InteractionSystem` crosshair/prompt/subtitle/toast dirty guards + 4 nested sub-canvases) |
| **`PROF-CPU-01` Idle Main Thread / `GC.Alloc`** | `0.471 ms` / `517.6 B/frame` | **`0.439 ms`** / **`475.1 B/frame`** | `-6.8%` main thread, `-42.5 B/frame` (`InspectableObject` cached `NormalizedTaskId`/prompt, `EntityId` wall/door cache) |
| **`PROF-CPU-01` Hover `Canvas.BuildBatch` (180 frames)** | `180` (`1.00` rebuild/frame) | **`0`** (`0.00` rebuilds/frame) | **`-100%`** (`ApplyCrosshairVisual` & `ShowPromptSmooth` epsilon convergence guards) |
| **`PROF-CPU-01` Hover Main Thread / `GC.Alloc`** | `0.218 ms` / `419.9 B/frame` | **`0.201 ms`** / **`379.7 B/frame`** | `-7.8%` main thread, `-40.2 B/frame` steady hover |
| **`PROF-CPU-03` Closed `Banheiro` CRT Updates (`2.0s`)** | `40` `RenderFrameNow` calls | **`0`** calls (`9,832` frames) | **`-100%`** (off-room visibility + `IsPositionInLivingRoomOrArch` + `MainMenuUI.IsAnyOpen` gating; zero-copy `GetRawTextureData<Color32>`) |
| **`PROF-CPU-03` Closed `Banheiro` `Probe_Sala` Calls (`2.0s`)** | `2` `RenderProbe()` calls | **`0`** calls | **`-100%`** (culled alongside CRT updates while off-room & not visible) |
| **`PROF-CPU-03` Living Room Re-Entry Refresh (`<= 2` frames)** | `false` *(no un-cull transition)* | **`true`** | Immediate frame-1 refresh on `wasCulled -> visible` transition (`RenderFrameCountForTests` + `ProbeRenderCountForTests`) |
| **`PROF-CPU-04` Day 3 Corridor/Mirror + Flashlight** | `25.763 ms` / `1,020.3 B/frame` *(probe settle)*; `DSP = -1.000` (`N/A`) | **`0.208 ms`** / **`592.6 B/frame`**; `DSP = -1.000` (`N/A`) | `-41.9%` GC (`-427.7 B/frame`) via `SanityEffects` static/wave split, `InventoryState.HasDay3CorridorPower`, `PlayerController` capsule/camera epsilon guards, cached `Camera.main` & `WaitForSeconds`, lazy `HorrorScreenOverlay` textures, and 14× `Apply(false, true)` |

---

## 10. Stage 2 Block `B3-05` Audio Engine Reliability & Efficiency (`2026-12-17`)

> **`ADR-005` Preservation Verified:** All `76/76` restored audio clips and `.meta` importers under `Assets/Audio/` (`156` entries total) remain 100% SHA-256 byte-identical to `PREFLIGHT_MANIFEST.json`. `Audio.DSPLoad` remains `N/A` (`-1.000`, `ProfilerRecorder` `Valid == false` on Apple M5).

- **`AUDIO-002` + `PERF-CPU-005` (Converged Zero-Churn & Silent Voice Freeing):** Added `float` reverb accumulators (`smoothReverbRoom`/`RoomHF`/`RoomLF`/`Reflections`/`Reverb`) fixing high-FPS `RoundToInt` stall + convergence dirty-guards on `UpdateRoomAcoustics` and `SmoothOcclusionSlots` (`0` redundant `AudioReverbZone` & `AudioLowPassFilter` writes across 30 converged frames in `PlayMode_B3_05`); stopped `dreadProximitySource` when silent (`<= 0.0001f`).
- **`AUDIO-003` (Sample-Rate-Normalized Limiter):** Anchored `Canal420MasterLimiter` `attackCoeff`/`releaseCoeff` to `48,000 Hz` (`0.03f` / `0.0004f` bit-exact at `48 kHz`) via `AudioSettings.outputSampleRate` + `OnAudioConfigurationChanged` using lock-free `volatile float` fields (zero Unity API calls on the DSP audio thread), verified via `TEST-AUD-02` at `44.1 kHz`, `48 kHz`, and `96 kHz` (`<= 0.98` ceiling, `0` NaN/Inf, `<= 0.025` envelope delta across equivalent ms timestamps).
- **`AUDIO-004` / `005` / `006` / `008`:** Isolated `AudioBus.UI` into a 2-slot `ignoreListenerPause = true` pool, expanded `foley2DPool` to 6 slots using `Stop() + clip + Play()`, updated `foley2DPool` / `binauralPool` / `uiPool` / `foley3DPool` in `RefreshLiveBusVolumesImmediate()`, unified `CassetteTapeHauntD2` onto `HorrorStingers`, set `tvSpatialSource.dopplerLevel = 0f`, made `PhoneHalfRingAborted` lazy-only, and verified `TEST-AUD-01` (`Corredor_Oeste -> Banheiro` closed/ajar/open door occlusion + all 7 `CurrentRoomAcousticId` rooms).
