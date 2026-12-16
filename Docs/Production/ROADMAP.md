# Production Roadmap — Canal 420

- **Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Repository Revision:** Branch `experimental/nova-versao`, HEAD `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`5c74d55`), `main` untouched at `a585949`
- **Preflight Manifest:** [PREFLIGHT_MANIFEST.json](../Audit/Evidence/PREFLIGHT_MANIFEST.json) (`1,781` tracked files; aggregate SHA-256 `ab7b72874755cceb26737dfa7b5dfecf145aaf33a360659f1556cfa23ac8e770`)
- **Engine / Platform Baseline:** Unity `6000.5.0f1 (88b47c5e7076)` · URP `17.5.0` Forward+ · Input System `1.19.0` · UGUI `2.5.0` · Test Framework `1.7.0` · Single Scene `Assets/Scenes/SampleScene.unity` (`Greybox_Arquitetura_v53`)
- **Commercial Target Context:** Steam PC & macOS release (USD 9.90 indie psychological horror positioning; Windows64 IL2CPP + signed/notarized macOS ARM64; full 12-day campaign ~15 min/day, ~3h total)
- **Canonical Language:** English (preserving C# identifiers, filenames, literal PT-BR Unity `MenuItem` paths, and verbatim PT-BR narrative quotes)
- **Owner Role:** `@custodian-2` (Build, Release, Production & Baseline Integrity)

---

## 1. Governance, Scope & Epistemic Policy

This roadmap defines the milestone-based execution path from the locked Stage 1 technical audit baseline (`C420-AUDIT-20261216-5c74d55`) through Stage 2 restructuring, Stage 3 independent verification, demo consolidation, visual and campaign expansion, commercial Steam release, and post-release support.

1. **Zero Fabricated Schedules or Effort Estimates:** This roadmap is strictly **milestone-, dependency-, and criteria-driven**. Calendar dates, sprint durations, and unmeasured effort estimates are intentionally omitted.
2. **Verified Evidence Grounding:** Every milestone dependency cites verified Finding IDs from Stage 1 Wave 1 audit evidence:
   - Domain 01 & 09 (`ARCH-001`..`ARCH-009`, `GAMEPLAY-001`..`GAMEPLAY-008`): [WAVE1_SYSTEMS_D01_D09.md](../Audit/Evidence/WAVE1_SYSTEMS_D01_D09.md)
   - Domain 02 & 05 (`HYGIENE-001`..`HYGIENE-011`, `GRAYBOX-001`..`GRAYBOX-009`): [WAVE1_ENVIRONMENT_D02_D05.md](../Audit/Evidence/WAVE1_ENVIRONMENT_D02_D05.md)
   - Domain 04 & 06 (`PERF-GPU-001`..`PERF-GPU-012`, `LIGHT-001`..`LIGHT-008`): [WAVE1_RENDER_D04_D06.md](../Audit/Evidence/WAVE1_RENDER_D04_D06.md)
   - Domain 10 (`QA-001`..`QA-010`, `REG-01`..`REG-27`): [WAVE1_UNITYQA_D10.md](../Audit/Evidence/WAVE1_UNITYQA_D10.md)
   - Domain 11 (`BUILD-001`..`BUILD-010`): [WAVE1_CUSTODIAN_D11.md](../Audit/Evidence/WAVE1_CUSTODIAN_D11.md)
   - Domain 03, 07 & 08 (`PERF-CPU-001`..`PERF-CPU-009`, `PHYSICS-001`..`PHYSICS-008`, `AUDIO-001`..`AUDIO-008`): [WAVE1_RUNTIME_D03_D07_D08.md](../Audit/Evidence/WAVE1_RUNTIME_D03_D07_D08.md)
3. **Inviolable Creative & Governance Constraints ([DECISIONS.md](DECISIONS.md)):**
   - **Procedural Backbone + Hybrid Art (`ADR-001`, `ADR-002`, `ADR-003`, `ADR-004`):** Retain C# procedural construction for architecture/wiring/invariants while preserving manual edits/asymmetries, separating Editor editability (`PropSelectionRoot`) from runtime batching (`Canal420ProcessGameScene`), and graduating hero/organic/narrative props to authored 3D prefabs.
   - **Audio Identity Preservation (`ADR-005`):** Zero artistic overhaul, remastering, or replacement of the 76 restored audio clips under `Assets/Audio/`.
   - **1990s Coastal Brazilian Identity (`ADR-006`):** Preserve authentic 1994–1995 Santos/SP (Baixada Santista) domestic aesthetics, material culture, and dry/exhausted psychological tone.
   - **Narrative Restraint & Non-Invention (`ADR-007`, `ADR-008`):** Preserve intentional ambiguity around `10/09/1994` and keep [roteiro_completo_canal_420.md](../../roteiro_completo_canal_420.md) verbatim until developer-authored changes are approved. Zero story content is invented in this roadmap for Days 5–12.
   - **Three-Stage Governance & Branch Safety (`ADR-009`, `ADR-010`, `ADR-011`, `ADR-012`):** `main` (`a585949`) remains untouched; Stage 2 executes approved blocks tracked in [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md) (may use Teamwork only if the owner selects it and the exact local workspace is verified); Stage 3 executes as a fresh, independent verification pass using **no Swarm** (historical `ADR-009` framing preserved in [DECISIONS.md](DECISIONS.md)).

---

## 2. Master Milestone Dependency Map

```mermaid
flowchart TD
    B0(["Stage 1 Audit Complete\nBaseline C420-AUDIT-20261216-5c74d55"]) --> M01

    M01["M01: Stage 2 Technical Restructuring\n(Phases 0–6)"]
    M01 --> M02["M02: Stage 3 Independent Validation\n(Fresh Independent Review — No Swarm)"]

    M02 --> M03["M03: Demo Consolidation\n(Days 1–4)"]
    M02 --> M08["M08: Audio Preservation &\nTechnical Efficiency"]
    M02 --> M09["M09: Accessibility & Controls"]
    M02 --> M10["M10: Steamworks, JSON/Cloud Saves,\nGraphics Settings & SysReq"]

    M03 --> M04["M04: Final Vertical Slice\n(Visual & Technical Gold Bar)"]
    M04 --> M05["M05: Art Direction, 3D Models &\nMaterials (Hybrid Strategy)"]
    M04 --> M07["M07: Narrative & Localization\nPipeline (pt-BR + en-US+)"]

    M05 --> M06["M06: Full 12-Day Campaign\n(~15 min/day, ~3h Total)"]
    M07 --> M06
    M08 --> M06
    M09 --> M06
    M10 --> M06

    M06 --> M11["M11: Hardware Testing &\nExternal Playtesting"]
    M10 --> M11

    M11 --> M12["M12: Alpha -> Beta ->\nRelease Candidate"]
    M12 --> M13["M13: Commercial Preparation,\nRelease & Post-Release Support"]
