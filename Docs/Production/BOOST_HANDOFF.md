# Canal 420 — Stage 2 Boost Handoff & Stage 3 Verification Guide (`BOOST_HANDOFF.md`)

- **Document ID:** Doc 14 (`Docs/Production/BOOST_HANDOFF.md`)
- **Audit Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Target Audience:** Fresh **Stage 2 (Boost Implementation)** agent or developer starting execution cold from the repository, and **Stage 3 (Independent Verification)** reviewer.
- **Stage 2 Authorization Gate:** Stage 1 Wave 3 Independent Review is **COMPLETE** with verdict **`READY WITH CONDITIONS`** ([TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md) §9). **DO NOT MODIFY** `Assets/`, `Packages/`, `ProjectSettings/`, or `roteiro_completo_canal_420.md` until the developer explicitly authorizes Stage 2, clears any open Unity Editor behind `Temp/UnityLockfile`, and adjudicates the relevant Proposed Decisions (`PDR-P01`..`PDR-P12` in [DECISIONS.md](DECISIONS.md) — starting with `PDR-P05` for `B0-01`).

---

## A. Project Identification, Repository State & Toolchain

| Field | Verified Value |
|---|---|
| **Project Root** | `/Users/felipemacbook/Documents/Projects/Canal 420` |
| **Active Development Branch** | `experimental/nova-versao` (Stage 1 pre-audit HEAD: `5c74d559cd114b2fb3ccd074c4dd9654192c2771`) |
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
  - `ADR-008`–`ADR-012`: Prepare lean solo-indie architecture for 12 days; enforce Audit -> Boost -> Fresh Verification governance; maintain English repository docs (`roteiro_completo_canal_420.md` stays verbatim PT-BR); keep `main` untouched (`a585949`); anchor deltas to `C420-AUDIT-20261216-5c74d55`.
- **Pending Policy Decisions (`PDR-P01`..`PDR-P12` in [DECISIONS.md](DECISIONS.md) §4):** Check developer approval status for the specific `PDR-*` gating each block before executing it!

---

## C. Exact Cold-Start Reading Order

### Mandatory Before Any Edit (Read in Exact Order)
1. [AGENTS.md](../../AGENTS.md) — Operational rules, hard constraints, active Editor hook warnings, routing map.
2. [BOOST_HANDOFF.md](BOOST_HANDOFF.md) *(this document)* — Execution sequence, safety rules, Block `B0-01` blueprint.
3. [DECISIONS.md](DECISIONS.md) — Binding `ADR-001`..`012` and developer-adjudicated `PDR-P01`..`P12`.
4. [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md) — Check which blocks are `Pending`, `In Progress`, or `Done`.
5. [RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md) — Exact specification of your assigned Block ID (`B0-01`..`B6-02`).

### Domain-Specific References (Read Only When Your Assigned Block Touches That Domain)
- **Runtime C#, `DayManager`, Progression, Modals:** [ARCHITECTURE.md](../../ARCHITECTURE.md) & [MAPA_MENTAL_OPERACIONAL.md](../../MAPA_MENTAL_OPERACIONAL.md)
- **Scene Builders, Props, Persistence, Folder Moves:** [GRAYBOX.md](../Art/GRAYBOX.md), [ASSET_INVENTORY.md](../Art/ASSET_INVENTORY.md), [MIGRATION_MANIFEST_DRAFT.json](../Audit/Evidence/MIGRATION_MANIFEST_DRAFT.json)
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
  3. `QA-003` (**P1**): `M1VisualShaders` deterministically false-fails in cold `-batchmode` — **solved in `B0-02`**.
  4. `QA-004` (**P1**): 8 of 33 tests mutate host OS `PlayerPrefs` — **solved in `B0-03`**.
  5. `HYGIENE-006` (**P1**): `153` hardcoded `"Assets/..."` paths across 10 scripts — **NEVER move asset folders before `B1-02` Batch 0 (`Canal420AssetPaths.cs`)**.
  6. `ARCH-001` (**P1**): Moving `[SerializeField]` arrays off `DayManager` (`B2-01`) clears scene YAML links unless `Canal420GreyboxBuilder.cs` is updated and `SampleScene.unity` rebuilt atomically.
