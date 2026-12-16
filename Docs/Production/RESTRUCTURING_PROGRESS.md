# Restructuring Progress & Operational Continuity Tracker — Canal 420

> **Purpose:** Single operational ledger ensuring uninterrupted continuity across **Stage 1 (Technical Audit)**, **Stage 2 (Boost Implementation)**, and **Stage 3 (Independent Verification)**. Updated at every phase/block transition.

---

## 1. Anchor Metadata & Integrity Baseline

| Field | Verified Value |
|---|---|
| **Project Root** | `/Users/felipemacbook/Documents/Projects/Canal 420` |
| **Active Git Branch** | `experimental/nova-versao` (upstream `origin/experimental/nova-versao`, `+0/-0` at preflight) |
| **Baseline Commit (`HEAD`)** | `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`5c74d55`, `2026-12-16 01:23:50 -0300`) |
| **Preserved `main` Branch** | `a58594984afd3dd12d4cd4154a9f049161b4483b` (`a585949`, tag `backup-estado-atual-2026-11-25`) — **UNTOUCHED** |
| **Audit Start Date** | `2026-12-16` |
| **Official Baseline ID** | `C420-AUDIT-20261216-5c74d55` |
| **Preflight Manifest** | `Docs/Audit/Evidence/PREFLIGHT_MANIFEST.json` |
| **Hashed Baseline Scope** | `1,781` tracked files (`59,569,034` bytes / `56.81 MB`) |
| **Aggregate Manifest SHA-256** | `ab7b72874755cceb26737dfa7b5dfecf145aaf33a360659f1556cfa23ac8e770` |
| **Verified Engine Stack** | Unity `6000.5.0f1 (88b47c5e7076)` · URP `17.5.0` Forward+ · Input System `1.19.0` · UGUI `2.5.0` · Test Framework `1.7.0` |
| **Main Scene & Greybox Marker** | `Assets/Scenes/SampleScene.unity` · `Greybox_Arquitetura_v53` (`5,414` GOs, `273` `PropSelectionRoot`, `0` `Lote_*`) |
| **Unity MCP Live Bridge Status** | `instance_count: 0` (offline/unattached at preflight; `Temp/UnityLockfile` present at `2026-12-16 01:45` local) |
| **Current Stage** | **Stage 1 — Complete (Verdict: `READY WITH CONDITIONS`; Stage 2 Boost NOT Started)** |

---

## 2. Stage 1 — Audit Execution Checkpoints (Waves 0–3)

### 2.1. Wave 0 — Read-Only Preflight & Baseline Lock (COMPLETE)

| Workstream | Owner | Status | Completed UTC | Evidence Artifact | Summary / Open Risks |
|---|---|---|---|---|---|
| Preflight Baseline, Git, Versions, Hooks, Docs & Engineering Metrics | `@custodian` | **Done** | `2026-12-16` (`#5`) | `Docs/Audit/Evidence/PREFLIGHT_MANIFEST.json` | 1,781 files hashed before any write; 11 hooks cataloged (high conditional risk on `Canal420GreyboxBuilder` & undocumented `Canal420LightingTests` `[InitializeOnLoad]`); 7 broken doc links identified; 0 builds on disk. |
| Unity MCP Preflight & Validator/Test Side-Effect Audit | `@unityqa` | **Done** | `2026-12-16` (`#6`) | `Docs/Audit/Evidence/UNITY_PREFLIGHT.json` | Live MCP bridge confirmed `instance_count: 0` (`#7`); all 33 tests (`26` EditMode + `7` PlayMode) and menu/batch validators classified into Categories A/B/C; `PlayerPrefs` mutation hazards flagged for disposable-copy isolation. |

### 2.2. Wave 1 — Parallel Deep Domain Audits (COMPLETE)

