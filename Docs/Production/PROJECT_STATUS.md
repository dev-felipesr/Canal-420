# Canal 420 — Project Status & Evidence-Based Dashboard Source (`PROJECT_STATUS.md`)

- **Document ID:** Doc 11 (`Docs/Production/PROJECT_STATUS.md`)
- **Audit Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Snapshot Date:** `2026-12-16`
- **Repository Revision:** Branch `experimental/nova-versao`, HEAD `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`main` intact at `a585949`)
- **Current Governance Stage:** **Stage 1 Complete + Stage 2 Phase 2 Complete (`B0-01`..`B2-04` `Done`, `B2-05` `Verified` awaiting non-author review — see [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md); immutable Stage 1 audit snapshot preserved below)**

> **Dashboard Epistemic Rule:** This document strictly separates three states:
> - **`Verified`:** Empirically confirmed via execution, cryptographic manifest, YAML extraction, or direct test run at `C420-AUDIT-20261216-5c74d55`.
> - **`Implemented`:** Present in C# source / `SampleScene.unity` at commit `5c74d55`, inspected statically, but not yet end-to-end verified in PlayMode or Standalone Player.
> - **`Planned`:** Proposed in [RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md) / [ROADMAP.md](ROADMAP.md) — **NOT implemented in code/assets**.
> **Zero arbitrary completion percentages are used.**

---

## 1. Project Identity, Engine & Repository Snapshot

| Field | Status | Verified Value |
|---|---|---|
| **Title / Genre / Target** | `Verified` | **Canal 420** — First-person psychological horror (1995 Santos/SP coastal Brazil), Steam PC & macOS (USD 9.90 positioning, 12-day campaign target) |
| **Unity & Pipeline Versions** | `Verified` | Unity `6000.5.0f1 (88b47c5e7076)` · URP `17.5.0` Forward+ (Render Graph ON) · New Input System `1.19.0` · UGUI `2.5.0` · Test Framework `1.7.0` |
| **Codebase Size** | `Verified` | `42` authorial `.cs` scripts (`63,761` LOC; `33` runtime `36,711` LOC + `9` editor/test `27,050` LOC; `10` namespaces; `0` `.asmdef`) |
| **Assets & Integrity** | `Verified` | `853` non-meta assets / `888` `.meta` (`50.91 MB` `Assets/`; `0` missing/orphan `.meta`; `0` dup GUIDs; `5` missing scripts & `11` broken GUIDs confined to `DefaultVolumeProfile.asset` & `PC_Renderer.asset`) |
| **Single Scene** | `Verified` | `Assets/Scenes/SampleScene.unity` (`Greybox_Arquitetura_v53`: `5,414` GOs, `273` `PropSelectionRoot`, `0` `Lote_*` on disk, `126` runtime `Lote_*`, `149,158` total tris) |
| **Compilation (`Check A`)** | `Verified` | Serialized `dotnet build`: **PASS (`0` errors, `0` warnings, `4.409 s`)** |
| **Standalone Builds on Disk** | `Verified` | **`0` builds on disk** (`Builds/` absent; Windows Mono2x & macOS ARM64 IL2CPP menu helpers exist, unexecuted in Stage 1) |

---

## 2. Campaign Days Status (`Day 1`–`Day 12`)

| Campaign Slice | Implemented | Verified | Pending / Blocking Notes |
|---|---|---|---|
| **Day 1 (`29/10/1995` — Burnout & Routine)** | `Implemented` (all 4 tasks, office key, remote batteries, `CH 04->09->17->420` TV tuning, optional lore) | `Partial` (static + validators + CRT pixels; **0% automated PlayMode walkthrough**, `REG-04..09`) | Genuine PlayMode walkthrough (`B6-01`), doc close completion timing (`B1-04`), hero Living Room/Kitchen/Bath art upgrades (M05) |
| **Day 2 (Monday — Depressant & Hallucinations)** | `Implemented` (Depressant physics, Doc #2 prescription, bathroom cassette, 3 corridor triggers, optional VHS, Sep/94 News + `[E]` resistance) | `Partial` (`P4` stops at `IsDay2NewsActive`, `REG-10..15`) | Cassette vs `1.35s` beckon SFX overlap (`GAMEPLAY-004`), unpausable News (`GAMEPLAY-002`), VHS standing LOS (`PHYSICS-004`), walkthrough (`B6-01`) |
| **Day 3 (`03:12` — Blackout, Vertigo & Revelation)** | `Implemented` (no pre-pill lock, vertigo + 2 stimulant doses, flashlight, fuse/breaker, Docs #3–#9, portrait fall, `1009` safe, `Quarto_Filhas` trap + Margaret attack) | `Partial` (`P5`/`P6` use reflection/bypasses & stop before climax attack, `REG-16..21`) | `Porta_Quarto_Pivot` `92°` wall clip (`PHYSICS-003`), beat D cross-wall trigger (`GAMEPLAY-001`), dim Day 3 portrait (`LIGHT-003`), walkthrough (`B6-01`) |
| **Day 4 (`Day4_Prelude` — Interactive Epilogue)** | `Implemented` (`Spawn_Dia4_QuartoFilhas`, `130°` look, 3 gaze/`[E]` confession beats, `MainMenuUI.ShowEndScreen`) | `Unverified in PlayMode` (`P3` skips `RunDay4PreludeEndingRoutine`, `REG-22`) | Unpausable Day 4 (`GAMEPLAY-002`), window static-batching frost bug (`LIGHT-001`), walkthrough (`B6-01`) |
| **Days 5–12 (Full 3-Hour Commercial Campaign)** | **Not Implemented** | N/A | **`Planned` (M06):** Requires `DayDefinitionSO` + dynamic `Props_Dia{N}` prefabs (`B2-04`), JSON saves (`B2-04`), localization (`B2-05`), and developer-authored story/puzzles (`ADR-007`/`ADR-008`) |

---

## 3. Residence Rooms & Art / Model Status (`SampleScene.unity` `v53`)

| Room / Zone | Geometry (`GOs / Tris`) | Implemented State | Verification State | Art / Technical Status |
|---|---|---|---|---|
| **Architecture / Shell** | `769` / `19,654` | `Implemented` (`SH-01`–`SH-10`, `13.20×12.20×2.74m`) | `Verified` (`AuditSceneGeometry` `0E/0W`, `VIS-01..10`) | `production-ready procedural`; minor threshold dedup (`HYGIENE-004`) & window static-batching fix (`LIGHT-001`) |
| **Master Bedroom (`Quarto_Casal`)** | `754` / `23,904` | `Implemented` (Overhauled `v50` + `v53` polish) | `Verified` (`VIS-05`, `AuditSceneGeometry`) | Mostly `production-ready procedural`; strip 2 stray earring `CapsuleCollider`s (`PHYSICS-002`) |
| **Corridor & East Wing** | `832` / `20,446` | `Implemented` (Overhauled `v51` + `v53` polish) | `Verified` (`VIS-03`, `VIS-04`, `VIS-08`, `VIS-09`) | Mostly `production-ready procedural`; group `Porta_Rua` (`GRAYBOX-005`), upgrade 2D portrait art (`CORR-06`), corridor gradient A/B (`LIGHT-003`) |
| **Living Room (`Sala de Estar`)** | `676` / `21,134` | `Implemented` (Main Menu hero — partial polish) | `Verified` (`VIS-01`, `VIS-02` EditMode) | Pending Room Overhaul: `TV_Sala` (55 Cubes) & `Sofa_Sala` `replacement recommended` (`GRAYBOX-008`), `PropSelectionRoot` missing on `TV_Sala` (`GRAYBOX-003`) |
| **Kitchen & Dining (`Cozinha e Copa`)** | `850` / `20,696` | `Implemented` (Un-overhauled procedural) | `Verified` (`VIS-02`, `AuditSceneGeometry`) | Pending Room Overhaul: `(0,0,0)` counter pivot (`GRAYBOX-004`), walk-through bin collider (`PHYSICS-002`), fridge/stove `replacement recommended` / `hybrid` |
| **Bathroom (`Banheiro`)** | `501` / `12,618` | `Implemented` (Un-overhauled; `M_Mirror_Glass == 1`) | `Partial` (`VIS-06` EditMode; PlayMode mirror uncaptured) | Pending Room Overhaul: `(0,0,0)` vanity/sink pivots (`GRAYBOX-004`), toilet/sink `replacement recommended`, mirror SSAO/throttle fix (`PERF-GPU-004`) |
| **Office (`Escritório`)** | `568` / `11,068` | `Implemented` (Un-overhauled; `70.6%` primitives) | `Verified` (`VIS-07`, `AuditSceneGeometry`) | Pending Room Overhaul: desk chair/accessories upgrade (`GRAYBOX-008`), cabinet pull dedup (`HYGIENE-004`) |
| **Daughters' Room (`Quarto_Filhas`)** | `338` / `10,170` | `Implemented` (Phase 4 polish + Climax Clear Zone) | `Verified` (`VIS-10`, `AuditSceneGeometry` `0` colliders in clear zone) | Doll & Music Box `replacement recommended` (M05); `Porta_Quarto_Pivot` `92°` clip (`PHYSICS-003`) & missing `PropSelectionRoot` (`GRAYBOX-003`) |
| **Characters / Apparitions (`5` Rigs)** | `105` / `9,468` | `Implemented` (4 procedural 17-bone rigs, 6 `.anim` clips) | `Verified` (YAML + EditMode rig tests) | `Margaret_Jumpscare` & `ChildWatcher` `replacement recommended` (M05); fix 8 unbound `.anim` curves (`HYGIENE-007`) |

---

## 4. Core Systems, Engineering & Commercial Readiness Matrix

| Area | Implemented | Verified | Planned (Stage 2 / Roadmap) | Key Active Findings |
|---|---|---|---|---|
| **Player Movement, Verbs & Flashlight** | `Implemented` (3 chemical modes, crouch/zoom/sprint, `[F]`/`[V]` flashlight + indirect bounce) | `Partial` (EditMode + static YAML; no real-input PlayMode) | InputAction remapping & Hold/Toggle (`B2-05`), crouch native write guard (`B3-04`) | `BUILD-005`, `PERF-CPU-005`, `QA-002` |
| **Interaction, Puzzles & Modals** | `Implemented` (2-stage zero-GC raycast, 9 docs, `[J]` Journal, `[I]` 3D Inspector, `[TAB]` HUD, `1009` Safe, TV) | `Partial` (EditMode + static; `P1`/`P7` skipped in Stage 1 for `PlayerPrefs`) | `ModalCoordinator` (`B2-01`), UGUI dirtying fix (`B3-04`), Day 2/4 pause (`B1-04`), Journal JSON persistence (`B2-04`) | `ARCH-003`, `PERF-CPU-001`, `GAMEPLAY-002..004` |
| **Physics & Navigation** | `Implemented` (`292` colliders, `0` MeshCollider, `100%` 9-room BFS connectivity, `68/68` interactables reachable) | `Verified` (YAML BFS + Check B1 `AuditSceneGeometry`) | Anti-entrapment overlap check, bin/earring/door fixes, semantic layers, `SyncTransforms` (`B1-05`) | `PHYSICS-001`..`008` |
| **Lighting, Shaders & URP** | `Implemented` (Forward+, 6 custom shaders, `9/3/1/8` lights/probes, 7 cookies, `OpalReturn`, `floorReturn`) | `Verified (EditMode Metal 4)` (`VIS-01..10`, `0%` clip, `98.30 MB` assets); **PlayMode GPU ms `N/A`** | Window `DisableBatching` & bias fix (`B1-03`), shadow atlas tiers, MSAA/SMAA/SSAO decoupling, BC7 textures, `1024²` cookies, PSO warmup (`B3-01`–`03`) | `LIGHT-001..008`, `PERF-GPU-001..012` |
| **Audio (`ADR-005` Preserved)** | `Implemented` (`76/76` clips serialized, `preloadAudioData: 1`, 8 buses, zero-GC limiter, 21 occlusion slots, 7 reverbs) | `Verified` (Check B2 `M2` + Check B4 `10.83 MB` RAM); **DSP % `N/A`** | Acoustic occlusion layer mask (`B1-05`), limiter SR math, pool isolation, reverb/LPF guards (`B3-05`), grouped bus sliders (`B2-05`) — **0 clip edits** | `AUDIO-001`..`008` |
| **Narrative & Localization** | `Implemented` (PT-BR verbatim parity with `roteiro_completo_canal_420.md`; `10/09/1994` ambiguity preserved) | `Verified` (automated C# ↔ script scan) | Key-based `LocalizationService` (`pt-BR` + `en-US`) keeping diegetic 3D textures PT-BR (`B2-05`, M07) | `BUILD-004`, `GAMEPLAY-007` |
| **Graybox & Manual Persistence** | `Implemented` (`v53` editable scene + runtime `Lote_*` split) | `Verified (Check B3)` — **Critical loss & duplication confirmed** | Disarm auto-hooks + pre-rebuild backup (`B0-01`), `stableId` + `Canal420SceneOverrides.asset` + Capture Tool (`B4-01`–`03`) | `GRAYBOX-001` (**P0**), `GRAYBOX-002..009`, `QA-005` |
| **Architecture & `.asmdef`** | `Implemented` (monolithic `DayManager`, 1 circular SCC, `0` `.asmdef`) | `Verified` (AST/token graph & YAML scan) | 4 lean `DayManager` extractions (`B2-01`/`02`), 4-assembly (4 `.asmdef`) layout (`B2-03`), 5 SO 12-day schemas (`B2-04`) | `ARCH-001`..`009`, `GAMEPLAY-006` |
| **Automated Tests & QA** | `Implemented` (`26` EditMode + `7` PlayMode + `3` validators) | `Verified (25/33 Run)` — `ValidateAllBatch` `0E/0W`; `24/25` PASS (`M1` cold-CI FAIL); `8` skipped (`PlayerPrefs`) | Cold-CI `M1` fix (`B0-02`), hermetic `PlayerPrefs` (`B0-03`), PlayMode `.asmdef` & domain split (`B2-03`), genuine walkthroughs & benchmarks (`B6-01`) | `QA-001`..`010` |
| **Persistence, Platform & Builds** | `Implemented` (`PlayerPrefs` `1..3`, manual macOS ARM64 / Win64 Mono2x menus) | `Unverified in Standalone Player` (`0` builds on disk) | Atomic JSON saves (`B2-04`), Win64 IL2CPP CI + macOS signing/notarization, `IPlatformService` / `CANAL420_DEMO` / `link.xml` (`B5-01`) | `BUILD-002` (**P0**), `BUILD-001`/`003`/`006`/`007`/`008` |
| **Documentation Suite (15 Docs)** | `Implemented (Stage 1 Waves 2–3)` — all 15 canonical English docs on disk | `Verified (Wave 3 Independent Review — READY WITH CONDITIONS)` | Ongoing per-block sync & link gate (`B5-02`) | `BUILD-009`, `HYGIENE-008` |

---

## 5. Mechanics & Puzzles Status (`Day 1`–`Day 4`)

| Mechanic / Puzzle | Day(s) | Implemented | Verified | Planned Stage 2 Improvement |
|---|---|---|---|---|
| **First-Person Locomotion & M3 Verbs (Crouch, Zoom, Contextual Sprint)** | 1–3 | `Implemented` (`PlayerController`: 3 chemical speeds, ceiling `SphereCast`, sprint disabled in Depressant) | `Partial` (YAML + EditMode #25 skipped for `PlayerPrefs`; no real-input PlayMode) | `InputActionAsset` remapping + Hold/Toggle (`B2-05`), crouch native-write guard (`B3-04`) |
| **Flashlight (`[F]` Toggle, `[V]` Focus, Wall Pullback, Bounce, Anomaly)** | 3 | `Implemented` (`FlashlightController`, `46°/10.5m` open, `24°/14.5m` focus, `Lanterna_Rebote_Indireto`) | `Partial` (EditMode + static; PlayMode capture pending `VIS-12b`) | Genuine PlayMode input & pullback check (`B6-01`), `Reduced Flashing` anomaly clamp (`B2-05`) |
| **2-Stage Interaction, Subtitles & Document Reader (9 Docs + `[J]` Journal)** | 1–4 | `Implemented` (`InteractionSystem`, `DocumentJournalUI`, `InspectableObject`) | `Partial` (static + `roteiro` parity; `P7` skipped for `PlayerPrefs`) | UGUI dirtying fix (`B3-04`), deferred doc close tick (`B1-04`), JSON Journal persistence (`B2-04`) |
| **3D Inventory Inspector (`[I]`, Layer 31 Stage, 8 Canonical Items)** | 1–3 | `Implemented` (`InventoryState`, `InventoryInspectorUI`, `640×640` preview RT) | `Partial` (validator + EditMode; `P7` skipped) | Lazy RT creation (`antiAliasing=1`, `B3-01`/`B3-04`), remove `Resources.FindObjectsOfTypeAll` (`B2-02`) |
| **Day 1 Office Key & Utility Drawer Batteries** | 1 | `Implemented` (`Pratinho_Chaves_Copa` -> `Porta_Escritorio_Pivot`; `Gaveta_Utilitaria_Cozinha` -> `pilhas_controle`) | `Source Inspection` (`REG-06`, `REG-08`) | Anti-entrapment drawer guard (`B1-05`), genuine PlayMode walkthrough (`B6-01`) |
| **Day 1 Seated CRT Tuning (`CH 04 -> 09 -> 17 -> 420`)** | 1 | `Implemented` (`SofaTVProxy`, `TVController`, `ProceduralCRTFeed` `240×180` 20 FPS) | `Partial` (CRT pixel EditMode only; `0%` PlayMode tuning, `REG-09`) | Off-room CRT culling (`B3-04`), genuine PlayMode tuning & transition test (`B6-01`) |
| **Day 2 Prescription, Bathroom Microcassette & Optional VHS (`NÃO APAGAR / 94`)** | 2 | `Implemented` (out-of-order `DayProgressionRules`, `Fita_Cassete_D2`, `vcr_visor_opc`) | `Partial` (`P4` late-prescription interaction only; `REG-11..14`) | Fix `1.35s` beckon SFX overlap over `6.2s` cassette (`B1-04`), `VHS` standing LOS (`B1-05`) |
| **Day 2 Corridor Hallucinations & Sep/94 News Bulletin (`[E]` Resistance)** | 2 | `Implemented` (`vulto_corredor`, `quadros_familia_alterados`, `Trigger_3_SussurrosPorta`, News -> Canal 420) | `Partial` (`P4` stops at `IsDay2NewsActive`; `REG-13`, `REG-15`) | Allow Pause during Day 2 News (`B1-04`), genuine trigger + News walkthrough (`B6-01`) |
| **Day 3 Blackout, Systemic Vertigo (2 Stimulant Doses) & Fuse / Breaker (`Quadro_Forca`)** | 3 | `Implemented` (no pre-pill hard lock, `Capsulas_Estimulante_Dia3`, `fusivel_reserva` -> `energia_corredor_ativa`) | `Partial` (`P3`/`P6` use reflection/lid bypasses; `REG-16`, `REG-18`) | Extract `Day3ConditionController` (`B2-02`), genuine lid/breaker walkthrough (`B6-01`) |
| **Day 3 Clues (Docs #3–#9), Portrait Fall & `1009` Wall Safe (`Cofre_Parede_1009`)** | 3 | `Implemented` (`FallingPictureFrame`, `SafeBoxPuzzle` `1009` + latch + brass key, `chave_arquivo_pessoal`) | `Partial` (`P5` `0` `.Interact()`; `P6` `PressDigit` direct; `REG-19`, `REG-20`) | Fix Beat D cross-wall trigger (`B1-04`), genuine keypad + clue walkthrough (`B6-01`) |
| **Day 3 Daughters' Room Climax Trap & Margaret Attack (`Quarto_Filhas`)** | 3 | `Implemented` (5 optional props, depth/18s/interaction slam, pitch-black, turn-around lunge) | `Partial` (`P6` stops before climax attack; `REG-21`) | Clamp `Porta_Quarto_Pivot` `92° -> 86°` (`B1-05`), genuine climax walkthrough (`B6-01`) |
| **Day 4 Interactive Epilogue (`Day4_Prelude` — 3 Gaze / `[E]` Confession Beats)** | 4 | `Implemented` (`Spawn_Dia4_QuartoFilhas`, `130°` look, `RunDay4PreludeEndingRoutine` -> `ShowEndScreen`) | `Unverified in PlayMode` (`P3` skips routine; `REG-22`) | Allow Pause on Day 4 (`B1-04`), fix PlayMode window frost (`B1-03`), genuine walkthrough (`B6-01`) |

---

## 6. Optimization & Performance Status (Baseline vs Planned Stage 2 Targets)

| Domain / Metric | Verified Stage 1 Baseline (`C420-AUDIT-20261216-5c74d55`) | Status | Planned Stage 2 Target (Not Implemented) | Block |
|---|---|---|---|---|
| **Runtime Renderer Batching (`PrepareGameGeometry`)** | `4,732 -> 2,942` enabled `MeshRenderer`s (`-37.8%`, `126` `Lote_*`) | `Verified` | Fix unbatched shadow drift (`GRAYBOX-006`) & leaked `PropSelectionRoot` (`QA-005`) | `B0-01`, `B4-02` |
| **Additional Light Shadow Atlas (`4096²`)** | **`23` active shadow maps -> live Metal 4 `2×` downgrade warning** (`PERF-GPU-003`) | `Verified (Defect)` | `0` URP shadow-atlas downgrade warnings across `VIS-01..12` | `B3-01` |
| **Loaded `Texture2D` Runtime Memory** | **`73.49 MB`** (`67` textures; `42` uncompressed Details PNGs + `2048²` `KENOMA`) | `Verified` | **`<= 35 MB`** via Details BC7 + `nPOTScale=None` + `1024²` `KENOMA` (`PERF-GPU-005`) | `B3-02` |
| **URP Light Cookie Atlas** | **`16.0 MB`** (`2048² ColorHigh` for 7 grayscale cookies) | `Verified` | **`<= 2.0 MB`** (`1024² GrayscaleLow/High`, `PERF-GPU-006`) | `B3-02` |
| **Cold First-Frame PSO Compile (`VIS-01`)** | **`124.971 ms`** vs `1.972 ms` warm average (`VIS-02..10`, peak `3.738 ms` `VIS-03`) | `Verified` | Traced `GraphicsStateCollection` (`m_WarmupAsync: 1`) + unused variant stripping (`PERF-GPU-008`) | `B3-02` |
| **AA / SSAO / Mirror / `LowPolyDirtyLit` GPU** | Stacked `2×/4× MSAA` + `SMAA High` + Full-Res SSAO; Mirror runs SSAO; back-face 5×5 PCF waste | `Verified (Static)` | Decouple AA, `PC_Renderer_NoSSAO` for `Baixo`/Mirror/Inventory, zero-delta back-face guard | `B3-01`, `B3-02` |
| **Main-Thread CPU & Idle GC** | Per-frame UGUI dirtying (`PERF-CPU-001`), 5,414-Transform transition sorts (`PERF-CPU-002`), unculled 20 FPS CRT (`PERF-CPU-003`) | `Verified (Static)` | `0` idle `Canvas.BuildBatch`, `0 B/frame` idle `GC.Alloc`, `0` off-room CRT/probe work | `B2-02`, `B3-04` |
| **Live PlayMode `PlayerLoop` FPS / GPU ms / GC / DSP %** | **`N/A`** (requires active `PlayerLoop` capture; never reported as zero) | `Unverified` | Populate via `Unity.PerformanceTesting` (`PROF-CPU-01..04`, `VIS-01..12`) | `B6-01` |

---

## 7. Active Problems, Risks Register, Decisions, Priorities & Milestones

### 7.1. Findings Tally (`102` Raw -> `~74` Distinct Across Domains 01–11)
- **P0 (Critical):** `2` — `GRAYBOX-001` (silent auto-rebuild data loss), `BUILD-002` (commercial `PlayerPrefs` Steam Cloud/12-day blocker).
- **P1 (High):** `31` · **P2 (Medium):** `46` · **P3 (Low):** `23` (mapped 100% into `26` blocks in [RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md)).

### 7.2. Active Risks Register
| Risk ID | Severity | Description & Trigger | Current Status | Planned Mitigation & Owner Block |
|---|---|---|---|---|
| `RSK-01` | **P0 (Critical)** | `[InitializeOnLoad]` / `EnteredEditMode` hook silently wipes manual edits & saves `SampleScene.unity` if any of ~25 sentinels trips (`GRAYBOX-001`/`002`). | `Active` | Require separate owner authorization + `PDR-P05`, verified Editor/scene identity, durable non-volatile recovery point + isolated restore check; disarm to opt-in warning + unsafe-regeneration blocker (`B0-01`). |
| `RSK-02` | **P0 (Critical)** | `PlayerPrefs`-only save (`1..3` clamp, OS Registry/plist) prevents Steam Auto-Cloud, wipes `[J]` Journal on `Continue`, and blocks Days 5–12 (`BUILD-002`). | `Mitigated in B2-04 (Verified)` | Atomic versioned JSON `SaveStorageService` + 5-SO 12-day schema + `CampaignSkuRules` (`CANAL420_DEMO`) implemented & verified (`B2-04`, `PDR-P01`/`PDR-P04`/`PDR-P12`). |
| `RSK-03` | **P1 (High)** | Moving any of `DayManager`'s 53 `[SerializeField]` fields onto extracted controllers clears `SampleScene.unity` YAML links if builder isn't rebuilt atomically (`ARCH-001`). | `Active` | Preserve authored state + run isolated before/after diff, update `Canal420GreyboxBuilder.cs` + rebuild + `ValidateAllBatch` atomically (`B2-01`/`B2-02`, `PDR-P07`). |
| `RSK-04` | **P1 (High)** | Relocating folders into `Assets/_Project/` before centralizing path sites across all `11` scripts (`141` unique per-asset triples / `162` non-comment sites) silently disables `Canal420ProcessGameScene:26` & `KenomaLogoTexturePostprocessor:7497` (`HYGIENE-006`). | `Active` | Mandatory Batch 0 (Runtime-visible `Assets/Scripts/Core/Canal420AssetPaths.cs`); defer optional Batches 1–7 while manifest discrepancies remain or until `PDR-P08` is approved (`B1-02`). |
| `RSK-05` | **P1 (High)** | Unverified standalone `.exe`/`.app` builds risk `Shader.Find("URP/Particles/Unlit")` stripping (`BUILD-001`) and PlayMode Static Batching window frost corruption (`LIGHT-001`). | `Active` | Serialize particle shader refs + `"DisableBatching"="True"` (`B1-03`) + smoke builds (`B5-01`/`B6-02`). |
| `RSK-06` | **P1 (High)** | `0/27` gameplay flows covered by genuine PlayMode input/raycast automation (`QA-002`) and `8/33` tests write host OS `PlayerPrefs` (`QA-004`). | `Active` | Hermetic test `IPreferencesBackend` (`B0-03`), PlayMode `.asmdef` (`B2-03`), Day 1–4 walkthroughs (`B6-01`). |
| `RSK-07` | **P2 (Medium)** | Unity `6000.5.0f1` macOS Editor quit crash (`SIGSEGV` in `objc_retain` during `terminate:`, `BUILD-008`) & unknown in-memory state behind `Temp/UnityLockfile`. | `Active` | Disarm auto-hooks (`B0-01`), always isolate batchmode runs, save/close Editor cleanly before Stage 2. |

### 7.3. Execution Priorities Queue (Stage 2 Sequencing)
1. **Priority 0 (Strict Serialized Safety & Test Foundation):** `B0-01` (disarm auto-hooks + unsafe-regeneration blocker + durable non-volatile backup + strip leaked `PropSelectionRoot`; requires `PDR-P05` + separate owner authorization) -> `B0-02` (cold-CI `M1` fix w/ warmed GPU + negative control) -> `B0-03` (hermetic test `PlayerPrefs`) -> `B0-04` (repair `DefaultVolumeProfile`/`PC_Renderer` + name Layers 30/31; requires `PDR-P11`). *(Serialized because `B0-02`–`B0-04` share `Canal420LightingTests.cs`.)*
2. **Priority 1 (Serialized Correctness, Visual/Physics Parity & Architecture Foundations):** `B1-01` -> `B1-02` (`Assets/Scripts/Core/Canal420AssetPaths.cs`) -> `B1-03` (`LIGHT-001`/`002`, `BUILD-001`) -> `B1-04` (gameplay/pause/cassette) -> `B1-05` (`PHYSICS-001`, `AUDIO-001`, `PDR-P11`) -> `B2-01`–`B2-05` (lean `DayManager` w/ `PDR-P07`, `.asmdef`, JSON saves + 12-day SOs + `CANAL420_DEMO` w/ `PDR-P01`/`PDR-P04`/`PDR-P12`, localization/accessibility/input) -> `B3-01`–`B3-05` (after isolated pre-change runtime baseline capture) -> `B4-01`–`B4-03` (override persistence & prefab graduation w/ `PDR-P09`) -> `B5-01`–`B6-02` (builds, walkthroughs, Stage 3 handoff). All overlapping code writes, asset moves, builder changes, shared docs, and Unity ops remain serialized with one Unity operator.
3. **Priority 2 (Optional / Conditional Scope Requiring Explicit Disposition):** `B1-02` Batches 1–7 (`PDR-P08`, deferred while discrepancies remain) and `B3-03` (optional corridor/64-bit HDR A/B, `PDR-P10` — must have a recorded A/B result or explicit owner deferral before `B6-02` / Stage 3).

### 7.4. Governance & Decision Gate Status ([DECISIONS.md](DECISIONS.md))
- **Established & Binding (`12`):** `ADR-001` through `ADR-012` (all active).
- **Proposed — Awaiting Developer Approval (`12`):** `PDR-P01` through `PDR-P12` (JSON saves, localization policy, accessibility/input, build/signing, disarming auto-hooks, AI/Mobile package cleanup, `DayManager`/`.asmdef` split, `Assets/_Project/` migration go/no-go, override persistence, rendering/lighting experiments, semantic physics layers, 12-day SO schemas).

### 7.5. Milestone Status ([ROADMAP.md](ROADMAP.md))
| Milestone | Status | Gate |
|---|---|---|
| **Stage 1 — Technical Audit (Waves 0–3)** | `Verified` (`READY WITH CONDITIONS`) | Wave 3 Independent Review & Final Integrity Gate complete ([TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md) §9) |
| **M01 — Stage 2 Technical Restructuring (Phases 0–6)** | `Planned` (`0 / 26` blocks started) | Gated on developer authorization, Editor check (`Temp/UnityLockfile`), & PDR approvals (`PDR-P05` first for `B0-01`) |
| **M02 — Stage 3 Independent Validation (Fresh Independent Review — No Swarm)** | `Planned` | Blocked on M01 exit (`B6-02`) & recorded result or explicit deferral for `B3-03` |
| **M03–M13 — Demo Consolidation -> Vertical Slice -> Art -> 12-Day -> Steam Launch** | `Planned` | Sequenced in [ROADMAP.md](ROADMAP.md) |
