# Architectural & Production Decision Records (ADRs / PDRs) — Canal 420

- **Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Repository Revision:** Branch `experimental/nova-versao`, HEAD `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`5c74d55`), `main` intact at `a585949`
- **Last Updated:** `2026-12-16` (Stage 1 Audit — Early Records Initialization)
- **Maintainer Role:** `@custodian` (synchronized across all audit and implementation stages)
- **Canonical Language:** English (preserving C# identifiers, filenames, literal PT-BR Unity `MenuItem` paths, and verbatim PT-BR narrative text where quoted)

---

## 1. Governance & Epistemic Boundaries

This document serves as the permanent institutional memory for architectural, artistic, engineering, and production decisions in **Canal 420**. To prevent drift between agents and across development stages, every record strictly separates:

1. **Verified Current Implementation:** Facts directly verified in C# source (`Assets/Scripts/`), scene YAML (`Assets/Scenes/SampleScene.unity`), `ProjectSettings/`, `Packages/`, and `Docs/Audit/Evidence/PREFLIGHT_MANIFEST.json` (`1,781` tracked files; aggregate SHA-256 `ab7b72874755cceb26737dfa7b5dfecf145aaf33a360659f1556cfa23ac8e770`).
2. **Historical Claims / Missing Artifacts:** Claims inherited from `AGENTS.md`, `MAPA_MENTAL_OPERACIONAL.md`, or prior overhaul passes whose external documentation files (`Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md`, `Docs/RoomOverhaul/Revisao-manual-v53.md`, `Docs/RoomOverhaul/Canal420-Manual-v52.zip`, and `Docs/{Difusao,Luz,Visual}-v49/*.html|csv`) are absent from disk and Git history (see `BUILD-009` in `Docs/Audit/Evidence/WAVE1_CUSTODIAN_D11.md`).
3. **Established Decisions (`ADR-001`..`ADR-012`):** Binding project direction set by the developer and operational governance. Agents must **not** contradict or silently reverse these without explicit developer approval and a superseding ADR.
4. **Proposed Decisions (`Section 4`):** Recommendations emerging from the Stage 1 Technical Audit that remain **Pending Developer Approval** until Stage 1 consolidation and Stage 2 authorization.

---

## 2. Decision Index

| ID | Title | Scope | Known Date | Status |
|---|---|---|---|---|
| `ADR-001` | Retain Procedural Construction Pipeline Through Commercial Release | Architecture / Environment | Pre-2026-12-16 (v2–v53) | **Established (Active)** |
| `ADR-002` | Hybrid Modeling Strategy (Procedural Architecture/Reusables + Dedicated/Hybrid Hero/Organic/Narrative Assets) | Art / Technical Art | 2026-12-14..16 (v50–v53) | **Established (Active)** |
| `ADR-003` | Preserve Manual Modifications and Intentional Imperfections/Asymmetry | Environment / Level Art | 2026-12-15 (v52–v53) | **Established (Active)** |
| `ADR-004` | Separate Editor Editability (`PropSelectionRoot`) from Runtime/Export Optimization (`Canal420ProcessGameScene` / `Lote_*`) | Environment / Rendering | 2026-12-15 (v52–v53) | **Established (Active)** |
| `ADR-005` | Preserve Restored Original Audio Identity (No Artistic Overhaul, Remaster, or Replacement) | Audio / Direction | Pre-2026-12-16 | **Established (Active — Inviolable)** |
| `ADR-006` | Brazilian Coastal 1990s (Santos/SP, Baixada Santista) Artistic and Cultural Identity | Art / Narrative / Setting | Project Inception | **Established (Active)** |
| `ADR-007` | Preserve Intentional Narrative Ambiguity Around `10/09/1994` in the Days 1–4 Demo | Narrative / Design | Project Inception | **Established (Active — Inviolable)** |
| `ADR-008` | Architectural Preparation for a 12-Day Commercial Campaign (~15 min/day, ~3h Total) | Gameplay / Production | 2026-12-16 (Stage 1 Scope) | **Established (Active — Target Architecture)** |
| `ADR-009` | Independent Three-Stage Governance (Stage 1 Audit -> Stage 2 Implementation -> Stage 3 Fresh Independent Verification) | Engineering Governance | 2026-12-16 (clarified Stage 1.5) | **Established (Active)** |
| `ADR-010` | Permanent Repository Documentation as Cross-Agent Institutional Memory | Governance / Documentation | 2026-12-16 (Policy Update #4) | **Established (Active)** |
| `ADR-011` | Preserve `main` (`a585949`) Untouched While Developing on `experimental/nova-versao` | VCS / Release Safety | 2026-11-25 (`a585949`) | **Established (Active — Inviolable)** |
| `ADR-012` | Lock Current Local Workspace Baseline (`C420-AUDIT-20261216-5c74d55`) as Primary Reference | Audit / Baseline Control | 2026-12-16 | **Established (Active)** |

---

## 3. Established Decisions (`ADR-001`–`ADR-012`)

---

### `ADR-001` — Retain Procedural Construction Pipeline Through Commercial Release
- **ID:** `ADR-001`
- **Known Date:** Pre-2026-12-16 (evolved through `Greybox_Arquitetura_v2`..`v53`; reaffirmed 2026-12-16)
- **Context:** The entire single-scene residence (`Assets/Scenes/SampleScene.unity`, `5,414` GameObjects, `509` procedural meshes under `Assets/Meshes/`, `127` `.mat` files, `42` detail PNGs under `Assets/Textures/Generated/Details/`, `13` retro surface textures, and `4` 17-bone character rigs) is generated and wired by C# Editor builders (`Canal420GreyboxBuilder.cs`, `Canal420PropDetailBuilders.cs`, `Canal420CharacterModelBuilder.cs`, `Canal420RetroSurfaceGenerator.cs`, `Canal420PrintDetailsGenerator.cs` — part of the `27,050` LOC under `Assets/Scripts/Editor/`).
- **Problem:** Whether to abandon C# procedural construction in favor of a purely manual Unity scene/prefab workflow before commercial release, or retain and harden the procedural pipeline.
- **Alternatives:**
  1. Freeze `SampleScene.unity` as a purely manual scene and retire `Canal420GreyboxBuilder.cs` (loses deterministic wiring, automated invariant verification, and rapid parametric room/prop iteration across a 12-day campaign).
  2. Migrate to third-party DCC-first level authoring (Blender/ProBuilder) for every wall, trim, light, and trigger (excessive solo-developer overhead and high regression risk against 33 existing automated tests).
  3. **Retain procedural construction as the backbone** while introducing safe manual-override persistence and hybrid hero-asset injection (`ADR-002`, `ADR-003`).
- **Decision:** Retain C# procedural construction through commercial release as the structural and wiring backbone of the residence.
- **Justification:** For a solo indie developer targeting a single evolving residence across 12 days, deterministic C# construction enforces exact spatial invariants (`13.20m x 12.20m`, `H=2.74m`, climax clear zone, light/probe counts, normalized IDs) and integrates directly with `Canal420SceneValidator` and `Canal420LightingTests`.
- **Consequences:**
  - Structural/wiring changes continue to live in C# source code as the canonical source of truth.
  - Because `Canal420GreyboxBuilder.MenuBuildResidence()` currently overwrites the scene from scratch (`BUILD-008`), manual-edit persistence mechanisms must be audited (Wave 1 `@environment`) and hardened in Stage 2.
  - `VersionMarkerName` (`Greybox_Arquitetura_v53` at `Canal420GreyboxBuilder.cs:88`) and `LegacyVersionMarkers` (`v2..v52`) remain synchronized with `Canal420SceneValidator.cs` and `Canal420LightingTests.cs`.
- **Risks:** Uncaptured Inspector/Scene-view manual edits can be lost on rebuild or `[InitializeOnLoad]` auto-rebuild (`TryAutoBuildOnceOnLoad`); builder script size (`7,524` lines in `Canal420GreyboxBuilder.cs` alone) creates maintenance drag if left monolithic.
- **Status:** **Established (Active)**

---

### `ADR-002` — Hybrid Modeling Strategy (Procedural Architecture & Reusables + Dedicated/Hybrid Hero, Organic & Narrative Assets)
- **ID:** `ADR-002`
- **Known Date:** 2026-12-14..2026-12-16 (evidenced in `v50` Room 1 Overhaul, `v51` Room 3 Overhaul, and `v53` manual review; formalized 2026-12-16)
- **Context:** Verified codebase currently constructs all architecture, furniture, props, and 4 humanoid characters procedurally in C# (`509` `.asset` meshes + `4` rigged character `.asset` meshes, zero `.fbx`/`.blend` models under `Assets/`). While procedural architecture, moldings, doors, frames, and repeated utilitarian hardware achieve clean precision and alignment, organic silhouettes (characters, soft fabrics, hero focal props, narrative focal pieces) hit diminishing returns when hand-coded as raw vertex arrays in C#.
- **Problem:** How to elevate visual quality to commercial USD 9.90 Steam horror standards without sacrificing procedural structural reliability or blowing up solo-dev production budgets.
- **Alternatives:**
  1. 100% C# procedural vertex generation for every organic prop and character (slow iteration, stiff silhouettes, high code complexity).
  2. Replace the entire house with external DCC/Asset Store kits (breaks architectural coherence, Santos 1990s authenticity, lighting bounds, and validator contracts).
  3. **Hybrid strategy:** Keep procedural generation for architecture, lighting/probe placement, trim, doors, hardware, and reusable parametric structures, while introducing dedicated/hybrid authored meshes or prefabs for hero, organic, and key narrative assets.
- **Decision:** Adopt a hybrid modeling strategy combining procedural architecture/reusables with dedicated or hybrid authored meshes/prefabs for hero, organic, and narrative focal assets.
- **Justification:** Focuses limited solo-developer artistic bandwidth on player focal points (characters/apparitions, CRT television, portrait, safe, doll, beds/fabrics, hero domestic props) while keeping deterministic spatial accuracy on walls, arches, doors, and collider envelopes.
- **Consequences:**
  - The procedural builder must cleanly support external prefab/mesh slots without breaking `PropSelectionRoot`, `BatchRoomDetails`, or `Canal420SceneValidator` watertight/grounding invariants.
  - Asset classification (`Docs/Art/ASSET_INVENTORY.md`, Wave 2) will separate procedural-keep assets from upgrade/replace candidates.
- **Risks:** Visual style mismatch (texel density, shader response, normal/roughness language) if imported assets bypass `Canal420/LowPolyDirtyLit` retro surface conventions or ignore physical scale/pivot contracts.
- **Status:** **Established (Active)**

---

### `ADR-003` — Preserve Manual Authoring Modifications and Intentional Imperfections/Asymmetry
- **ID:** `ADR-003`
- **Known Date:** 2026-12-15 (`v52`/`v53` manual review cited in `AGENTS.md:208,223` and `MAPA_MENTAL_OPERACIONAL.md:6-10,25,530`; reaffirmed 2026-12-16)
- **Context:** Historical notes in `AGENTS.md:208,223` and `MAPA_MENTAL_OPERACIONAL.md:8,25,530` record deliberate author placements, removals, and lived-in asymmetries (e.g., master bedroom keeping two equal-volume pillows, one pair of earrings, four wardrobe leaves with three hinges each, empty coat rack, and specific prop removals such as `Espelho_Penteadeira_Comoda`, `Lixeira_Quarto`, `Cesto_Roupas_Quarto`; entryway coat stand holding only the umbrella; living room bookshelf repeating Margaret's portrait turned toward the wall; doors without lower kickplates; clear rug centers; sparse/austere East Wing). *Note:* The companion files `Docs/RoomOverhaul/Revisao-manual-v53.md` and `Canal420-Manual-v52.zip` are missing from disk/Git (`BUILD-009`), so current `SampleScene.unity` (`v53`) and `Canal420GreyboxBuilder.cs` serve as verified ground truth.
- **Problem:** Automated refactoring, "clean-up" passes, or builder regeneration can accidentally re-add removed clutter, snap intentional lived-in asymmetries back to sterile grids, or erase manual art tweaks.
- **Alternatives:**
  1. Treat builder defaults as authoritative and discard manual tweaks whenever regenerating (destroys artistic curation).
  2. **Preserve all intentional manual edits, removals, and lived-in asymmetries** as first-class invariants backed by diff/override persistence.
- **Decision:** All manual author modifications, intentional removals, and deliberate imperfections/asymmetries present in the verified `v53` baseline must be preserved across future audits, optimizations, and builder updates.
- **Justification:** Psychological horror relies on lived-in domestic specificity, negative space, and subtle visual storytelling (e.g., a portrait turned toward the wall or an intentionally sparse corridor wing); sterilizing or reverting them harms narrative tone and wastes manual authoring effort.
- **Consequences:**
  - Any Stage 2 restructuring of the builder or assets must verify zero unintended geometry/placement regressions against `C420-AUDIT-20261216-5c74d55`.
  - Stage 2 must implement a safe manual-override persistence workflow (to be specified in Wave 1 `@environment` / Wave 2 `Docs/Art/GRAYBOX.md`).
- **Risks:** Without `Revisao-manual-v53.md` on disk, distinguishing intentional asymmetry from accidental placement requires verifying directly against `SampleScene.unity`, `Canal420GreyboxBuilder.cs`, and developer confirmation where ambiguous.
- **Status:** **Established (Active)**

---

### `ADR-004` — Separate Editor Editability (`PropSelectionRoot`) from Runtime/Export Optimization (`Canal420ProcessGameScene` / `Lote_*`)
- **ID:** `ADR-004`
- **Known Date:** 2026-12-15 (`v52`/`v53`; verified in `Canal420GreyboxBuilder.cs:20-29, 1150-1215`, `PropSelectionRoot.cs`, and `SampleScene.unity`)
- **Context:** Verified inspection of `SampleScene.unity` confirms `5,414` individual GameObjects, `273` `PropSelectionRoot` (`[SelectionBase]`) assembly roots, and **`0` baked `Lote_*` mesh-batch objects** on disk. At Play Mode entry and Player Build time, `Canal420ProcessGameScene : IProcessSceneWithReport` (`callbackOrder = -100`) invokes `Canal420GreyboxBuilder.PrepareGameGeometry(scene)` on Unity's in-memory playable scene copy, stripping `PropSelectionRoot` components and running `BatchRoomDetails()` to combine eligible static room decorations into runtime `Lote_*` meshes before Unity's native static batching.
- **Problem:** Baking static combined meshes (`Lote_*`) directly into the saved editable scene destroyed artist ability to select, move, or tweak individual furniture pieces and props (such as the umbrella handle) in the Scene view.
- **Alternatives:**
  1. Pre-combine `Lote_*` meshes inside saved `SampleScene.unity` (breaks Scene-view editability and pivot preservation).
  2. Disable all room mesh combining completely (increases renderer/draw-call overhead in standalone builds).
  3. **Keep `SampleScene.unity` unbatched and editable with `PropSelectionRoot`**, performing `Lote_*` combining exclusively on the transient Play Mode / Build copy via `IProcessSceneWithReport`.
- **Decision:** Maintain strict separation between the editable saved scene (individual unbatched pieces with `PropSelectionRoot` assembly markers) and the optimized playable/exported scene copy (`Canal420ProcessGameScene` -> `BatchRoomDetails`).
- **Justification:** Preserves fast, non-destructive Scene-view editing and pivot integrity while retaining room-scoped draw-call batching at runtime and in exported builds.
- **Consequences:**
  - `SampleScene.unity` on disk must contain `0` `Lote_*` objects (audited by `Canal420LightingTests` M1).
  - Moving pivots, doors, drawers, `Porta_Forno_Pivot`, `Fita_VHS_2_Grp`, `Visor_VCR`, `Tecla_Cofre_*`, interactables, colliders, occluders, and parts crossing doorways must stay excluded from `BatchRoomDetails` and `BatchingStatic`.
  - Umbra occlusion culling (`Assets/Scenes/SampleScene/OcclusionCullingData.asset`, currently `365,142` bytes) is baked against the editable scene.
- **Risks:** `IProcessSceneWithReport` adds Play Mode entry latency and creates structural differences between Edit Mode and Play Mode hierarchies; runtime code or tests must never assume `Lote_*` exists in Edit Mode or that unbatched decoration renderers remain enabled in Play Mode.
- **Status:** **Established (Active)**

---

### `ADR-005` — Preserve Restored Original Audio Identity (No Artistic Overhaul, Remastering, or Replacement)
- **ID:** `ADR-005`
- **Known Date:** Pre-2026-12-16 (reaffirmed in Stage 1 audit mandate)
- **Context:** Following a prior artistic audio experiment that the developer explicitly rejected, the original audio identity was restored across `Assets/Audio/` (verified: **76** audio clips — `60` `.wav` and `16` `.mp3`, **76/76** with `preloadAudioData: 1` in `.meta` files), paired with `Canal420AudioManager.cs` (`4,267` LOC, `8` `AudioBus` channels, `57` active `FoleySoundId` entries / `58` including `None`, `21` acoustic occlusion slots, `7` reverb profiles, procedural `ObjectiveStepTick`, zero Day 3 phone ringing, and explicit clip-mapping invariants for `EerieLullabyHum` -> `eerie_lullaby_vocals` and `CassetteTapeHauntD2` -> `cassette_tape_haunt_d2`).
- **Problem:** Technical optimization or refactoring passes might inadvertently alter sound character, replace clips, regenerate/remaster audio files, or disrupt the psychological soundscape.
- **Alternatives:**
  1. Re-synthesize, remaster, or swap audio clips for newer stock libraries (explicitly rejected by developer).
  2. **Freeze 100% of the restored artistic audio identity** and permit only strictly transparent engineering/reliability/memory improvements (e.g., importer `loadType`/streaming tuning, mixer/bus UI exposure, serialized-clip parity checks) that preserve identical perceived output.
- **Decision:** Preserve 100% of the restored original audio files and artistic sound design; no agent may regenerate, remaster, replace, or artistically alter audio clips.
- **Justification:** Sound design is a primary pillar of Canal 420's psychological dread and already matches the developer's creative vision.
- **Consequences:**
  - All audio recommendations from Domain 08 (`@runtime`) and Domain 11 (`@custodian`, e.g., `BUILD-005` bus sliders, `BUILD-007` standalone serialized clip parity) must strictly preserve perceptual equivalence.
  - `FoleySoundId.PhoneHalfRingAborted` remains uncalled in runtime gameplay; all `.meta` files under `Assets/Audio/` maintain verified preload/import contracts unless an explicitly approved memory optimization is proven audibly identical.
- **Risks:** Overly aggressive compression settings or `Streaming` load-type changes on short looping/stinger clips could introduce audible artifacts or start latency if not validated by ear and profiler.
- **Status:** **Established (Active — Inviolable)**

---

### `ADR-006` — Brazilian Coastal 1990s (Santos/SP, Baixada Santista) Artistic and Cultural Identity
- **ID:** `ADR-006`
- **Known Date:** Project Inception (verified in `roteiro_completo_canal_420.md`, `AGENTS.md`, `Canal420PrintDetailsGenerator.cs`, `ProceduralCRTFeed.cs`)
- **Context:** Canal 420 is set at Rua das Acácias, 420, in Santos/SP (Baixada Santista, coastal São Paulo, Brazil) in October 1995 (with repressed events from September 10, 1994). The atmosphere draws on grounded Brazilian 1990s domestic materiality: CRT VHF television (`Canal 420`, `PLANTAO`, `BAIXADA`, `SANTOS 19C`), VHS cassettes (`NÃO APAGAR / 94`), microcassette answering machine, `Jornal da Baixada`, compounded pharmacy prescriptions (`clonazepam`, stimulants), ceramic tiles, wood parquet, sodium-vapor streetlights through rain-streaked glass, and dry, exhausted Brazilian Portuguese dialogue.
- **Problem:** Commercial expansion, asset upgrades, or international localization could accidentally genericize the setting into generic North American horror tropes.
- **Alternatives:**
  1. Neutralize cultural specificity into generic US/European suburban aesthetics for global markets (destroys the game's distinctive artistic identity and competitive differentiation).
  2. **Anchor all art, lighting, props, and narrative in authentic 1990s coastal Brazilian realism**, using localization (`BUILD-004`) to translate UI/subtitles/documents while keeping the setting unmistakably Santos/SP 1994–1995.
- **Decision:** Preserve authentic 1990s Baixada Santista (Santos/SP, Brazil) domestic aesthetics, material culture, and dry/exhausted psychological tone across all rooms, assets, lighting passes, and future campaign days.
- **Justification:** Cultural and period specificity is a core creative strength and commercial differentiator in the crowded USD 9.90 indie psychological horror genre.
- **Consequences:**
  - All future asset upgrades (`ADR-002`) and lighting passes must respect period-accurate 1990s Brazilian domestic fixtures, restrained chiaroscuro, and HSV light saturation `<= 0.45f`.
  - Future English/international localization (`BUILD-004`) should preserve the setting's authentic Brazilian geographic/period identity (e.g., keeping Santos/Baixada references and authentic diegetic PT-BR prop textures paired with translated inspection/document modals).
- **Risks:** Sourcing off-the-shelf 3D assets without curating materials/proportions could introduce anachronistic modern or generic American domestic fixtures.
- **Status:** **Established (Active)**

---

### `ADR-007` — Preserve Intentional Narrative Ambiguity Around `10/09/1994` in the Days 1–4 Demo
- **ID:** `ADR-007`
- **Known Date:** Project Inception (verified in `roteiro_completo_canal_420.md`, `DayManager.cs`, `AGENTS.md` §2)
- **Context:** In the Days 1–4 vertical slice / demo, Cian Nabs lives in dissociative denial (believing it is Sunday, `29/10/1995`, stressed by corporate work for Tavares), while clues gradually expose a repressed tragedy on Saturday, `10/09/1994` (`10/09`), involving Margaret and their two daughters (ages 6 and 8). The exact nature of what happened on `10/09/1994` is intentionally left ambiguous in the demo, with Cian's lines kept dry, exhausted, defensive, and telegraphic (avoiding melodrama or explicit puzzle hints).
- **Problem:** Well-meaning narrative edits, "helpful" hint text, or premature story expansion during technical refactoring could over-explain the mystery, invent canon for Days 5–12, or break the psychological horror tone.
- **Alternatives:**
  1. Clarify the `10/09/1994` mystery explicitly in Day 3/4 or add overt tutorial hints (undermines the psychological hook needed to carry a 12-day commercial campaign).
  2. **Preserve intentional ambiguity and dry PT-BR tone strictly as authored in `roteiro_completo_canal_420.md`**, treating the script as read-only during technical audits and never inventing future story canon.
- **Decision:** Preserve the exact narrative ambiguity around `10/09/1994` and the dry, exhausted tone of Cian's dialogue; architectural expansion for 12 days (`ADR-008`) must provide data-driven systems without inventing or altering story canon.
- **Justification:** Narrative restraint sustains dread across the demo and preserves authorial freedom for Days 5–12.
- **Consequences:**
  - `roteiro_completo_canal_420.md` remains strictly untouched during Stage 1 audit; any discrepancy discovered between C# and the script is logged for developer adjudication (never silently rewritten).
  - Existing tone claims must be verified directly against C# source and `roteiro_completo_canal_420.md` before proposing changes *(e.g., the historical `"Dia e mês"` safe-feedback note from pre-audit `MAPA_MENTAL_OPERACIONAL.md:611` was verified **already resolved** in `SafeBoxPuzzle.cs:726-730`, which displays `"Não. De novo."` matching `roteiro_completo_canal_420.md:851`)*. Any genuine discrepancy is flagged for developer decision rather than unilaterally altered.
- **Risks:** Overly cryptic interaction feedback can cause softlocks or player frustration if physical affordances/lighting fail to guide attention diegetically; visual/spatial readability must compensate without breaking narrative restraint.
- **Status:** **Established (Active — Inviolable)**

---

### `ADR-008` — Architectural Preparation for a 12-Day Commercial Campaign (~15 min/day, ~3h Total)
- **ID:** `ADR-008`
- **Known Date:** 2026-12-16 (commercial production target; USD 9.90 Steam release)
- **Context:** The current verified codebase implements a 4-day vertical slice (`Day 1`..`Day 4` epilogue) hardcoded across a `6,685`-line `DayManager.cs` (`Assets/Scripts/Core/DayManager.cs`), a hardcoded `1..3` day checkpoint clamp in `MainMenuUI.cs:186-200`, `PlayerPrefs`-only persistence (`BUILD-002`), hardcoded PT-BR strings (`BUILD-004`), and hardcoded scene containers (`Props_Dia1`, `Props_Dia2`, `Props_Dia3`, `Quarto_Filhas`).
- **Problem:** Scaling from 4 days to a full 12-day commercial campaign (~15 minutes per day, ~3 hours total) by continuing to copy-paste branches inside `DayManager.cs` and `Canal420GreyboxBuilder.cs` will collapse maintainability, blow up memory/scene complexity, and break saves/localization/SKU separation.
- **Alternatives:**
  1. Continue extending `DayManager.cs` and `SampleScene.unity` linearly with `Props_Dia4..Props_Dia12` and monolithic `switch (currentDay)` blocks (unsustainable coupling, high regression probability, impossible Steam Cloud saves).
  2. Rewrite the entire game in a new engine or multi-scene architecture from scratch (excessive delay and risk to an already-working vertical slice).
  3. **Incrementally introduce data-driven day definitions, decoupled core services, file-based saves, localization tables, and Demo-vs-Full SKU gating** on top of the proven single-scene foundation.
- **Decision:** Design Stage 2 restructuring so Canal 420's architecture scales cleanly from the 4-day demo to a 12-day commercial Steam campaign without breaking existing Days 1–4 gameplay or requiring an engine rewrite.
- **Justification:** Investing in clean boundaries *now* (at 4 days / 63.8k LOC) costs a fraction of retrofitting 12 days of content later, while keeping solo-developer complexity lean.
- **Consequences:**
  - Directly drives Stage 2 work in `DayManager` decomposition (`@systems`), save migration off `PlayerPrefs` (`BUILD-002`), localization key extraction (`BUILD-004`), `CANAL420_DEMO` SKU separation (`BUILD-006`), and reusable day/prop configuration.
- **Risks:** Over-engineering (excessive abstraction layers or premature ECS/Addressables complexity) could slow solo-dev content velocity; every architectural extraction must stay indie-lean and justified by concrete coupling reduction.
- **Status:** **Established (Active — Target Architecture)**

---

### `ADR-009` — Independent Three-Stage Governance (Stage 1 Audit -> Stage 2 Implementation -> Stage 3 Fresh Independent Verification)
- **ID:** `ADR-009`
- **Known Date:** 2026-12-16 *(orchestration boundary clarified in Stage 1.5)*
- **Context:** Large technical audits combined with simultaneous refactoring frequently suffer from confirmation bias, untracked scope creep, dirty working trees, and unverified fixes. Historically, Stage 1 began with a multi-agent Swarm for Waves 0–2, which the owner explicitly stopped (`swarm kill`) to conserve tokens, concluding Waves 2–3 via single-flow subagents (including a fresh read-only independent reviewer).
- **Problem:** How to audit, restructure, and verify a complex 63.8k-LOC Unity 6 project safely without risking asset loss, scene corruption, false-positive sign-offs, or conflating **engineering stages** with specific **orchestration tools**.
- **Alternatives:**
  1. Single-pass "audit and fix as you go" (mixes observation with mutation, destroys clean baseline comparisons, hides side effects).
  2. **Strict three-stage engineering separation (distinct from orchestration choice):**
     - **Stage 1 (Completed — Read-Only Audit, historically started in Swarm & closed via single-flow subagents):** Read-only analysis, cryptographic preflight baseline (`PREFLIGHT_MANIFEST.json`), isolated disposable-copy verification only, and permanent canonical documentation. Zero mutations to `Assets/`, `Packages/`, `ProjectSettings/`, `roteiro_completo_canal_420.md`, or Git state.
     - **Stage 2 (Implementation — Handoff canonically retained at `Docs/Production/BOOST_HANDOFF.md`):** Phased, test-gated refactoring strictly executing owner-authorized blocks from `Docs/Production/RESTRUCTURING_PLAN.md`, tracked live in `Docs/Production/RESTRUCTURING_PROGRESS.md`. Serialized single-Unity-operator execution is the default; **Teamwork** may be used during Stage 2 **only if the owner explicitly selects it AND the exact local workspace identity is verified** (preserving strict serialization of overlapping code writes, asset moves, builder changes, shared docs, and Unity operations).
     - **Stage 3 (Fresh Independent Verification — NO Swarm):** Independent verification comparing final state, metrics, visual captures, and gameplay regressions against Stage 1 baseline without author bias. **Stage 3 MUST be fresh, independent (zero Stage 2 code authorship), and use NO Swarm.**
- **Decision:** Enforce strict three-stage engineering governance separating Stage 1 Audit, Stage 2 Implementation, and Stage 3 Fresh Independent Verification, keeping engineering stages cleanly decoupled from orchestration tools (keeping `Docs/Production/BOOST_HANDOFF.md` as the canonical handoff filename, allowing Teamwork in Stage 2 only if owner-selected on a verified local workspace, and requiring Stage 3 to be fresh, independent, and non-Swarm).
- **Justification:** Guarantees tamper-evident baseline comparison, clean rollback boundaries, objective non-author verification, and disciplined token/concurrency control without erasing Stage 1's historical execution record.
- **Consequences:**
  - Stage 1 delivers zero code/asset mutations; all findings are documented with falsifiable checks, safe rollback steps, and priority tiers (`P0`–`P3`).
  - Stage 2 begins only after explicit owner authorization for Stage 2 and the exact block scope, distinct from individual `PDR-*` policy approvals (`PDR-P05` alone does NOT authorize starting Stage 2).
- **Risks:** Longer upfront planning phase before code changes land; mitigated by producing immediately actionable Stage 2 implementation blocks (`RESTRUCTURING_PLAN.md`) and pre-initialized progress tracking (`RESTRUCTURING_PROGRESS.md`).
- **Status:** **Established (Active)**

---

### `ADR-010` — Permanent Repository Documentation as Cross-Agent Institutional Memory
- **ID:** `ADR-010`
- **Known Date:** 2026-12-16 (language policy clarified in Swarm Board `#4`)
- **Context:** Wave 0/1 inspection (`BUILD-009`) revealed that `AGENTS.md` and `MAPA_MENTAL_OPERACIONAL.md` referenced 7 missing files (including `Docs/RoomOverhaul/SHARED_OVERHAUL_MEMORY.md` and `Revisao-manual-v53.md`), `README.md` and `ARCHITECTURE.md` did not exist, and operational knowledge was fragmented across chat sessions and unversioned local artifacts. On `2026-12-16`, the user clarified that all canonical repository documentation, audit reports, and evidence deliverables must be written in **English**, preserving code identifiers, literal PT-BR Unity `MenuItem` paths, and verbatim PT-BR narrative quotes (while `roteiro_completo_canal_420.md` remains the canonical PT-BR game script).
- **Problem:** Ephemeral conversation logs cannot serve as reliable engineering memory across multiple agents, tools, or future development months.
- **Alternatives:**
  1. Store audit findings only in chat messages or temporary scratch files (lost upon compaction or new sessions).
  2. **Maintain a structured, versioned documentation suite inside the repository** (`AGENTS.md`, `ARCHITECTURE.md`, `MAPA_MENTAL_OPERACIONAL.md`, `Docs/README.md`, and `Docs/{Audit,Art,Performance,QA,Production}/` including `Docs/Production/PROJECT_STATUS.md` and `Docs/Production/ROADMAP.md`) written in English with zero broken links.
- **Decision:** Establish permanent, version-controlled English documentation in the repository as the canonical cross-agent institutional memory, synchronized with C# source code on every delivery.
- **Justification:** Eliminates institutional amnesia, enables safe handoffs from Stage 1 to Stage 2 and Stage 3, and provides a clean onboarding foundation for any future collaborator or agent.
- **Consequences:**
  - `AGENTS.md` and `MAPA_MENTAL_OPERACIONAL.md` were synchronized in Stage 1 Wave 2 to eliminate all 7 broken links and document all verified Editor hooks (`Canal420LightingTests`, `KenomaLogoTexturePostprocessor`, etc.).
  - `roteiro_completo_canal_420.md` remains verbatim PT-BR and synchronized with runtime game text.
- **Risks:** Documentation can rot again if Stage 2 deliveries skip updating affected docs; mitigated by enforcing doc-sync and link-validation gates in Stage 2 `RESTRUCTURING_PROGRESS.md`.
- **Status:** **Established (Active)**

---

### `ADR-011` — Preserve `main` (`a585949`) Untouched While Developing on `experimental/nova-versao`
- **ID:** `ADR-011`
- **Known Date:** 2026-11-25 (commit `a585949`, tag `backup-estado-atual-2026-11-25`; verified intact 2026-12-16)
- **Context:** Verified Git state (`PREFLIGHT_MANIFEST.json`): branch `main` (and `origin/main`) points to `a58594984afd3dd12d4cd4154a9f049161b4483b` (`2026-11-25`, `chore: salvar estado estavel atual antes de ramificacao experimental`, tagged `backup-estado-atual-2026-11-25`), while active development occurs on `experimental/nova-versao` (`5c74d55`, 2 commits ahead of `main`, 0 behind).
- **Problem:** Accidental commits, rebases, merges, or branch switches touching `main` could jeopardize the preserved stable pre-branching fallback point.
- **Alternatives:**
  1. Work directly on `main` or merge experimental changes prematurely before Stage 2/3 verification completes.
  2. **Keep `main` strictly untouched** as the known-good fallback anchor while all audit documentation and Stage 2 restructuring happen on `experimental/nova-versao` (or dedicated feature branches off it).
- **Decision:** Keep local and remote `main` (`a585949`) completely untouched throughout Stage 1, Stage 2, and Stage 3 until the developer explicitly approves a release merge.
- **Justification:** Guarantees zero-risk recovery to the pre-experimental stable baseline at all times.
- **Consequences:**
  - No agent may `git checkout main`, `git merge` into `main`, `git reset`, or alter Git refs/config during Stage 1.
  - Final Stage 1 integrity verification confirms `main` remains at `a58594984afd3dd12d4cd4154a9f049161b4483b`.
- **Risks:** Long-lived divergence between `main` and `experimental/nova-versao` increases eventual merge effort (acceptable because `experimental/nova-versao` is the intended forward evolution, and `main` acts purely as an immutable safety snapshot).
- **Status:** **Established (Active — Inviolable)**

---

### `ADR-012` — Lock Current Local Workspace Baseline (`C420-AUDIT-20261216-5c74d55`) as Primary Reference
- **ID:** `ADR-012`
- **Known Date:** 2026-12-16
- **Context:** Before any audit file was created in the repository, `@custodian` computed SHA-256 checksums across all **1,781** tracked project files (`Assets/`, `Packages/`, `ProjectSettings/`, pre-existing `Docs/`, `.vscode/`, and root docs/configs — `59,569,034` bytes, aggregate SHA-256 `ab7b72874755cceb26737dfa7b5dfecf145aaf33a360659f1556cfa23ac8e770`) and stored them in `Docs/Audit/Evidence/PREFLIGHT_MANIFEST.json`. Working tree status prior to audit output was 100% clean (`experimental/nova-versao` at `5c74d55`, synced `+0/-0` with `origin`). Live Unity MCP bridge reported `instance_count: 0` (offline/unattached), while `Temp/UnityLockfile` (`2026-12-16 01:45` local) indicates an open Unity Editor instance on disk whose unsaved in-memory state is treated as unverified and strictly separate from the on-disk baseline.
- **Problem:** Without a cryptographically anchored baseline, neither Stage 1 read-only compliance nor Stage 2/3 before-and-after comparisons can be objectively proven.
- **Alternatives:**
  1. Reference an older historical commit (`main` `a585949` or missing v49/v52 archives) as the audit baseline (outdated; misses `v53` geometry, audio restoration, and recent docs).
  2. **Lock `C420-AUDIT-20261216-5c74d55` on disk** as the sole primary baseline for Stage 1–3 comparison, using isolated disposable copies outside the workspace for any executable Unity checks.
- **Decision:** Designate local workspace baseline `C420-AUDIT-20261216-5c74d55` (`PREFLIGHT_MANIFEST.json`) as the official primary baseline and integrity anchor for all audit findings, performance baselines, and restructuring deltas.
- **Justification:** Provides 100% reproducible, cryptographic verification that Stage 1 touched zero production assets/code/settings and establishes an exact pre-Boost starting line.
- **Consequences:**
  - All Wave 1–3 deliverables reference `Baseline ID: C420-AUDIT-20261216-5c74d55`.
  - Stage 1 sign-off requires re-hashing all 1,781 baseline files against `PREFLIGHT_MANIFEST.json` to prove `0` unexpected mutations.
  - Any live Editor unsaved state (if present behind `Temp/UnityLockfile`) is explicitly distinguished from the disk baseline.
- **Risks:** If the user manually saves changes inside the open Unity Editor during the audit, disk hashes could shift relative to `PREFLIGHT_MANIFEST.json`; final Stage 1 integrity verification will detect and report any such delta explicitly.
- **Status:** **Established (Active)**

---

## 4. Proposed Decisions (Pending Developer Approval — `PDR-P01`..`PDR-P12`)

> **Status:** *Consolidated Stage 1 Proposal Ledger — ZERO Decisions Below Are Approved or Implemented in Stage 1.*  
> Each Proposed Decision Record (`PDR-P01`..`PDR-P12`) synthesizes findings from [TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md) and gates specific Stage 2 blocks in [RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md). No Stage 2 agent may execute a gated block until the developer explicitly marks its corresponding `PDR-*` as **Approved** (or specifies an alternative).

### 4.1. Proposed Decision Summary Index

| ID | Proposed Decision Topic | Originating Findings | Gated Stage 2 Block(s) | Status |
|---|---|---|---|---|
| `PDR-P01` | Atomic versioned JSON `SaveStorageService` (`Application.persistentDataPath`) replacing `PlayerPrefs` for campaign/Journal persistence (Steam Auto-Cloud compatible) | `BUILD-002` (P0), `QA-004` (P1), `GAMEPLAY-003` (P2), `ARCH-007` (P2) | `B2-04` | **Approved & Implemented (`B2-04`)** |
| `PDR-P02` | Lightweight JSON key-based `LocalizationService` (`pt-BR` + `en-US`) keeping Santos/SP 1994 diegetic 3D textures authentic in PT-BR while localizing UI, subtitles, prompts, documents, journal & CRT tickers | `BUILD-004` (P1) | `B2-05`, M07 | **Awaiting Developer Approval** |
| `PDR-P03` | Wire `InputSystem_Actions.inputactions` for interactive keybind remapping + Hold/Toggle verbs, add Photosensitivity / Reduced Flashing guard, and expose 4 grouped `AudioBus` sliders in `GameSettingsUI` | `BUILD-005` (P1), `HYGIENE-010` (P3) | `B2-05`, M09 | **Awaiting Developer Approval** |
| `PDR-P04` | Standardize commercial build pipeline: Win64 IL2CPP (Windows host/CI), macOS Developer ID signing & notarization (ARM64 vs Universal2 policy), `CANAL420_DEMO` SKU flag, `IPlatformService`, `Assets/link.xml`, and crash diagnostics | `BUILD-003` (P1), `BUILD-006` (P1), `BUILD-007` (P2) | `B2-04` *(SKU work)*, `B5-01`, M10–M13 | **`B2-04` SKU Gate Implemented (`CampaignSkuRules`); `B5-01` Pending** |
| `PDR-P05` | Disarm silent `[InitializeOnLoad]` / `EnteredEditMode` auto-rebuild, auto-save (`Canal420GreyboxBuilder`), and auto-test (`Canal420LightingTests`) hooks to non-destructive off-by-default opt-in warnings *(distinct from owner permission to start Stage 2 / `B0-01`)* | `GRAYBOX-001` (P0), `GRAYBOX-002` (P1), `QA-007` (P2), `BUILD-008` (P2) | **`B0-01`** *(First Block)* | **Awaiting Developer Approval** |
| `PDR-P06` | Confirm removal or retention of pre-release `com.unity.ai.assistant`, unused `com.unity.ai.inference`, unused `Mobile_*` RP/Quality assets, and 9 removed-prop orphan meshes + unused print materials | `BUILD-010` (P3), `HYGIENE-003` (P3), `HYGIENE-005` (P3), `HYGIENE-010` (P3), `PERF-GPU-008` (P2) | `B1-01` | **Awaiting Developer Approval** |
| `PDR-P07` | Adopt lean 4-component `DayManager` decomposition (`InteriorLightingController`, `ModalCoordinator`, `Day3ConditionController`, `DayTransitionOverlay`) + 4-assembly (4 `.asmdef`) layout (`Runtime`, `Editor`, `Tests.EditMode`, `Tests.PlayMode`) | `ARCH-001` (P1), `ARCH-002` (P1), `ARCH-003` (P1), `QA-001` (P1), `QA-006` (P2) | `B2-01`, `B2-02` *(inherited)*, `B2-03` | **Awaiting Developer Approval** |
| `PDR-P08` | Reconcile hardcoded path sites (`141` unique per-asset triples / `162` Stage 1.5 non-comment sites / `205` post-`B1-01` sites across `11` scripts; `MIGRATION_MANIFEST_DRAFT.json` summary `146` / prose `153` reconciled in `RESTRUCTURING_PLAN.md` §3), execute mandatory Batch 0 (`Canal420AssetPaths.cs` visible to all consuming assemblies -> `0` raw `"Assets/"` literals remaining), and **defer `Assets/_Project/` Batches 1–7** | `HYGIENE-006` (P1) | `B1-02` | **Batch 0 Complete (`B1-02`); Batches 1–7 Explicitly Deferred** |
| `PDR-P09` | Adopt 3-Phase Graybox Manual-Override Persistence (`stableId` + `Canal420SceneOverrides.asset` + `Capturar Edições Manuais` diff tool + incremental Prefab Graduation slots) | `GRAYBOX-001` (P0), `GRAYBOX-008` (P1), `QA-005` (P1), `ADR-003` | `B4-01`, `B4-02` *(inherited)*, `B4-03` *(inherited)* | **Awaiting Developer Approval** |
| `PDR-P10` | Authorize rendering/lighting calibrations & controlled A/B experiments: MSAA/SMAA decoupling & tiered SSAO (`PERF-GPU-001`), shadow-atlas tiering (`PERF-GPU-003`), per-light shadow bias calibration (`LIGHT-002`), optional corridor midpoint gradient (`LIGHT-003`), and 32-bit vs 64-bit HDR (`LIGHT-006`) | `PERF-GPU-001` (P1), `PERF-GPU-003` (P1), `LIGHT-002` (P1), `LIGHT-003` (P2), `LIGHT-006` (P2) | `B1-03`, `B3-01`, `B3-03` | **`B1-03`/`B3-01` Implemented; `B3-03` A/B Tested -> Rejected (Baseline Retained)** |
| `PDR-P11` | Introduce semantic Physics layers (`Player`, `InteractableProxy`, `AcousticOccluder`, named Layers `30`/`31`) to fix proxy bump walls & acoustic occlusion `~0` overflow, plus transparent audio engine reliability fixes (100% `ADR-005` sound preservation) | `AUDIO-001` (P1), `PHYSICS-005` (P2), `PHYSICS-007` (P2), `AUDIO-002..005` (P2) | `B0-04` *(Layer 30/31 naming)*, `B1-05`, `B3-05` | **Awaiting Developer Approval** |
| `PDR-P12` | Adopt lean 5-`ScriptableObject` 12-day campaign data schema (`CampaignCatalogSO`, `DayDefinitionSO`, `DocumentDefinitionSO`, `ItemDefinitionSO`, `LightingMoodPresetSO`) + dynamic per-day `Props_Dia{N}` prefabs | `GAMEPLAY-006` (P1), `ADR-008` | `B2-04`, M06 | **Approved & Implemented (`B2-04`)** |

### 4.2. Concise Technical Rationale & Tradeoffs (`PDR-P01`..`PDR-P12`)
- **`PDR-P01` (JSON Save & Settings Split):** *Context:* `PlayerPrefs` uses Windows Registry / macOS `cfprefsd` plist, incompatible with Steam Auto-Cloud and wiping `[J]` Journal on `Continue`. *Recommended:* Separate Steam-Cloud-synced `campaign_save.json` (atomic `.tmp -> replace` + `.bak`, `schemaVersion: 1`, days `1..12` + journal/flags) from machine-local `settings.json` (prevents Steam Deck / desktop resolution clashes), with one-time `PlayerPrefs` import. *Alternative:* Keep display settings in `PlayerPrefs` and move only campaign saves to JSON.
- **`PDR-P02` (Localization Strategy):** *Context:* `~889` hardcoded PT-BR C# strings + `42` baked detail PNGs block international Steam USD 9.90 market. *Recommended:* Indie-lean JSON `LocalizationService` (`pt-BR` canonical auto-checked vs `roteiro_completo_canal_420.md`, `en-US` launch minimum), keeping 1994 Santos/SP 3D world textures authentically PT-BR (`ADR-006`) while localizing 100% of UI, subtitles, prompts, modal documents, journal, and CRT tickers. *Alternative:* `com.unity.localization` + Addressables + multi-language baked textures (high solo-dev maintenance).
- **`PDR-P03` (Accessibility & Input):** *Context:* No photosensitivity toggle despite heavy strobes/flicker; 8 existing `AudioBus` channels hidden behind 1 Master slider; `InputSystem_Actions.inputactions` preloaded with 0 consumers. *Recommended:* Phased rollout — Photosensitivity notice + `Reduced Flashing` + 4 grouped bus sliders + Hold/Toggle verbs first, followed by interactive `InputActionAsset` remapping.
- **`PDR-P04` (Commercial Build & Steamworks):** *Context:* Manual Win64 Mono2x vs unsigned macOS ARM64 IL2CPP; zero Steamworks/crash diagnostics/`link.xml`. *Recommended:* Dialog-free batch builds, Windows64 IL2CPP on Windows CI/host, macOS Apple Developer ID signing + notarization (decide ARM64-only vs Universal2), `IPlatformService` offline/Steam boundary, `CANAL420_DEMO` SKU flag, `Assets/link.xml`, opt-in crash diagnostics.
- **`PDR-P05` (Disarm `[InitializeOnLoad]` Auto-Hooks — Immediate Priority):** *Context:* `TryAutoBuildOnceOnLoad()` silently wipes & overwrites `SampleScene.unity` if any of ~25 sentinels trips; `Canal420LightingTests` auto-runs 26 mutating tests on load. *Recommended:* Replace silent auto-rebuild/save/test with non-destructive Console warnings + off-by-default `EditorPrefs` opt-in (`B0-01`). **Governance Note:** Approving `PDR-P05` approves the technical design only and is strictly distinct from explicit owner authorization to begin Stage 2 execution for `B0-01`'s exact scope.
- **`PDR-P06` (Template & AI Packages Cleanup):** *Context:* `com.unity.ai.assistant` (`2.23.0-pre.1`), `com.unity.ai.inference` (`2.6.1`), `Mobile_RPAsset`, `9` removed-prop meshes, and unused print mats (`M_Print_Clock_*`, `coffeeTinLabel`, `sugarJarLabel`, `mailEnvelope`) add bloat/confusion. *Recommended:* Developer confirms whether Unity AI Assistant is actively used in Editor and confirms pruning of `HYGIENE-003`/`005` candidates before `B1-01`.
- **`PDR-P07` (Lean `DayManager` & `.asmdef` Split):** *Context:* 8 runtime namespaces form 1 circular SCC around `6,685`-LOC `DayManager`; `0` `.asmdef` files break `-testPlatform PlayMode`. *Recommended:* Extract ONLY the 4 high-ROI collaborators (rejecting generic `CinematicController` & `GameStateManager` over-engineering) and adopt 4-assembly (4 `.asmdef`) layout (`Runtime`, `Editor`, `Tests.EditMode`, `Tests.PlayMode`) with `InternalsVisibleTo`. *(Gating applies to `B2-01`, inherited by `B2-02`, and `B2-03`.)*
- **`PDR-P08` (`Assets/_Project/` Migration Go/No-Go — Batch 0 Complete, Batches 1–7 Deferred):** *Context:* Direct Stage 1.5 source scan reconciled `141` unique per-asset triples (`162` total non-comment sites; `205` post-`B1-01` sites across `11` scripts: `9` Editor + `2` Runtime `Canal420AudioManager.cs` & `DayManager.cs`), resolving the `153`/`146`/`141` tally discrepancy in immutable `MIGRATION_MANIFEST_DRAFT.json` ([RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md) §3). *Execution (`B1-02` Batch 0):* Created runtime-visible `Assets/Scripts/Core/Canal420AssetPaths.cs` and centralized all 11 scripts so **`0` raw `"Assets/"` path literals** remain outside `Canal420AssetPaths.cs` while keeping all paths pointed at current `Assets/*` locations. *Explicit Deferral & Reconsideration Trigger:* **Batches 1–7 (`Assets/_Project/` moves) remain DEFERRED** (NOT completed). Trigger to reconsider Batches 1–7: post-`B1-01` cleanup complete, refreshed path inventory verified (`0` unresolved discrepancies — satisfied in `B1-02`), room/art passes stabilized (post-Phase 4 or dedicated hygiene window), and explicit developer Go authorizing atomic `AssetDatabase.MoveAsset` execution per batch (`1` Scripts -> `2` Settings -> `3` Shaders -> `4` Art -> `5` Audio `76/76` `preloadAudioData: 1` -> `6` `Resources/UI/KENOMA.png` -> `7` `SampleScene.unity` + `OcclusionCullingData.asset`, each with pre-batch durable backup, `ValidateAllBatch`, `dotnet build`, and full EditMode/PlayMode checks).
- **`PDR-P09` (Graybox Persistence Architecture):** *Context:* Check B3 proved `MenuBuildResidence()` wipes manual edits and duplicates reparented props. *Recommended:* Adopt `stableId` + `Canal420SceneOverrides.asset` + `Capturar Edições Manuais` diff tool + Prefab Graduation slots (`B4-01`, inherited by `B4-02` and `B4-03`).
- **`PDR-P10` (Rendering & Lighting Controlled Experiments):** *Context:* 23-map shadow overflow, stacked MSAA+SMAA+Full-Res SSAO, `24/24` ignored per-light shadow bias, corridor `7.2 EV` midpoint saddle (`VIS-03`/`VIS-09`), and 32-bit HDR `+1.29 EV` banding risk. *Recommended:* Fix shadow atlas overflow and decouple MSAA/SMAA/SSAO with A/B verification; calibrate bias acne-free; run corridor gradient & 64-bit HDR strictly as optional A/B experiments with hard rejection criteria preserving `ADR-006` darkness. *`B3-03` Recorded Outcome (`2026-12-17`):* Both `LIGHT-003` (`2.75m/56°` lifted `VIS-04` P50 by `+23%` and flattened corridor chiaroscuro `ADR-006`) and `LIGHT-006` (`64-bit` HDR showed imperceptible dark-gradient change in `VIS-12b` vs `32-bit + dithering` while doubling HDR color RT bandwidth) were **Rejected** from isolated A/B captures (`Stage2_B3_03_AB_Comparison.json`), cleanly retaining `2.26m/48°` and `32-bit` HDR baseline pending any explicit developer override.
- **`PDR-P11` (Semantic Physics Layers & Transparent Audio Hardening):** *Context:* Single Layer `0` forces solid interaction proxies to block walking and exposes audio occlusion `RaycastNonAlloc(48)` to dropped-wall overflow. *Recommended:* Add `Player`, `InteractableProxy`, `AcousticOccluder` layers + `AUDIO-002..005` reliability fixes while keeping all `76/76` audio clips 100% byte-identical (`ADR-005`).
- **`PDR-P12` (12-Day Campaign Data Schema):** *Context:* Hardcoded `GameDay` switches and static `Props_Dia1..3` scene trees would bloat `DayManager` to ~18k LOC and >15k GOs at Day 12. *Recommended:* Migrate Days 1–4 onto 5 lean `ScriptableObject` assets + dynamic `Props_Dia{N}` prefabs as proof-of-concept before Day 5 authoring (`ADR-008`).