- **Explicit Stage 1 Uncertainties (`N/A` / Unverified — Must Be Measured in Stage 2/3):**
  - Live PlayMode `PlayerLoop` FPS, CPU/GPU ms, Draw Calls, Batches, SetPass, `GC.Alloc B/frame`, and `Audio.DSPLoad %` are **`N/A`** (collected in `B6-01` via `PROF-CPU-01..04` & `VIS-01..12`).
  - All `8` `PlayerPrefs`-touching tests (`M3` + `P1`–`P7`) were skipped in Stage 1 for host isolation (run first in `B0-03`).
  - Standalone Windows/macOS Player execution (`BUILD-001` shader stripping & `BUILD-007` standalone resolution) was not executed in Stage 1 (verified in `B5-01` / `B6-02`).

---

## E. Implementation Sequence, Parallelization & Blockers

Full 26-block specifications and Mermaid dependency graph live in [RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md).

| Phase | Blocks | Execution Mode | Primary Prerequisite / Blocker |
|---|---|---|---|
| **Phase 0: Preparation & Safety** | `B0-01` -> (`B0-02` \|\| `B0-03` \|\| `B0-04`) | `B0-01` strictly first; then `B0-02/03/04` parallelizable | `PDR-P05` (auto-hooks) |
| **Phase 1: Cleanup & Critical Correctness** | (`B1-01` -> `B1-02`) \|\| `B1-03` \|\| `B1-04` \|\| `B1-05` | `B1-01/03/04/05` parallel after Phase 0; `B1-02` after `B1-01` | `PDR-P06` (packages), `PDR-P08` (`_Project/` go/no-go), `PDR-P10` (bias), `PDR-P11` (layers) |
| **Phase 2: Core Architecture & 12-Day** | `B2-01` -> `B2-02` -> (`B2-03` \|\| (`B2-04` -> `B2-05`)) | `B2-01 -> B2-02` sequential; then `B2-03` parallel with `B2-04 -> B2-05` | `PDR-P01` (JSON save), `PDR-P02` (loc), `PDR-P03` (input/access), `PDR-P07` (`.asmdef`/extract), `PDR-P12` (12-day SOs) |
| **Phase 3: Performance & Project Settings** | (`B3-01` -> `B3-02` -> `B3-03`) \|\| `B3-04` \|\| `B3-05` | 3 parallel tracks (GPU, CPU, Audio) after upstream prereqs | `PDR-P10` (AA/SSAO/Corridor/HDR), `PDR-P11` (Audio) |
| **Phase 4: Graybox Maturation** | `B4-01` -> `B4-02` -> `B4-03` | Strictly sequential | `PDR-P09` (override ledger) |
| **Phase 5: Release Automation & Docs** | `B5-01` -> `B5-02` | Strictly sequential | `PDR-P04` (Win IL2CPP, macOS signing, Steamworks) |
| **Phase 6: Walkthroughs & Stage 3 Gate** | `B6-01` -> `B6-02` | Strictly sequential | All prior approved blocks `Done` |

---

## F. Protected Files, GUID Rules, Invariants & Rollback Discipline

