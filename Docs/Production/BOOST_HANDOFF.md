# Canal 420 — Stage 2 Boost Handoff & Stage 3 Verification Guide (`BOOST_HANDOFF.md`)

- **Document ID:** Doc 14 (`Docs/Production/BOOST_HANDOFF.md` — canonical filename retained per `ADR-009`)
- **Audit Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Target Audience:** Fresh **Stage 2 (Implementation)** agent or developer starting execution cold from the repository (default single-Unity-operator flow; Teamwork permitted ONLY if explicitly selected by the owner on a verified local workspace), and **Stage 3 (Fresh Independent Verification — NO Swarm)** reviewer.
- **Stage 2 Authorization Gate:** Stage 1 Wave 3 Independent Review is **COMPLETE** with verdict **`READY WITH CONDITIONS`** ([TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md) §9), hardened by Stage 1.5 instruction corrections. **DO NOT MODIFY** `Assets/`, `Packages/`, `ProjectSettings/`, or `roteiro_completo_canal_420.md` until the owner explicitly authorizes Stage 2 AND the exact scope of `B0-01` (distinct from `PDR-P05` technical approval!), approves relevant `PDR-P01`..`PDR-P12` records in [DECISIONS.md](DECISIONS.md), verifies Editor/scene identity behind `Temp/UnityLockfile`, preserves any unsaved edits, and confirms a durable recovery point outside volatile directories with a successful isolated restore check.

---

## A. Project Identification, Repository State & Toolchain

| Field | Verified Value |
|---|---|
| **Project Root** | `/Users/felipemacbook/Documents/Projects/Canal 420` |
| **Active Development Branch** | `experimental/nova-versao` (Stage 1 pre-audit baseline commit: `5c74d559cd114b2fb3ccd074c4dd9654192c2771`; Stage 1 docs committed at `b155d9fcd81824478e5d56709427f71e72244bb4` with zero production changes) |
| **Protected Fallback Branch** | `main` @ `a58594984afd3dd12d4cd4154a9f049161b4483b` (`backup-estado-atual-2026-11-25`) — **NEVER ALTER, MERGE, OR FORCE-PUSH** |
| **Preflight Integrity Anchor** | [PREFLIGHT_MANIFEST.json](../Audit/Evidence/PREFLIGHT_MANIFEST.json) (`1,781` files, SHA-256 `ab7b72874755cceb26737dfa7b5dfecf145aaf33a360659f1556cfa23ac8e770`) |
| **Unity Editor** | `/Applications/Unity/Hub/Editor/6000.5.0f1/Unity.app/Contents/MacOS/Unity` (`6000.5.0f1 (88b47c5e7076)`) |
| **Render / Input / UI / Test Stack** | URP `17.5.0` Forward+ (Render Graph ON) · New Input System `1.19.0` · UGUI `2.5.0` · Test Framework `1.7.0` · .NET SDK `10.0.301` |
| **Single Scene & Marker** | `Assets/Scenes/SampleScene.unity` · `Greybox_Arquitetura_v53` (`5,414` GOs, `273` `PropSelectionRoot`, `0` `Lote_*` on disk) |
| **Codebase** | `42` authorial `.cs` files (`63,761` LOC, `10` namespaces, `0` `.asmdef`; `Assembly-CSharp.csproj` + `Assembly-CSharp-Editor.csproj`) |
| **Unity MCP Bridge Status (Stage 1)** | Offline (`instance_count: 0`) despite `Temp/UnityLockfile` present on disk. Before live Editor operations, check `mcpforunity://instances` and `mcpforunity://editor/state`; if offline or unsaved changes exist, use an isolated disposable copy outside `Assets/`. |
| **Host OS `PlayerPrefs` File (macOS)** | `~/Library/Preferences/unity.KENOMA.Canal 420.plist` (Stage 1 SHA-256: `70d7907606eb9ce3cbb970f995d73ba790a70e6c8fea568f1195798dbff54d53`) |

---

## B. Context, Creative Intent, Binding Decisions & Hard Constraints