| Workstream | Owner | Domains / Scope | Status | Evidence Artifact | Key Highlights |
|---|---|---|---|---|---|
| Build, Release, Production, §5 Docs & §10.3 Player/Build Settings | `@custodian` | Domain 11, §5, §10.3 | **Done** | [WAVE1_CUSTODIAN_D11.md](../Audit/Evidence/WAVE1_CUSTODIAN_D11.md) | `10` findings (`BUILD-001`..`010`): `PlayerPrefs` Steam Cloud/12-day blocker (`P0`), unreferenced `Shader.Find()` (`P1`), unsigned/asymmetric builds (`P1`), zero localization (`P1`), unused `InputSystem_Actions` + missing photosensitivity/bus UI (`P1`), `7` broken doc links (`P1`), diagnosed `6000.5.0f1` macOS quit crash (`P2`). |
| Architecture, `DayManager`, `.asmdef`, Gameplay & Narrative | `@systems` | Domains 01, 09, §10.1, §12 | **Done** | [WAVE1_SYSTEMS_D01_D09.md](../Audit/Evidence/WAVE1_SYSTEMS_D01_D09.md) | `17` findings (`ARCH-001`..`009`, `GAMEPLAY-001`..`008`): 8-namespace 1-SCC graph (`78.6%` density), `6,685`-LOC `DayManager` 4-component lean extraction plan, 4-assembly (4 `.asmdef`) layout plan, §12 forensic verification, `roteiro` parity verified, 12-day 5-SO schema. |
| Hygiene, Asset Integrity, Migration Manifest & §11 Graybox Persistence | `@environment` | Domains 02, 05, §10.2, §11 | **Done** | [WAVE1_ENVIRONMENT_D02_D05.md](../Audit/Evidence/WAVE1_ENVIRONMENT_D02_D05.md), [MIGRATION_MANIFEST_DRAFT.json](../Audit/Evidence/MIGRATION_MANIFEST_DRAFT.json) | `20` findings (`HYGIENE-001`..`011`, `GRAYBOX-001`..`009`): `GRAYBOX-001` silent auto-rebuild (`P0`), `DefaultVolumeProfile`/`PC_Renderer` broken GUIDs (`P1`), `131` orphan `Mesh_Lote_*` (`6.68 MiB` / `7.00 MB` decimal), `153` hardcoded paths, 853-asset migration manifest, 3-phase persistence roadmap. |
| CPU/Memory Performance, Physics/Interaction & Audio | `@runtime` | Domains 03, 07, 08, §10.3 | **Done** | [WAVE1_RUNTIME_D03_D07_D08.md](../Audit/Evidence/WAVE1_RUNTIME_D03_D07_D08.md) | `25` findings (`PERF-CPU-001`..`009`, `PHYSICS-001`..`008`, `AUDIO-001`..`008`): UGUI dirtying (`P1`), 5,414-Transform transition scans (`P1`), unculled 20 FPS CRT (`P1`), door anti-entrapment (`P1`), acoustic occlusion `~0` mask (`P1`), `76/76` audio clips verified intact (`ADR-005`). |
| GPU/URP Rendering, Lighting, Shaders & Visual Scenarios | `@render` | Domains 04, 06, §9, §10.3 | **Done** | [WAVE1_RENDER_D04_D06.md](../Audit/Evidence/WAVE1_RENDER_D04_D06.md) | `20` findings (`PERF-GPU-001`..`012`, `LIGHT-001`..`008`): PlayMode window `BatchingStatic` bug (`P1`), `24/24` ignored shadow bias (`P1`), MSAA+SMAA+Full-Res SSAO (`P1`), `LowPolyDirtyLit` back-face shadow waste (`P1`), live 23-map shadow atlas overflow (`P1`), corridor `7.2 EV` photometry (`P2`). |
| QA/Tests Audit, Regression Matrix & Isolated Disposable-Copy Runs | `@unityqa` | Domain 10, Checks A & B1–B4 | **Done** | [WAVE1_UNITYQA_D10.md](../Audit/Evidence/WAVE1_UNITYQA_D10.md), [DOTNET_BUILD_RESULT.json](../Audit/Evidence/DOTNET_BUILD_RESULT.json), [EDITMODE_ISOLATED_RUN_RESULTS.json](../Audit/Evidence/EDITMODE_ISOLATED_RUN_RESULTS.json), [GRAYBOX_PERSISTENCE_EXPERIMENT.json](../Audit/Evidence/GRAYBOX_PERSISTENCE_EXPERIMENT.json), [RENDER_TELEMETRY_AND_CAPTURES.json](../Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json) | `10` findings (`QA-001`..`010`): `dotnet build` PASS (`0E/0W`); `ValidateAllBatch` PASS (`0E/0W`); EditMode `24/25` PASS (`M1` cold-CI FAIL `QA-003`; `8` `PlayerPrefs` tests skipped; `.plist` unchanged); Check B3 empirical wipe/duplication proof; Check B4 `VIS-01..10` Metal 4 captures & `98.30 MB` asset memory. |