- **Protected Never-Touch Targets:** `main` branch (`a585949`); all `76` audio binaries under `Assets/Audio/` (`ADR-005`); `roteiro_completo_canal_420.md` narrative tone/canon (`ADR-007`); `Docs/Audit/Evidence/PREFLIGHT_MANIFEST.json` (immutable historical baseline anchor).
- **GUID Integrity Rule:** NEVER move, rename, or delete any file under `Assets/` via shell `mv`/`rm`. Always use `AssetDatabase.MoveAsset` / `AssetDatabase.DeleteAsset` inside Unity Editor so `.meta` GUIDs remain 100% intact.
- **Hard Technical Invariants:** `13.20m × 12.20m × 2.74m` perimeter; `Player` `1.80m / r=0.30m / eye=1.65m`; Climax Clear Zone `X:[3.08,4.78], Z:[2.15,4.48], Y:(0.025,1.80)` collider-free; `Fogao/Pano_Forno_Frente` direct child; `Fogao_Interagir.minY >= 0.83m`; `Estante_Sala_Interagir.maxY <= 1.66m`; `0` `Lote_*` on disk in `SampleScene.unity`; `BatchingStatic` OFF on all 43 moving pivots + 8 window/backdrop renderers (post-`B1-03`); `skybox == null`, `sun == null`, `9/3/1/8` lights/probes, `HSV sat <= 0.45f`; `M_Mirror_Glass == 1`; `76/76` audio `preloadAudioData: 1`; zero Day 3 phone ringing.
- **Atomic Rollback Rule:** Land **1 commit per block** (or per sub-batch for `B1-02`) on `experimental/nova-versao` (or a feature branch off it). Tag `pre-<block-id>` before any asset move or scene-schema change. Rollback is `git revert <commit>` (plus scene rebuild if builder/scene changed).

---

## G. Verified vs Unverified Operational Procedures

| Procedure | Status in Stage 1 | Command / Exact Invocation | Notes / Caveats |
|---|---|---|---|
| **Serialized `dotnet build`** | **VERIFIED** (`4.41s`, `0E/0W`) | Acquire `${TMPDIR:-/tmp}/canal420_build.lock` -> `dotnet build "Assembly-CSharp.csproj" --no-incremental -v minimal && dotnet build "Assembly-CSharp-Editor.csproj" --no-incremental -v minimal` | Writes only to `Temp/obj` & `Temp/bin/Debug`. Update `.csproj` names after `B2-03` `.asmdef` split. |
| **Headless Scene & Spatial Validation** | **VERIFIED** (`56.09s` cold, `0E/0W`) | `Unity -batchmode -nographics -quit -projectPath "<path>" -executeMethod Canal420.EditorTools.Canal420SceneValidator.ValidateAllBatch` | Category B1 (opens `SampleScene` if inactive; `0` disk writes; throws on errors). |
| **Filtered EditMode Tests (25 non-`PlayerPrefs`)** | **VERIFIED** (`24/25` PASS, `M1` FAIL `QA-003`) | `Unity -batchmode -nographics -projectPath "<path>" -runTests -testPlatform EditMode -testFilter <filter>` | All `26/26` become CI-green & hermetic only after `B0-02` + `B0-03`. |
| **PlayMode Tests (`7` `[UnityTest]`)** | **UNVERIFIED (Skipped in Stage 1)** | Until `B2-03`: `-runTests -testPlatform EditMode -testFilter Canal420.EditorTools.Canal420PlayModeTests`. After `B2-03`: `-testPlatform PlayMode`. | **DO NOT RUN** against host without backing up `~/Library/Preferences/unity.KENOMA.Canal 420.plist` until `B0-03` lands! |
| **Live Unity MCP Inspection** | **UNVERIFIED (Bridge Offline `0` instances)** | Read `mcpforunity://instances` & `mcpforunity://editor/state` first; never call `execute_menu_item` on Category C rebuilds without backup. | Fall back to disposable-copy batchmode if bridge is offline. |
| **Disposable Copy Creation (Safe Sandbox)** | **VERIFIED** (Checks B1–B4) | Copy `Assets/`, `Packages/`, `ProjectSettings/` to scratch folder outside repo (never inside `Assets/`); snapshot host `.plist` SHA-256 before/after. | Always delete scratch copy after harvesting logs/JSONs. |
| **Standalone macOS / Windows Build** | **UNVERIFIED (Unrun in Stage 1)** | `Canal420BuildHelper.BuildMacOSStandaloneBatch` (macOS); `BuildWindowsStandaloneBatch` added in `B5-01`. | Never run on original repo before `B0-01`; inspect `Player.log` (`0` errors). |