```

---

## 3. Master Milestone Summary Index

| Milestone | Title | Primary Track | Key Upstream Gates | Primary Finding IDs Addressed |
|---|---|---|---|---|
| **M01** | Stage 2 Technical Restructuring (Phases 0–6) | Core Engineering | Stage 1 sign-off & developer approval | `GRAYBOX-001..009`, `HYGIENE-001..011`, `BUILD-001..010`, `ARCH-001..009`, `GAMEPLAY-001..008`, `QA-001..010`, `PERF-GPU-001..012`, `LIGHT-001..008`, `PERF-CPU-001..009`, `PHYSICS-001..008`, `AUDIO-001..008` |
| **M02** | Stage 3 Independent Validation (Fresh Independent Review — No Swarm) | Independent QA | M01 Phase 0–6 exit | `QA-001..010`, `LIGHT-001..003`, `PERF-GPU-001..004`, `GAMEPLAY-001..005`, `BUILD-001`, `BUILD-007` |
| **M03** | Demo Consolidation (Days 1–4) | Playable Product | M02 sign-off | `GAMEPLAY-001..004`, `BUILD-002`, `BUILD-005`, `BUILD-006`, `QA-002`, `REG-01..27` |
| **M04** | Final Vertical Slice | Visual & Technical Benchmark | M03 | `GRAYBOX-008`, `LIGHT-001..003`, `LIGHT-006`, `PERF-GPU-001..006` |
| **M05** | Art Direction, 3D Models & Materials (Hybrid Strategy) | Art Production | M04 (M01 Phase 3 override ledger) | `GRAYBOX-003..008`, `HYGIENE-003..007`, `PERF-GPU-005`, `LIGHT-007` |
| **M06** | Full 12-Day Campaign (~15 min/day, ~3h Total) | Content & Systems | M05, M07, M08, M09, M10 | `GAMEPLAY-006`, `ARCH-001`, `BUILD-002`, `BUILD-004`, `BUILD-006`, `LIGHT-005` |
| **M07** | Narrative & Localization Pipeline | Narrative & Global Market | M04 (M01 Phase 5 schema) | `BUILD-004`, `GAMEPLAY-007`, `PERF-GPU-005` |
| **M08** | Audio Preservation & Technical Efficiency | Audio Engineering | M02 (M01 Phase 3) | `AUDIO-001..008`, `BUILD-005`, `BUILD-007`, `ARCH-007`, `GAMEPLAY-004`, `HYGIENE-011` |
| **M09** | Accessibility & Controls | UX & Compliance | M02 (M01 Phase 5) | `BUILD-005`, `GAMEPLAY-002`, `HYGIENE-010` |
| **M10** | Steamworks, JSON + Steam Cloud Saves, Graphics Settings & System Requirements | Platform & Persistence | M02 (M01 Phase 5–6) | `BUILD-002`, `BUILD-003`, `BUILD-006`, `BUILD-007`, `QA-004`, `GAMEPLAY-003`, `PERF-GPU-001..008` |
| **M11** | Hardware Testing & Playtesting | Real-World Validation | M06, M10 | `PERF-GPU-001..010`, `BUILD-003`, `BUILD-005`, `BUILD-007`, `QA-010` |
| **M12** | Alpha → Beta → Release Candidate | Release Gating | M11 | All remaining P0/P1/P2 findings across all 11 domains |
| **M13** | Commercial Preparation, Release & Post-Release Support | Distribution & Live Ops | M12 | `BUILD-003`, `BUILD-006`, `BUILD-008`, `ADR-011` |

---

## 4. Detailed Milestone Specifications (M01–M13)

---

### Milestone 01 — Stage 2 Technical Restructuring (Phases 0–6)

#### Objectives
Execute the developer-approved, phase-gated technical stabilization and architectural refactoring plan defined in `Docs/Production/RESTRUCTURING_PLAN.md` and tracked live in [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md), eliminating data-loss hazards, PlayMode/build visual regressions, test isolation defects, God-Object coupling, and commercial blockers while keeping Days 1–4 playable at every commit.

#### Phased Scope (Phases 0–6)
- **Phase 0 — Safety Nets, Test Isolation & Auto-Hook Guards:**
  - Disarm destructive silent auto-rebuild and auto-save inside `Canal420GreyboxBuilder.TryAutoBuildOnceOnLoad()` (`GRAYBOX-001`, `GRAYBOX-002`, `BUILD-008`) and convert `Canal420LightingTests` `[InitializeOnLoad]` auto-execution to an off-by-default opt-in guard (`QA-007`, `BUILD-008`).
  - Add a pre-rebuild divergence detector, unsafe-regeneration blocker, and unique non-overwriting durable recovery backup outside `Assets/` and volatile directories (`Temp/`, `/tmp/`) before `MenuBuildResidence()` (`GRAYBOX-001`, `QA-005`).
  - Fix cold-batchmode deterministic CI failure in `M1VisualShadersCookiesWindowsAndParticlesInvariants` without weakening shader assertions (`QA-003`), eliminate duplicate validator calls in `RunAllSuiteBatch()` (`QA-008`), and add `try/finally` + in-memory test storage injection so zero tests mutate OS `PlayerPrefs` (`QA-004`).
  - Repair `DefaultVolumeProfile.asset` (5 missing scripts, 4 broken GUIDs) and re-serialize `PC_Renderer.asset` (`HYGIENE-001`, `PERF-GPU-012`), remove 131 verified-safe orphaned `Mesh_Lote_*.asset` files (`6.68 MiB` / `7.00 MB` decimal, `HYGIENE-002`), and add pre-extraction characterization tests.
- **Phase 1 — Critical Correctness, Visual Parity & Gameplay Fixes:**
  - Fix PlayMode/Build Static Batching corruption on `RainyWindowGlass.shader` and `NightWindowBackdrop.shader` (`"DisableBatching"="True"` + exclude `Vidro_Janela_*` and `ShadowBox_*_Backdrop` from `BatchingStatic`, `LIGHT-001`).
  - Resolve URP `UniversalAdditionalLightData.usePipelineSettings = true` silently discarding all custom per-light shadow bias values (`LIGHT-002`).
  - Serialize runtime particle/fallback shaders on `AtmosphericParticlesController`, `FaucetWaterController`, and `HallucinationTrigger`, removing legacy `Shader.Find("Standard")` (`BUILD-001`, `PERF-GPU-009`).
  - Fix active gameplay defects: room-bounds guard on Bathroom/Bedroom alarm clock beat (`GAMEPLAY-001`), pause/options support during Day 4 epilogue and Day 2 News (`GAMEPLAY-002`), non-reload `Return to Main Menu`/`Continue` door & restricted-look cleanup (`GAMEPLAY-003`), Day 2 cassette audio overlap (`GAMEPLAY-004`), `HallucinationTrigger` control-lock recovery (`GAMEPLAY-005`), and minor coroutine/emission hygiene (`GAMEPLAY-008`).
  - Fix Editor-vs-Standalone parity defects: remove `AutoAssignImportedClips()` from runtime `Canal420AudioManager.Awake()` (`BUILD-007`, `ARCH-007`), unify macOS/Windows default resolution to Native display resolution (`BUILD-007`), and strip `PropSelectionRoot` across all scene roots in `PrepareGameGeometry` (`QA-005`, `GRAYBOX-003`).
- **Phase 2 — Core Architecture Refactoring (`DayManager`, Modals, `.asmdef` & Tests):**
  - Extract lean, high-ROI collaborators from `DayManager.cs` (`6,685` LOC): `InteriorLightingController` (~1,830 LOC), `ModalCoordinator` (~180 LOC unifying 6 UI/gameplay modal callers), `Day3ConditionController` (~398 LOC), and `DayTransitionOverlay` (~450 LOC), preserving delegating facade methods during migration (`ARCH-001`, `ARCH-003`).
  - Establish the recommended 4-assembly (4 `.asmdef`) layout (`Canal420.Runtime.asmdef`, `Canal420.Editor.asmdef`, `Canal420.Tests.EditMode.asmdef`, `Canal420.Tests.PlayMode.asmdef`) with `InternalsVisibleTo` (`ARCH-002`, `QA-006`).
  - Replace runtime lookup sprawl (`Resources.FindObjectsOfTypeAll<Transform>()`, 21 `FindAnyObjectByType<PlayerController>()` calls, full-scene scans in `PsychologicalHorrorDirector`/`MirrorHauntController`, `ARCH-004`), unify deterministic bootstrap + singleton duplicate guards (`ARCH-005`), add `SubsystemRegistration` resets for Fast Enter Play Mode (`ARCH-006`), centralize `SettingsStore` (`ARCH-007`), and prune dead events/fields (`ARCH-008`, `ARCH-009`).
  - Split monolithic tests into domain fixtures (`QA-008`), migrate string-based `BindingFlags.NonPublic` reflection onto narrow `internal` test seams (`QA-001`), and harden batch runners (`QA-009`).
- **Phase 3 — Environment, Graybox Manual-Override Persistence & Controlled Directory Hygiene:**
  - Implement semantic `stableId` anchors, `Canal420SceneOverrides.asset`, and `Canal 420/Capturar Edições Manuais` so manual transforms, material swaps, deletions, and prefab replacements survive `MenuBuildResidence()` indefinitely (`ADR-003`, `GRAYBOX-001`, `QA-005`).
  - Fix `PropSelectionRoot` gaps on `TV_Sala`, `Porta_Quarto_Pivot`, and `Props_Dia1..3` (`GRAYBOX-003`), re-pivot `(0,0,0)` furniture containers (`Balcao_Cozinha_Sul`, `Gabinete_Pia_Banheiro`, `Bancada_Porcelana`, `GRAYBOX-004`), group `Porta_Rua_Folha` (`GRAYBOX-005`), fix `BatchRoomDetails` shadow-off mutation before `filters.Count < 3` (`GRAYBOX-006`), and document/separate shared meshes (`GRAYBOX-007`, `GRAYBOX-009`).
  - Centralize hardcoded path sites across all `11` scripts (`141` unique per-asset triples / `162` non-comment sites, reconciled in [RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md) §3.1) into Runtime-visible `Assets/Scripts/Core/Canal420AssetPaths.cs` (`HYGIENE-006`), resolve approved orphan/duplicate/unused assets (`HYGIENE-003`, `HYGIENE-004`, `HYGIENE-005`, `HYGIENE-009`, `HYGIENE-010`, `BUILD-010`), name Layers 30 & 31 in `TagManager.asset` (`PDR-P11`), and defer optional `Assets/_Project/` folder moves (`Batches 1–7`) while manifest discrepancies remain or until `PDR-P08` is approved.
- **Phase 4 — GPU/URP Rendering, Lighting, CPU/Memory & Audio Engineering:**
  - Fix 23-slice shadow atlas oversubscription (`PERF-GPU-003`, `QA-010`), decouple MSAA from FXAA/SMAA and tier SSAO (`PERF-GPU-001`), apply the zero-visual-change back-face shadow guard in `LowPolyDirtyLit.shader` (`PERF-GPU-002`), assign `PC_Renderer_NoSSAO` to `Camera_Reflexo_Espelho` & `previewCamera` and fix `isMirrorDoorDiscrepancyArmed` -> `Showing` (`PERF-GPU-004`, `PERF-GPU-010`, `LIGHT-004`).
  - Optimize texture VRAM & crispness (`BC7` + `nPOTScale = None` on printed details, `aniso = 4`, `KENOMA.png` sizing, `1024²` grayscale Light Cookie Atlas; `PERF-GPU-005`, `PERF-GPU-006`), tighten camera/shadow distances and strip unused URP variants + trace `GraphicsStateCollection` (`PERF-GPU-007`, `PERF-GPU-008`, `PERF-GPU-011`, `PERF-GPU-012`, `LIGHT-008`), externalize `LowPolyDirtyLit` portal boxes into C# (`LIGHT-005`), run controlled visual experiments for corridor midpoint/portrait (`LIGHT-003`) and 64-bit HDR (`LIGHT-006`), and execute verified Domain 03/07/08 CPU/Physics/Audio optimizations (`PERF-CPU-001..009`, `PHYSICS-001..008`, `AUDIO-001..008`) strictly preserving `ADR-005`.
- **Phase 5 — Data-Driven 12-Day, Save, Localization & Accessibility Foundations:**
  - Implement atomic versioned JSON `SaveStorageService` (`BUILD-002`, `GAMEPLAY-003`), data-driven `ScriptableObject` campaign schemas (`CampaignCatalogSO`, `DayDefinitionSO`, `DocumentDefinitionSO`, `ItemDefinitionSO`, `LightingMoodPresetSO`, `GAMEPLAY-006`), key-based `LocalizationService` scaffolding (`BUILD-004`), photosensitivity/reduced-flashing guard, grouped `AudioBus` sliders, and `InputAction` abstraction (`BUILD-005`).
- **Phase 6 — Commercial Build Automation, SKU Boundary & PlayMode Gates:**
  - Refactor `Canal420BuildHelper.cs` into dialog-free core + `BuildWindowsStandaloneBatch()` + SemVer/SHA stamping (`BUILD-003`), add `CANAL420_DEMO` SKU flag + `IPlatformService` offline/Steamworks boundary + `Assets/link.xml` (`BUILD-006`), and land PlayMode walkthrough + `Unity.PerformanceTesting` benchmark gates (`QA-002`, `QA-010`).

#### Deliverables
- All approved Phase 0–6 implementation blocks completed on `experimental/nova-versao` (or feature branches off it) with per-block logs and evidence recorded in [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md).
- Synchronized canonical documentation (`AGENTS.md`, `ARCHITECTURE.md`, `MAPA_MENTAL_OPERACIONAL.md`, `Docs/Art/GRAYBOX.md`, `Docs/QA/TESTING.md`, `Docs/Production/DECISIONS.md`) with zero broken relative links.

#### Dependencies
- **Upstream:** Stage 1 Wave 1–3 completion, `Docs/Production/RESTRUCTURING_PLAN.md` lock, and explicit developer approval of Proposed Decisions (`PDR-P01`..`PDR-P06+` in [DECISIONS.md](DECISIONS.md)).
- **Finding IDs:** `GRAYBOX-001`..`009`, `HYGIENE-001`..`011`, `BUILD-001`..`010`, `ARCH-001`..`009`, `GAMEPLAY-001`..`008`, `QA-001`..`010`, `PERF-GPU-001`..`012`, `LIGHT-001`..`008`, `PERF-CPU-001`..`009`, `PHYSICS-001`..`008`, `AUDIO-001`..`008`.

#### Risks
- Moving `[SerializeField]` references off `DayManager` clears YAML links in `SampleScene.unity` unless `Canal420GreyboxBuilder.cs` is updated and the scene is rebuilt atomically (`ARCH-001`).
- Naive folder moves prior to `Canal420AssetPaths.cs` (Batch 0) can silently disable `Canal420ProcessGameScene` room batching or `KenomaLogoTexturePostprocessor` (`HYGIENE-006`).
- Enabling `usePipelineSettings = false` on lights without URP-scale bias calibration can introduce shadow acne (`LIGHT-002`).
- Disabling MSAA when SMAA is active or changing SSAO resolution can subtly alter thin doorframe edges or AO corners (`PERF-GPU-001`).

#### Developer Decisions Required
- Approve/modify Proposed Decisions in [DECISIONS.md](DECISIONS.md): JSON save split (`PDR-P01`), localization diegetic-prop policy (`PDR-P02`), input/accessibility scope (`PDR-P03`), build/signing policy (`PDR-P04`), opt-in `[InitializeOnLoad]` guards (`PDR-P05`), AI/Mobile package cleanup (`PDR-P06`), `.asmdef` topology (`ARCH-002`), `Assets/_Project/` migration go/no-go (`HYGIENE-006`), and corridor lighting experiment (`LIGHT-003`).

#### Objective Completion Criteria
1. Serialized `dotnet build` across all runtime/editor/test projects passes with **0 errors, 0 warnings**.
2. `Canal420SceneValidator.ValidateAllBatch` and `AuditSceneGeometry` exit `0` with **0 errors, 0 warnings**.
3. **100%** of EditMode and PlayMode automated tests pass hermetically in cold `-batchmode` with **zero host `PlayerPrefs` mutation** (verified by `.plist`/Registry hash).
4. `SampleScene.unity` preserves `0` `Lote_*` on disk, `0` missing scripts/broken GUIDs, and manual edits survive repeated `MenuBuildResidence()` rebuilds via `Canal420SceneOverrides.asset`.
5. Zero URP shadow-atlas downgrade warnings logged during Metal/D3D11 PlayMode runs.
6. Branch `main` remains untouched at `a585949`, and `ADR-005` (audio) / `ADR-006` (aesthetic) / `ADR-007` (ambiguity) invariants are 100% preserved.

---

### Milestone 02 — Stage 3 Independent Validation (Fresh Independent Review — No Swarm)

#### Objectives
Conduct an unbiased, independent verification of all Stage 2 changes using a fresh, independent reviewer session with **no Swarm** (`ADR-009`) that authored none of the Stage 2 code, validating functional, visual, photometric, architectural, persistence, and standalone-build parity against the locked Stage 1 baseline `C420-AUDIT-20261216-5c74d55`.

#### Deliverables
- Stage 3 Independent Verification Report comparing post-Stage-2 metrics directly against `PREFLIGHT_MANIFEST.json`, `Docs/Performance/PERFORMANCE_BASELINE.md`, and [RENDER_TELEMETRY_AND_CAPTURES.json](../Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json).
- Executed PlayMode `PlayerLoop` GPU/CPU/VRAM/GC telemetry across `VIS-01`..`VIS-12` (closing Stage 1's EditMode-only `ProfilerRecorder` blind spot).
- Side-by-side A/B visual regression comparison (`VIS-01`..`VIS-12`) verifying `LIGHT-001` window clarity, `LIGHT-002` contact shadows, `PERF-GPU-001` AA/SSAO quality, `PERF-GPU-003` shadow sharpness, and `PERF-GPU-004` mirror parity.
- Completed 27-row Regression Matrix audit (`REG-01`..`REG-27` from `Docs/QA/TESTING.md`) with empirical verification levels (`Automated Interaction` / `Genuine Gameplay`).
- Standalone player smoke-test report (macOS ARM64 + Windows64) confirming `Player.log` has zero null shader/audio/missing-script errors.

#### Dependencies
- **Upstream:** Milestone 01 (all approved Phase 0–6 blocks marked `Done` in [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md)).
- **Finding IDs:** `QA-001`..`QA-010`, `LIGHT-001`..`LIGHT-003`, `PERF-GPU-001`..`PERF-GPU-006`, `GAMEPLAY-001`..`GAMEPLAY-005`, `BUILD-001`, `BUILD-007`, `GRAYBOX-001`..`GRAYBOX-006`.

#### Risks
- Subtle visual regressions in dark chiaroscuro scenes (`VIS-03`, `VIS-08`, `VIS-09`, `VIS-12`) or unintended brightening after shader/lighting adjustments.
- Standalone-only bugs (IL2CPP stripping, shader stripping, resolution switching under `#if !UNITY_EDITOR`) missed if validation relies solely on Editor Play Mode.