### 2.3. Wave 2 & Wave 3 — Canonical 15-Document Suite & Independent Sign-Off

| Doc # | Canonical Deliverable | Relative Path | Status | Notes |
|---|---|---|---|---|
| Doc 01 | Master Technical Audit | [TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md) | **Done (Wave 2 + Wave 3)** | Consolidates all `102` findings, 12-domain coverage, §12 ledger, §15 28-dimension maturity scores, & §9 Wave 3 Independent Review (`READY WITH CONDITIONS`). |
| Doc 02 | Master Restructuring Plan | [RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md) | **Done (Wave 2)** | Phases 0–6 (`B0-01`..`B6-02`), Mermaid dependency graph, §10.2 summary, consolidated §10.3 Project Settings matrix. |
| Doc 03 | Performance & Visual Baseline | [PERFORMANCE_BASELINE.md](../Performance/PERFORMANCE_BASELINE.md) | **Done (Wave 2)** | Hardware/URP baseline, `98.30 MB` memory, `VIS-01..10` captures, `VIS-11..12` specs, explicit `N/A` counters & acceptance criteria. |
| Doc 04 | Software Architecture | [ARCHITECTURE.md](../../ARCHITECTURE.md) | **Done (Wave 2)** | Part I verified current architecture (`5c74d55`) vs Part II proposed Stage 2 target architecture. |
| Doc 05 | Agent Operational Manual | [AGENTS.md](../../AGENTS.md) | **Done (Wave 2 + Wave 3)** | Updated with active hook warnings, `ADR-001..012`, `0` broken links; `git diff AGENTS.md` independently audited & `L281`/`L286` aligned in Wave 3. |
| Doc 06 | Operational Mental Map | [MAPA_MENTAL_OPERACIONAL.md](../../MAPA_MENTAL_OPERACIONAL.md) | **Done (Wave 2)** | Reconciled v53 metrics, hooks, §12 resolved-vs-active risks, `0` broken links. |
| Doc 07 | Graybox & Persistence Reference | [GRAYBOX.md](../Art/GRAYBOX.md) | **Done (Wave 2)** | `v2`–`v53` history, builder overwrite policy, Check B3 empirical persistence matrix, 3-phase persistence roadmap. |
| Doc 08 | Room-by-Room Asset Inventory | [ASSET_INVENTORY.md](../Art/ASSET_INVENTORY.md) (+ [CSV](../Art/ASSET_INVENTORY.csv)) | **Done (Wave 2)** | `52`-row room/asset classification & P1 commercial visual-ROI upgrade queue. |
| Doc 09 | Testing & Regression Matrix | [TESTING.md](../QA/TESTING.md) | **Done (Wave 2)** | All `33` tests + `3` validators, Cat A/B/C side effects, baseline results, `REG-01..27`, `PROF-CPU`/`TEST-PHYS`/`TEST-AUD`, Stage 3 replays. |
| Doc 10 | Architectural & Production Decisions | [DECISIONS.md](DECISIONS.md) | **Done (Wave 2)** | `ADR-001`..`012` established + `PDR-P01`..`P12` consolidated for developer approval. |
| Doc 11 | Project Status (Dashboard Source) | [PROJECT_STATUS.md](PROJECT_STATUS.md) | **Done (Wave 2)** | Structured `Verified` / `Implemented` / `Planned` snapshot across days, rooms, systems, tests, builds, milestones (0 arbitrary %). |
| Doc 12 | Production Roadmap | [ROADMAP.md](ROADMAP.md) | **Done (Wave 2)** | Milestone-driven `M01`–`M13` commercial path synced with all 11 audited domains. |
| Doc 13 | Restructuring Progress Tracker | [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md) | **Done (Wave 2)** | Synchronized with all `26` final Block IDs (`B0-01`..`B6-02`). |
| Doc 14 | Stage 2 Boost Handoff & Stage 3 Guide | [BOOST_HANDOFF.md](BOOST_HANDOFF.md) | **Done (Wave 2 + Wave 3)** | Complete A–J handoff, full `B0-01` blueprint, recovery playbook, and §K Stage 3 guide; verified via Wave 3 cold-read (3 `B0-01` traps patched). |
| Doc 15 | Documentation Index | [Docs/README.md](../README.md) | **Done (Wave 2 + Wave 3)** | Central index, 11 role-based reading paths, evidence directory, `0` broken relative links. |
| **Gate** | **Wave 3 — Independent Review (Domain 12) & Final Integrity Gate** | [TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md) (§9) | **Done (Wave 3)** | Fresh read-only `DeepInvestigator` verified `33/33` P0/P1 + removals + `15/15` P2/P3 (`0` false positives), `git diff AGENTS.md`, cold-read `BOOST_HANDOFF.md`, `1,779/1,781` preflight files + `.plist` SHA-256 unchanged. **Verdict: `READY WITH CONDITIONS`.** |