---

## H. First Safe Executable Block in Complete Detail (`B0-01`)

> **Prerequisite Check:** Confirm (1) Stage 1 Wave 3 verdict is `READY` / `READY WITH CONDITIONS`, (2) developer approved `PDR-P05`, (3) `git status` shows zero unexpected edits in `Assets/`/`Packages/`/`ProjectSettings/`, and (4) you have marked `B0-01` as `In Progress` with a UTC timestamp in [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md).

### Exact Code Changes for `B0-01` (Zero Scene or Asset Mutations!)
1. **File 1: `Assets/Scripts/Editor/Canal420GreyboxBuilder.cs`**
   - **Target 1 (Auto-hook registration L153–165 & `TryAutoBuildOnceOnLoad` L167–299):**
     - In the static constructor (`Canal420GreyboxBuilder()`, L153–157) and `OnPlayModeStateChanged` (L159–165), guard automatic scheduling so headless batchmode runs never auto-trigger rebuilds on load:
       ```csharp
       if (!Application.isBatchMode)
       {
           EditorApplication.delayCall += TryAutoBuildOnceOnLoad;
       }
       ```
     - Inside `TryAutoBuildOnceOnLoad()` (L167–299), keep the sentinel checks runnable when invoked explicitly (e.g., via an `internal static void RunSentinelCheckForTests()` wrapper or reflection in a disposable test), and replace ALL three silent mutating call sites with opt-in guards (`!Application.isBatchMode && EditorPrefs.GetBool("Canal420_EnableAutoRebuild", false)`):
       1. **L285–291 (`NeedsAudioClipReassign`):** Instead of calling `existingAudio.AutoAssignImportedClips()` + `EditorSceneManager.SaveScene(activeScene)`, log a non-destructive `Debug.LogWarning("[Canal 420] Audio clips need reassignment. Auto-save is disabled for safety (GRAYBOX-002).")` unless opt-in is enabled.
       2. **L292 (`EnsureKenomaLogoAndAppIconOptimized`):** Gate `EnsureKenomaLogoAndAppIconOptimized()` (L301–324, which silently calls `ti.SaveAndReimport()` on `KENOMA.png` and `PlayerSettings.SetIcons(...)`) behind the same opt-in guard so opening Unity never silently mutates `.meta` or `ProjectSettings`.
       3. **L298 (`BuildAndFixCompleteResidence(saveScene: true, logBanner: true)`):** Replace with:
          ```csharp
          if (!Application.isBatchMode && EditorPrefs.GetBool("Canal420_EnableAutoRebuild", false))
          {
              BuildAndFixCompleteResidence(saveScene: true, logBanner: true);
          }
          else
          {
              Debug.LogWarning("[Canal 420] Scene/assets out of sync with GreyboxBuilder v53 sentinels. Auto-rebuild is disabled for safety (GRAYBOX-001). Run 'Canal 420/Construir e Corrigir Residência Greybox Completa' manually if intended.");
          }
          ```
   - **Target 2 (`MenuBuildResidence`, L365–375):**
     - **Compilation Safety Warning (`CS0104`):** Do **NOT** add a bare `using System;` directive to `Canal420GreyboxBuilder.cs` — the file contains 10 unqualified `Object.*` calls (`L443, 471, 491, 651, 1159, 5622, 5630, 7334, 7454, 7462`) that become ambiguous (`System.Object` vs `UnityEngine.Object`) if `using System;` is added. Either fully qualify `System.IO.Path`, `System.IO.Directory`, `System.IO.File`, and `System.DateTime.UtcNow`, or add only `using System.IO;` while keeping `System.DateTime.UtcNow` fully qualified.
     - Before calling `BuildAndFixCompleteResidence(saveScene: true, logBanner: true)`:
       1. Ensure the backup directory exists outside `Assets/` (anchored to the project root via `Application.dataPath`, never assuming process CWD) and copy `Assets/Scenes/SampleScene.unity`:
          ```csharp
          string projectRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, ".."));
          string backupDir = System.IO.Path.Combine(projectRoot, "Temp", "Canal420SceneBackups");
          System.IO.Directory.CreateDirectory(backupDir);
          string sourceScene = System.IO.Path.Combine(projectRoot, "Assets", "Scenes", "SampleScene.unity");
          string backupPath = System.IO.Path.Combine(backupDir, $"SampleScene_{System.DateTime.UtcNow:yyyyMMdd_HHmmss}.unity");
          if (System.IO.File.Exists(sourceScene))
              System.IO.File.Copy(sourceScene, backupPath, overwrite: true);
          ```
          *(Lifecycle note: `Temp/Canal420SceneBackups/` is gitignored outside `Assets/` and persists across rebuilds within the active Editor/batch session; Unity clears `Temp/` on clean Editor exit, so use Git for cross-session recovery.)*
       2. If `!Application.isBatchMode && SceneManager.GetActiveScene().isDirty`, display `EditorUtility.DisplayDialog("Canal 420 — Confirmar Reconstrução", "A cena aberta tem alterações não salvas que serão substituídas. Um backup do arquivo em disco foi salvo em Temp/Canal420SceneBackups/.", "Reconstruir", "Cancelar")` and return early if cancelled.
   - **Target 3 (`PrepareGameGeometry`, L1150–1162):**
     - Strip `GetComponentsInChildren<PropSelectionRoot>(true)` across **every** root returned by `scene.GetRootGameObjects()` (not only `arch` and `daughters`) so reparented props can never leak `PropSelectionRoot` into Play Mode or builds (`QA-005`).
     - **Critical Ordering Constraint:** This full-scene `PropSelectionRoot` stripping pass **MUST execute BEFORE** calling `BatchRoomDetails(arch)` and `BatchRoomDetails(daughters)` — `BatchRoomDetails` (`L1193`) skips any subtree containing a `MonoBehaviour`, so leaving `PropSelectionRoot` attached during batching would suppress `Lote_*` batch creation.