#### Developer Decisions Required
- Adjudicate any intentional visual deltas surfaced in `VIS-01`..`VIS-12` A/B captures (e.g., `LIGHT-002` shadow bias, `LIGHT-003` corridor wall rolloff, `LIGHT-006` HDR precision).
- Authorize progression from Stage 3 validation into Demo Consolidation (M03) and parallel commercial tracks (M08–M10).

#### Objective Completion Criteria
1. **0** open P0 defects and **0** unwaived P1 regressions relative to `C420-AUDIT-20261216-5c74d55`.
2. All automated EditMode, PlayMode walkthrough, persistence, and performance tests pass cleanly on a fresh checkout/disposable copy.
3. Live PlayMode `PlayerLoop` telemetry recorded for all `VIS-01`..`VIS-12` scenarios with zero shadow-atlas downgrade warnings and verified memory/VRAM reductions (`PERF-GPU-005`, `PERF-GPU-006`).
4. Both macOS and Windows standalone smoke builds launch cleanly with `0` shader/audio/script errors in `Player.log`.
5. Independent sign-off confirms `ADR-003`, `ADR-005`, `ADR-006`, `ADR-007`, and `ADR-011` compliance.

---

### Milestone 03 — Demo Consolidation (Days 1–4)

#### Objectives
Lock the 4-day vertical slice (`Day 1`..`Day 4_Prelude`) as a rock-solid, self-contained, externally playable **Demo** build (`CANAL420_DEMO`), closing all remaining Days 1–4 gameplay, UI, save-continuity, and safety gaps without expanding campaign scope.

#### Deliverables
- Dedicated `CANAL420_DEMO` SKU configuration cleanly terminating after Day 4 (`MainMenuUI.ShowEndScreen`) with demo-appropriate messaging and wishlist/call-to-action hook readiness (`BUILD-006`).
- Verified end-to-end playthrough stability across all 27 regression flows (`REG-01`..`REG-27`), including `New Game`, `Continue` preserving `[J]` Journal records (`GAMEPLAY-003`), out-of-order Days 1–3 puzzles (`DayProgressionRules`), Day 2 News & Day 4 pause support (`GAMEPLAY-002`), and clean `Return to Main Menu` / `Play Again` cycles (`REG-26`).
- Startup Photosensitivity Notice and `Reduced Flashing` safety toggle active before external demo distribution (`BUILD-005` Phase 1).
- Reproducible Demo standalone builds (Windows64 + macOS) verified on clean user profiles.

#### Dependencies
- **Upstream:** Milestone 02 (Stage 3 validation pass).
- **Finding IDs:** `GAMEPLAY-001`..`GAMEPLAY-004`, `BUILD-001`, `BUILD-002`, `BUILD-005`, `BUILD-006`, `BUILD-007`, `QA-002`, `QA-004`.

#### Risks
- Distributing a public demo before photosensitivity warnings or save-schema versioning exists creates player-safety liability and breaks Demo-to-Full save carryover later.
- Over-explaining clues during demo polish could violate `ADR-007` (intentional `10/09/1994` ambiguity and anti-hint tone).

#### Developer Decisions Required
- Decide Demo release channel and timing (private tester build vs itch.io vs Steam Demo / Steam Next Fest).
- Confirm whether Demo saves must seamlessly carry over into the Full 12-Day Steam Release (`BUILD-006`).
- Confirm Demo language scope (PT-BR first for private testing vs `pt-BR` + `en-US` required before public Steam Demo, `BUILD-004`).

#### Objective Completion Criteria
1. All **27/27** rows of the Regression Matrix (`REG-01`..`REG-27`) pass via real gameplay (`Genuine Gameplay`) + automated PlayMode walkthroughs (`QA-002`).
2. **0** softlocks across standard and out-of-order Days 1–3 routes (prescription last, portrait before power, skipping Day 3 stimulants, early sofa sit, repeated `Return to Main Menu` -> `Continue`).
3. Startup photosensitivity warning and `Reduced Flashing` mode verified across Day 2 corridor triggers, VCR tear, Safe wrong-year flashes, Day 3 corridor flicker, and Margaret climax.
4. Repeated 3-cycle soak (`New Game -> Day 1..4 -> End Screen -> Menu -> Continue -> New Game`) shows stable memory and zero leaked audio, coroutines, modals, or door/camera state.