---

## 3. Stage 2 (Boost Implementation) — Phased Execution Ledger (`B0-01`..`B6-02`)

> **Synchronization Status:** Synchronized 1:1 with [RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md) (`26` blocks, `0/26` started). Stage 1 Wave 3 Independent Review completed with verdict **`READY WITH CONDITIONS`**; Stage 2 execution remains **STRICTLY GATED** until the developer authorizes Stage 2, clears any open Unity Editor behind `Temp/UnityLockfile`, and adjudicates relevant `PDR-*` approvals (starting with `PDR-P05` for `B0-01`).
>
> **Mandatory Per-Block Update Rule for Stage 2 Agents:** Never start a block without marking it `In Progress` with a UTC start timestamp; never close a block without recording exact modified files, serialized `dotnet build` (`0E/0W`), required Unity validators/tests, regression check, evidence links, and next action.

### Phase 0 — Preparation & Safety (`B0-01`..`B0-04`)
| Block ID | Related Finding IDs | Status | Started / Completed (UTC) | Affected Files | Modifications | Tests Executed | Results | Regressions | Corrections | Evidence Links | Pending Work | Next Action |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `B0-01` | `GRAYBOX-001`, `GRAYBOX-002`, `QA-005`, `QA-007`, `BUILD-008` | `Pending` | — / — | `Canal420GreyboxBuilder.cs`, `Canal420LightingTests.cs` | — | — | — | — | — | [RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md) | First executable block (`PDR-P05`) | Await developer `PDR-P05` approval & Editor check -> start `B0-01` |
| `B0-02` | `QA-003`, `QA-008` (partial), `QA-009` (partial) | `Pending` | — / — | `Canal420LightingTests.cs`, `Canal420SceneValidator.cs` | — | — | — | — | — | [TESTING.md](../QA/TESTING.md) | Cold-CI `M1VisualShaders` fix & single validator run | Blocked on `B0-01` |
| `B0-03` | `QA-004` (prep `BUILD-002`) | `Pending` | — / — | `PreferenceStore.cs`, `MainMenuUI.cs`, `GameSettingsUI.cs`, test files | — | — | — | — | — | [TESTING.md](../QA/TESTING.md) | Injectable in-memory `IPreferencesBackend` + `try/finally` | Blocked on `B0-01` |
| `B0-04` | `HYGIENE-001`, `PERF-GPU-012` (profile), `PHYSICS-007` (names) | `Pending` | — / — | `DefaultVolumeProfile.asset`, `PC_Renderer.asset`, `TagManager.asset`, tests | — | — | — | — | — | [TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md) | Strip 9 broken sub-assets, re-serialize renderer, name Layers 30/31 | Blocked on `B0-01` |