2. **File 2: `Assets/Scripts/Editor/Canal420LightingTests.cs`**
   - **Target (`[InitializeOnLoad]` ctor/handler L26–46 & `TryRunDeferredEditorCheck` L48–126):**
     - Add early guard at entry of `TryRunDeferredEditorCheck()` (L48):
       ```csharp
       if (Application.isBatchMode || !EditorPrefs.GetBool("Canal420_EnableAutoTests", false))
           return;
       ```
     - Keep `MenuRunAllSuite()` (MenuItem) and `RunAllSuiteBatch()` / `RunBatchBuildAndAudit()` (CLI) 100% unchanged and fully functional.

### Exact Verification Sequence for `B0-01`
1. Run serialized `dotnet build` (`Assembly-CSharp.csproj` & `Assembly-CSharp-Editor.csproj`) -> **must exit `0` with `0` errors, `0` warnings**.
2. Verify `git diff --stat` touches **ONLY** `Canal420GreyboxBuilder.cs`, `Canal420LightingTests.cs`, and docs (`AGENTS.md`, `GRAYBOX.md`, `RESTRUCTURING_PROGRESS.md`). Zero modifications to `SampleScene.unity` or any asset!
3. Run isolated disposable-copy verification:
   - `ValidateAllBatch` -> **`0E/0W`**.
   - Move `Perfil_Porta_Box.localPosition.y` to `1.035f`, save scene, invoke `TryAutoBuildOnceOnLoad()` directly (via `internal` test helper or `BindingFlags.Static | BindingFlags.NonPublic` reflection — note `Application.isBatchMode` only suppresses auto-registration and destructive rebuild, NOT the warning branch!) -> assert warning logged AND `Perfil_Porta_Box.localPosition.y == 1.035f` (NOT overwritten!).
   - Run `PrepareGameGeometry` on a preview scene with a reparented `Cinzeiro_MesaCentro` under `Casa_Base` -> assert `0` `PropSelectionRoot` remaining across the entire scene.
   - Verify explicit rebuild backup in headless batchmode inside the disposable copy: note that `MenuBuildResidence()` (`L366–375`) does **not** call `EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity")`. Open `SampleScene.unity` first via a disposable batch wrapper calling `EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single); Canal420GreyboxBuilder.MenuBuildResidence(); Canal420SceneValidator.ValidateAllBatch();` -> assert a timestamped `SampleScene_*.unity` backup file is created under `Temp/Canal420SceneBackups/` (verify before Unity exits or inside the same batch method, since Unity clears `Temp/` on exit) and rebuild + validation succeed cleanly (`0E/0W`). **Do NOT invoke `Canal420LightingTests.RunBatchBuildAndAudit()` during `B0-01`:** it chains into `RunAllSuiteBatch()`, which runs `M1VisualShaders` (deterministic cold-CI failure `QA-003` until `B0-02`) and `M3Verbs...` (writes host OS `PlayerPrefs` `QA-004` until `B0-03`).
