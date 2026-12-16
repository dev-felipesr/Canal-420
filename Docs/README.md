# Canal 420 — Documentation Index & Navigation Hub (`Docs/README.md`)

- **Document ID:** Doc 15 (`Docs/README.md`)
- **Audit Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Repository Revision:** Branch `experimental/nova-versao`, HEAD `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`main` untouched at `a585949`)
- **Engine / Scene:** Unity 6 (`6000.5.0f1`) · URP `17.5.0` Forward+ · Single Scene `Assets/Scenes/SampleScene.unity` (`Greybox_Arquitetura_v53`)
- **Language Policy (`ADR-010`):** All 15 canonical engineering/production documents are maintained in **English** (preserving C# identifiers, filenames, literal PT-BR Unity `MenuItem` paths, and verbatim PT-BR narrative quotes). The official in-game Brazilian Portuguese script catalog [roteiro_completo_canal_420.md](../roteiro_completo_canal_420.md) is strictly preserved verbatim in PT-BR.

---

## 1. Canonical 15-Document Suite & Companion Artifacts

| Doc # | Document | Relative Link | Primary Responsibility | Consult When... | Maintenance Trigger | Upstream Dependencies | Current Status |
|---|---|---|---|---|---|---|---|
| **01** | **Master Technical Audit** | [TECHNICAL_AUDIT.md](Audit/TECHNICAL_AUDIT.md) | Consolidated 12-domain audit, `102` findings catalog, §12 ledger, §15 28-dimension maturity scores, §9 Wave 3 Review | Reviewing technical debt, priorities, maturity baseline, or audit sign-off | Post-Stage 3 re-scoring | Wave 0/1 `Docs/Audit/Evidence/*` + Wave 3 | Stage 1 Complete (`READY WITH CONDITIONS`) |
| **02** | **Master Restructuring Plan** | [RESTRUCTURING_PLAN.md](Production/RESTRUCTURING_PLAN.md) | Executable Stage 2 blueprint (Phases 0–6, `26` blocks `B0-01`..`B6-02`), dependency graph, §10.2 & §10.3 matrices | Planning or executing any Stage 2 refactoring/optimization block | Developer PDR approvals; scope/dependency adjustments | Doc 01, Doc 10, `MIGRATION_MANIFEST_DRAFT.json` | Proposed Blueprint *(0/26 Executed)* |
| **03** | **Performance & Visual Baseline** | [PERFORMANCE_BASELINE.md](Performance/PERFORMANCE_BASELINE.md) | Hardware/stack specs, `98.30 MB` memory, batching stats, `VIS-01..10` captures, `VIS-11..12` specs, `N/A` counters & acceptance gates | Profiling, tuning URP/shaders/lighting/CPU/VRAM, or validating visual deltas | Any Stage 2 rendering/CPU/VRAM block (`B1-03`, `B3-01..05`, `B6-01`) | `RENDER_TELEMETRY_AND_CAPTURES.json`, `BASELINE_METRICS_SUMMARY.csv` | Locked Stage 1 Baseline |
| **04** | **Software Architecture** | [ARCHITECTURE.md](../ARCHITECTURE.md) | Verified current C# topology (`42` scripts, 1 circular SCC, `DayManager`, events, singletons) vs Stage 2 target architecture | Refactoring runtime C#, extracting services, introducing `.asmdef` or 12-day schemas | Any runtime architectural change (`B2-01`..`B2-05`) | C# source (`Assets/Scripts/`), `WAVE1_SYSTEMS_D01_D09.md` | Verified Baseline (`5c74d55`) |
| **05** | **Agent Operational Manual** | [AGENTS.md](../AGENTS.md) | Inviolable rules, active Editor hook warnings, routing map, build/test commands, system contracts | **MANDATORY BEFORE EVERY EDIT** by any developer or AI agent | Every change affecting constraints, hooks, commands, or invariants | All canonical docs + C# source | Active Operational Authority |
| **06** | **Operational Mental Map** | [MAPA_MENTAL_OPERACIONAL.md](../MAPA_MENTAL_OPERACIONAL.md) | Live initialization hooks, state ownership, event bus, Days 1–4 flows, modals, impact matrix, invariants | Tracing runtime side effects, progression rules, or cross-script impact | Every gameplay, modal, hook, or progression change | Doc 04, C# source, `roteiro_completo_canal_420.md` | Verified Baseline (`5c74d55`) |
| **07** | **Graybox & Persistence Reference** | [GRAYBOX.md](Art/GRAYBOX.md) | Procedural builder architecture (`19,504` LOC), `v2`–`v53` history, `PropSelectionRoot`, Check B3 §11 persistence matrix, override roadmap | Editing `SampleScene.unity`, builders, props, pivots, or manual-edit persistence | Any builder, room overhaul, or persistence change (`B0-01`, `B4-01..03`) | `WAVE1_ENVIRONMENT_D02_D05.md`, `GRAYBOX_PERSISTENCE_EXPERIMENT.json` | Verified Baseline (`5c74d55`) |
| **08** | **Room-by-Room Asset Inventory** | [ASSET_INVENTORY.md](Art/ASSET_INVENTORY.md) (+ [CSV](Art/ASSET_INVENTORY.csv)) | `52`-row room/asset taxonomy (`production-ready procedural` to `replacement recommended`), polycounts, P1 art upgrade queue | Planning 3D model swaps, room overhauls, or orphan cleanup | Any asset graduation, room overhaul, or orphan removal (`B1-01`, `B4-02..03`, M05) | Doc 07, `SampleScene.unity` YAML | Verified Baseline (`5c74d55`) |
| **09** | **Testing & Regression Matrix** | [TESTING.md](QA/TESTING.md) | All `33` tests + `3` validators, side-effect tiers (Cat A/B/C), baseline results, `QA-001..010`, `REG-01..27`, `PROF-CPU`/`TEST-PHYS`/`TEST-AUD`, Stage 3 replays | Running tests safely, writing new tests, fixing CI, or running Stage 3 replays | Any test/validator change (`B0-02`, `B0-03`, `B2-03`, `B6-01`) | `UNITY_PREFLIGHT.json`, `EDITMODE_ISOLATED_RUN_RESULTS.json`, `WAVE1_UNITYQA_D10.md` | Verified Baseline (`5c74d55`) |
| **10** | **Decision Records (ADRs / PDRs)** | [DECISIONS.md](Production/DECISIONS.md) | `12` established binding decisions (`ADR-001`..`012`) & `12` proposed Stage 2 decisions (`PDR-P01`..`P12`) awaiting approval | Checking creative/technical constraints or adjudicating Stage 2 policy choices | Every developer approval, rejection, or superseding architecture decision | Doc 01, Doc 02, developer directives | Active (`ADR` Locked; `PDR` Pending Approval) |
| **11** | **Project Status (Dashboard Source)** | [PROJECT_STATUS.md](Production/PROJECT_STATUS.md) | Structured snapshot separating `Verified`, `Implemented`, and `Planned` across days, rooms, systems, tests, builds, milestones | Checking overall project state without reading deep reports | At every Stage 2 phase exit and milestone completion | Docs 01–10, 12, 13 | Stage 1 Snapshot (`2026-12-16`) |
| **12** | **Production Roadmap** | [ROADMAP.md](Production/ROADMAP.md) | Milestone-driven commercial path (`M01`–`M13`) from Stage 2 through Demo, Vertical Slice, Hybrid Art, 12-Day Campaign & Steam Launch | Sequencing post-Stage-2 production milestones and commercial gates | Milestone transitions or scope changes | Docs 01, 02, 08, 10 | Active Strategic Roadmap |
| **13** | **Restructuring Progress Tracker** | [RESTRUCTURING_PROGRESS.md](Production/RESTRUCTURING_PROGRESS.md) | Live per-block ledger (`B0-01`..`B6-02`) tracking timestamps, files, commands, results, regressions, and continuity log | **MANDATORY BEFORE/AFTER EVERY STAGE 2 BLOCK** | Start and completion of every Stage 2 block & stage handoff | Doc 02 (`RESTRUCTURING_PLAN.md`) | Live Operational Ledger (`0/26` Done) |
| **14** | **Stage 2 Boost Handoff & Stage 3 Guide** | [BOOST_HANDOFF.md](Production/BOOST_HANDOFF.md) | Self-contained cold-start manual (Items A–J), full `B0-01` implementation blueprint, recovery playbook, and Stage 3 verification spec | Starting Stage 2 cold, resuming after session reset, or executing Stage 3 | Stage transitions or `B0-01` / recovery procedure updates | Docs 01, 02, 03, 05, 09, 10, 13 | Verified by Wave 3 Cold-Read |
| **15** | **Documentation Index** | [README.md](README.md) *(this file)* | Central navigation hub, role-based reading tracks, evidence archive directory | First entry point into `Docs/` for any human or AI contributor | Whenever canonical docs are added, renamed, or reorganized (`B5-02`) | All 14 sibling canonical docs | Active Hub |
| **Script** | **Official PT-BR Game Script (Verbatim)** | [roteiro_completo_canal_420.md](../roteiro_completo_canal_420.md) | Verbatim Brazilian Portuguese dialogue, 9 documents, prompts, HUD, UI, CRT tickers (`1,007` lines) | Auditing or updating any player-visible narrative/UI text (`ADR-007`) | Any approved player-visible PT-BR text change | Runtime C# & `Canal420GreyboxBuilder.cs` | Active Authoritative PT-BR Script |

---

## 2. Role-Based Reading Tracks

### 1. New Developer (Onboarding)
1. [AGENTS.md](../AGENTS.md) (§0–§4) -> 2. [PROJECT_STATUS.md](Production/PROJECT_STATUS.md) -> 3. [DECISIONS.md](Production/DECISIONS.md) -> 4. [ARCHITECTURE.md](../ARCHITECTURE.md) -> 5. [TESTING.md](QA/TESTING.md) (§1–§2) -> 6. [ROADMAP.md](Production/ROADMAP.md)

### 2. AI Coding Agent (General Session — Matches `AGENTS.md` §0.2)
1. [AGENTS.md](../AGENTS.md) *(mandatory)* -> 2. [MAPA_MENTAL_OPERACIONAL.md](../MAPA_MENTAL_OPERACIONAL.md) -> 3. [DECISIONS.md](Production/DECISIONS.md) -> 4. Domain-specific doc from `AGENTS.md` §0.4 Routing Map -> 5. [TESTING.md](QA/TESTING.md) (before running any command)

### 3. Stage 2 Implementation Agent (`BOOST_HANDOFF.md` — Canonical Filename)
1. [AGENTS.md](../AGENTS.md) -> 2. [MAPA_MENTAL_OPERACIONAL.md](../MAPA_MENTAL_OPERACIONAL.md) -> 3. [DECISIONS.md](Production/DECISIONS.md) *(verify PDR approvals; never infer approval!)* -> 4. [BOOST_HANDOFF.md](Production/BOOST_HANDOFF.md) *(complete A–J + Block `B0-01`)* -> 5. [RESTRUCTURING_PROGRESS.md](Production/RESTRUCTURING_PROGRESS.md) -> 6. [RESTRUCTURING_PLAN.md](Production/RESTRUCTURING_PLAN.md) *(assigned block)*

### 4. Stage 3 Independent Verification Reviewer (Fresh, Independent, No Swarm — `ADR-009`)
1. [BOOST_HANDOFF.md](Production/BOOST_HANDOFF.md) (§K) -> 2. [TECHNICAL_AUDIT.md](Audit/TECHNICAL_AUDIT.md) -> 3. [TESTING.md](QA/TESTING.md) (§9 Replays 1–5) -> 4. [PERFORMANCE_BASELINE.md](Performance/PERFORMANCE_BASELINE.md) (§6–§8) -> 5. [PREFLIGHT_MANIFEST.json](Audit/Evidence/PREFLIGHT_MANIFEST.json) & [RESTRUCTURING_PROGRESS.md](Production/RESTRUCTURING_PROGRESS.md)

### 5. Gameplay & Narrative Programmer
1. [AGENTS.md](../AGENTS.md) -> 2. [ARCHITECTURE.md](../ARCHITECTURE.md) -> 3. [MAPA_MENTAL_OPERACIONAL.md](../MAPA_MENTAL_OPERACIONAL.md) -> 4. [roteiro_completo_canal_420.md](../roteiro_completo_canal_420.md) -> 5. [WAVE1_SYSTEMS_D01_D09.md](Audit/Evidence/WAVE1_SYSTEMS_D01_D09.md) -> 6. [TESTING.md](QA/TESTING.md) (§6 `REG-01..27`)

### 6. Environment Artist / Technical Artist
1. [AGENTS.md](../AGENTS.md) (§0.2 hook warnings!) -> 2. [GRAYBOX.md](Art/GRAYBOX.md) -> 3. [ASSET_INVENTORY.md](Art/ASSET_INVENTORY.md) (+ [CSV](Art/ASSET_INVENTORY.csv)) -> 4. [DECISIONS.md](Production/DECISIONS.md) (`ADR-001..004`, `ADR-006`) -> 5. [MIGRATION_MANIFEST_DRAFT.json](Audit/Evidence/MIGRATION_MANIFEST_DRAFT.json)

### 7. Audio Engineer
1. [DECISIONS.md](Production/DECISIONS.md) (**`ADR-005` — Inviolable Audio Preservation**) -> 2. [AGENTS.md](../AGENTS.md) (§0.3 audio invariants) -> 3. [WAVE1_RUNTIME_D03_D07_D08.md](Audit/Evidence/WAVE1_RUNTIME_D03_D07_D08.md) (§3 Domain 08) -> 4. [TESTING.md](QA/TESTING.md) (`TEST-AUD-01..02`)

### 8. Lighting & Shader Specialist
1. [PERFORMANCE_BASELINE.md](Performance/PERFORMANCE_BASELINE.md) -> 2. [WAVE1_RENDER_D04_D06.md](Audit/Evidence/WAVE1_RENDER_D04_D06.md) -> 3. [DECISIONS.md](Production/DECISIONS.md) (`ADR-006`, `PDR-P10`) -> 4. Visual baseline captures under `Docs/Performance/Evidence/Captures/VIS-01..VIS-10*.png` and surviving v49 refs under [Docs/Luz-v49/](Luz-v49/sete-comodos.png)

### 9. QA & Test Engineer
1. [TESTING.md](QA/TESTING.md) -> 2. [UNITY_PREFLIGHT.json](Audit/Evidence/UNITY_PREFLIGHT.json) -> 3. [EDITMODE_ISOLATED_RUN_RESULTS.json](Audit/Evidence/EDITMODE_ISOLATED_RUN_RESULTS.json) -> 4. [GRAYBOX_PERSISTENCE_EXPERIMENT.json](Audit/Evidence/GRAYBOX_PERSISTENCE_EXPERIMENT.json) -> 5. [WAVE1_UNITYQA_D10.md](Audit/Evidence/WAVE1_UNITYQA_D10.md)

### 10. Performance Engineer (CPU / GPU / Memory)
1. [PERFORMANCE_BASELINE.md](Performance/PERFORMANCE_BASELINE.md) -> 2. [BASELINE_METRICS_SUMMARY.csv](Performance/Evidence/BASELINE_METRICS_SUMMARY.csv) -> 3. [RENDER_TELEMETRY_AND_CAPTURES.json](Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json) -> 4. [WAVE1_RENDER_D04_D06.md](Audit/Evidence/WAVE1_RENDER_D04_D06.md) & [WAVE1_RUNTIME_D03_D07_D08.md](Audit/Evidence/WAVE1_RUNTIME_D03_D07_D08.md) -> 5. [RESTRUCTURING_PLAN.md](Production/RESTRUCTURING_PLAN.md) (Phase 3 & §4)

### 11. Build & Release Engineer
1. [WAVE1_CUSTODIAN_D11.md](Audit/Evidence/WAVE1_CUSTODIAN_D11.md) -> 2. [RESTRUCTURING_PLAN.md](Production/RESTRUCTURING_PLAN.md) (`B5-01`, §4 Project Settings Matrix) -> 3. [DECISIONS.md](Production/DECISIONS.md) (`ADR-011`, `PDR-P01`..`P06`) -> 4. [ROADMAP.md](Production/ROADMAP.md) (`M10`–`M13`)

---

## 3. Evidence & Historical Archive Directory

- **Wave 0 & Wave 1 Audit Evidence (`Docs/Audit/Evidence/`):**
  - Manifests & Empirical JSONs: [PREFLIGHT_MANIFEST.json](Audit/Evidence/PREFLIGHT_MANIFEST.json), [UNITY_PREFLIGHT.json](Audit/Evidence/UNITY_PREFLIGHT.json), [DOTNET_BUILD_RESULT.json](Audit/Evidence/DOTNET_BUILD_RESULT.json), [EDITMODE_ISOLATED_RUN_RESULTS.json](Audit/Evidence/EDITMODE_ISOLATED_RUN_RESULTS.json), [GRAYBOX_PERSISTENCE_EXPERIMENT.json](Audit/Evidence/GRAYBOX_PERSISTENCE_EXPERIMENT.json), [MIGRATION_MANIFEST_DRAFT.json](Audit/Evidence/MIGRATION_MANIFEST_DRAFT.json)
  - Specialist Wave 1 Reports: [WAVE1_SYSTEMS_D01_D09.md](Audit/Evidence/WAVE1_SYSTEMS_D01_D09.md), [WAVE1_ENVIRONMENT_D02_D05.md](Audit/Evidence/WAVE1_ENVIRONMENT_D02_D05.md), [WAVE1_RUNTIME_D03_D07_D08.md](Audit/Evidence/WAVE1_RUNTIME_D03_D07_D08.md), [WAVE1_RENDER_D04_D06.md](Audit/Evidence/WAVE1_RENDER_D04_D06.md), [WAVE1_UNITYQA_D10.md](Audit/Evidence/WAVE1_UNITYQA_D10.md), [WAVE1_CUSTODIAN_D11.md](Audit/Evidence/WAVE1_CUSTODIAN_D11.md)
- **Performance Telemetry & Captures (`Docs/Performance/Evidence/`):**
  - [BASELINE_METRICS_SUMMARY.csv](Performance/Evidence/BASELINE_METRICS_SUMMARY.csv), [RENDER_TELEMETRY_AND_CAPTURES.json](Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json), and 10 `1920×1080` Metal 4 captures (`VIS-01`..`VIS-10` under `Docs/Performance/Evidence/Captures/`).
- **Historical Visual References (`Docs/Luz-v49/`):** [antes-depois.png](Luz-v49/antes-depois.png), [sete-comodos.png](Luz-v49/sete-comodos.png) *(sole surviving v49 visual captures; historical v49 HTML/CSV and `Docs/RoomOverhaul/*` files are confirmed absent from disk and Git history)*.