### Phase 1 — Cleanup, Organization & Critical Correctness (`B1-01`..`B1-05`)
| Block ID | Related Finding IDs | Status | Started / Completed (UTC) | Affected Files | Modifications | Tests Executed | Results | Regressions | Corrections | Evidence Links | Pending Work | Next Action |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `B1-01` | `HYGIENE-002..005`, `009`, `011`, `ARCH-009`, `BUILD-010` | `Pending` | — / — | `Assets/Meshes/Greybox/`, `Materials/`, generators, `.gitignore`, `manifest.json` | — | — | — | — | — | [ASSET_INVENTORY.md](../Art/ASSET_INVENTORY.md) | Prune `131` `Mesh_Lote_*` & approved orphans (`PDR-P06`) | Blocked on Phase 0 |
| `B1-02` | `HYGIENE-006` | `Pending` | — / — | `Canal420AssetPaths.cs` + 10 scripts (+ optional `Assets/_Project/` Batches 1–7) | — | — | — | — | — | [MIGRATION_MANIFEST_DRAFT.json](../Audit/Evidence/MIGRATION_MANIFEST_DRAFT.json) | Centralize 153 paths (Batch 0); optional moves (`PDR-P08`) | Blocked on `B1-01` |
| `B1-03` | `LIGHT-001`, `002`, `004`, `008`, `BUILD-001`, `PERF-GPU-009` | `Pending` | — / — | 5 `.shader` files, `AtmosphericParticles`, `FaucetWater`, `HallucinationTrigger`, `GreyboxBuilder`, `PC_RPAsset` | — | — | — | — | — | [PERFORMANCE_BASELINE.md](../Performance/PERFORMANCE_BASELINE.md) | Window `DisableBatching`, shadow bias (`PDR-P10`), particle shader refs | Blocked on Phase 0 |
| `B1-04` | `GAMEPLAY-001..005`, `008`, `BUILD-007`, `AUDIO-007` | `Pending` | — / — | `HorrorDirector`, `GameSettingsUI`, `DayManager`, `MainMenuUI`, `InspectableObject`, `HallucinationTrigger`, `AudioManager` | — | — | — | — | — | [MAPA_MENTAL_OPERACIONAL.md](../../MAPA_MENTAL_OPERACIONAL.md) | Beat D room guard, Day 2/4 pause, menu door reset, cassette delay, audio parity | Blocked on Phase 0 |
| `B1-05` | `PHYSICS-001..008`, `AUDIO-001` | `Pending` | — / — | `DoorInteractable`, `AnimatedContainer`, `AudioManager`, `InteractionSystem`, builders, `Tag/Dynamics/TimeManager` | — | — | — | — | — | [WAVE1_RUNTIME_D03_D07_D08.md](../Audit/Evidence/WAVE1_RUNTIME_D03_D07_D08.md) | Anti-entrapment, collider fixes, semantic layers (`PDR-P11`), acoustic mask | Blocked on `B0-04` |

### Phase 2 — Core Architecture & 12-Day Campaign Foundations (`B2-01`..`B2-05`)
| Block ID | Related Finding IDs | Status | Started / Completed (UTC) | Affected Files | Modifications | Tests Executed | Results | Regressions | Corrections | Evidence Links | Pending Work | Next Action |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `B2-01` | `ARCH-001`, `ARCH-003`, `ARCH-009` | `Pending` | — / — | `InteriorLightingController.cs`, `ModalCoordinator.cs`, `DayManager.cs`, 5 modals, `GreyboxBuilder.cs` | — | — | — | — | — | [ARCHITECTURE.md](../../ARCHITECTURE.md) | Extract lighting (~1,830 LOC) & modal stack (`PDR-P07`) | Blocked on Phase 1 |
| `B2-02` | `ARCH-001`, `004..008`, `PERF-CPU-002`, `009` | `Pending` | — / — | `Day3ConditionController`, `DayTransitionOverlay`, `SettingsStore`, `RuntimeBootstrap`, `DayManager`, `PlayerController`, etc. | — | — | — | — | — | [ARCHITECTURE.md](../../ARCHITECTURE.md) | Extract condition/overlay, remove `Find*` sprawl, `SubsystemRegistration` | Blocked on `B2-01` |
| `B2-03` | `ARCH-002`, `QA-001`, `QA-006`, `QA-008`, `QA-009` | `Pending` | — / — | 4 `.asmdef` files, `Assets/Tests/{EditMode,PlayMode}/`, `InternalsVisibleTo`, refactored fixtures | — | — | — | — | — | [TESTING.md](../QA/TESTING.md) | 4-assembly (4 `.asmdef`) layout (`PDR-P07`), domain test split, replace `NonPublic` | Blocked on `B2-02` |
| `B2-04` | `BUILD-002`, `BUILD-006` (SKU), `GAMEPLAY-006`, `GAMEPLAY-003` | `Pending` | — / — | `SaveStorageService.cs`, 5 Campaign SOs, `MainMenuUI`, `DocumentJournalUI`, `DayManager`, `InventoryState` | — | — | — | — | — | [DECISIONS.md](DECISIONS.md) | Atomic JSON saves (`PDR-P01`), 12-day SOs (`PDR-P12`), `CANAL420_DEMO` | Blocked on `B0-03`, `B2-02` |
| `B2-05` | `BUILD-004`, `BUILD-005`, `HYGIENE-010` | `Pending` | — / — | `LocalizationService.cs`, `pt-BR/en-US.json`, `InputSystem_Actions`, `GameSettingsUI`, `PlayerController`, `HorrorScreenOverlay` | — | — | — | — | — | [DECISIONS.md](DECISIONS.md) | Reduced flashing, bus sliders, InputAction remap (`PDR-P03`), Loc (`PDR-P02`) | Blocked on `B2-04` |