---

### Milestone 04 — Final Vertical Slice

#### Objectives
Elevate the consolidated Days 1–4 demo into the **Final Vertical Slice** that sets the definitive commercial visual, atmospheric, lighting, UX, and performance quality bar for the USD 9.90 Steam release — proving every production pipeline (hybrid 3D modeling, override persistence, lighting calibration, retro shaders, UI polish, and target FPS) on a representative slice before scaling content to Days 5–12.

#### Deliverables
- Completed visual-benchmark polish on the highest-visibility showcase spaces:
  - **Main Menu Showcase & Living Room (`Sala de Estar`):** upgraded hero silhouette readability on `TV_Sala` housing, `Sofa_Sala`, and `Poltrona_Canto` (`VIS-01`, `VIS-02`, `VIS-11`).
  - **Corridor & East Wing (`Corredor_AlaLeste`):** finalized v51/v53 corridor lighting & contact-shadow calibration (`LIGHT-002`, `LIGHT-003`, `VIS-03`, `VIS-04`, `VIS-09`) preserving deliberate chiaroscuro darkness.
  - **Daughters' Room (`Quarto_Filhas`) & Climax:** verified Day 3 trap lighting/pitch-black containment, Day 4 cold dawn window (`LIGHT-001`), and focal emotional prop readiness (`VIS-12`).
- Locked Visual Quality & Performance Bar documented in `Docs/Performance/PERFORMANCE_BASELINE.md` across all 4 graphics tiers (`Baixo`, `Médio`, `Alto`, `Ultra`), including finalized `32-bit` vs `64-bit` HDR decision (`LIGHT-006`).
- Complete Vertical Slice asset/material style guide confirming how Blender-authored `.fbx`/`.prefab` assets integrate with `Canal420/LowPolyDirtyLit` micro-surfaces, `PropSelectionRoot`, `Canal420SceneOverrides.asset`, and `AuditSceneGeometry`.

#### Dependencies
- **Upstream:** Milestone 03 (Demo Consolidation) and Milestone 01 Phase 3–4 (override ledger + rendering fixes).
- **Finding IDs:** `GRAYBOX-008`, `GRAYBOX-003`, `GRAYBOX-004`, `LIGHT-001`..`LIGHT-003`, `LIGHT-006`, `PERF-GPU-001`..`PERF-GPU-006`.

#### Risks
- Visual style clash between procedural `v50`/`v51` rooms (`Quarto_Casal`, `Corredor_AlaLeste`) and newly authored 3D hero models if texel density, bevel language, or roughness response diverges.
- Scope creep during vertical slice art polish delaying campaign systems; mitigated by restricting M04 strictly to benchmark rooms/props and deferring house-wide prop graduation to M05.

#### Developer Decisions Required
- Lock the visual benchmark ("bar of done") on `VIS-01`..`VIS-12` captures across `Baixo..Ultra`.
- Approve final corridor lighting gradient (`LIGHT-003`) and `64-bit` HDR tier assignment (`LIGHT-006`) from A/B captures.

#### Objective Completion Criteria
1. All `VIS-01`..`VIS-12` benchmark captures pass developer artistic sign-off with `0.00%` unwanted highlight clipping, zero crushed blacks (`SanityEffects` invariants green), and verified `ADR-006` 1990s Santos/SP authenticity.
2. Hybrid prefab injection workflow is proven end-to-end on at least one hero prop and one character/focal prop, surviving `MenuBuildResidence()` via `Canal420SceneOverrides.asset` with `AuditSceneGeometry` (`0E/0W`) and `ValidateAllBatch` (`0E/0W`).
3. Target frame pacing and VRAM budgets pass on the reference development hardware across all 4 quality tiers without shadow-atlas downgrades or PSO compilation hitches.

---

### Milestone 05 — Art Direction, 3D Models & Materials (Hybrid Production Strategy)

#### Objectives
Execute the hybrid modeling strategy (`ADR-002`) across the entire residence — retaining procedural C# generation for architecture, moldings, doors, triggers, and already-polished `v50`/`v51` furniture (`ADR-001`, `ADR-003`) while systematically upgrading remaining rooms and graduating prioritized organic/curved/narrative hero assets from raw primitives (`81.8%` baseline primitive ratio, `GRAYBOX-008`) to cohesive PS1/VHS-styled low-poly 3D prefabs and materials.

#### Deliverables
- **Priority 1 — Hero Characters & Emotional Focal Props (`Substituir por Modelo 3D`):**
  - `Margaret_Jumpscare` and `ChildWatcher` (`Watcher_Figura_D3`, `Aparicao_Porta_Banheiro_D2`) authored in Blender as low-poly stylized `.fbx`/`.prefab` models preserving bone/animation hooks (`HumanoidSpasmAnimator`, `AC_Canal420_Humanoid.controller` or `AnimatorOverrideController`), resolving unbound `Cabeca_Silhueta/Cabelo_Caido_Esq` curves (`HYGIENE-007`) and dead `M_Margaret_Nightgown` override (`HYGIENE-005`).
  - Daughters' Room focal props on `Mesinha_Infantil`: **Doll** (`qf_boneca_mesa`) and **Music Box** (`qf_caixinha_musica`) while strictly preserving the Climax Clear Zone (`X:[3.08, 4.78]`, `Z:[2.15, 4.48]`, `Y:(0.025, 1.80)`).
  - Living Room / Main Menu focal setpieces: `TV_Sala` 90s CRT chassis (preserving exact CRT screen quad, `TVController`, `ProceduralCRTFeed`), `Sofa_Sala` (preserving `>= 4` compound colliders & `SofaTVProxy`), `Poltrona_Canto`, and `VCR` deck.
- **Priority 2 — Remaining Un-Overhauled Room Passes (`Reconstrução Parcial` / `Substituir por Modelo 3D`):**
  - **Bathroom (`Banheiro`):** Fix `(0,0,0)` pivots on `Gabinete_Pia_Banheiro` and `Bancada_Porcelana` (`GRAYBOX-004`); upgrade ceramic fixtures (`Vaso_Sanitario`, porcelain sink/faucet, shower hardware) while preserving exclusive `M_Mirror_Glass == 1` (`Espelho_Banheiro`) and `FaucetWaterController` alignment.
  - **Kitchen & Dining (`Cozinha e Copa`):** Fix `(0,0,0)` pivot on `Balcao_Cozinha_Sul` (`GRAYBOX-004`); upgrade 90s rounded appliance silhouettes (`Geladeira_Copa`, `Fogao` shell, dining chairs) while preserving `Fogao/Pano_Forno_Frente` direct child, `Fogao_Interagir.minY >= 0.83m`, `Porta_Forno_Pivot`, and non-static `Cadeira_Jantar_Norte`.
  - **Office (`Escritório`):** Reduce `69.4%` primitive ratio by upgrading `Cadeira_Escritorio` (non-static), banker's lamp shell, and desk accessories while preserving `M_Office_Cabinet_Metal` dielectric enamel, drawer pivots, and calculator paper tape (`ADR-003`).
- **Priority 3 — Architectural & Material Hygiene:**
  - Consolidate 4 duplicate mesh groups (`HYGIENE-004`), resolve `Investigate` unused print materials (`HYGIENE-005`), maintain `Quarto_Casal` (`v50`/`v53`) and `Corredor_AlaLeste` (`v51`/`v53`) intentional austerity (`ADR-003`), and standardize `LowPolyDirtyLit` smooth-vs-matte `_SurfaceTexStrength` guidelines (`LIGHT-007`).

#### Deliverables Summary
- Updated `Docs/Art/ASSET_INVENTORY.md` tracking every room assembly's graduation status (`Pronto para Produção`), polycount, material shader, and override-ledger entry.
- Authored hero `.fbx`/`.prefab` assets integrated cleanly via `Canal420SceneOverrides.asset` or `PrefabUtility.InstantiatePrefab` inside the builder.

#### Dependencies
- **Upstream:** Milestone 04 (Final Vertical Slice style bar) and Milestone 01 Phase 3 (`Canal420SceneOverrides.asset`, `GRAYBOX-001`, `GRAYBOX-003`, `GRAYBOX-004`).
- **Finding IDs:** `GRAYBOX-003`..`GRAYBOX-008`, `HYGIENE-003`..`HYGIENE-007`, `PERF-GPU-005`, `PERF-GPU-011`, `LIGHT-007`.

#### Risks
- Swapping furniture/appliances can violate hard spatial invariants (`AuditSceneGeometry`: `Fogao_Interagir.minY >= 0.83m`, `Estante_Sala_Interagir.maxY <= 1.66m`, 5 non-overlapping `Rack_TV` volumes, Climax Clear Zone, doorway clearances).
- Replacing rigged characters can break `Canal420LightingTests` tri-count (`1,200–2,500`) / bone-count (`>= 15`) / jaw-mask assertions or `HumanoidSpasmAnimator` bone lookups if contracts are not updated deliberately.
- Sourcing generic off-the-shelf models could break `ADR-006` (1990s coastal Brazil domestic authenticity).

#### Developer Decisions Required
- Confirm asset sourcing per `Substituir por Modelo 3D` item (custom Blender authoring vs curated/retextured base meshes conforming to PS1/VHS low-poly + `LowPolyDirtyLit` guidelines).
- Decide fate of `Investigate` print materials (`coffeeTinLabel`, `sugarJarLabel`, `mailEnvelope`, `agedVanityMirror`; `HYGIENE-005`) and 9 removed-prop orphan meshes (`HYGIENE-003`).
- Confirm whether `SlumpedCian` (`Watcher_Figura_D2`) gets a bespoke Blender sculpt or light refinement, and approve any intentional updates to character triangle/bone test bounds.