- **Product Vision:** **Canal 420** is a first-person psychological horror game set in a coastal Brazilian residence (Santos/SP, Baixada Santista, Oct 1995 / repressed tragedy `10/09/1994`), currently at a playable 4-day vertical slice (`Day 1`–`Day 4_Prelude`), targeting a commercial **12-day Steam campaign (~15 min/day, ~3h total, USD 9.90)** on Windows64 & macOS.
- **Inviolable Established Decisions ([DECISIONS.md](DECISIONS.md) §3):**
  - `ADR-001`–`ADR-004`: Keep procedural C# construction as structural/wiring backbone; adopt hybrid 3D graduation for hero/organic props; preserve 100% of manual art refinements/asymmetries (`v50`–`v53`); keep `SampleScene.unity` unbatched (`0` `Lote_*`) while `Canal420ProcessGameScene` batches the playable copy.
  - `ADR-005` (**INVIOLABLE**): **NEVER** remaster, replace, or artistically alter any of the `76` restored audio clips under `Assets/Audio/` (`preloadAudioData: 1` on all 76 `.meta` files; zero Day 3 phone ringing; `EerieLullabyHum -> eerie_lullaby_vocals.wav`; `CassetteTapeHauntD2 -> cassette_tape_haunt_d2.wav`; procedural `ObjectiveStepTick`).
  - `ADR-006`–`ADR-007` (**INVIOLABLE**): Preserve 1990s coastal Brazilian chiaroscuro (`HSV sat <= 0.45f`, zero skybox/sun, non-crushed blacks), dry/exhausted PT-BR dialogue (no explicit puzzle hints), intentional `10/09/1994` ambiguity, and zero invented story canon for Days 5–12.
  - `ADR-008`–`ADR-012`: Prepare lean solo-indie architecture for 12 days; enforce three-stage engineering governance (Stage 1 Audit -> Stage 2 Implementation [Teamwork only if owner-selected on verified local workspace] -> Stage 3 Fresh Independent Verification using **NO Swarm**); maintain English repository docs (`roteiro_completo_canal_420.md` stays verbatim PT-BR); keep `main` untouched (`a585949`); anchor deltas to `C420-AUDIT-20261216-5c74d55`.
- **Pending Policy Decisions (`PDR-P01`..`PDR-P12` in [DECISIONS.md](DECISIONS.md) §4):** All 12 remain **`Awaiting Developer Approval`**. Never infer approval of any `PDR-*` or Stage 2 execution; `PDR-P05` technical approval is strictly distinct from owner permission to implement `B0-01`.

---

## C. Exact Cold-Start Reading Order (Synchronized With `AGENTS.md` §0.2)

### Mandatory Before Any Edit (Read in Exact Order)
1. [AGENTS.md](../../AGENTS.md) — Operational rules, hard constraints, active Editor hook warnings, routing map.
2. [MAPA_MENTAL_OPERACIONAL.md](../../MAPA_MENTAL_OPERACIONAL.md) — Live hooks, state ownership, Days 1–4 flows, modal contracts, impact matrix.
3. [DECISIONS.md](DECISIONS.md) — Binding `ADR-001`..`012` and developer-adjudicated `PDR-P01`..`P12`.
4. [BOOST_HANDOFF.md](BOOST_HANDOFF.md) *(this document)* — Execution sequence, safety/rollback rules, Block `B0-01` blueprint.
5. [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md) — Check which blocks are `Pending`, `In Progress`, or `Done`.
6. [RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md) — Exact specification of your assigned Block ID (`B0-01`..`B6-02`).

### Domain-Specific References (Read Only When Your Assigned Block Touches That Domain)
- **Runtime C#, `DayManager`, Progression, Modals:** [ARCHITECTURE.md](../../ARCHITECTURE.md)
- **Scene Builders, Props, Persistence, Folder Moves:** [GRAYBOX.md](../Art/GRAYBOX.md), [ASSET_INVENTORY.md](../Art/ASSET_INVENTORY.md), [MIGRATION_MANIFEST_DRAFT.json](../Audit/Evidence/MIGRATION_MANIFEST_DRAFT.json) *(read with §F/§J Quarantine Warning!)*
- **Rendering, Shaders, Lighting, CPU/GPU/VRAM:** [PERFORMANCE_BASELINE.md](../Performance/PERFORMANCE_BASELINE.md)
- **Tests, Validators, Regression Matrix:** [TESTING.md](../QA/TESTING.md)
- **Master Audit Findings & Maturity Scores:** [TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md)
- **Player-Visible PT-BR Text:** [roteiro_completo_canal_420.md](../../roteiro_completo_canal_420.md)

---

## D. Consolidated Findings, Top Risks & Explicit Uncertainties