### Phase 3 — Performance & Project Settings Optimization (`B3-01`..`B3-05`)
| Block ID | Related Finding IDs | Status | Started / Completed (UTC) | Affected Files | Modifications | Tests Executed | Results | Regressions | Corrections | Evidence Links | Pending Work | Next Action |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `B3-01` | `PERF-GPU-001`, `003`, `004`, `010`, `QA-010` | `Pending` | — / — | `PC_RPAsset`, `PC_Renderer*`, `GameSettingsUI`, `MirrorHauntController`, `InventoryInspectorUI`, `AtmosphericParticles`, `GreyboxBuilder` | — | — | — | — | — | [PERFORMANCE_BASELINE.md](../Performance/PERFORMANCE_BASELINE.md) | Shadow atlas tiers, MSAA/SMAA/SSAO decoupling (`PDR-P10`), mirror/cone opt | Blocked on `B1-03`, `B2-01` |
| `B3-02` | `PERF-GPU-002`, `005..008`, `011`, `012`, `LIGHT-005` | `Pending` | — / — | `LowPolyDirtyLit.shader`, `InteriorLightingController`, generators, `PC_RPAsset`, `GraphicsSettings`, `URPGlobalSettings` | — | — | — | — | — | [PERFORMANCE_BASELINE.md](../Performance/PERFORMANCE_BASELINE.md) | Back-face shadow guard, C# portals, BC7 Details, `1024²` cookies, stripping & PSO | Blocked on `B3-01` |
| `B3-03` | `LIGHT-003`, `LIGHT-006` | `Pending` | — / — | `Canal420GreyboxBuilder.cs`, `PC_RPAsset.asset`, `GameSettingsUI.cs` | — | — | — | — | — | [PERFORMANCE_BASELINE.md](../Performance/PERFORMANCE_BASELINE.md) | Controlled A/B: corridor midpoint gradient & 64-bit HDR (`PDR-P10`) | Blocked on `B3-02` |
| `B3-04` | `PERF-CPU-001`, `003..008` | `Pending` | — / — | `InteractionSystem`, `InspectableObject`, `ProceduralCRTFeed`, `HorrorScreenOverlay`, `SanityEffects`, `PlayerController`, etc. | — | — | — | — | — | [PERFORMANCE_BASELINE.md](../Performance/PERFORMANCE_BASELINE.md) | UGUI dirtying, CRT culling, `Apply(false,true)`, Day 3 Volume split | Blocked on `B2-02` |
| `B3-05` | `AUDIO-002..006`, `008`, `PERF-CPU-005` | `Pending` | — / — | `Canal420AudioManager.cs`, PlayMode audio tests (`0` edits in `Assets/Audio/`) | — | — | — | — | — | [WAVE1_RUNTIME_D03_D07_D08.md](../Audit/Evidence/WAVE1_RUNTIME_D03_D07_D08.md) | Limiter SR math, pool isolation, reverb/LPF guards, TV doppler (`ADR-005`) | Blocked on `B1-05`, `B2-05` |

### Phase 4 — Graybox Maturation & Manual-Override Persistence (`B4-01`..`B4-03`)
| Block ID | Related Finding IDs | Status | Started / Completed (UTC) | Affected Files | Modifications | Tests Executed | Results | Regressions | Corrections | Evidence Links | Pending Work | Next Action |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `B4-01` | `GRAYBOX-001`, `QA-005` | `Pending` | — / — | `Canal420AnchorId.cs`, `Canal420SceneOverrides.cs`, `Canal420OverrideCaptureTool.cs`, `GreyboxBuilder.cs` | — | — | — | — | — | [GRAYBOX.md](../Art/GRAYBOX.md) | `stableId` + `SceneOverrides.asset` + Capture Tool (`PDR-P09`) | Blocked on `B0-01`, `B1-02`, `B2-01` |
| `B4-02` | `GRAYBOX-003..007`, `009` | `Pending` | — / — | `Canal420GreyboxBuilder.cs`, `Canal420PropDetailBuilders.cs`, validator & tests | — | — | — | — | — | [GRAYBOX.md](../Art/GRAYBOX.md) | `PropSelectionRoot` coverage, `(0,0,0)` re-pivots, `Porta_Rua` group, batch shadow parity | Blocked on `B4-01` |
| `B4-03` | `HYGIENE-007`, `GRAYBOX-008` | `Pending` | — / — | `Canal420CharacterModelBuilder.cs`, `Canal420SceneOverrides.cs`, `AC_Canal420_Humanoid.controller` | — | — | — | — | — | [ASSET_INVENTORY.md](../Art/ASSET_INVENTORY.md) | Fix 8 unbound character anim curves + Prefab Graduation slot pipeline | Blocked on `B4-02` |