4. Update `AGENTS.md` §0.2, `Docs/Art/GRAYBOX.md`, and mark `B0-01` **`Done`** in `Docs/Production/RESTRUCTURING_PROGRESS.md` with exact timestamps, modified files, and test output. Commit atomically on `experimental/nova-versao`, then proceed to `B0-02` / `B0-03` / `B0-04`!

---

## I. Documentation Maintenance Procedures

After EVERY completed Stage 2 block:
1. Update the block's row in [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md) (status, UTC timestamps, files, commands run, pass/fail, evidence, next action).
2. Update any affected canonical doc listed in the block's `Required Documentation Updates` field (`AGENTS.md`, `ARCHITECTURE.md`, `MAPA_MENTAL_OPERACIONAL.md`, `GRAYBOX.md`, `ASSET_INVENTORY.md`, `PERFORMANCE_BASELINE.md`, `TESTING.md`, `DECISIONS.md`, `PROJECT_STATUS.md`).
3. If any player-visible PT-BR text changes (with developer approval), update [roteiro_completo_canal_420.md](../../roteiro_completo_canal_420.md) in the same delivery.
4. Run a relative markdown link check across all 15 canonical docs (`0` broken links).

---

## J. Recovery Procedures & Exact Cold-Restart Sequence

### Incident Recovery Playbook
- **Accidental Scene Overwrite / Corrupt Scene:** Restore from `Temp/Canal420SceneBackups/` (post-`B0-01`) or `git checkout -- Assets/Scenes/SampleScene.unity Assets/Scenes/SampleScene/OcclusionCullingData.asset`, refresh Unity, run `ValidateAllBatch`.
- **Crashed / Aborted PlayMode Test Polluted Host `PlayerPrefs` (pre-`B0-03`):** Restore the pre-test backup copy of `~/Library/Preferences/unity.KENOMA.Canal 420.plist` and run `killall cfprefsd` on macOS so cached plist state flushes cleanly.
- **Stuck Serialized `dotnet build` Lock:** Verify no `dotnet` process is running (`ps aux | grep dotnet`), then `rmdir "${TMPDIR:-/tmp}/canal420_build.lock"`.
- **Broken Asset GUIDs After Move:** Immediately `git reset --hard pre-batch-<N>` and let Unity reimport; NEVER hand-edit `.meta` GUIDs.