- **Total Stage 1 Findings:** `102` raw across 11 domains (`2` P0, `31` P1, `46` P2, `23` P3 -> `~74` distinct root causes; full catalog in [TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md) §4).
- **Top Immediate Hazards to Respect From Minute One:**
  1. `GRAYBOX-001` (**P0**) & `GRAYBOX-002` (**P1**): `Canal420GreyboxBuilder.TryAutoBuildOnceOnLoad()` silently overwrites `SampleScene.unity` & generated assets on domain reload/Play exit if any of ~25 sentinels fails — **solved first in `B0-01`**.
  2. `QA-007` (**P2**): `Canal420LightingTests` `[InitializeOnLoad]` auto-runs all 26 tests + mutates `PlayerPrefs` once per Editor session — **solved first in `B0-01`**.
  3. `QA-003` (**P1**): `M1VisualShaders` deterministically false-fails in cold `-batchmode` — **solved in `B0-02`** (requires warmed GPU verification + negative control; static parse alone is NOT GPU proof).
  4. `QA-004` (**P1**): 8 of 33 tests mutate host OS `PlayerPrefs` — **solved in `B0-03`** (`M3` & PlayMode strictly excluded until `B0-03` proves isolation).
  5. `HYGIENE-006` (**P1**): Reconciled hardcoded path sites across **`11` scripts** (`141` unique per-asset triples in `MIGRATION_MANIFEST_DRAFT.json` / `162` total non-comment C# sites across `9` Editor + `2` Runtime scripts `Canal420AudioManager.cs` & `DayManager.cs`) — **NEVER move asset folders or run path-dependent deletions before `B1-02` Batch 0 (`Canal420AssetPaths.cs` visible to every consuming assembly) resolves all discrepancies!**
  6. `ARCH-001` (**P1**): Moving `[SerializeField]` arrays off `DayManager` (`B2-01`) clears scene YAML links unless `Canal420GreyboxBuilder.cs` is updated and `SampleScene.unity` rebuilt atomically (with pre-`B4-01` authored-state preservation & isolated before/after diff).
- **Explicit Stage 1 Uncertainties (`N/A` / Unverified — Must Be Measured on Isolated Pre-Change Baselines Before Optimizations):**
  - Live PlayMode `PlayerLoop` FPS, CPU/GPU ms, Draw Calls, Batches, SetPass, `GC.Alloc B/frame`, and `Audio.DSPLoad %` are **`N/A`** — capture a **separate pre-change PlayMode baseline** before `B2-02` / `B3-01..05` (never overwriting Stage 1 EditMode files, never mixing EditMode vs PlayMode timings, retaining `N/A` without speedup claims if unavailable).
  - All `8` `PlayerPrefs`-touching tests (`M3` + `P1`–`P7`) were skipped in Stage 1 for host isolation (unlocked only in `B0-03`).
  - Standalone Windows/macOS Player execution (`BUILD-001` shader stripping & `BUILD-007` standalone resolution) was not executed in Stage 1 (verified in `B5-01` / `B6-02`).

---

## E. Serialized Implementation Sequence, Concurrency Boundaries & Blockers

Full 26-block specifications and serialized Mermaid dependency graph live in [RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md). **Rule:** Serialize ALL overlapping code writes, asset moves, builder changes, shared doc edits, and Unity Editor/CLI operations under **one Unity operator** (parallel read-only inspection only where useful).

| Phase | Serialized Block Chain | Concurrency Rule | Primary Decision / Blocker Gates |
|---|---|---|---|
| **Phase 0: Preparation & Safety** | `B0-01 -> B0-02 -> B0-03 -> B0-04` | **Strictly serialized** (`B0-02/03/04` share `Canal420LightingTests.cs`) | Owner `B0-01` auth + `PDR-P05` (`B0-01`), **`PDR-P11`** (`B0-04` Layer 30/31 naming) |
| **Phase 1: Cleanup & Critical Correctness** | `B1-01 -> B1-02 -> B1-03 -> B1-04 -> B1-05` | **Strictly serialized** (overlaps on `AudioManager`, `GreyboxBuilder`, `PropDetailBuilders`, `SceneValidator`, `HallucinationTrigger`, `InteractionSystem`, scene rebuilds) | `PDR-P06` (`B1-01`), `PDR-P08` (`B1-02` Batch 0; Batches 1–7 deferred), `PDR-P10` (`B1-03`), `PDR-P11` (`B1-05`) |
| **Phase 2: Core Architecture & 12-Day** | `B2-01 -> B2-02 -> B2-03 -> B2-04 -> B2-05` | **Strictly serialized** (overlaps on `DayManager`, `MainMenuUI`, `.asmdef` moves, shared docs) | `PDR-P07` (`B2-01`, **inherited `B2-02`**, `B2-03`), `PDR-P01` + **`PDR-P04`** *(SKU)* + `PDR-P12` (`B2-04`), `PDR-P02` + `PDR-P03` (`B2-05`) |
| **Phase 3: Performance & Project Settings** | `B3-01 -> B3-02 -> B3-03 (opt) -> B3-04 -> B3-05` | **Strictly serialized** (overlaps on `GameSettingsUI`, `MirrorHauntController`, `GreyboxBuilder`, shared docs & Unity profiling) | `PDR-P10` (`B3-01`, optional `B3-03` — **MUST record result or explicit owner deferral before final review**), `PDR-P11` (`B3-05`) |
| **Phase 4: Graybox Maturation** | `B4-01 -> B4-02 -> B4-03` | **Strictly serialized** | `PDR-P09` (`B4-01`, **inherited `B4-02` & `B4-03`**) |
| **Phase 5: Release Automation & Docs** | `B5-01 -> B5-02` | **Strictly serialized** | `PDR-P04` (`B5-01`) |
| **Phase 6: Walkthroughs & Stage 3 Gate** | `B6-01 -> B6-02` | **Strictly serialized** | All prior approved blocks `Done` + **`B3-03` recorded result or explicit deferral** |

---

## F. Protected Files, GUID Rules, Invariants & Safe Rollback Discipline

- **Protected Never-Touch Targets:** `main` branch (`a585949`); all `76` audio binaries under `Assets/Audio/` (`ADR-005`); `roteiro_completo_canal_420.md` narrative tone/canon (`ADR-007`); all immutable Stage 1 evidence files under `Docs/Audit/Evidence/` and `Docs/Performance/Evidence/` (including `PREFLIGHT_MANIFEST.json`, `MIGRATION_MANIFEST_DRAFT.json`, `RENDER_TELEMETRY_AND_CAPTURES.json`, `VIS-01..VIS-10*.png`); untracked owner workspace files (e.g., `Canal420-Auditoria.py`, `Docs.zip`).
- **GUID Integrity Rule:** NEVER move, rename, or delete any file under `Assets/` via shell `mv`/`rm`. Always use `AssetDatabase.MoveAsset` / `AssetDatabase.DeleteAsset` inside Unity Editor so `.meta` GUIDs remain 100% intact.
- **Hard Technical Invariants:** `13.20m × 12.20m × 2.74m` perimeter; `Player` `1.80m / r=0.30m / eye=1.65m`; Climax Clear Zone `X:[3.08,4.78], Z:[2.15,4.48], Y:(0.025,1.80)` collider-free; `Fogao/Pano_Forno_Frente` direct child; `Fogao_Interagir.minY >= 0.83m`; `Estante_Sala_Interagir.maxY <= 1.66m`; `0` `Lote_*` on disk in `SampleScene.unity`; `BatchingStatic` OFF on all 43 moving pivots + 8 window/backdrop renderers (post-`B1-03`); `skybox == null`, `sun == null`, `9/3/1/8` lights/probes, `HSV sat <= 0.45f`; `M_Mirror_Glass == 1`; `76/76` audio `preloadAudioData: 1`; zero Day 3 phone ringing.
- **Safe Rollback & VCS Permission Discipline (Stage 1.5):**
  - **Never assume permission** for `git commit`, `git tag`, branch creation, pushes, or external operations — obtain explicit owner authorization first.
  - **PROHIBITED rollback commands:** `git reset --hard`, broad `git checkout -- <dir>`, `killall cfprefsd` / host preference overrides, and **unconditional `MenuBuildResidence()` rebuilds**.
  - **Quarantine Warning:** `Docs/Audit/Evidence/MIGRATION_MANIFEST_DRAFT.json` is immutable historical evidence whose `batch_execution_plan[].rollback` fields contain superseded `git checkout -- Assets/` and `git reset --hard pre-batch-<N>` strings — those strings are **QUARANTINED AND PROHIBITED**.
  - **Approved Rollback:** Record pre/post SHA-256 hashes of agent-owned files and protect concurrent owner edits. Roll back ONLY via (a) verified isolated recovery from the durable non-volatile pre-block backup, or (b) narrowly reversing ONLY authorized agent-owned edits (stopping immediately if a target file's hash no longer matches the expected post-edit hash!).

---

## G. Executed, Reconstructed (`UNRUN`), Blocked & Proposed Operational Procedures

| Procedure | Classification / Status | Command / Exact Invocation | Notes / Caveats |
|---|---|---|---|
| **Serialized `dotnet build`** | **EXECUTED & VERIFIED** (`4.41s`, `0E/0W`) | Acquire `${TMPDIR:-/tmp}/canal420_build.lock` -> `dotnet build "Assembly-CSharp.csproj" --no-incremental -v minimal && dotnet build "Assembly-CSharp-Editor.csproj" --no-incremental -v minimal` | Writes only to `Temp/obj` & `Temp/bin/Debug`. |
| **Headless Scene & Spatial Validation** | **EXECUTED & VERIFIED** (`56.09s` cold, `0E/0W`) | `Unity -batchmode -nographics -quit -projectPath "<disposable>" -executeMethod Canal420.EditorTools.Canal420SceneValidator.ValidateAllBatch` | Category B1 (opens `SampleScene` if inactive; `0` disk writes; throws on errors). |
| **Isolated `M1VisualShaders` Check (Metal)** | **EXECUTED — FAIL (`QA-003` Evidence)** | `Unity -batchmode -projectPath "<disposable>" -runTests -testPlatform EditMode -testFilter Canal420.EditorTools.Canal420LightingTests.M1VisualShadersCookiesWindowsAndParticlesInvariants` | Deterministic cold-CI failure (`srp_code=1` pre-render); preserved as `QA-003` evidence. |
| **Safe Explicit 25-Test EditMode Selection** | **RECONSTRUCTED — `UNRUN`** *(derived from `EDITMODE_ISOLATED_RUN_RESULTS.json`)* | Exact 25-name `-testFilter` in [TESTING.md](../QA/TESTING.md) §2.1.B (excludes `M3` & PlayMode) | Use for `B0-01` (`24/25` PASS, ONLY `M1` fail allowed) & `B0-02` (`25/25` PASS + warmed GPU + negative control). |
| **Unfiltered EditMode (`26` tests incl. `M3`)** | **BLOCKED UNTIL `B0-03`** | `-runTests -testPlatform EditMode -testFilter Canal420.EditorTools.Canal420LightingTests` | **PROHIBITED** until `B0-03` demonstrates `IPreferencesBackend` isolation (`QA-004`). |
| **PlayMode Tests (`7` `[UnityTest]`)** | **BLOCKED UNTIL `B0-03`** | `-runTests -testPlatform EditMode -testFilter Canal420.EditorTools.Canal420PlayModeTests` | **PROHIBITED** until `B0-03` proves host `.plist`/Registry SHA-256 unchanged. |
| **Native `.asmdef` Build & `-testPlatform PlayMode`** | **PROPOSED — POST `B2-03` ONLY** | `dotnet build "Canal420.Runtime.csproj" && dotnet build "Canal420.Editor.csproj"` + `-testPlatform PlayMode` | Invalid before `B2-03` creates the 4-assembly layout. |
| **Live Unity MCP Inspection** | **UNVERIFIED (Bridge Offline `0` instances)** | Read `mcpforunity://instances` & `mcpforunity://editor/state` first; never drive Unity without explicit verification. | Fall back to disposable-copy batchmode if bridge is offline; keep one Unity operator. |
| **Disposable Copy Creation (Safe Sandbox)** | **EXECUTED & VERIFIED** (Checks B1–B4) | Copy `Assets/`, `Packages/`, `ProjectSettings/` to scratch folder outside repo (never inside `Assets/`); verify host `.plist` SHA-256 before/after. | Always delete scratch copy after harvesting logs/JSONs. |
| **Standalone macOS / Windows Build** | **UNVERIFIED (Unrun in Stage 1)** | `Canal420BuildHelper.BuildMacOSStandaloneBatch` (macOS); `BuildWindowsStandaloneBatch` proposed in `B5-01`. | Never run before `B0-01` & owner approval; inspect `Player.log` (`0` errors). |

---

## H. First Safe Executable Block in Complete Detail (`B0-01`)

> **Mandatory Pre-`B0-01` Checklist (ALL 6 Must Be True Before Editing a Single Line):**
> 1. **Explicit owner authorization** for `B0-01`'s exact scope (distinct from `PDR-P05`!).
> 2. **`PDR-P05` approved** in [DECISIONS.md](DECISIONS.md).
> 3. **Verified Editor & scene identity:** Inspect/confirm any Unity Editor behind `Temp/UnityLockfile`, confirm active scene path (`Assets/Scenes/SampleScene.unity`), and preserve any unsaved edits before touching Editor scripts.
> 4. **Durable pre-block recovery point + isolated restore check:** Create a unique, non-overwriting durable backup **outside `Assets/` and outside volatile `Temp/` / `/tmp/`** (covering `SampleScene.unity`, `SampleScene.unity.meta`, `OcclusionCullingData.asset` + `.meta`, generated assets/settings, and target Editor scripts) AND verify a successful isolated restore check!
> 5. **Clean protected inputs:** Confirm `git status` shows zero unexpected edits in `Assets/`/`Packages/`/`ProjectSettings/` (preserving untracked owner files like `Canal420-Auditoria.py` and `Docs.zip`) and record expected pre-edit SHA-256 hashes of `Canal420GreyboxBuilder.cs` & `Canal420LightingTests.cs`.
> 6. Mark `B0-01` as `In Progress` with a UTC timestamp in [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md).

### Exact Code Changes for `B0-01` (Zero Production Scene or Asset Mutations!)
1. **File 1: `Assets/Scripts/Editor/Canal420GreyboxBuilder.cs`**
   - **Target 1 (Auto-hook registration L153–165 & `TryAutoBuildOnceOnLoad` L167–299):**
     - In the static constructor (`Canal420GreyboxBuilder()`, L153–157) and `OnPlayModeStateChanged` (L159–165), guard automatic scheduling so headless batchmode runs never auto-trigger rebuilds on load:
       ```csharp
       if (!Application.isBatchMode)
       {
           EditorApplication.delayCall += TryAutoBuildOnceOnLoad;
       }
       ```
     - Inside `TryAutoBuildOnceOnLoad()` (L167–299), replace ALL three silent mutating call sites with opt-in guards (`!Application.isBatchMode && EditorPrefs.GetBool("Canal420_EnableAutoRebuild", false)`):
       1. **L285–291 (`NeedsAudioClipReassign`):** Log `Debug.LogWarning("[Canal 420] Audio clips need reassignment. Auto-save is disabled for safety (GRAYBOX-002).")` instead of calling `AutoAssignImportedClips()` + `EditorSceneManager.SaveScene(activeScene)`.
       2. **L292 (`EnsureKenomaLogoAndAppIconOptimized`, L301–324):** Gate `ti.SaveAndReimport()` and `PlayerSettings.SetIcons(...)` behind the same opt-in guard so opening Unity never silently mutates `.meta` or `ProjectSettings`.
       3. **L298 (`BuildAndFixCompleteResidence(saveScene: true, logBanner: true)`):** Replace with opt-in guard + non-destructive `Debug.LogWarning(...)` naming `GRAYBOX-001`.
   - **Target 2 (`MenuBuildResidence`, L365–375 — Unsafe Regeneration Blocking & Durable Non-Volatile Backup):**
     - **Compilation Safety Warning (`CS0104`):** Do **NOT** add a bare `using System;` directive to `Canal420GreyboxBuilder.cs` — 10 unqualified `Object.*` calls (`L443, 471, 491, 651, 1159, 5622, 5630, 7334, 7454, 7462`) become ambiguous (`System.Object` vs `UnityEngine.Object`). Fully qualify `System.IO.Path`, `System.IO.Directory`, `System.IO.File`, `System.Guid`, and `System.DateTime.UtcNow`.
     - **A clean `isDirty` flag and a file copy in `Temp/` do NOT establish safety.** Before calling `BuildAndFixCompleteResidence(saveScene: true, logBanner: true)`, enforce ALL 5 abort guards in order:
       1. **Wrong / Unloaded Scene Guard:** Verify `activeScene.IsValid() && activeScene.isLoaded && string.Equals(activeScene.path, "Assets/Scenes/SampleScene.unity", System.StringComparison.Ordinal)` — abort with error if wrong or untitled scene!
       2. **Dirty State & Interactive Cancellation Guard:** If `activeScene.isDirty`, block automatically in batchmode (abort!) and in interactive mode prompt via `EditorUtility.DisplayDialog(...)` returning early on `Cancelar`.
       3. **Saved-but-Uncaptured & Unknown Divergence Guard:** Compare current SHA-256 of `Assets/Scenes/SampleScene.unity` (and generated dependency hashes) against the last recorded builder-generation manifest (stored outside `Assets/` or in an Editor state file). If the scene/assets diverged on disk without being captured — OR if baseline divergence is unknown — **block regeneration** (requiring explicit owner confirmation in interactive mode or explicit opt-in flag in disposable tests).
       4. **Unique, Non-Overwriting Durable Backup Outside Volatile Directories:** Resolve project root via `System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, ".."))` and create a **unique non-overwriting directory outside `Assets/` AND outside volatile `Temp/`** (e.g., `<projectRoot>/.canal420_backups/rebuild_<yyyyMMdd_HHmmssfff>_<guid8>/`, ensuring `.canal420_backups/` is gitignored or using an owner-configured external backup path). Copy `Assets/Scenes/SampleScene.unity` + `SampleScene.unity.meta`, `Assets/Scenes/SampleScene/OcclusionCullingData.asset` + `.meta`, and every generated dependency & paired `.meta` touched by `BuildAndFixCompleteResidence` (`Assets/Materials/Greybox/`, `Assets/Meshes/Greybox/`, `Assets/Textures/{Generated,RetroSurface,Characters}/`, `Assets/Models/Characters/`, `Assets/Settings/{PC_RPAsset,PC_Renderer,SampleSceneProfile}.asset`) with `overwrite: false`, verifying non-zero copied bytes and paired `.meta` presence.
       5. **Backup Failure Guard:** Wrap backup creation/verification in `try/catch`; **any** failure (I/O error, existing folder collision, missing `.meta`, zero-byte copy) MUST log an error and **abort `MenuBuildResidence()` before destroying any scene root**!
   - **Target 3 (`PrepareGameGeometry`, L1150–1162 — `QA-005` Marker Cleanup):**
     - Strip `GetComponentsInChildren<PropSelectionRoot>(true)` across **every** root returned by `scene.GetRootGameObjects()` (not only `arch` and `daughters`) **BEFORE** calling `BatchRoomDetails(arch)` and `BatchRoomDetails(daughters)` (`BatchRoomDetails` at `L1193` skips subtrees with any `MonoBehaviour`).
2. **File 2: `Assets/Scripts/Editor/Canal420LightingTests.cs`**
   - **Target (`[InitializeOnLoad]` ctor/handler L26–46 & `TryRunDeferredEditorCheck` L48–126):**
     - Add early guard at entry of `TryRunDeferredEditorCheck()` (L48):
       ```csharp
       if (Application.isBatchMode || !EditorPrefs.GetBool("Canal420_EnableAutoTests", false))
           return;
       ```
     - Keep `MenuRunAllSuite()` (MenuItem) and `RunAllSuiteBatch()` (CLI) unchanged.

### Exact Verification Sequence for `B0-01` (Per-Block Gate — [TESTING.md](../QA/TESTING.md) §2.1.D)
1. Run serialized `dotnet build` (`Assembly-CSharp.csproj` & `Assembly-CSharp-Editor.csproj`) -> **`0E/0W`**.
2. Verify `git diff --stat` touches **ONLY** `Canal420GreyboxBuilder.cs`, `Canal420LightingTests.cs`, and authorized docs (`AGENTS.md`, `GRAYBOX.md`, `RESTRUCTURING_PROGRESS.md`). Zero modifications to `SampleScene.unity` or any asset!
3. Run isolated disposable-copy checks (host `.plist` SHA-256 verified unchanged before & after):
   - `ValidateAllBatch` -> **`0E/0W`**.
   - **Safe Explicit 25-Test EditMode Filter** ([TESTING.md](../QA/TESTING.md) §2.1.B — excludes `M3` & PlayMode) -> **`24/25` PASS** (ONLY known `M1` cold-CI failure `QA-003` allowed; `0` new failures).
   - **Real Hook Checks:** Lower `Perfil_Porta_Box.localPosition.y` to `1.035f`, save scene, trigger real domain reload & `PlayModeStateChange.EnteredEditMode` -> assert warning logged, `Perfil_Porta_Box.localPosition.y == 1.035f` (NOT overwritten), `SaveScene` NOT called, `KENOMA.png.meta` untouched, and `Canal420LightingTests` auto-check NOT executed.
   - **Negative & Cancellation Tests:** (a) active untitled/wrong scene -> `MenuBuildResidence()` aborts with zero mutation; (b) dirty scene + cancellation -> aborts with zero mutation; (c) saved-but-uncaptured / unknown divergence -> aborts; (d) unwritable backup target -> aborts with zero mutation.
   - **Durable Backup & Isolated Restore Check:** Open `Assets/Scenes/SampleScene.unity` in a disposable wrapper and invoke explicit `MenuBuildResidence()` (with divergence acknowledged) -> assert unique non-overwriting backup folder created **outside `Temp/`** containing `SampleScene.unity`, generated dependencies & paired `.meta` files, verify isolated restore succeeds, and run `ValidateAllBatch` (`0E/0W`). (**Do NOT invoke `RunBatchBuildAndAudit()` during `B0-01`** — it chains into `M1` and `M3`.)
   - **`QA-005` Marker Cleanup:** Run `PrepareGameGeometry` on a preview scene with reparented `Cinzeiro_MesaCentro` under `Casa_Base` -> assert `0` `PropSelectionRoot` remaining across the entire scene while preserving `126` `Lote_*` batches.
4. Record pre/post file hashes, verification outputs, and mark `B0-01` **`Done`** in `Docs/Production/RESTRUCTURING_PROGRESS.md`, update `AGENTS.md` §0.2 & `Docs/Art/GRAYBOX.md`, and request owner authorization for any VCS commit before advancing sequentially to `B0-02`!

---

## I. Documentation Maintenance Procedures

After EVERY completed Stage 2 block:
1. Update the block's row in [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md) (status, UTC timestamps, files, commands run, pass/fail, evidence, next action).
2. Update any affected canonical doc listed in the block's `Required Documentation Updates` field (`AGENTS.md`, `ARCHITECTURE.md`, `MAPA_MENTAL_OPERACIONAL.md`, `GRAYBOX.md`, `ASSET_INVENTORY.md`, `PERFORMANCE_BASELINE.md`, `TESTING.md`, `DECISIONS.md`, `PROJECT_STATUS.md`).
3. If any player-visible PT-BR text changes (with developer approval), update [roteiro_completo_canal_420.md](../../roteiro_completo_canal_420.md) in the same delivery.
4. Run a relative markdown link check across all 15 canonical docs (`0` broken links).

---

## J. Safe Incident Recovery & Exact Cold-Restart Sequence

> **QUARANTINE NOTICE (`MIGRATION_MANIFEST_DRAFT.json`):** The immutable historical draft `Docs/Audit/Evidence/MIGRATION_MANIFEST_DRAFT.json` contains superseded rollback strings (`git checkout -- Assets/ && reimport`, `git reset --hard pre-batch-<N>`). Those strings are **QUARANTINED AND PROHIBITED**. Never run broad restores, `git reset --hard`, system-wide preference actions (`killall cfprefsd`), or unconditional `MenuBuildResidence()` rebuilds!

### Safe Incident Recovery Playbook
- **Accidental Scene Overwrite / Corrupt Scene:** STOP immediately. Restore `SampleScene.unity`, `SampleScene.unity.meta`, `OcclusionCullingData.asset` (+ `.meta`), and paired generated dependencies ONLY from the verified, unique, non-overwriting **durable recovery point outside `Temp/`** (verifying pre-block SHA-256 hashes match expected baseline), never overwriting concurrent owner edits. Refresh Unity and run `ValidateAllBatch`.
- **Suspected `PlayerPrefs` Drift (Pre-`B0-03`):** **DO NOT run system-wide `killall cfprefsd` or mutate host OS preference daemons.** Stop test execution immediately, report the SHA-256 delta on `~/Library/Preferences/unity.KENOMA.Canal 420.plist` to the owner, and keep `M3` / `Canal420PlayModeTests` blocked until `B0-03` delivers in-memory `IPreferencesBackend` isolation.
- **Stuck Serialized `dotnet build` Lock:** Confirm no `dotnet` build process is active before removing `${TMPDIR:-/tmp}/canal420_build.lock` (only if the lock belongs to your own aborted session).
- **Broken Asset GUIDs After Move (`B1-02` / `B2-03`):** STOP immediately; NEVER hand-edit `.meta` GUIDs and NEVER run `git reset --hard`. Restore the exact moved files and `.meta` pairs from the verified isolated pre-batch durable recovery point (or narrowly reverse ONLY the authorized agent-owned move batch after verifying file hashes with owner approval).

### Exact Cold-Restart Sequence (When Resuming After Any Compaction or Session Reset)
1. Run read-only `git status` and `git log -n 5 --oneline` (confirm branch `experimental/nova-versao`, `main` still at `a585949`, and protect any concurrent/untracked owner files).
2. Re-read mandatory docs in canonical order: `AGENTS.md` -> `MAPA_MENTAL_OPERACIONAL.md` -> `DECISIONS.md` -> `BOOST_HANDOFF.md` -> `RESTRUCTURING_PROGRESS.md` -> `RESTRUCTURING_PLAN.md` (assigned block).
3. Verify Editor instance and unsaved state (`Temp/UnityLockfile`), confirm owner authorization + gating `PDR-*` approval for the exact next block, and confirm the pre-block durable recovery point exists.
4. Run serialized `dotnet build` (`0E/0W`) before writing a single line of code. Never blindly replay a destructive or partially completed action!

---

## K. Stage 3 — Independent Fresh Verification Specification (`ADR-009` — NO Swarm)

> **Governance (`ADR-009`):** Stage 3 MUST be executed by a **fresh, independent verifier that authored ZERO Stage 2 code and uses NO Swarm**.

1. **Original Anchored Baseline:** `C420-AUDIT-20261216-5c74d55` ([PREFLIGHT_MANIFEST.json](../Audit/Evidence/PREFLIGHT_MANIFEST.json), [PERFORMANCE_BASELINE.md](../Performance/PERFORMANCE_BASELINE.md), [RENDER_TELEMETRY_AND_CAPTURES.json](../Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json) — all original Stage 1 evidence files must remain **unmodified**).
2. **Expected Cumulative Diff Scope:** All owner-approved blocks (`B0-01`..`B6-02`) recorded as `Done` in [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md) (with optional **`B3-03`** explicitly recorded as measured `Done`/`Rejected` OR owner-`Deferred`), with **zero** commits on `main` (`a585949`) and **zero** byte mutations across all `76` audio clips under `Assets/Audio/`.
3. **Independent Replay Steps (All 5 Mandatory):** Execute **Replays 1–5** defined in [TESTING.md](../QA/TESTING.md) §9 verbatim against a clean checkout/disposable copy:
   - Replay 1: Serialized `dotnet build` (`0E/0W`) + `ValidateAllBatch` (`0E/0W`) + `100%` cumulative EditMode & PlayMode pass (including all newly added Stage 2 tests) in cold `-batchmode` + warmed GPU shader verification (`QA-003`) with host `.plist`/Registry SHA-256 unchanged.
   - Replay 2: Manual edit persistence (`Cabo_J_Curvo` + material + deletion -> Capture -> `2× MenuBuildResidence()` -> `PrepareGameGeometry` -> `100%` survival, `0` duplicates, `0` leaked `PropSelectionRoot`).
   - Replay 3: Genuine Days 1–4 playthrough covering `REG-01`..`REG-27` (incl. out-of-order routes, Day 2/4 pause, `Return to Main Menu` -> `Continue` preserving `[J]` Journal and closed doors).
   - Replay 4: Visual & `PlayerLoop` performance delta comparing separate Stage 2 pre-change vs post-change PlayMode baselines (never overwriting Stage 1 EditMode baseline or mixing EditMode vs PlayMode timings): `VIS-01..12`, `PROF-CPU-01..04`, `0` shadow-atlas downgrade warnings, `Texture2D <= 35 MB`, Cookie Atlas `<= 2 MB`, `VIS-12c` PlayMode windows frost/parallax fixed, `0` idle `Canvas.BuildBatch` / `GC.Alloc`, `0` off-room CRT work, `0` leak over 3-cycle soak (retaining `N/A` if any runtime metric is unavailable).
   - Replay 5: Standalone Windows64 & macOS ARM64 smoke builds (`0` `Player.log` errors), `ADR-005` audio SHA-256 parity (`76/76`), `main` @ `a585949`, `B3-03` recorded result or explicit deferral, `0` broken links across all 15 docs.
4. **Hard Stage 3 Release Blockers (Automatic `BLOCKED` Verdict If Any Fails):**
   - Any open **P0** defect or unwaived **P1** regression.
   - Any test failure in cold `-batchmode`, missing warmed GPU shader proof (`QA-003`), or any host `PlayerPrefs` mutation.
   - Any mutation to `main` (`a585949`), original Stage 1 evidence files, or any of the `76` restored audio files (`ADR-005`).
   - Any URP shadow-atlas downgrade warning, PlayMode window frost bug (`LIGHT-001`), shadow acne regression (`LIGHT-002`), or unintended brightening of deliberate horror darkness (`ADR-006`).
   - Any `Player.log` null-shader, missing-script, or missing-audio error in a standalone Player build, or missing disposition for `B3-03`.