#### Objective Completion Criteria
1. All Priority 1 & Priority 2 assets classified `Substituir por Modelo 3D` or `Reconstrução Parcial` reach `Pronto para Produção` in `Docs/Art/ASSET_INVENTORY.md`.
2. **0** unbound animation curves across all scene `Animator` rigs (`HYGIENE-007` resolved) and **0** `(0,0,0)` misplaced furniture pivots (`GRAYBOX-004` resolved).
3. `ValidateAllBatch` (`0E/0W`), `AuditSceneGeometry` (`0E/0W`), Umbra Occlusion Culling rebake, and all automated tests pass after every room graduation.
4. Visual A/B captures (`VIS-01`..`VIS-12`) confirm cohesive 1990s Santos/SP aesthetic, preserved `v50`/`v51`/`v53` manual curation (`ADR-003`), and zero GPU/VRAM budget regressions.

---

### Milestone 06 — Full 12-Day Campaign (~15 min/day, ~3h Total)

#### Objectives
Scale Canal 420 from the 4-day demo to a complete **12-day commercial psychological horror campaign (~15 minutes per day, ~3 hours total)** (`ADR-008`) on top of the data-driven single-scene architecture, strictly authoring Days 5–12 from developer-provided narrative/puzzle designs **without inventing story content or prematurely resolving the `10/09/1994` mystery** (`ADR-007`).

#### Deliverables
- **Data-Driven Campaign Migration (Days 1–4 Proof-of-Concept first, then Days 5–12):**
  - `CampaignCatalogSO` (ordered days `1..12` + `CANAL420_DEMO` day ceiling), `DayDefinitionSO`, `DocumentDefinitionSO`, `ItemDefinitionSO`, and `LightingMoodPresetSO` under `Assets/_Project/Data/` (or `Assets/Data/`), replacing hardcoded `GameDay` switches and `MainMenuUI`'s `1..3` clamp (`GAMEPLAY-006`).
  - Dynamic per-day prop lifecycle (`Props_Dia{N}.prefab` instantiated on day load and destroyed on day transition) keeping active `SampleScene.unity` GameObject count flat (~5,500 GOs rather than >15,000 inactive objects in RAM).
- **Scalable World & Horror Systems:**
  - Generalized progression rules (`DayProgressionRules` table-driven gates), multi-day journal & inventory persistence (`SaveSlotData` tracking day index `1..12`, unlocked documents/clues, story flags, and carry-over items; `BUILD-002`, `GAMEPLAY-003`), C#-uploaded portal bounds (`LIGHT-005`) if any house layout/door state evolves, and parameterized chemical/psychological profiles in `PlayerConditionSystem` + `PsychologicalHorrorDirector`.
- **Days 5–12 Production Integration (Developer-Authored Story & Puzzles Only):**
  - Authoring, wiring, localization-key binding, and softlock-auditing of Days 5–12 (`Props_Dia5..12` prefabs, `DayDefinitionSO` assets, documents, puzzles, lighting moods, and horror beats) strictly from the developer's finalized design script (`roteiro_completo_canal_420.md` extended by the developer).
  - Automated per-day validator checks verifying ID normalization, reachable interactables, zero orphan keys/locks, and clean day-to-day transitions across all 12 days.

#### Dependencies
- **Upstream:** Milestone 05 (Hybrid art pipeline), Milestone 07 (Localization key pipeline — **mandatory before writing Days 5–12 text to avoid 3x–4x rework**), Milestone 08 (Audio technical baseline), Milestone 09 (Input/Accessibility), and Milestone 10 (JSON save schema).
- **Finding IDs:** `GAMEPLAY-006`, `GAMEPLAY-003`, `GAMEPLAY-005`, `ARCH-001`, `BUILD-002`, `BUILD-004`, `BUILD-006`, `LIGHT-005`.

#### Risks
- Authoring Days 5–12 before localization keys and `DayDefinitionSO` are locked would re-introduce monolithic C# switches (`~16,000–20,000` LOC) and massive translation rework (`GAMEPLAY-006`, `BUILD-004`).
- Repetitive single-house fatigue across 12 days if spatial/lighting/environmental state shifts are not carefully paced by the developer's design.
- Cross-day state leaks (doors, containers, probes, journal flags, watchers, chemical states) causing late-campaign softlocks.

#### Developer Decisions Required
- Supply the canonical developer-authored narrative, puzzle, and pacing design for Days 5–12 (updating `roteiro_completo_canal_420.md` under developer authorship; strictly preserving `ADR-007` control over the `10/09/1994` mystery).
- Confirm save-slot policy for a 3-hour campaign (single auto-save slot with Day Select / Chapter Replay after completion vs multiple manual slots).
- Confirm whether Days 5–12 stay 100% inside the existing `13.20m x 12.20m` floorplan or unlock/alter existing sealed spaces.

#### Objective Completion Criteria
1. Days 1–4 execute with **100% behavioral parity** via `DayDefinitionSO` + `Props_Dia1..4` prefabs before Day 5 production starts.
2. All 12 days (`Day 1`..`Day 12`) are playable end-to-end with **0** hard or soft locks across primary and alternate item orderings.
3. Active scene GameObject count and runtime memory stay within bounded single-day budgets across transitions from Day 1 through Day 12 (no cumulative prefab/material/audio/coroutine leaks).
4. Every day's average playtest pacing aligns with the ~15 min/day (~3h total) campaign target, and `Continue` cleanly restores exact day, journal, clues, and flags at every day boundary (`1..12`).

---

### Milestone 07 — Narrative & Localization Pipeline

#### Objectives
Eliminate PT-BR hardcoding (`BUILD-004`) by establishing a clean, indie-lean key-based localization architecture supporting **`pt-BR`** (canonical) and **`en-US`** (minimum commercial Steam launch requirement, extensible to `es-LA`/`es-ES` and additional languages) before Days 5–12 are authored, while preserving authentic Santos/SP 1994–1995 cultural identity (`ADR-006`) and verbatim script parity (`ADR-007`).

#### Deliverables
- **Key-Based `LocalizationService` & String Tables:**
  - Externalized structured tables (`pt-BR.json` canonical, `en-US.json`, extensible schema) covering all **~889 candidate PT-BR C# string literals** across 34 scripts (`Canal420GreyboxBuilder.cs`: 264, `DayManager.cs`: 149, `DocumentJournalUI.cs`: 44, `Canal420PropDetailBuilders.cs`: 36, `InventoryState.cs`: 30, `GameSettingsUI.cs`: 27, `TVController.cs`: 22, `MainMenuUI.cs`: 16, `SafeBoxPuzzle.cs`: 15, `InteractionSystem.cs`: 14, `InspectableObject.cs`: 12, `FlashlightController.cs`: 10, etc.) plus serialized scene prompts/documents.
  - Runtime language selector in `GameSettingsUI` (`Jogo` / `Áudio e Legendas` tab) persisted to settings JSON with live UI refresh and safe `pt-BR` fallback on missing keys.
- **CRT OSD / Ticker & Diegetic 3D Texture Strategy:**
  - Localized CRT OSD and news-ticker pipeline for `ProceduralCRTFeed.cs` (`"BAIXADA - CORTES NO SETOR ADMINISTRATIVO   SANTOS 19C"`, `"PLANTAO"`, `"SEM SINAL"`, `"AO VIVO"`, `"SO HOJE"`, `"HORA CERTA"`) — either localized bitmap/font rendering or synchronized subtitle overlays.
  - Documented and implemented policy for the **42 procedurally baked detail PNGs** under `Assets/Textures/Generated/Details/` (calendars, newspaper front page, medicine labels, VHS labels, sticky notes): recommended strategy keeps Santos/SP 1994 3D world textures authentically PT-BR for cultural realism (`ADR-006`) while providing 100% localized inspection prompts, subtitles, modal documents, and `[J]` journal transcripts — paired with `PERF-GPU-005` NPOT crispness fixes.
- **Script Synchronization & QA Tooling:**
  - Automated script/validator reconciling `pt-BR` string tables against [roteiro_completo_canal_420.md](../../roteiro_completo_canal_420.md) (eliminating manual dual-maintenance drift) and fixing stale narrative doc claims (`GAMEPLAY-007`).
  - Font glyph coverage verification (`LegacyRuntime.ttf` vs bundled retro font/TMP) for accented Portuguese (`á, ã, ç, é, ê, í, ó, ô, õ, ú`), English, and Spanish characters.
  - EditMode localization validator asserting 100% key parity across all active locales, zero unlocalized literals in UI/documents, and UI text fit verification at `1.35x` subtitle scale.

#### Dependencies
- **Upstream:** Milestone 04 (UI layout lock) and Milestone 01 Phase 5 (`LocalizationService` scaffolding). **Must complete before Milestone 06 Days 5–12 authoring.**
- **Finding IDs:** `BUILD-004`, `GAMEPLAY-007`, `PERF-GPU-005`.

#### Risks
- Literal or overly verbose English translation diluting Cian's dry, exhausted, telegraphic PT-BR voice (`ADR-007`) or accidentally adding puzzle hints.
- Longer translated strings (e.g., EN/ES vs PT-BR) overflowing fixed UGUI buttons, `GameSettingsUI` tabs, `SafeBoxPuzzle` keypad prompts, or `1.35x` subtitle boxes.
- Re-baking 42 detail PNGs per language would multiply VRAM/build bloat and art maintenance unless the diegetic-PT-BR-world + localized-modal strategy is adopted.

#### Developer Decisions Required
- Approve `PDR-P02` ([DECISIONS.md](DECISIONS.md)): lightweight JSON `LocalizationService` vs `com.unity.localization`, and **confirm keeping 3D Santos/SP 1994 prop textures authentic in PT-BR** (with 100% localized modal documents/subtitles/UI) vs generating localized texture sets.
- Confirm launch language list (`pt-BR` + `en-US` minimum; optional `es-LA`/`es-ES`) and professional/native EN literary localization review budget to preserve psychological horror tone.

#### Objective Completion Criteria
1. **0** hardcoded player-visible PT-BR strings remain in runtime gameplay/UI/document/CRT code paths.
2. Automated EditMode validator reports **100% key parity** across `pt-BR` and `en-US` (and any additional target locales) with **0** missing-key tokens.
3. Full Days 1–4 (and later Days 1–12) playthrough in `en-US` at `1.35x` subtitle scale exhibits **0** truncated buttons, overlapping panels, or unreadable glyphs.
4. `roteiro_completo_canal_420.md` matches the canonical `pt-BR` table 100% with zero unreviewed tone deviations.