### Phase 5 — Documentation Consolidation & Commercial Release Automation (`B5-01`..`B5-02`)
| Block ID | Related Finding IDs | Status | Started / Completed (UTC) | Affected Files | Modifications | Tests Executed | Results | Regressions | Corrections | Evidence Links | Pending Work | Next Action |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `B5-01` | `BUILD-003`, `BUILD-006`, `BUILD-007` | `Pending` | — / — | `Canal420BuildHelper.cs`, `IPlatformService.cs`, `Assets/link.xml`, `Build Profiles/*`, `ProjectSettings.asset`, `Tools/sign_notarize_macos.sh` | — | — | — | — | — | [DECISIONS.md](DECISIONS.md) | Win/Mac batch builds, SemVer, signing script, Steamworks interface (`PDR-P04`) | Blocked on Phases 2–4 |
| `B5-02` | `BUILD-009`, `HYGIENE-008`, `GAMEPLAY-007`, `LIGHT-007` | `Pending` | — / — | All 15 canonical `.md` docs + CSV companions | — | — | — | — | — | [Docs/README.md](../README.md) | Sync all 15 docs with post-Stage-2 state + `0` broken links gate | Blocked on `B5-01` |

### Phase 6 — Final Validation, Walkthrough Tests & Stage 3 Handoff (`B6-01`..`B6-02`)
| Block ID | Related Finding IDs | Status | Started / Completed (UTC) | Affected Files | Modifications | Tests Executed | Results | Regressions | Corrections | Evidence Links | Pending Work | Next Action |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `B6-01` | `QA-002`, `QA-010`, `AUDIO-008` | `Pending` | — / — | `Assets/Tests/PlayMode/` (4 Day walkthroughs + `PerformanceBenchmarkTests.cs`) | — | — | — | — | — | [TESTING.md](../QA/TESTING.md) | Genuine `REG-01..27` walkthroughs + `Unity.PerformanceTesting` (`PROF-CPU`, `VIS-01..12`) | Blocked on `B2-03`, `B3-04`, `B3-05`, `B5-02` |
| `B6-02` | `ADR-009`, `ADR-011`, `ADR-012` | `Pending` | — / — | Stage 2 exit logs & standalone smoke builds | — | — | — | — | — | [BOOST_HANDOFF.md](BOOST_HANDOFF.md) | Full 5-Replay Stage 2 exit gate + Windows/macOS smoke launch -> Stage 3 Handoff | Blocked on `B6-01` |

---

## 4. Mandatory Verification Gates Between Phases (Stage 2 Entry & Exit Criteria)

Every Stage 2 block must record pass/fail evidence against the applicable gates below:

1. **Serialized C# Build Gate:** `dotnet build "Assembly-CSharp.csproj" && dotnet build "Assembly-CSharp-Editor.csproj"` (under `canal420_build.lock`) -> **0 errors, 0 warnings**.
2. **Scene & Geometry Gate (whenever scene/builder/materials/lighting/colliders change):** `MenuBuildResidence` (or manual-override-safe rebuild) -> `MenuBakeOcclusionCulling` -> `ValidateAllBatch` (`0` errors) -> `AuditSceneGeometry` (`0` errors).
3. **Automated Regression Gate:** All `26` EditMode tests (`Canal420LightingTests`) + all `7` PlayMode tests (`Canal420PlayModeTests`) + any new characterization/regression tests added in Stage 2 (running with isolated test persistence so user `PlayerPrefs` is never polluted).
4. **Inviolable Preservation Gate:** Confirm `main` untouched (`a585949`), audio identity untouched (`ADR-005`), Santos 1990s chiaroscuro preserved (`ADR-006`), `10/09/1994` ambiguity untouched (`ADR-007`), and zero manual art regressions (`ADR-003`).
5. **Documentation Sync Gate:** Update affected canonical docs (`AGENTS.md`, `ARCHITECTURE.md`, `MAPA_MENTAL_OPERACIONAL.md`, `Docs/Production/DECISIONS.md`, `PROJECT_STATUS.md`, and this tracker) in the same delivery, with `0` broken relative links.