### Exact Cold-Restart Sequence (When Resuming After Any Compaction or Session Reset)
1. Run `git status` and `git log -n 5 --oneline` (confirm branch `experimental/nova-versao` and `main` still at `a585949`).
2. Read [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md) to identify the last `Done` block and the next `Pending` (or interrupted `In Progress`) block.
3. Read that block's full specification in [RESTRUCTURING_PLAN.md](RESTRUCTURING_PLAN.md) and its gating `PDR-*` status in [DECISIONS.md](DECISIONS.md).
4. Run serialized `dotnet build` to verify clean starting compile state (`0E/0W`) before writing a single line of code.

---

## K. Stage 3 — Independent Fresh Verification Swarm Specification

> **Governance (`ADR-009`):** Stage 3 MUST be executed by a **fresh agent/swarm that authored ZERO Stage 2 code**.

1. **Original Anchored Baseline:** `C420-AUDIT-20261216-5c74d55` ([PREFLIGHT_MANIFEST.json](../Audit/Evidence/PREFLIGHT_MANIFEST.json), [PERFORMANCE_BASELINE.md](../Performance/PERFORMANCE_BASELINE.md), [RENDER_TELEMETRY_AND_CAPTURES.json](../Performance/Evidence/RENDER_TELEMETRY_AND_CAPTURES.json)).
2. **Expected Cumulative Diff Scope:** All approved blocks (`B0-01`..`B6-02`) recorded as `Done` in [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md), committed on `experimental/nova-versao` (or Stage 2 branch), with **zero** commits on `main` (`a585949`) and **zero** byte mutations across all `76` audio clips under `Assets/Audio/`.
3. **Independent Replay Steps (All 5 Mandatory):** Execute **Replays 1–5** defined in [TESTING.md](../QA/TESTING.md) §9 verbatim against a clean checkout/disposable copy:
   - Replay 1: Serialized `dotnet build` (`0E/0W`) + `ValidateAllBatch` (`0E/0W`) + `100%` EditMode & PlayMode pass in cold `-batchmode` with host `.plist`/Registry SHA-256 unchanged.
   - Replay 2: Manual edit persistence (`Cabo_J_Curvo` + material + deletion -> Capture -> `2× MenuBuildResidence()` -> `PrepareGameGeometry` -> `100%` survival, `0` duplicates, `0` leaked `PropSelectionRoot`).
   - Replay 3: Genuine Days 1–4 playthrough covering `REG-01`..`REG-27` (incl. out-of-order routes, Day 2/4 pause, `Return to Main Menu` -> `Continue` preserving `[J]` Journal and closed doors).
   - Replay 4: Visual & `PlayerLoop` performance delta vs `C420-AUDIT-20261216-5c74d55` (`VIS-01..12`, `PROF-CPU-01..04`, `0` shadow-atlas downgrade warnings, `Texture2D <= 35 MB`, Cookie Atlas `<= 2 MB`, `VIS-12c` PlayMode windows frost/parallax fixed, `0` idle `Canvas.BuildBatch` / `GC.Alloc`, `0` off-room CRT work, `0` leak over 3-cycle soak).
   - Replay 5: Standalone Windows64 & macOS ARM64 smoke builds (`0` `Player.log` errors), `ADR-005` audio SHA-256 parity (`76/76`), `main` @ `a585949`, `0` broken links across all 15 docs.
4. **Hard Stage 3 Release Blockers (Automatic `BLOCKED` Verdict If Any Fails):**
   - Any open **P0** defect or unwaived **P1** regression.
   - Any test failure in cold `-batchmode` or any host `PlayerPrefs` mutation.
   - Any mutation to `main` (`a585949`) or any of the `76` restored audio files (`ADR-005`).
   - Any URP shadow-atlas downgrade warning, PlayMode window frost bug (`LIGHT-001`), shadow acne regression (`LIGHT-002`), or unintended brightening of deliberate horror darkness (`ADR-006`).
   - Any `Player.log` null-shader, missing-script, or missing-audio error in a standalone Player build.