---

### Milestone 08 — Audio Preservation & Technical Efficiency

#### Objectives
Strictly **preserve 100% of the restored original audio identity** (`ADR-005` — zero artistic overhaul, remastering, or replacement of any of the 76 clips under `Assets/Audio/`) while resolving technical reliability, standalone parity, sequencing clarity, and user mix-control gaps.

#### Deliverables
- **Audio Identity Preservation Lock (`ADR-005`):**
  - Cryptographic checksum lock (extending `PREFLIGHT_MANIFEST.json`) verifying all 76 original audio files (`60` `.wav`, `16` `.mp3`) remain byte-identical through commercial release.
  - Continued automated enforcement of all audio invariants (`M2AudioBusesLimiterRainDesyncSpectrumAndSilenceInvariants`, `AudioAssetsAllHavePreloadAudioDataEnabled`, zero `PhoneHalfRingAborted` calls on Day 3, `EerieLullabyHum` -> `eerie_lullaby_vocals`, `CassetteTapeHauntD2` -> `cassette_tape_haunt_d2`, procedural `ObjectiveStepTick`).
- **Standalone Parity & Sequencing Fixes:**
  - Remove `AutoAssignImportedClips()` from runtime `Canal420AudioManager.Awake()` (`BUILD-007`, `ARCH-007`) so Editor Play Mode can never mask missing serialized clips in standalone builds; rely on explicit builder wiring + `Canal420SceneValidator` serialized-clip assertions.
  - Fix Day 2 haunted cassette overlap (`GAMEPLAY-004`) so `PlayEastCorridorBeckonCueRoutine()` (`BulbFlickerBuzz` + `DistantFloorCreak`) waits via `NarrativeTime.Wait` until `CassetteTapeHauntD2` finishes playback.
  - Update stale `eerie_lullaby_hum.mp3` comment in `Canal420AudioManager.cs:1180` (`HYGIENE-011`) while keeping regression assertions intact.
- **Technical Efficiency & Bus Control Integration:**
  - Expose grouped user volume sliders wired directly to the existing **8 `AudioBus` channels** (`Master`, `Voice/TV`, `Ambience/SFX`, `Horror Stingers`) without altering default `1.0x` / baseline calibrated mix ratios (`BUILD-005`).
  - Execute verified transparent Domain 08 reliability/efficiency improvements ([WAVE1_RUNTIME_D03_D07_D08.md](../Audit/Evidence/WAVE1_RUNTIME_D03_D07_D08.md): `AUDIO-001` acoustic occlusion layer mask, `AUDIO-002` reverb/LPF convergence guards, `AUDIO-003` sample-rate-normalized `Canal420MasterLimiter`, `AUDIO-004` UI/foley pool isolation, `AUDIO-005` `tvSpatialSource.dopplerLevel = 0`, `AUDIO-006` lazy `PhoneHalfRingAborted` synth, `AUDIO-008` door-occlusion/reverb tests) with **zero** clip mutations (`ADR-005`).
  - Verify `AudioListener.pause` synchronization with `GameSettingsUI` during newly pausable Day 2 News and Day 4 epilogue (`GAMEPLAY-002`).

#### Dependencies
- **Upstream:** Milestone 02 (Stage 3 validation) and Domain 08 Wave 1 evidence ([WAVE1_RUNTIME_D03_D07_D08.md](../Audit/Evidence/WAVE1_RUNTIME_D03_D07_D08.md)).
- **Finding IDs:** `AUDIO-001`..`008`, `BUILD-005`, `BUILD-007`, `ARCH-007`, `GAMEPLAY-002`, `GAMEPLAY-004`, `HYGIENE-011`.

#### Risks
- Changing `.meta` `loadType` (`DecompressOnLoad` vs `CompressedInMemory`/`Streaming`) or compression settings on short stingers or rain/hum loops could introduce start latency or audible artifacts if not gated by perceptual listening and `M2` tests.
- Altering default bus gains while exposing UI sliders could accidentally shift the developer's calibrated horror mix.

#### Developer Decisions Required
- Confirm whether `10.83 MB` measured `AudioClip` runtime memory (`RENDER_TELEMETRY_AND_CAPTURES.json`) is already small enough to leave all 76 `.meta` import settings (`preloadAudioData: 1`) untouched (`ADR-005` safest path), or approve any strictly transparent streaming optimization for long ambience beds only.
- Approve the exact user-facing audio slider grouping in `GameSettingsUI` (`Master`, `Voice/TV`, `SFX/Ambience`, `Horror Stingers`).

#### Objective Completion Criteria
1. SHA-256 hashes of all 76 files in `Assets/Audio/` match baseline `C420-AUDIT-20261216-5c74d55` **100%**.
2. All `M2` EditMode and `P2` PlayMode audio tests pass with `AutoAssignImportedClips()` removed from runtime `Awake()`.
3. Standalone macOS and Windows builds confirm all 76 clips play cleanly with zero missing-clip fallbacks and clean Day 2 cassette audio clarity (`GAMEPLAY-004`).
4. Grouped `AudioBus` sliders adjust their respective buses cleanly while default settings produce bit-identical mix gain to baseline.

---

### Milestone 09 — Accessibility & Controls

#### Objectives
Bring Canal 420's input architecture and accessibility options up to modern Steam commercial and player-safety standards (`BUILD-005`, `GAMEPLAY-002`), retaining existing strengths (subtitle scale `0.85x–1.35x`, instant subtitles, FOV `50°–85°`, headbob `0–1.5x`, invert Y, sensitivity, brightness `0–100%`, `Sombras claras`) while closing safety, remapping, audio-caption, and pause gaps.

#### Deliverables
- **Photosensitivity & Visual Comfort Guard (Safety Priority):**
  - Startup Photosensitivity Notice screen (concise, skippable, localized) before or integrated with studio intro.
  - `Reduced Flashing / Soften Flicker` toggle in `GameSettingsUI` capping flicker frequency and replacing high-contrast strobe flashes in `HorrorScreenOverlay.cs` (`SubliminalType`), `ProceduralCRTFeed.TriggerShockFrame`, Day 3 corridor flicker (`DayManager`), and `FlashlightController` anomaly flicker with smooth dark-vignette/fade alternatives.