---

## 5. Continuity Log (Chronological Audit & Handoff Entries)

| Timestamp (UTC) | Stage / Wave | Actor | Event / Milestone | Evidence / Reference |
|---|---|---|---|---|
| `2026-12-16 02:24` | Stage 1 — Wave 0 | `@coordinator` | Swarm initialized; Wave 0 preflight assigned to `@custodian` and `@unityqa`. | Board `#2`, `#3` |
| `2026-12-16 02:25` | Stage 1 — Policy | `@coordinator` | English canonical documentation policy confirmed across all repository deliverables (preserving C# symbols, PT-BR `MenuItem` literals, and verbatim PT-BR narrative quotes). | Board `#4` |
| `2026-12-16 02:28` | Stage 1 — Wave 0 | `@custodian` | Baseline `C420-AUDIT-20261216-5c74d55` locked; 1,781 pre-audit files hashed before first write (`ab7b72874755...`). | `Docs/Audit/Evidence/PREFLIGHT_MANIFEST.json`, Board `#5` |
| `2026-12-16 02:30` | Stage 1 — Wave 0 | `@unityqa` | Side-effect classification of all 33 tests & validators completed; worker MCP blocked -> confirmed `instance_count: 0` by `@coordinator`. | `Docs/Audit/Evidence/UNITY_PREFLIGHT.json`, Board `#6`, `#7` |
| `2026-12-16 02:32` | Stage 1 — Wave 1 | `@coordinator` | Wave 1 launched across 6 parallel specialists (`@systems`, `@environment`, `@runtime`, `@render`, `@custodian`, `@unityqa`). | Board `#7`–`#13` |
| `2026-12-16 02:38` | Stage 1 — Wave 1 | `@custodian` | Completed Domain 11, §5 Documentation Audit, and §10.3 Settings Audit (`BUILD-001`..`BUILD-010`). | `Docs/Audit/Evidence/WAVE1_CUSTODIAN_D11.md`, Board `#14` |
| `2026-12-16 02:41` | Stage 1 — Early Records | `@custodian` | Initialized `Docs/Production/DECISIONS.md` (`ADR-001`..`ADR-012`) and `Docs/Production/RESTRUCTURING_PROGRESS.md` (this tracker). | `Docs/Production/DECISIONS.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md` |
| `2026-12-16 02:55` | Stage 1 — Wave 1 Complete | Wave 1 Specialists | Completed all 6 Wave 1 specialist reports (`102` findings across Domains 01–11), Checks A & B1–B4, `MIGRATION_MANIFEST_DRAFT.json`, and `VIS-01..10` Metal 4 captures. | `Docs/Audit/Evidence/*`, `Docs/Performance/Evidence/*` |
| `2026-12-16 17:35` | Stage 1 — Wave 2 Complete | Stage 1 Subagent | Completed all 15 canonical English repository docs (`TECHNICAL_AUDIT.md`, `RESTRUCTURING_PLAN.md`, `PERFORMANCE_BASELINE.md`, `TESTING.md`, `PROJECT_STATUS.md`, `BOOST_HANDOFF.md`, `Docs/README.md`, plus synced `DECISIONS.md` `PDR-P01..12`, `ROADMAP.md`, and `RESTRUCTURING_PROGRESS.md` `B0-01..B6-02`). Queued for Wave 3 Independent Review (Domain 12). | [Docs/README.md](../README.md), [TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md) |
| `2026-12-16 18:35` | Stage 1 — Wave 3 Complete & Final Integrity Gate | Fresh Independent Reviewer (`DeepInvestigator`) + Stage 1 Finalizer | Independent verification of `33/33` P0/P1 + removals + `15/15` sampled P2/P3 (`0` false positives), `git diff AGENTS.md`, cold-read of `BOOST_HANDOFF.md`, cross-doc harmonization (`102/102` Findings, `26/26` Blocks, `0` broken relative links), and final `PREFLIGHT_MANIFEST.json` + `.plist` integrity verification (`1,779/1,781` byte-identical + 2 authorized root docs; `0` staged/non-doc edits; `main` @ `a585949`). Single Stage 1 Verdict issued: **`READY WITH CONDITIONS`**. Stage 2 remains unstarted (`0/26` `Pending`). | [TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md) (§9), [BOOST_HANDOFF.md](BOOST_HANDOFF.md) |