- **Input System Migration & Interactive Remapping:**
  - Wire `Assets/InputSystem_Actions.inputactions` (currently preloaded with 0 C# consumers, `BUILD-005`, `HYGIENE-010`) behind a clean input facade across `PlayerController`, `InteractionSystem`, `FlashlightController`, `TVController`, `SafeBoxPuzzle`, and all 5 UI modals (`MainMenuUI`, `GameSettingsUI`, `DocumentJournalUI`, `InventoryInspectorUI`, `ObjectiveHUD`).
  - Replace static shortcut chips in `GameSettingsUI`'s `CONTROLES` tab with interactive keyboard and gamepad rebinding, conflict detection, `Reset to Defaults`, and JSON persistence (`SaveBindingOverridesAsJson()`), supporting QWERTY, AZERTY, Dvorak, and left-handed layouts.
  - Add **Hold vs Toggle** options for Crouch, Sprint, and Zoom (`PlayerController.cs:291-336`).
- **Audio & Cognitive Accessibility:**
  - Grouped multi-bus volume sliders (`Master`, `Voice/TV`, `Ambience/SFX`, `Horror Stingers`) + optional Mono Audio downmix toggle (`BUILD-005`).
  - Optional descriptive non-speech audio cues in subtitles (e.g., muffled crying behind the corridor door, door knocks, breaker hum, cassette click, answering machine beep) so deaf/hard-of-hearing players never miss progression cues.
  - Full `ESC`/Pause capability during Day 2 News (~28s), Day 1 420 lock, and Day 4 interactive epilogue (~45s) (`GAMEPLAY-002`).

#### Dependencies
- **Upstream:** Milestone 02 (Stage 3 validation), Milestone 01 Phase 2 (`ModalCoordinator`), and Milestone 01 Phase 5 (JSON settings store).
- **Finding IDs:** `BUILD-005`, `GAMEPLAY-002`, `HYGIENE-010`, `ARCH-003`.

#### Risks
- Migrating input reads from `Keyboard.current`/`Mouse.current`/`Gamepad.current` across 10+ scripts can introduce subtle modal-isolation or `[TAB]`-concurrency regressions if not gated by `ModalCoordinator` and PlayMode input tests (`InputTestFixture`).
- `Reduced Flashing` mode must preserve narrative readability of `Date1009` / `MargaretImpact` cues without relying on high-frequency strobing.

#### Developer Decisions Required
- Approve `PDR-P03` ([DECISIONS.md](DECISIONS.md)): confirm exact scope of Steam Accessibility store tags targeted at launch (Remappable Controls, Subtitle Options, Camera Comfort / Headbob, Reduced Flashing, Adjustable Volume Channels, Gamepad Support).
- Confirm whether full Gamepad-only navigation (including `SafeBoxPuzzle` keypad, `[I]` 3D inspector rotation/zoom, `[J]` journal tabs, and Day 1 TV tuning) is mandatory for Steam Partial vs Full Controller Support badge.

#### Objective Completion Criteria
1. Full Days 1–4 (and later Days 1–12) playthrough completes using custom rebound non-WASD keys AND using gamepad-only controls with zero deadlocks.
2. `PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup` and new `InputTestFixture` PlayMode tests confirm `[TAB]` never closes active modals and `ESC` pauses/resumes cleanly during gameplay, TV tuning, Day 2 News, and Day 4 epilogue.
3. `Reduced Flashing` mode eliminates strobe-rate luminance jumps across all horror triggers while keeping every narrative clue legible.
4. Rebound controls, hold/toggle preferences, bus volumes, and accessibility toggles persist cleanly across restarts via `settings.json`.

---

### Milestone 10 — Steamworks, JSON + Steam Cloud Save Architecture, Graphics Settings & System Requirements

#### Objectives
Replace prototype `PlayerPrefs` persistence with a commercial, Steam-Cloud-ready JSON save and settings architecture (`BUILD-002`), integrate Steamworks behind a clean offline-safe abstraction (`BUILD-006`), finalize coherent desktop graphics settings (`PERF-GPU-001..008`, `BUILD-007`), and establish empirically measured Minimum and Recommended System Requirements.

#### Deliverables
- **Atomic JSON Persistence & Steam Auto-Cloud Split (`BUILD-002`, `QA-004`, `GAMEPLAY-003`):**
  - Split persistence cleanly under `Application.persistentDataPath`:
    - `saves/campaign_save.json` (+ `.bak` fallback, `schemaVersion`, atomic write `write .tmp -> flush -> replace`, checksum/validation): stores current day index (`1..12`), completed progression flags, discovered `[J]` documents and clues, carry-over items, playtime, and UTC timestamp — **mapped to Steam Auto-Cloud**.
    - `config/settings.json` (machine-local — **excluded from Steam Cloud** so resolution/display mode/quality tier never corrupt across desktop PC, laptop, and Steam Deck!): stores video, audio bus, accessibility, and keybind override settings.
  - One-time non-destructive migrator importing legacy `PlayerPrefs` keys (`Canal420_SavedDay` + 16 settings keys) for existing demo players, plus removal of hardcoded duplicate key strings (`Canal420AudioManager.cs:400`, `SanityEffects.cs:172-173`).
- **Steamworks SDK Integration (`BUILD-006`):**
  - `IPlatformService` abstraction (`NullPlatformService` default for offline/CI/unit tests; `SteamworksPlatformService` under `#if STEAMWORKS` using `com.rlabrecque.steamworks.net` or developer-chosen wrapper).
  - Steam Overlay pause hook (`GameOverlayActivated_t` -> opens `GameSettingsUI` pause menu + freezes simulation/audio; also auto-pause on desktop `OnApplicationFocus(false)` during active gameplay).
  - Steam Auto-Cloud directory configuration (verified in Steamworks Partner portal), Steam Achievements hooks (key campaign/lore milestones without spoiling `10/09/1994`), and Demo-to-Full save import compatibility.
  - Curated `Assets/link.xml` protecting JSON serialization, Localization, and Steamworks types under IL2CPP `stripEngineCode: 1` (`BUILD-006`).
- **Commercial Graphics Settings & Engine Config Polish (`PERF-GPU-001..008`, `BUILD-003`, `BUILD-007`):**
  - Coherent AA & Quality matrix (`MSAA` decoupled from `FXAA`/`SMAA`; `Baixo` SSAO off; `Médio` half-res SSAO + working `aniso=4`; `Alto`/`Ultra` calibrated).
  - Native display resolution default on both macOS and Windows (`BUILD-007`), `resizableWindow: 1`, `forceSingleInstance: 1`, explicit Graphics APIs locked (`Direct3D11` on Windows; `Metal` on macOS), release `m_StackTraceTypes` set to `None` for `Log`/`Warning` (`BUILD-007`), and traced `GraphicsStateCollection` for async PSO warmup (`PERF-GPU-008`).
- **Empirically Measured System Requirements Specification:**
  - Minimum (target: 1080p `Baixo`/`Médio` 30–60 FPS) and Recommended (target: 1080p `Alto` 60 FPS) Windows 10/11 64-bit and macOS Apple Silicon specifications derived strictly from Milestone 11 real hardware telemetry (VRAM, RAM, CPU, GPU, disk footprint) — never fabricated from guesswork.

#### Dependencies
- **Upstream:** Milestone 02 (Stage 3 validation) and Milestone 01 Phase 4–6 foundations.
- **Finding IDs:** `BUILD-002`, `BUILD-003`, `BUILD-006`, `BUILD-007`, `QA-004`, `GAMEPLAY-003`, `PERF-GPU-001`..`PERF-GPU-008`.

#### Risks
- Syncing `settings.json` via Steam Cloud would overwrite display resolution and graphics tiers between different machines (e.g., 4K desktop vs 1080p laptop); strict file separation prevents this.
- Enabling IL2CPP with `Newtonsoft.Json` / `Steamworks.NET` without `Assets/link.xml` can cause silent runtime stripping crashes only visible in IL2CPP standalone builds (`BUILD-006`).
- Missing Steam Overlay pause hook leaves players vulnerable during Day 3 encounters or misses narrative subtitles while reading Steam messages.

#### Developer Decisions Required
- Approve `PDR-P01` (JSON save/settings split) and `PDR-P04` (`Steamworks.NET` vs `Facepunch.Steamworks`, Steam AppID setup for Demo & Full Release, crash-reporting provider: Sentry vs Unity Cloud Diagnostics).
- Confirm macOS minimum support policy: **Apple Silicon ARM64 only** (current `Canal420BuildHelper.cs:165`) vs **Universal2 (ARM64 + x86_64)** (`BUILD-003`).
- Define Steam Achievements list (developer-authored, spoiler-free regarding `10/09/1994`).

#### Objective Completion Criteria
1. Simulated mid-write crash recovers cleanly from `campaign_save.json.bak` with zero data loss; legacy `PlayerPrefs` migration verified once on upgrade.
2. Steam Auto-Cloud syncs `campaign_save.json` between two test machines (Windows <-> macOS) without overwriting local `settings.json` resolution/quality settings.
3. Opening Steam Overlay or Alt-Tabbing during active gameplay pauses `Time.timeScale` and audio cleanly and resumes with zero control/cursor drift.
4. IL2CPP standalone builds (Windows64 and macOS) run all save/load, settings, resolution/display-mode toggles (`#if !UNITY_EDITOR`), and Steamworks callbacks with zero stripping exceptions.
5. Published System Requirements table cites exact measured hardware benchmark data from M11.

---

### Milestone 11 — Hardware Testing & Playtesting

#### Objectives
Validate real-world performance, visual fidelity, stability, usability, and horror pacing across diverse consumer Windows and macOS hardware tiers and blind external playtesters before locking Alpha/Beta.

#### Deliverables
- **Multi-Hardware Telemetry Matrix (`VIS-01`..`VIS-12` + Live Playthrough):**
  - Empirical frame-time (avg / P95 / P99), GPU ms, CPU ms, VRAM, System RAM, PSO hitch check, and resolution/aspect-ratio tests (16:9 `1080p`/`1440p`/`4K`, 16:10 Retina `2560×1664`, ultrawide letterbox/FOV sanity, multi-monitor windowed/borderless) across:
    1. Entry Windows DX11 laptop / integrated GPU (Minimum Spec validation — `Baixo`/`Médio`).
    2. Mid-range dedicated GPU Windows desktop (Recommended Spec validation — `Alto`/`Ultra`).
    3. Apple Silicon macOS (internal Retina display + external 1080p/4K display, validating `BUILD-007` native resolution fix).
    4. Gamepad-only / Steam Deck (Proton or native compatibility check if targeted).
- **Structured External Blind Playtesting Rounds:**
  - Round A (Days 1–4 Demo) and Round B (Full 12-Day Campaign) with blind playtesters in both `pt-BR` and `en-US`, measuring:
    - Average completion time per day (validating ~15 min/day / ~3h total pacing target).
    - Friction/confusion points (resolving spatial/visual affordance clarity **without** adding explicit puzzle hints that violate `ADR-007`).
    - Accessibility & comfort validation (non-QWERTY remapping, `Reduced Flashing`, headbob `0%`, `1.35x` subtitles, multi-bus audio).
    - Crash log & bug triage report categorized P0–P3.

#### Dependencies
- **Upstream:** Milestone 06 (Full 12-Day Campaign playable) and Milestone 10 (Steamworks, JSON saves, finalized graphics settings, crash reporting).
- **Finding IDs:** `PERF-GPU-001`..`PERF-GPU-010`, `BUILD-003`, `BUILD-005`, `BUILD-006`, `BUILD-007`, `QA-010`.

#### Risks
- Testing exclusively on high-end Apple Silicon hardware (`M5` 16 GB unified memory) masks Windows DX11 driver quirks, lower VRAM budgets (4 GB dGPU), and slower CPU/disk shader-cache stalls.
- Reacting to single-tester confusion by inserting hand-holding hints could erode Canal 420's defining psychological tension (`ADR-007`).

#### Developer Decisions Required
- Select exact physical hardware test pool (owned devices, friend/community beta testers, or cloud/QA hardware matrix) and define minimum acceptable FPS/P99 thresholds per spec tier.
- Triage playtester feedback separating genuine UX/affordance/softlock defects from intentional horror friction.

#### Objective Completion Criteria
1. All target hardware tiers meet developer-approved FPS, P99 frame-time, and zero-crash criteria across `VIS-01`..`VIS-12` and a full playthrough.
2. Minimum and Recommended System Requirements in Milestone 10 are finalized exclusively from empirical M11 measurements.
3. Blind playtesting in both `pt-BR` and `en-US` completes the full campaign with **0** unrecoverable softlocks, **0** crashes, and verified pacing aligned with ~15 min/day (~3h total).
4. All P0 and P1 hardware, visual, localization, and usability defects discovered in M11 are resolved and verified prior to M12 Beta lock.

---

### Milestone 12 — Alpha → Beta → Release Candidate

#### Objectives
Enforce disciplined commercial quality gates progressing from **Alpha** (feature/content complete) through **Beta** (content/art/localization locked, external testing) to **Release Candidate** (gold-master binaries verified identically to shipping Steam depots).

#### Deliverables
- **Stage 12A — Alpha Gate (Feature & Campaign Complete):**
  - All 12 days playable end-to-end on `CampaignCatalogSO` / `DayDefinitionSO`; JSON + Steam Cloud saves, `LocalizationService`, `InputAction` remapping, accessibility guards, and Steamworks offline/online wrappers integrated.
- **Stage 12B — Beta Gate (Content, Art & Localization Freeze):**
  - All M05 hybrid 3D art passes, M07 `pt-BR`/`en-US` translations, and M08 audio preservation checks locked; crash diagnostics active (`BUILD-006`); external closed-beta build distributed via Steam Beta branch; full M11 hardware & blind playtest findings triaged and fixed.
- **Stage 12C — Release Candidate (RC) Gate (Gold Master Sign-Off):**
  - Reproducible CI/headless RC builds for **Windows64 IL2CPP** and **signed/notarized macOS** (`BUILD-003`) stamped with final `1.0.0` SemVer + Git SHA.
  - Full automated suite (`dotnet build` `0E/0W`, `ValidateAllBatch` `0E/0W`, `AuditSceneGeometry` `0E/0W`, 100% EditMode + PlayMode walkthroughs + performance benchmarks) plus complete clean-machine manual playthroughs of both Demo SKU (`CANAL420_DEMO`) and Full 12-Day SKU directly from Steam staging depots.
  - Independent release-readiness verification confirming `ADR-005` audio hashes, `ADR-006` aesthetic integrity, `ADR-007` script parity, and zero regressions against baseline `C420-AUDIT-20261216-5c74d55`.

#### Dependencies
- **Upstream:** Milestone 11 (Hardware Testing & Playtesting).
- **Finding IDs:** Closure verification of all P0/P1/P2 findings across `BUILD-*`, `ARCH-*`, `GAMEPLAY-*`, `HYGIENE-*`, `GRAYBOX-*`, `PERF-GPU-*`, `LIGHT-*`, `QA-*`, and Domain 03/07/08 findings.

#### Risks
- Late feature additions after Beta freeze re-introducing save-schema incompatibility, untranslated strings, or untested softlocks.
- Windows IL2CPP or macOS notarization issues discovered only at RC if not exercised earlier in Alpha/Beta CI builds (`BUILD-003`).

#### Developer Decisions Required
- Formal sign-off on each sub-gate (**Alpha Lock**, **Beta Freeze**, **RC Gold Approval**).
- Approve any deferred P3 polish items moved to post-release patch backlog.

#### Objective Completion Criteria
1. **Alpha:** All 12 days and all commercial systems integrated and playable end-to-end; **0** P0 blockers.
2. **Beta:** Art, narrative, localization, and audio frozen; closed-beta crash reporting active; **0** P0/P1 defects; external playtesting complete.
3. **Release Candidate:** **0** open P0/P1 defects, clean signed/notarized macOS (`codesign --verify --deep --strict` + `spctl --assess`) and Windows64 IL2CPP builds verified directly via Steam staging depot on non-developer machines, and full regression matrix passing 100%.

---

### Milestone 13 — Commercial Preparation, Release & Post-Release Support

#### Objectives
Complete Steam store, legal/distribution, build-signing, and launch-operations preparation for the **USD 9.90** commercial release on Windows64 (IL2CPP) and macOS (signed & notarized), execute a clean launch, and maintain disciplined post-release support without breaking saves or creative invariants.

#### Deliverables
- **Commercial Build & Distribution Infrastructure (`BUILD-003`, `BUILD-006`, `BUILD-008`):**
  - Automated headless Windows64 **IL2CPP** build pipeline (Windows build host or GitHub Actions `windows-latest` runner — eliminating Mono2x-vs-IL2CPP parity risk, `BUILD-003`).
  - Automated macOS post-build signing (`codesign` with Apple Developer ID + hardened runtime + entitlements) and Apple notarization (`notarytool` + `stapler`) script, verified via `spctl --assess`.
  - SteamPipe VDF depot/app build scripts separating Windows64 and macOS depots for both Demo AppID (`CANAL420_DEMO`) and Full Release AppID, with automated SemVer (`bundleVersion`) + Git SHA tagging.
  - Unity splash screen license review (`m_ShowUnitySplashScreen: 0` if Unity Pro/licensed so `KENOMA.png` opens cleanly, `BUILD-003`) and Unity `6000.5.x` patch / LTS engine stability lock (`BUILD-008` macOS Editor crash mitigation).
  - Privacy policy disclosure (if opt-in crash diagnostics/telemetry is enabled, `BUILD-006`) and age/content/photosensitivity advisories on the Steam store page.
- **Steam Store & Commercial Positioning (USD 9.90 Context):**
  - Storefront capsule assets, localized PT-BR & EN-US store descriptions emphasizing authentic 1990s coastal Brazil psychological horror (`ADR-006`), gameplay trailer and screenshots captured from the Milestone 04/12 Final Vertical Slice/Beta (zero fake/bullshot visuals), accurate Steam Accessibility tags (M09), Controller Support badge, and empirically measured System Requirements (M10/M11).
  - Steam Demo launch (optional Steam Next Fest alignment) funneling wishlists and Demo-to-Full save continuity into Full Release.
- **Release Execution & Post-Release Support:**
  - Developer-approved release merge/tag strategy respecting `ADR-011` (`main` stays untouched until explicit release approval; tag release commit `v1.0.0`).
  - Day-0 / Week-1 triage workflow using crash diagnostics + `Player.log` (`[Canal 420] Video:` boot diagnostics) for rapid hotfix turnaround.
  - Forward-compatible `schemaVersion` save policy guaranteeing post-release patches **never** break existing player `campaign_save.json` files or Steam Cloud progress.
  - Curated post-launch patch backlog (community-reported edge-case bugs, additional language tables if commercially warranted, Steam Deck verification) strictly preserving `ADR-005` audio identity and `ADR-007` narrative integrity.

#### Dependencies
- **Upstream:** Milestone 12 (Release Candidate Gold Master sign-off).
- **Finding IDs:** `BUILD-003`, `BUILD-006`, `BUILD-008`, `ADR-005`, `ADR-006`, `ADR-007`, `ADR-011`.

#### Risks
- Apple Developer ID enrollment, notarization timeouts, or Steamworks store/build review rejections delaying launch if initiated too late.
- Shipping Windows Mono2x instead of Windows IL2CPP from a macOS host creates untested backend divergence and exposes raw managed assemblies (`BUILD-003`).
- Hotfix regressions breaking in-progress player saves or Steam Cloud sync if `schemaVersion` migration tests are bypassed.

#### Developer Decisions Required
- Provision external commercial accounts/credentials (never committed to repo): Steamworks Partner AppIDs (Full + Demo), Apple Developer Program ID & notarization credentials, Windows IL2CPP CI runner or Windows build machine, and Unity license tier for splash-screen configuration.
- Confirm regional pricing parity around the **USD 9.90** anchor (including BRL regional pricing for the core Brazilian audience).
- Explicitly approve merging the verified release candidate into `main` (lifting `ADR-011`'s pre-release freeze) and tagging `v1.0.0`.

#### Objective Completion Criteria
1. Steamworks store page, builds (Windows64 IL2CPP + signed/notarized macOS), content/photosensitivity disclosures, accessibility tags, and Demo/Full depots pass Valve review with **0** rejections.
2. Live Steam download smoke test on clean Windows 10/11 and macOS machines verifies launch, Steam Overlay pause, Steam Cloud save/load, Achievements, and zero Gatekeeper/SmartScreen execution blocks.
3. Crash-reporting intake and hotfix build pipeline are operational prior to public unlock, and `schemaVersion` save-compatibility tests pass on every post-launch patch.

---

## 5. Consolidated Developer Decision Gates (Cross-Referenced to `DECISIONS.md`)

Before executing downstream milestones, the following explicit developer decisions unlock major architectural and commercial forks (tracked permanently in [DECISIONS.md](DECISIONS.md)):

| Decision Gate | Unlocking Milestones | Linked Record / Findings | Core Choice for Developer |
|---|---|---|---|
| **Gate D1 — Stage 2 Restructuring Approval** | M01 | `PDR-P05`, `PDR-P06`, `ARCH-001`, `ARCH-002`, `HYGIENE-006`, `GRAYBOX-001` | Approve Phase 0–6 plan (`RESTRUCTURING_PLAN.md`), opt-in `[InitializeOnLoad]` guards, 4-assembly (4 `.asmdef`) layout, `Assets/_Project/` migration go/no-go, and removal of unused AI/Mobile packages. |
| **Gate D2 — Save & Localization Architecture** | M01 (Ph 5), M06, M07, M10 | `PDR-P01`, `PDR-P02`, `BUILD-002`, `BUILD-004` | Approve split JSON persistence (`campaign_save.json` Cloud vs `settings.json` local) and lightweight JSON localization keeping 3D Santos/SP 1994 textures authentic in PT-BR while localizing all UI/subtitles/documents/CRT text (`pt-BR` + `en-US`+). |
| **Gate D3 — Accessibility & Input Scope** | M01 (Ph 5), M03, M09 | `PDR-P03`, `BUILD-005`, `GAMEPLAY-002` | Approve `InputSystem_Actions` interactive remapping, `Reduced Flashing` mode, grouped `AudioBus` sliders, descriptive audio cues, and target Steam Controller / Accessibility tags. |
| **Gate D4 — Visual & Audio Benchmarks** | M04, M05, M08 | `ADR-002`, `ADR-005`, `LIGHT-003`, `LIGHT-006`, `GRAYBOX-008`, `HYGIENE-005` | Approve corridor lighting & 64-bit HDR A/B experiments, hybrid 3D asset sourcing per `Substituir por Modelo 3D` target, unused print/orphan cleanup, and keeping all 76 audio clips/imports untouched (`ADR-005`). |
| **Gate D5 — 12-Day Campaign Design Input** | M06 | `ADR-007`, `ADR-008`, `GAMEPLAY-006` | Provide developer-authored Days 5–12 narrative, puzzle, and pacing script (preserving developer control over `10/09/1994`) and confirm single-slot vs multi-slot / chapter-replay policy. |
| **Gate D6 — Commercial Build, Platform & Launch** | M10, M12, M13 | `PDR-P04`, `BUILD-003`, `BUILD-006`, `BUILD-008`, `ADR-011` | Confirm Windows64 IL2CPP CI/host setup, macOS ARM64-only vs Universal2 + Apple Developer ID notarization, Steamworks wrapper & AppIDs, crash-reporting provider, Unity `6000.5.x`/LTS lock, BRL/USD 9.90 pricing, and final `main` release merge approval. |
