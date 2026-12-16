# Canal 420 — Master Stage 2 Restructuring Plan (`RESTRUCTURING_PLAN.md`)

- **Document ID:** Doc 02 (`Docs/Production/RESTRUCTURING_PLAN.md`)
- **Audit Baseline ID:** `C420-AUDIT-20261216-5c74d55`
- **Repository Revision:** Branch `experimental/nova-versao`, Baseline Pre-Audit Commit `5c74d559cd114b2fb3ccd074c4dd9654192c2771` (`main` untouched at `a585949`; Stage 1 docs committed at `b155d9fcd81824478e5d56709427f71e72244bb4` with zero production changes)
- **Governance Status:** **PROPOSED BLUEPRINT — ZERO BLOCKS EXECUTED (`0/26` Pending).** Stage 1 Wave 3 Independent Review completed with verdict **`READY WITH CONDITIONS`** ([TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md) §9); Stage 2 implementation remains **STRICTLY GATED** on explicit owner authorization for Stage 2 and each block's exact scope (distinct from `PDR-*` technical approvals in [DECISIONS.md](DECISIONS.md)).
- **Live Execution Tracker:** [RESTRUCTURING_PROGRESS.md](RESTRUCTURING_PROGRESS.md) (100% Block ID synchronized: `B0-01`..`B6-02`, all `Pending`)
- **Directory Migration Companion:** [MIGRATION_MANIFEST_DRAFT.json](../Audit/Evidence/MIGRATION_MANIFEST_DRAFT.json) *(immutable Stage 1 draft — see §3 below for reconciled path counts: `141` unique per-asset triples / `162` total non-comment C# sites across `11` scripts, and **quarantined rollback warnings**)*
- **Master Findings Reference:** [TECHNICAL_AUDIT.md](../Audit/TECHNICAL_AUDIT.md) (`102` raw findings mapped 100% across `26` atomic blocks)

---

## 1. Execution Governance, Serialization Rules & Dependency Graph

### 1.1. Binding Execution & Rollback Safety Rules (Stage 1.5 Hardened)
1. **No Inferred Approvals or VCS Permissions:** Never assume approval of any `PDR-P01`..`PDR-P12` or Stage 2 execution. Approving `PDR-P05` approves the technical hook-disarm design only and is **distinct from owner permission to implement `B0-01` or start Stage 2**. Never assume permission for Git commits, tags, branch switches, pushes, or external operations — obtain explicit owner authorization before any VCS write.
2. **Strict Serialization & Single Unity Operator:** Serialize **all** code writes touching overlapping files, asset moves, builder changes, shared documentation updates (`AGENTS.md`, `RESTRUCTURING_PROGRESS.md`, `PERFORMANCE_BASELINE.md`, `TESTING.md`), and Unity Editor/CLI operations under **one Unity operator**. Parallel independent **read-only** inspection/analysis is allowed where useful. Stage 2 may use Teamwork **only if the owner explicitly selects it AND the exact local workspace is verified** (`ADR-009`).
3. **Authored-State Protection Before Any Pre-`B4-01` Rebuild:** Before any block ahead of `B4-01` that requires a scene rebuild (`B1-03`, `B1-05`, `B2-01`, `B2-02`, etc.), require explicit preservation of authored manual state, a **unique non-overwriting durable backup outside `Assets/` and outside volatile `Temp/`** (including `SampleScene.unity`, generated dependencies, and paired `.meta` files) with a verified isolated restore check, AND **isolated before/after comparisons** in a disposable copy (hierarchy, transforms, materials, serialized bindings, duplicate counts). **STOP immediately on any unexplained edits, lost bindings, or duplicate objects.**
4. **Safe Narrow Rollback Policy (Broad Restores & Hard Resets Prohibited):**
   - **PROHIBITED** in all active instructions: `git reset --hard`, broad `git checkout -- <folder>`, system-wide preference actions (e.g., `killall cfprefsd` or overwriting host `PlayerPrefs` plists), and **unconditional `MenuBuildResidence()` rebuilds** during rollback.
   - **REQUIRED:** Record expected pre/post SHA-256 hashes of agent-owned files and protect concurrent/untracked owner work. To roll back, either (a) **restore from the verified isolated pre-block durable recovery point** (verifying hashes match expected pre-block state), or (b) **narrowly reverse ONLY the authorized agent-owned file edits** (stopping immediately if any file's current hash no longer matches the expected post-edit hash, indicating concurrent user edits!). If an owner-authorized VCS commit exists, revert only that narrow authorized commit with owner confirmation; never discard unrelated edits.
5. **Progressive Per-Block Verification & Pre-Change Runtime Baselines:** Every block requires serialized `dotnet build` (`0E/0W`), the applicable progressive per-block test gate ([TESTING.md](../QA/TESTING.md) §2.1.D — including **all newly added tests from earlier blocks**; never apply the `33/33` gate before `B0-03` proves `PlayerPrefs` isolation), zero violations of `ADR-001`–`ADR-012`, and pre-change isolated PlayMode baseline measurements before affected optimizations (`B2-02`, `B3-01`..`B3-05`; never overwrite original Stage 1 EditMode baseline files).

```mermaid
flowchart TD
    S1(["Stage 1 Complete + Owner Auth\nC420-AUDIT-20261216-5c74d55"]) --> B0_01["B0-01: Disarm Auto-Hooks,\nDurable Backup & Guard (P0)"]
    B0_01 --> B0_02["B0-02: Cold-CI M1 + Warmed GPU\n& Validator Hygiene (P1)"]
    B0_02 --> B0_03["B0-03: Injectable Test\nPlayerPrefs Isolation (P1)"]
    B0_03 --> B0_04["B0-04: Repair URP Assets,\nLayers 30/31 & Char Tests (P1)"]

    B0_04 --> B1_01["B1-01: Safe Orphan Prune +\nGit/Root Hygiene (P2)"]
    B1_01 --> B1_02["B1-02: Reconciled Path Registry\nBatch 0 + Deferred Moves (P1)"]
    B1_02 --> B1_03["B1-03: Window Batching Fix,\nShadow Bias & Shader.Find (P1)"]
    B1_03 --> B1_04["B1-04: Gameplay, Pause,\nMenu/Continue & Audio Parity (P2)"]
    B1_04 --> B1_05["B1-05: Physics Anti-Snag,\nColliders, Layers & Occlusion (P1)"]

    B1_05 --> B2_01["B2-01: Extract ModalCoordinator\n& InteriorLightingController (P1)"]
    B2_01 --> B2_02["B2-02: Extract Condition/Overlay,\nRemove Find* & SettingsStore (P1)"]
    B2_02 --> B2_03["B2-03: 4-Assembly (4 .asmdef) +\nTest Split & Internal Seams (P1)"]
    B2_03 --> B2_04["B2-04: Atomic JSON Save,\n12-Day SOs & DEMO SKU (P0/P1)"]
    B2_04 --> B2_05["B2-05: Localization, Reduced\nFlashing, Bus Sliders & Input (P1)"]

    B2_05 --> B3_01["B3-01: Shadow Atlas Tiers,\nMSAA/SMAA/SSAO & Mirror (P1)"]
    B3_01 --> B3_02["B3-02: DirtyLit Guard, Portal\nBounds, Textures & Stripping (P1)"]
    B3_02 --> B3_03["B3-03: Optional A/B Corridor &\n64-bit HDR (Result or Deferral) (P2)"]
    B3_03 --> B3_04["B3-04: UGUI Dirtying, CRT\nCulling & CPU/RAM Polish (P1)"]
    B3_04 --> B3_05["B3-05: Audio Limiter SR,\nPools & Reverb Guards (P2)"]

    B3_05 --> B4_01["B4-01: stableId, SceneOverrides\nLedger & Capture Tool (P0/P1)"]
    B4_01 --> B4_02["B4-02: PropSelectionRoot,\nRe-Pivots & Batch Parity (P2)"]
    B4_02 --> B4_03["B4-03: Prefab Graduation Slots\n& Character Curve Fix (P1)"]

    B4_03 --> B5_01["B5-01: Win/Mac Batch Build,\nSigning, Steamworks & link.xml (P1)"]
    B5_01 --> B5_02["B5-02: Sync All 15 Canonical\nDocs + Link CI Gate (P1)"]

    B5_02 --> B6_01["B6-01: Genuine Walkthroughs &\nUnity.PerformanceTesting (P1)"]
    B6_01 --> B6_02["B6-02: Standalone Smoke Builds,\nB3-03 Disposition & Stage 3 Gate (P1)"]
```

---

## 2. Phase-by-Phase Executable Block Specifications (`B0-01`..`B6-02`)

### Phase 0 — Preparation & Safety (`B0-01`..`B0-04`)

#### `B0-01` — Disarm Destructive `[InitializeOnLoad]` Auto-Hooks + Pre-Rebuild Divergence Guard, Durable Backup & `QA-005` Marker Cleanup
- **Related Finding IDs:** `GRAYBOX-001` (**P0**), `GRAYBOX-002` (**P1**), `QA-005` (**P1**), `QA-007` (**P2**), `BUILD-008` (**P2**)
- **Objective & Justification:** Eliminate the #1 workspace data-loss hazard before any other code, scene, or asset edit runs — ensuring domain reloads and Play Mode exits never silently rebuild/overwrite `SampleScene.unity`, never auto-save unrelated edits, never silently reimport `KENOMA.png` / mutate `PlayerSettings`, and never auto-run mutating tests, while preventing unsafe manual rebuilds and leaked `PropSelectionRoot` markers.
- **Priority / Dependencies / Prerequisites:** **P0** · Dependencies: None (First Executable Block) · **Mandatory Pre-Execution Prerequisites:** (1) Explicit owner authorization for `B0-01`'s exact scope (distinct from `PDR-P05`), (2) `PDR-P05` approved in [DECISIONS.md](DECISIONS.md), (3) verified Unity Editor & active scene identity (confirming any open session behind `Temp/UnityLockfile`), (4) preservation of any unsaved edits, and (5) a **durable pre-block recovery point outside volatile directories (`Temp/`, `/tmp/`)** with a **successful isolated restore check** recorded before editing.
- **File Ownership Boundary:** Editor hooks only (`Canal420GreyboxBuilder.cs`, `Canal420LightingTests.cs`) + non-volatile backup path configuration. Zero runtime or scene asset mutations in the production workspace.
- **Affected Files / Symbols:** `Assets/Scripts/Editor/Canal420GreyboxBuilder.cs` (ctor/`OnPlayModeStateChanged` L153–165, `TryAutoBuildOnceOnLoad` L167–299, `EnsureKenomaLogoAndAppIconOptimized` L301–324, `MenuBuildResidence` L365–375, `PrepareGameGeometry` L1150–1162), `Assets/Scripts/Editor/Canal420LightingTests.cs` (`[InitializeOnLoad]` ctor/handler L26–46, `TryRunDeferredEditorCheck` L48–126).
- **Specific Proposed Modifications:**
  1. Guard automatic scheduling in `Canal420GreyboxBuilder()` (L153–157) & `OnPlayModeStateChanged` (L159–165) on `!Application.isBatchMode`, and inside `TryAutoBuildOnceOnLoad()` (L167–299) replace all three silent mutating call sites — `BuildAndFixCompleteResidence(saveScene: true)` (L298), `EditorSceneManager.SaveScene()` (L285–291), and `EnsureKenomaLogoAndAppIconOptimized()` (L292, which calls `ti.SaveAndReimport()` & `PlayerSettings.SetIcons()`) — with non-destructive `Debug.LogWarning(...)` prompts gated behind `!Application.isBatchMode && EditorPrefs.GetBool("Canal420_EnableAutoRebuild", false)`.
  2. In `MenuBuildResidence()` (L365–375): **A clean `isDirty` flag and a single file copy in `Temp/` do NOT establish safety** (`Temp/` is cleared by Unity on clean exit, and saved-on-disk manual edits have `isDirty == false`). Implement strict pre-rebuild blocking & durable backup:
     - **Block unsafe regeneration** immediately (aborting before destroying any root) on **any** of: (a) **wrong/unloaded scene** (`activeScene.path != "Assets/Scenes/SampleScene.unity"`), (b) **dirty in-memory state** (`activeScene.isDirty` without explicit confirmation; cancel aborts cleanly), (c) **saved-on-disk but uncaptured changes** (scene or generated assets differ from the last recorded builder manifest/hash without explicit override), (d) **unknown divergence** (baseline hash unreadable/missing), or (e) **backup failure** (any I/O exception, zero-byte copy, or missing paired metadata).
     - **Unique, non-overwriting durable backups outside volatile directories:** Resolve the backup root outside `Assets/` AND outside volatile `Temp/` (e.g., an owner-approved gitignored `<projectRoot>/.canal420_backups/<yyyyMMdd_HHmmssfff>_<guid8>/` directory or external path outside the workspace), creating a unique folder per run (never overwriting an existing backup!) containing `Assets/Scenes/SampleScene.unity` + `SampleScene.unity.meta`, `Assets/Scenes/SampleScene/OcclusionCullingData.asset` + `.meta`, and every generated dependency & paired `.meta` overwritten by `BuildAndFixCompleteResidence` (`Assets/Materials/Greybox/`, `Assets/Meshes/Greybox/`, `Assets/Textures/{Generated,RetroSurface,Characters}/`, `Assets/Models/Characters/`, `Assets/Settings/{PC_RPAsset,PC_Renderer,SampleSceneProfile}.asset`). Use fully qualified `System.IO.*` and `System.DateTime.UtcNow` — **never** add bare `using System;` to `Canal420GreyboxBuilder.cs` (triggers `CS0104` across 10 unqualified `Object.*` calls at `L443, 471, 491, 651, 1159, 5622, 5630, 7334, 7454, 7462`).
  3. In `PrepareGameGeometry(Scene scene)` (L1150–1162): strip `PropSelectionRoot` across **all** `scene.GetRootGameObjects()` (not only `arch` and `daughters`) **BEFORE** calling `BatchRoomDetails(arch)` and `BatchRoomDetails(daughters)` (`BatchRoomDetails` at `L1193` skips subtrees with any `MonoBehaviour`), closing the `QA-005` leaked-marker bug immediately.
  4. In `Canal420LightingTests`: gate `TryRunDeferredEditorCheck()` (L48) behind `if (Application.isBatchMode || !EditorPrefs.GetBool("Canal420_EnableAutoTests", false)) return;`.
- **Execution Order:** **Strictly Sequential (Phase 0 Step 1 of 4: `B0-01 -> B0-02 -> B0-03 -> B0-04`).**
- **Risks & Protected Invariants:** Explicit `MenuBuildResidence()` (when invoked on the verified scene with durable backup succeeding) must remain functional; `SampleScene.unity` and all generated assets must remain untouched by `B0-01` itself. Note `MenuBuildResidence()` (`L366–375`) does not open `SampleScene.unity` itself, so headless disposable-copy verification must open `Assets/Scenes/SampleScene.unity` first — **do NOT invoke `RunBatchBuildAndAudit()` during `B0-01`** because it chains into `RunAllSuiteBatch()` (`M1` cold-CI failure until `B0-02` and `M3` host `PlayerPrefs` mutation until `B0-03`).
- **Mandatory Tests & Measurements (Per-Block Gate — [TESTING.md](../QA/TESTING.md) §2.1.D):**
  1. Serialized `dotnet build` (`0E/0W`); `ValidateAllBatch` (`0E/0W`); **Safe 25-test EditMode filter** (§2.1.B — `24/25` PASS with ONLY known `M1` cold-CI failure `QA-003`; `M3` & PlayMode excluded until `B0-03`; host `.plist` SHA-256 unchanged).
  2. **Real hook checks** in isolated disposable copy: disturb `Perfil_Porta_Box.localPosition.y` to `1.035f`, save scene, trigger real domain reload / `PlayModeStateChange.EnteredEditMode` (not only direct method reflection!) -> confirm warning logged, scene NOT overwritten, `EditorSceneManager.SaveScene` NOT called, `KENOMA.png` `.meta` NOT reimported, and `Canal420LightingTests` auto-check NOT executed.
  3. **Negative tests & cancellation checks** in disposable copy: (a) active untitled/wrong scene -> `MenuBuildResidence()` blocks with zero mutation; (b) dirty scene + dialog `Cancelar` -> aborts cleanly with zero mutation; (c) saved-but-uncaptured divergence / unknown divergence -> blocked; (d) simulated unwritable backup path -> aborts with zero scene/asset mutation; (e) valid rebuild on verified scene -> creates unique non-overwriting durable backup outside `Temp/` containing scene, generated deps & `.meta`, and restores cleanly in an isolated restore check.
  4. **`QA-005` marker cleanup check:** Run `PrepareGameGeometry` on a preview scene with reparented `Cinzeiro_MesaCentro` under `Casa_Base` -> assert `0` `PropSelectionRoot` remaining across the entire scene while preserving `126` `Lote_*` batches.
- **Acceptance Criteria:** Zero silent rebuilds/saves/reimports/auto-tests on real Editor hooks; all negative, cancellation, durable-backup, and `QA-005` checks pass; `24/25` safe EditMode filter (`0` new failures); host `PlayerPrefs` SHA-256 unchanged.
- **Stop Conditions:** Any negative guard fails to block, backup writes inside `Assets/` or `Temp/`, explicit rebuild on verified scene fails, or host `PlayerPrefs` mutates.
- **Rollback Procedures:** Verify pre/post SHA-256 hashes of agent-owned files (`Canal420GreyboxBuilder.cs`, `Canal420LightingTests.cs`) and narrowly reverse ONLY those authorized edits (or restore from the verified isolated pre-block durable recovery point if untouched by owner edits; never overwrite concurrent owner changes).
- **Required Documentation Updates:** `AGENTS.md` §0.2, `Docs/Art/GRAYBOX.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B0-02` — Fix Deterministic Cold-CI Failure in `M1VisualShaders` & Batch Validator Hygiene
- **Related Finding IDs:** `QA-003` (**P1**), `QA-008` (**P2** partial), `QA-009` (**P2** partial)
- **Objective & Justification:** Make headless Unity `-batchmode -nographics` and Metal EditMode test runs deterministic without weakening shader SRP Batcher proof, and remove redundant double validator runs.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: **`B0-01`** (strictly serialized — shares `Canal420LightingTests.cs` with `B0-03` & `B0-04`).
- **File Ownership Boundary:** `Assets/Scripts/Editor/Canal420LightingTests.cs`, `Assets/Scripts/Editor/Canal420SceneValidator.cs`.
- **Affected Files / Symbols:** `Canal420LightingTests.M1VisualShadersCookiesWindowsAndParticlesInvariants` (L3333–3351), `Canal420LightingTests.RunAllSuiteBatch` (L157–166, L226–227).
- **Specific Proposed Modifications:**
  1. In `M1VisualShaders`: preserve historical Stage 1 `M1` cold-CI failure evidence intact; when `SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null` (headless `-nographics`), run a strict static HLSL `CBUFFER_START(UnityPerMaterial)` cross-pass consistency audit on `Assets/Shaders/*.shader` AND clearly label the `-nographics` path as static-only (NOT GPU proof). When a real GPU device is present (Metal/DX11), warm up the shaders by rendering an offscreen frame if `URP/Lit` reports unwarmed `srp_code != 0`, and enforce the genuine **`ShaderUtil.GetSRPBatcherCompatibilityCode(sh, 0) == 0`** GPU assertion across all rendered passes!
  2. In `RunAllSuiteBatch()`: remove duplicate `ValidateOpenScene`/`AuditSceneGeometry` execution (run each validator exactly once and throw on error).
  3. Add `[Category("ReadOnly")]` attributes to the 8 Category A tests so CI/agents can run read-only checks cleanly.
- **Execution Order:** **Strictly Sequential (Phase 0 Step 2 of 4: after `B0-01`, before `B0-03` — shares `Canal420LightingTests.cs`).**
- **Risks & Protected Invariants:** Must NEVER weaken shader SRP Batcher verification; **static HLSL parsing alone NEVER counts as GPU proof**.
- **Mandatory Tests & Measurements (Per-Block Gate — [TESTING.md](../QA/TESTING.md) §2.1.D):** Serialized `dotnet build` (`0E/0W`); `ValidateAllBatch` (`0E/0W`); **Safe 25-test EditMode filter** (§2.1.B — **`25/25` PASS** in `-nographics` AND Metal; `M3` & PlayMode still excluded until `B0-03`); **warmed GPU verification** proving `GetSRPBatcherCompatibilityCode == 0` on active shaders after a real GPU render; **negative control** (inject a temporary `UnityPerMaterial` mismatch in the disposable copy and verify BOTH the static parser and warmed GPU check FAIL); plus all `B0-01` tests.
- **Acceptance Criteria:** `25/25` PASS in `-nographics` and warmed Metal GPU; negative control fails deterministically; validators execute once per `RunAllSuiteBatch`; host `PlayerPrefs` SHA-256 unchanged.
- **Stop Conditions:** Static parser or warmed GPU check fails to catch an injected `UnityPerMaterial` mismatch, or host `PlayerPrefs` mutates.
- **Rollback Procedures:** Narrowly reverse ONLY the authorized `B0-02` edits to `Canal420LightingTests.cs` & `Canal420SceneValidator.cs` after verifying expected file hashes (or restore from the isolated pre-block durable recovery point).
- **Required Documentation Updates:** `Docs/QA/TESTING.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B0-03` — Hermetic Test Persistence Isolation (`IPreferencesBackend` + `try/finally` Guards)
- **Related Finding IDs:** `QA-004` (**P1**), prep for `BUILD-002` (**P0**)
- **Objective & Justification:** Stop automated tests from writing to host OS `PlayerPrefs` (`~/Library/Preferences/unity.KENOMA.Canal 420.plist` / Windows Registry) so `M3` and all 7 PlayMode tests run hermetically on any machine or CI runner.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: **`B0-02`** (strictly serialized — shares `Canal420LightingTests.cs` with `B0-02` & `B0-04`).
- **File Ownership Boundary:** New `Assets/Scripts/Core/PreferenceStore.cs` (tiny adapter), `MainMenuUI.cs`, `GameSettingsUI.cs`, `Canal420LightingTests.cs`, `Canal420PlayModeTests.cs`.
- **Affected Files / Symbols:** `MainMenuUI.SaveDayCheckpoint/GetSavedDayCheckpoint/ClearDayCheckpoint` (`MainMenuUI.cs:212`), `GameSettingsUI` `PlayerPrefs.*` calls, `Canal420PlayModeTests.SetUp/TearDown/PlayMode_MainMenuLiveShowcase...` (L37–71, L135–194), `Canal420LightingTests.M3Verbs...` (L3752–3827).
- **Specific Proposed Modifications:**
  1. Introduce `internal interface IPreferencesBackend` with default `UnityPlayerPrefsBackend` and test `InMemoryPreferencesBackend` injected via `PreferencesBackend.OverrideForTests(...)` in `[SetUp]` and cleared in `[TearDown]` / `finally`.
  2. Wrap `Canal420_FOV` restoration in `PlayMode_MainMenuLiveShowcase...` inside `try/finally`, and remove unconditional `PlayerPrefs.SetFloat("Canal420_MasterVolume", ...)` creation in `TearDown`.
- **Execution Order:** **Strictly Sequential (Phase 0 Step 3 of 4: after `B0-02`, before `B0-04` — shares `Canal420LightingTests.cs`).**
- **Risks & Protected Invariants:** Production runtime behavior with default `UnityPlayerPrefsBackend` must remain 100% identical until `B2-04` migrates to JSON.
- **Mandatory Tests & Measurements (Per-Block Gate — [TESTING.md](../QA/TESTING.md) §2.1.D):** Serialized `dotnet build` (`0E/0W`); `ValidateAllBatch` (`0E/0W`); **first gate unlocking full `26/26` EditMode (incl. `M3`) + `7/7` PlayMode (`Canal420PlayModeTests`) + new `B0-03` isolation tests + all `B0-01`/`B0-02` tests** in disposable copy; verify host `~/Library/Preferences/unity.KENOMA.Canal 420.plist` SHA-256 is **100% byte-identical** before and after!
- **Acceptance Criteria:** `33/33` baseline tests + all `B0-01`/`B0-02`/`B0-03` tests PASS with `0` bytes written to host OS `PlayerPrefs`.
- **Stop Conditions:** Any test still modifies host `.plist` / Registry or breaks `M3`/`P1`–`P7`.
- **Rollback Procedures:** Narrowly reverse ONLY the authorized `B0-03` edits (and remove new `PreferenceStore.cs` if created) after verifying expected file hashes; never touch host OS preference services.
- **Required Documentation Updates:** `Docs/QA/TESTING.md`, `AGENTS.md` §0.2, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B0-04` — Repair Corrupt URP Assets (`DefaultVolumeProfile` / `PC_Renderer`), Name Layers 30/31 & Add Characterization Tests
- **Related Finding IDs:** `HYGIENE-001` (**P1**), `PERF-GPU-012` (**P3** profile part), `PHYSICS-007` (**P2** layer-naming part)
- **Objective & Justification:** Eliminate 5 missing scripts and 11 broken external GUIDs in active URP assets, name unnamed runtime Layers 30 & 31, and freeze pure-C# characterization tests before Phase 1–2 refactors.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: **`B0-03`** (strictly serialized — shares `Canal420LightingTests.cs` with `B0-02` & `B0-03`) · **Prereq: `PDR-P11` approved** (for naming Layers 30/31 in `TagManager.asset`).
- **File Ownership Boundary:** `Assets/Settings/DefaultVolumeProfile.asset`, `Assets/Settings/PC_Renderer.asset`, `ProjectSettings/TagManager.asset`, new characterization test methods in `Canal420LightingTests.cs`.
- **Affected Files / Symbols:** `DefaultVolumeProfile.asset` (preserve GUID `ab09877e2e707104187f6f83e2f62510`), `PC_Renderer.asset` (lines 19–26), `TagManager.asset` (`layers[30]="VolumetricFX"`, `layers[31]="InventoryPreview3D"`).
- **Specific Proposed Modifications:**
  1. Cleanly strip the 9 broken sub-assets from `DefaultVolumeProfile.asset` in Unity Editor preserving its `.meta` GUID; re-serialize `PC_Renderer.asset` in Unity `6000.5.0f1` dropping 7 obsolete `probeVolumeResources` GUIDs while keeping Forward+ and SSAO settings untouched.
  2. Name `layers[30] = "VolumetricFX"` and `layers[31] = "InventoryPreview3D"` in `TagManager.asset` (zero bitmask change).
  3. Add pure-C# characterization unit tests covering `DayProgressionRules` and `DaughtersRoomVisit`.
- **Execution Order:** **Strictly Sequential (Phase 0 Step 4 of 4: after `B0-03`, precedes Phase 1).**
- **Risks & Protected Invariants:** Preserve exact GUIDs of `DefaultVolumeProfile.asset` and `PC_Renderer.asset`; keep `SampleSceneProfile.asset` and all lighting invariants untouched.
- **Mandatory Tests & Measurements (Cumulative Gate):** `dotnet build` (`0E/0W`), YAML GUID check confirming `0` missing scripts / `0` broken external GUIDs across `Assets/Settings/`, `ValidateAllBatch` (`0E/0W`), `33/33` baseline tests + **all prior `B0-01..B0-03` tests + new `B0-04` characterization tests**.
- **Acceptance Criteria:** `0` missing scripts and `0` broken GUIDs project-wide; Layers 30/31 named; `33/33` + all newly added Phase 0 tests green.
- **Stop Conditions:** Any `PC_RPAsset` / `UniversalRenderPipelineGlobalSettings` GUID reference breaks or SSAO/Forward+ alters.
- **Rollback Procedures:** Restore ONLY the exact pre-block backup copies of `Assets/Settings/DefaultVolumeProfile.asset`, `Assets/Settings/PC_Renderer.asset`, and `ProjectSettings/TagManager.asset` (verifying expected hashes — never broad `git checkout -- Assets/Settings/`) and narrowly reverse `B0-04` additions in `Canal420LightingTests.cs`.
- **Required Documentation Updates:** `AGENTS.md`, `Docs/Art/ASSET_INVENTORY.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

---

### Phase 1 — Cleanup, Organization & Critical Correctness (`B1-01`..`B1-05`)

#### `B1-01` — Safe Orphan Cleanup (`131` `Mesh_Lote_*`), Duplicate Mesh Consolidation & Repo/Package Hygiene
- **Related Finding IDs:** `HYGIENE-002` (**P2**), `HYGIENE-003` (**P3**), `HYGIENE-004` (**P3**), `HYGIENE-005` (**P3**), `HYGIENE-009` (**P3**), `HYGIENE-011` (**P3**), `ARCH-009` (**P3** envelope part), `BUILD-010` (**P3**)
- **Objective & Justification:** Reclaim `~7+ MB` (`>13%` of `Assets/`) of verified dead assets, consolidate 4 byte-identical mesh duplicate groups, clean Git tracking of autogenerated `.slnx`, relocate root PNG, and remove developer-confirmed unused packages (`PDR-P06`).
- **Priority / Dependencies / Prerequisites:** **P2** · Dependencies: Phase 0 complete · Prereq: Developer sign-off on `PDR-P06` and `HYGIENE-003`/`005` removal candidates.
- **File Ownership Boundary:** `Assets/Meshes/Greybox/`, `Assets/Textures/RetroSurface/`, `Assets/Materials/Greybox/`, `Canal420PropDetailBuilders.cs`, `Canal420PrintDetailsGenerator.cs`, `Canal420CharacterModelBuilder.cs`, `Canal420AudioManager.cs:1180`, `.gitignore`, `Packages/manifest.json` (if approved).
- **Affected Files / Symbols:** `131` `Mesh_Lote_*.asset` (`AssetDatabase.DeleteAsset`), `9` removed-prop meshes + `Tex_Retro_FabricWeave.png` (if approved), `4` duplicate mesh groups, dead `M_Print_Clock_*` & `M_Margaret_Nightgown` (`CharacterModelBuilder:1400`), `Canal 420.slnx`, `Annotated corridor lighting plan.png` -> `Docs/Luz-v49/`.
- **Specific Proposed Modifications:** Delete verified-safe orphans via `AssetDatabase.DeleteAsset`; deduplicate 4 mesh groups in `Canal420PropDetailBuilders.cs`; prune dead `M_Print_Clock_*`/`M_Margaret_Nightgown` (and `M_Print_Envelope` if confirmed); update `Canal420AudioManager.cs:1180` comment; add `*.slnx` to `.gitignore` and `git rm --cached "Canal 420.slnx"`; remove `com.unity.ai.inference`/`Mobile_*` only if approved under `PDR-P06`.
- **Execution Order:** **Strictly Sequential (Phase 1 Step 1 of 5: after `B0-04`, before `B1-02`; shares `Canal420AudioManager.cs` with `B1-04`/`B1-05` and `Canal420PropDetailBuilders.cs` with `B1-05`).**
- **Risks & Protected Invariants:** NEVER delete `M_Portrait_Normal.mat` (live fallback at `PropDetailBuilders:6356`); NEVER touch any of the 76 audio clips (`ADR-005`); check `QualitySettings` indices before touching `Mobile_RPAsset`; **defer any path-dependent deletions until `B1-02` Batch 0 reconciles all path discrepancies**.
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), GUID zero-broken check, `ValidateAllBatch` (`0E/0W`), cumulative suite (`33/33` + all Phase 0 tests).
- **Acceptance Criteria:** `0` `Mesh_Lote_*.asset` on disk, `0` broken GUIDs, cumulative suite green.
- **Stop Conditions:** Any broken GUID or test failure.
- **Rollback Procedures:** Restore ONLY the pre-block durable backup copies of deleted/edited assets and narrowly reverse `B1-01` edits (never run broad `git checkout -- Assets/` or `git reset --hard`).
- **Required Documentation Updates:** `Docs/Art/ASSET_INVENTORY.md` + `.csv`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B1-02` — Centralize Reconciled Hardcoded Paths (`Canal420AssetPaths.cs`, Cross-Assembly Visible) + Conditional `Assets/_Project/` Migration (Batches 1–7)
- **Related Finding IDs:** `HYGIENE-006` (**P1**)
- **Objective & Justification:** Break fragile coupling to hardcoded asset paths across **`11` scripts** (`9` Editor + `2` Runtime: `Canal420AudioManager.cs` & `DayManager.cs` — reconciled in §3 below from the `153` / `146` / `141` discrepancy in the immutable draft), ensure the path registry is visible to **every consuming assembly** (both Runtime and Editor!), and optionally execute `Assets/_Project/` moves ONLY after discrepancies are closed and `PDR-P08` explicitly approves them.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: **`B1-01`** (and Phase 0 complete) · Prereq: `PDR-P08` (Batch 0 mandatory; **Batches 1–7 and path-dependent folder moves/deletions remain DEFERRED while any path discrepancy remains or unless developer explicitly opts in**).
- **File Ownership Boundary:** New **`Assets/Scripts/Core/Canal420AssetPaths.cs`** (namespace `Canal420.Core` — **Runtime-visible** so `Assembly-CSharp` / future `Canal420.Runtime.asmdef` AND `Assembly-CSharp-Editor` / future `Canal420.Editor.asmdef` + Test assemblies can all reference it! *Alternative:* extract `Canal420AudioManager.AutoAssignImportedClips()` to an Editor helper in `Assets/Scripts/Editor/` first) + all **11** scripts holding path literals (`Canal420AudioManager.cs`, `DayManager.cs`, `Canal420BuildHelper.cs`, `Canal420CharacterModelBuilder.cs`, `Canal420GreyboxBuilder.cs`, `Canal420LightingTests.cs`, `Canal420PlayModeTests.cs`, `Canal420PrintDetailsGenerator.cs`, `Canal420PropDetailBuilders.cs`, `Canal420RetroSurfaceGenerator.cs`, `Canal420SceneValidator.cs`).
- **Affected Files / Symbols:** All reconciled path sites itemized in §3 below (`141` unique per-asset triples + `9` `AssetDatabase.CreateFolder("Assets", ...)` root args + `1` `Application.dataPath` hum-loop join at `Canal420LightingTests.cs:3506` + `10` diagnostic/UI display strings; excluding generic `"Assets/"` guard `Canal420SceneValidator.cs:2066` and `Builds/` `projectRoot` joins `Canal420BuildHelper.cs:32,144`).
- **Specific Proposed Modifications:**
  1. **Batch 0 (Mandatory):** Create runtime-visible `Assets/Scripts/Core/Canal420AssetPaths.cs` (unconditional `Resources`-relative constants like `KenomaResourcePath = "UI/KENOMA"`, and `#if UNITY_EDITOR` `"Assets/..."` path constants + folder-creation helpers) centralizing every reconciled path across all `11` scripts (still pointing to current `Assets/*` paths -> zero behavior change) and verify cross-assembly compilation + cumulative tests green.
  2. **Batches 1–7 (DEFERRED unless `PDR-P08` explicitly approves `Assets/_Project/` after Batch 0 verifies `0` remaining discrepancies):** Execute one serialized batch at a time via `AssetDatabase.MoveAsset` (never OS `mv`/`rm`) with owner-authorized recovery points before each batch: Batch 1 `Scripts/` -> Batch 2 `Settings/` + `InputSystem_Actions` -> Batch 3 `Shaders/` -> Batch 4 `Art/{Textures,Materials,Meshes,Models}` -> Batch 5 `Audio/` (verifying `76/76` `preloadAudioData: 1`) -> Batch 6 `Resources/UI/KENOMA.png` -> Batch 7 `Scenes/SampleScene.unity` + sibling `OcclusionCullingData.asset` + `EditorBuildSettings.asset`.
- **Execution Order:** **Strictly Sequential (Phase 1 Step 2 of 5: after `B1-01`, before `B1-03` — touches all 11 path-bearing scripts; Batch 0 -> deferred Batches 1..7).**
- **Risks & Protected Invariants:** **Critical Assembly Visibility Guard:** Placing `Canal420AssetPaths.cs` under `Assets/Scripts/Editor/` fails to compile (`CS0103`) because `Canal420AudioManager.cs` and `DayManager.cs` live in the Runtime assembly! Never use OS `mv`/`rm`; `SampleScene.unity` & `OcclusionCullingData.asset` MUST move together; verify `Canal420ProcessGameScene` still creates `126` `Lote_*` batches in Play Mode and `KenomaLogoTexturePostprocessor` still enforces `CompressedHQ`.
- **Mandatory Tests & Measurements:** After Batch 0 (and after EACH optional move batch): `dotnet build` (`0E/0W` across Runtime & Editor), `ValidateAllBatch` (`0E/0W`), cumulative test suite (`33/33` + all prior Stage 2 tests); after Batch 4 & 7: disposable rebuild verifying **zero** legacy folders recreated.
- **Acceptance Criteria:** `0` hardcoded `"Assets/..."` asset/folder path literals outside `Canal420AssetPaths.cs`; `Canal420AssetPaths` visible to every consuming assembly; `0` broken GUIDs; cumulative suite green.
- **Stop Conditions:** Any `CS0103` cross-assembly visibility error, missing script, stale `Lote_*` skip, or recreated legacy folder.
- **Rollback Procedures:** Restore from the verified isolated pre-batch durable recovery point (or narrowly reverse ONLY authorized Batch 0 edits after verifying expected file hashes; **NEVER** run `git reset --hard pre-batch-<N>` or `git checkout -- Assets/`!).
- **Required Documentation Updates:** `AGENTS.md`, `ARCHITECTURE.md`, `Docs/Art/GRAYBOX.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B1-03` — Fix PlayMode Window Static Batching Bug, Per-Light Shadow Bias & Standalone Shader Stripping
- **Related Finding IDs:** `LIGHT-001` (**P1**), `LIGHT-002` (**P1**), `BUILD-001` (**P1**), `PERF-GPU-009` (**P2**), `LIGHT-004` (**P2**), `LIGHT-008` (**P3**)
- **Objective & Justification:** Eliminate confirmed PlayMode/Build visual corruption on all 4 windows (`RainyWindowGlass` full-pane frost, `NightWindowBackdrop` broken X-parallax/seed), resolve dead per-light shadow bias configuration, prevent standalone particle shader stripping, and clean shader passes.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: **`B1-02`** (strictly serialized — shares `Canal420GreyboxBuilder.cs` with `B1-02`/`B1-05` and `HallucinationTrigger.cs` with `B1-04`) · Prereq: `PDR-P10` (bias calibration policy) + **Pre-`B4-01` Authored-State Preservation & Isolated Before/After Rebuild Diff (§1.1 #3)** + **Pre-Change PlayMode `VIS-12c` baseline capture**.
- **File Ownership Boundary:** `Assets/Shaders/{RainyWindowGlass,NightWindowBackdrop,PlanarMirror,LowPolyDirtyLit,CRTPhosphorDisplay}.shader`, `AtmosphericParticlesController.cs`, `FaucetWaterController.cs`, `HallucinationTrigger.cs`, `Canal420GreyboxBuilder.cs`, `PC_RPAsset.asset`.
- **Affected Files / Symbols:** `RainyWindowGlass.shader` (add `"DisableBatching"="True"`, remove unused `RenderingLayers.hlsl`, `#pragma target 3.5`), `NightWindowBackdrop.shader` (add `"DisableBatching"="True"`, optional `DepthNormals`), `PlanarMirror.shader` (fix `DepthOnly` `positionCS.z` & URP 17.5 world-space `DepthNormals`), `Canal420GreyboxBuilder.CollectDynamicMovingTargets` (exclude `Vidro_Janela_*` & `ShadowBox_*_Backdrop` from `BatchingStatic`), `ConfigureLightURPShadowTier` (`usePipelineSettings`), serialized `particleUnlitShader` fields.
- **Specific Proposed Modifications:**
  1. Add `"DisableBatching" = "True"` to `RainyWindowGlass.shader` & `NightWindowBackdrop.shader` AND clear `BatchingStatic` on all 8 window/backdrop renderers in builder.
  2. Calibrate `PC_RPAsset` shadow bias / selective `usePipelineSettings = false` on tight-range lamps (`Luz_Abajur_Margaret`, `Luz_Mesa_Escritorio_Circuito`, `Lanterna_Mao_Pivot`) with acne-free URP bias values; remove any dead bias assignments.
  3. Add serialized `[SerializeField] private Shader particleUnlitShader;` on `AtmosphericParticlesController` & `FaucetWaterController` wired by builder, and remove legacy `Shader.Find("Standard")` in `HallucinationTrigger.cs:687`.
  4. Fix `PlanarMirror.shader` `DepthOnly`/`DepthNormals` and set `#pragma target 3.5` on `LowPolyDirtyLit`/`CRTPhosphorDisplay`/`RainyWindowGlass`.
- **Execution Order:** **Strictly Sequential (Phase 1 Step 3 of 5: after `B1-02`, before `B1-04`).**
- **Risks & Protected Invariants:** Setting `usePipelineSettings = false` with old `0.012/0.10` values can cause shadow acne — MUST visually inspect `VIS-03`, `VIS-05`, `VIS-07`, `VIS-12b` at both `4096²` and `2048²` atlases! Because `B1-03` precedes `B4-01`, verify authored-state preservation and isolated disposable-copy before/after scene diff before touching `SampleScene.unity`.
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), isolated disposable-copy before/after rebuild diff (`0` unexplained edits, `0` lost bindings, `0` duplicates), `ValidateAllBatch` (`0E/0W`), cumulative test suite (`33/33` + all prior Stage 2 tests + warmed GPU shader check), PlayMode `VIS-12c` window capture (stored separately from Stage 1 EditMode captures) confirming 18% frost border & X-parallax, acne-free close-ups of doorframes/lamps.
- **Acceptance Criteria:** Windows render crisp in PlayMode/builds; zero dead bias configs & zero shadow acne; zero unreferenced `Shader.Find()` for particles/Standard; zero unexplained scene diff.
- **Stop Conditions:** Visible shadow acne on walls/furniture, shader compile errors on Metal/D3D11, or any unexplained edits, lost bindings, or duplicate objects in rebuild diff.
- **Rollback Procedures:** Restore from the verified isolated pre-block durable recovery point (covering `SampleScene.unity`, `PC_RPAsset.asset`, and edited shaders/scripts) or narrowly reverse ONLY authorized `B1-03` edits after verifying file hashes — **never** run an unconditional `MenuBuildResidence()` as rollback.
- **Required Documentation Updates:** `Docs/Performance/PERFORMANCE_BASELINE.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B1-04` — Fix Active Gameplay, Pause, Menu/Continue Reset, Cassette Overlap & Audio Standalone Parity
- **Related Finding IDs:** `GAMEPLAY-001` (**P2**), `GAMEPLAY-002` (**P2**), `GAMEPLAY-003` (**P2** door/look part), `GAMEPLAY-004` (**P2**), `GAMEPLAY-005` (**P2**), `GAMEPLAY-008` (**P3**), `BUILD-007` (**P2**), `AUDIO-007` (**P3**)
- **Objective & Justification:** Fix all 6 verified active/latent runtime gameplay defects and Editor-vs-Standalone parity blind spots while preserving 100% of Days 1–4 narrative text and audio identity (`ADR-005`, `ADR-007`).
- **Priority / Dependencies / Prerequisites:** **P2 (High User Impact)** · Dependencies: **`B1-03`** (strictly serialized — shares `HallucinationTrigger.cs` with `B1-03` and `Canal420AudioManager.cs`/`Canal420SceneValidator.cs`/`InteractionSystem.cs` with `B1-05`).
- **File Ownership Boundary:** `PsychologicalHorrorDirector.cs`, `GameSettingsUI.cs`, `DayManager.cs`, `MainMenuUI.cs`, `InspectableObject.cs`, `InteractionSystem.cs`, `HallucinationTrigger.cs`, `FallingPictureFrame.cs`, `SafeBoxPuzzle.cs`, `Canal420AudioManager.cs`, `Canal420SceneValidator.cs`.
- **Specific Proposed Modifications:**
  1. `GAMEPLAY-001`: Guard Beat C with `DayManager.InteriorRoom(p) == "Banheiro"` and Beat D with `DayManager.InteriorRoom(p) == "Casal"` (`PsychologicalHorrorDirector.cs:467-491`).
  2. `GAMEPLAY-002`: Remove `CurrentDay == GameDay.Day4_Prelude` block in `GameSettingsUI.cs:459`; allow pause during `TVState.Day2_PlayingNewsSequence` (auditing `TVController` waits to use scaled time / `NarrativeTime.Wait`).
  3. `GAMEPLAY-003`: In `DayManager.EnterMainMenuShowcase()`, force-close `officeDoor` & `corridorLockedDoor`, call `player.DisableRestrictedLook()` & `SetSofaCollisionEnabled(true)`, and pass `forceCloseImmediately: true` on Day 2/3 `officeDoor` setup.
  4. `GAMEPLAY-004`: Defer `PlayEastCorridorBeckonCueRoutine()` via `NarrativeTime.Wait` until Day 2 `6.2s` cassette playback completes; add optional `onClosed` callback on `ShowDocument` so doc completion ticks fire cleanly on close (verifying test compatibility).
  5. `GAMEPLAY-005` & `GAMEPLAY-008`: Wrap `HallucinationTrigger` `scriptCameraLook` restore in `try/finally` + `OnDisable`; route VCR tear emission through `TVController` linear `SetVector`; convert `FallingPictureFrame:255` & `DayManager:1608` to `NarrativeTime.Wait`; remove dead `SafeBoxPuzzle:537` branch.
  6. `BUILD-007` & `AUDIO-007`: Remove silent `AutoAssignImportedClips()` from runtime `Canal420AudioManager.Awake()` (log warning if null; enforce completeness in `Canal420SceneValidator`); unify macOS & Windows default resolution to Native (`DefaultResolutionPreset = 3` in `GameSettingsUI.cs:217`).
- **Execution Order:** **Strictly Sequential (Phase 1 Step 4 of 5: after `B1-03`, before `B1-05`).**
- **Risks & Protected Invariants:** Preserve 100% of `roteiro_completo_canal_420.md` strings (`ADR-007`), `ADR-005` audio clips, and `ResolutionAndVSyncDefaultsAndNotchClamping` test contract (update macOS default assertion deliberately).
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), cumulative test suite (`33/33` + all prior Stage 2 tests), plus new targeted runtime verification of `QA-SYS-01`..`QA-SYS-05` (included in all subsequent gates!).
- **Acceptance Criteria:** `QA-SYS-01..05` all pass; cumulative test suite green; zero silent audio auto-repair in PlayMode `Awake`.
- **Stop Conditions:** Pause-resume desynchronizes Day 2 News audio/subtitles or breaks `PlayMode_ModalConcurrency...`.
- **Rollback Procedures:** Narrowly reverse ONLY the authorized `B1-04` edits after verifying expected file hashes (or restore from the isolated pre-block durable recovery point).
- **Required Documentation Updates:** `MAPA_MENTAL_OPERACIONAL.md`, `Docs/QA/TESTING.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B1-05` — Fix Physics Anti-Entrapment, Collider Bugs, `92°` Door Clip, Semantic Layers & Acoustic Occlusion Mask
- **Related Finding IDs:** `PHYSICS-001` (**P1**), `AUDIO-001` (**P1**), `PHYSICS-002`..`007` (**P2**), `PHYSICS-008` (**P3**)
- **Objective & Justification:** Prevent player entrapment in doors/ovens/drawers, fix broken kitchen bin/earring/door colliders, eliminate invisible dining/fridge proxy bump walls, decouple raycast/occlusion masks via semantic physics layers, and guarantee zero dropped wall hits in audio occlusion (with 100% identical perceived sound per `ADR-005`).
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: **`B1-04`** (and `B0-04`; strictly serialized — shares `Canal420AudioManager.cs`, `Canal420SceneValidator.cs`, `InteractionSystem.cs`, `Canal420GreyboxBuilder.cs`, `Canal420PropDetailBuilders.cs`) · Prereq: `PDR-P11` approved + **Pre-`B4-01` Authored-State Preservation & Isolated Before/After Rebuild Diff (§1.1 #3)**.
- **File Ownership Boundary:** `DoorInteractable.cs`, `AnimatedContainerInteractable.cs`, `Canal420AudioManager.cs`, `InteractionSystem.cs`, `Canal420PropDetailBuilders.cs`, `Canal420GreyboxBuilder.cs`, `Canal420SceneValidator.cs`, `ProjectSettings/{TagManager,DynamicsManager,TimeManager}.asset`, `SampleScene.unity`.
- **Affected Files / Symbols:** `DoorInteractable.Update/SlamShutAndLock`, `AnimatedContainerInteractable.Update/ApplyPose`, `Canal420PropDetailBuilders.BuildKitchenPedalBin/AddPearl`, `Canal420AudioManager.ComputeOcclusionWeight`, `Canal420SceneValidator.AuditWalkwayAndSpawnClearance/AuditM4InteractiveBoundsAndClearance`.
- **Specific Proposed Modifications:**
  1. `PHYSICS-001`: Delay `SetIgnorePlayerCollision(false)` until `!IsOverlappingPlayerCapsule()` (`Physics.ComputePenetration` / padded bounds); extend `SetIgnorePlayerCollision` to `SlideDrawer`.
  2. `PHYSICS-002` & `PHYSICS-003`: Move `Lixeira_Cozinha` `BoxCollider` to unit-scaled parent (`size=(0.26,0.40,0.26)`); strip `CapsuleCollider` from `AddPearl` pins; clamp `Porta_Quarto_Pivot.openAngle` to `86°` (zero wall clip).
  3. `PHYSICS-004`: Stagger/raise `VHS_AnivMeninas94_Interagir` slightly (preserving `>1mm` `Rack_TV` 5-volume separation) and tune `assistSphereRadius` (`0.24m -> 0.15m`).
  4. `PHYSICS-005`, `PHYSICS-007`, `AUDIO-001`: Add layers `Player` (6), `InteractableProxy` (7), `AcousticOccluder` (8) in `TagManager.asset`; disable `Player <-> InteractableProxy` and Layers `30`/`31` collisions in `DynamicsManager.asset`; set `m_QueriesHitTriggers: 0`; pass `AcousticOccluder` layer mask to `Canal420AudioManager.ComputeOcclusionWeight()`.
  5. `PHYSICS-006` & `PHYSICS-008`: Add targeted `Physics.SyncTransforms()` on door/container snap/settle & before `SnapOcclusionImmediate()`; expand `Canal420SceneValidator` to cover all 6 spawns' `0.33m` clearance, door swing overlap, full-scene climax zone, and stray `CapsuleCollider`s; set `TimeManager.Maximum Allowed Timestep = 0.10`.
- **Execution Order:** **Strictly Sequential (Phase 1 Step 5 of 5: after `B1-04`, precedes Phase 2).**
- **Risks & Protected Invariants:** Must verify `ComputeOcclusionWeight()` returns numerically identical values (`±0.0001f`) across all 9 rooms before/after layer mask (`ADR-005`); preserve `Fogao_Interagir.minY >= 0.83m`, `Estante_Sala_Interagir.maxY <= 1.66m`, 5 `Rack_TV` non-overlap, and Climax Clear Zone. Verify isolated before/after rebuild diff before touching production `SampleScene.unity`.
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), isolated disposable-copy before/after rebuild diff (`0` unexplained edits, `0` lost bindings, `0` duplicates), Umbra rebake, `ValidateAllBatch` (`0E/0W`), `AuditSceneGeometry` (`0E/0W`), cumulative test suite (`33/33` + all prior Stage 2 tests), plus new `TEST-PHYS-01`, `TEST-PHYS-02`, `TEST-AUD-01` (included in all subsequent gates!).
- **Acceptance Criteria:** `0` door entrapments, `0` stray `CapsuleCollider`s, `0` door-wall overlap, `VHS_AnivMeninas94` standing-reachable, `ComputeOcclusionWeight` parity proven, cumulative suite green, `0` unexplained scene diff.
- **Stop Conditions:** Any `Rack_TV` overlap, dropped audio occlusion, blocked interactable raycast, or unexplained edits/lost bindings/duplicates in rebuild diff.
- **Rollback Procedures:** Restore from the verified isolated pre-block durable recovery point (covering `SampleScene.unity`, `OcclusionCullingData.asset`, `ProjectSettings/{TagManager,DynamicsManager,TimeManager}.asset`, and edited scripts) or narrowly reverse ONLY authorized `B1-05` edits — **never** run an unconditional `MenuBuildResidence()` as rollback.
- **Required Documentation Updates:** `AGENTS.md`, `Docs/Art/GRAYBOX.md`, `Docs/QA/TESTING.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

---

### Phase 2 — Core Architecture & 12-Day Campaign Foundations (`B2-01`..`B2-05`)

#### `B2-01` — Extract `ModalCoordinator` & `InteriorLightingController` From `DayManager` (Facade-Preserving)
- **Related Finding IDs:** `ARCH-001` (**P1**), `ARCH-003` (**P1**), `ARCH-009` (**P3** lamp cache part)
- **Objective & Justification:** Remove `~1,830` LOC of lighting/probes/emissives/RoomBounds (~27% of `DayManager`) and deduplicate modal locking/control restoration across 6 UI/gameplay classes with zero external breaking changes.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: Phase 1 complete (`B1-05`) · Prereq: `PDR-P07` approved + **Pre-`B4-01` Authored-State Preservation & Isolated Before/After Rebuild Diff (§1.1 #3)**.
- **File Ownership Boundary:** New `Assets/Scripts/Core/InteriorLightingController.cs`, `Assets/Scripts/UI/ModalCoordinator.cs`; updated `DayManager.cs`, `ObjectiveHUD.cs`, `InteractionSystem.cs`, `DocumentJournalUI.cs`, `InventoryInspectorUI.cs`, `GameSettingsUI.cs`, `SafeBoxPuzzle.cs`, `Canal420GreyboxBuilder.cs`.
- **Affected Files / Symbols:** `DayManager` lighting/probe/fixture methods (`L383-517`, `733-818`, `1575-1725`, `3023-4481`, `5877-5884`), `ObjectiveHUD.IsBlockingModalOpen` / `CanOpenGameplayModal`, `GetLampIdentifier` (replaced by cached `Dictionary<Light, RoomLightRole>`).
- **Specific Proposed Modifications:**
  1. Create plain-C# `ModalCoordinator` (push/pop stack capturing baseline move/look/cursor/timeScale/audioPause on depth `0->1` and restoring on `1->0`, plus atomic `ClearAllModals()`), wired behind `ObjectiveHUD` so existing tests keep working.
  2. Create `InteriorLightingController` on `GameManager`, move lighting/probe/emissive/RoomBounds logic & serialized light/probe arrays there (wiring in `Canal420GreyboxBuilder.cs` atomically!), and keep delegating facade methods on `DayManager`.
- **Execution Order:** **Strictly Sequential (Phase 2 Step 1 of 5: precedes `B2-02`).**
- **Risks & Protected Invariants:** **Critical Serialization & Authored-State Guard:** Moving `[SerializeField]` arrays off `DayManager` clears YAML links unless `Canal420GreyboxBuilder.cs` wires `InteriorLightingController` AND scene is rebuilt + validated atomically! Because `B2-01` precedes `B4-01`, preserve authored manual state and run an isolated before/after disposable-copy rebuild diff first (`0` unexplained edits, `0` lost bindings, `0` duplicates). Keep `9/3/1/8` counts and `RefreshProbePasses` coalescing identical.
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), isolated before/after rebuild diff, `ValidateAllBatch` (`0E/0W`), cumulative test suite (`33/33` + all prior Stage 2 tests + new `ModalCoordinator` unit tests).
- **Acceptance Criteria:** `DayManager.cs` reduced by `>= 1,700` LOC; `ModalCoordinator` unit-tested; cumulative suite green; zero missing serialized refs or unexplained scene edits.
- **Stop Conditions:** Any missing serialized light/probe ref, broken modal restoration, or unexplained edits/lost bindings/duplicates in rebuild diff.
- **Rollback Procedures:** Restore from the verified isolated pre-block durable recovery point (covering `SampleScene.unity` and modified scripts) or narrowly reverse ONLY authorized `B2-01` edits after verifying file hashes — **never** run an unconditional `MenuBuildResidence()` as rollback.
- **Required Documentation Updates:** `ARCHITECTURE.md`, `MAPA_MENTAL_OPERACIONAL.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B2-02` — Extract `Day3ConditionController` & `DayTransitionOverlay`, Eliminate `Find*` Sprawl, Unify Bootstrap & `SettingsStore`
- **Related Finding IDs:** `ARCH-001` (**P1**), `PERF-CPU-002` (**P1**), `ARCH-004` (**P2**), `ARCH-005` (**P2**), `ARCH-006` (**P2**), `ARCH-007` (**P2**), `ARCH-008` (**P3**), `PERF-CPU-009` (**P3**)
- **Objective & Justification:** Complete lean `DayManager` decomposition (removing `UnityEngine.UI` from `DayManager`), eliminate 5,414-Transform day-transition scans & `Resources.FindObjectsOfTypeAll<Transform>()`, centralize `SettingsStore`, enable Fast Enter Play Mode (`SubsystemRegistration`), and prune dead hooks.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: `B2-01` · **Prereq: `PDR-P07` approved (inherited from `B2-01`)** + **Pre-`B4-01` Authored-State Preservation & Isolated Before/After Rebuild Diff (§1.1 #3)** + **Pre-Change `PROF-CPU-02` transition baseline capture** on an isolated equivalent revision (retain `N/A` without speedup claims if unavailable).
- **File Ownership Boundary:** New `Day3ConditionController.cs`, `DayTransitionOverlay.cs`, `SettingsStore.cs`, `RuntimeBootstrap.cs`; updated `DayManager.cs`, `PlayerController.cs`, `PsychologicalHorrorDirector.cs`, `MirrorHauntController.cs`, `InventoryInspectorUI.cs`, `MainMenuUI.cs`, `DocumentJournalUI.cs`, `SanityEffects.cs`, `InteractionSystem.cs`, `ObjectiveHUD.cs`, `TVController.cs`, `AnimatedContainerInteractable.cs`, `Canal420GreyboxBuilder.cs`.
- **Affected Files / Symbols:** `DayManager` L1148–1545 & L5510–5830, `PsychologicalHorrorDirector.CacheSceneInteractiveProps` (L99–106, L886), `InventoryInspectorUI.FindSceneObjectByName` (L642), `PlayerController.Instance`, static resetters.
- **Specific Proposed Modifications:**
  1. Extract `Day3ConditionController` (~398 LOC) & `DayTransitionOverlay` (~450 LOC).
  2. Add `PlayerController.Instance` (replacing 21 `FindAnyObjectByType` calls); guard `CacheSceneInteractiveProps` once; replace `Resources.FindObjectsOfTypeAll<Transform>()` with serialized/cached preview targets; pass `FindObjectsSortMode.None` on any remaining fallback; delete dead fields `PsychologicalHorrorDirector:99-106`.
  3. Add duplicate-instance guards to `DayManager`/`SanityEffects`/`InteractionSystem`/`ObjectiveHUD`; unify 3 `AfterSceneLoad` bootstraps into deterministic `RuntimeBootstrap`; add `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` resets on all static-owning classes (`QA-SYS-06`); centralize all 16 settings keys into `SettingsStore`; guard `TVController.ConfigureTV` rebind material destruction.
- **Execution Order:** **Strictly Sequential (Phase 2 Step 2 of 5: after `B2-01`, before `B2-03`).**
- **Risks & Protected Invariants:** Preserve Day 3 vertigo/stimulant/crash behavior and `[I]` 3D preview visuals for all 7 inspectable items; verify isolated before/after rebuild diff before modifying `SampleScene.unity`.
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), isolated before/after rebuild diff (`0` unexplained edits/lost bindings/duplicates), `ValidateAllBatch` (`0E/0W`), cumulative test suite (`33/33` + all prior Stage 2 tests), `QA-SYS-06` (3 consecutive Play cycles with Domain Reload OFF), `PROF-CPU-02` transition spike check vs pre-change isolated PlayMode baseline (or `N/A`).
- **Acceptance Criteria:** `DayManager.cs` < `4,000` LOC with zero `UnityEngine.UI` dependency; `0` `Resources.FindObjectsOfTypeAll` calls; `0` per-transition 5,414-Transform sorts; Fast Enter Play Mode passes 3 consecutive cycles.
- **Stop Conditions:** Any item preview fails in `[I]`, Fast Enter Play Mode leaks static state, or unexplained scene edits/lost bindings/duplicates appear.
- **Rollback Procedures:** Restore from the verified isolated pre-block durable recovery point or narrowly reverse ONLY authorized `B2-02` edits after verifying file hashes — **never** run an unconditional `MenuBuildResidence()` as rollback.
- **Required Documentation Updates:** `ARCHITECTURE.md`, `MAPA_MENTAL_OPERACIONAL.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B2-03` — Introduce 4-Assembly (4 `.asmdef`) Split, Split Monolithic Tests & Replace `BindingFlags.NonPublic`
- **Related Finding IDs:** `ARCH-002` (**P1**), `QA-001` (**P1**), `QA-006` (**P2**), `QA-008` (**P2**), `QA-009` (**P2**)
- **Objective & Justification:** Establish compile-time Runtime/Editor/Test assembly isolation, enable native `-testPlatform PlayMode` discovery, expose `internal` test seams via `InternalsVisibleTo`, and split monolithic mega-tests into domain fixtures.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: `B2-02` · Prereq: `PDR-P07` approved.
- **File Ownership Boundary:** New `.asmdef` files (`Canal420.Runtime.asmdef`, `Canal420.Editor.asmdef`, `Canal420.Tests.EditMode.asmdef`, `Canal420.Tests.PlayMode.asmdef`), `Assets/Tests/{EditMode,PlayMode}/`, `AssemblyInfo.cs` (`InternalsVisibleTo`), refactored test fixtures.
- **Affected Files / Symbols:** `Canal420LightingTests.cs`, `Canal420PlayModeTests.cs` (moved via `AssetDatabase.MoveAsset` to `Assets/Tests/PlayMode/`), runtime `internal` read-only inspection properties.
- **Specific Proposed Modifications:**
  1. Create `Canal420.Runtime.asmdef` (refs: `Unity.InputSystem`, URP Runtime/Core, `UnityEngine.UI`), `Canal420.Editor.asmdef` (`includePlatforms: ["Editor"]`), `Canal420.Tests.EditMode.asmdef` (`Editor` + `UNITY_INCLUDE_TESTS` + `nunit.framework.dll`), and `Canal420.Tests.PlayMode.asmdef` (`UNITY_INCLUDE_TESTS` + `Unity.PerformanceTesting`).
  2. Add `[assembly: InternalsVisibleTo("Canal420.Tests.EditMode")]` and `Canal420.Tests.PlayMode`; replace string-based `BindingFlags.NonPublic` reflection across `DayManager`, `SanityEffects`, `GameSettingsUI`, `MainMenuUI`, `SafeBoxPuzzle` with compile-checked `internal` test seams.
  3. Split `Canal420LightingTests.cs` into cohesive domain fixtures (`LightingInvariantTests`, `AudioInvariantTests`, `UIModalInvariantTests`, `NarrativeProgressionTests`, `ShaderBatchingTests`, `GeometryAnchorTests`) preserving `>= 997` assertions; migrate `Canal420PlayModeTests` to `SceneManager.LoadScene` (eliminating 7 `EnterPlayMode` domain reloads).
- **Execution Order:** **Strictly Sequential (Phase 2 Step 3 of 5: after `B2-02`, before `B2-04` — involves Unity asset moves & overlapping runtime `internal` seams).**
- **Risks & Protected Invariants:** Regenerate `.csproj`/`.slnx` via Unity; verify `0` missing scripts in `SampleScene.unity`; preserve `>= 1,188` total test assertions plus all tests added in `B0-01`..`B2-02` (NEVER weaken or delete assertions!).
- **Mandatory Tests & Measurements:** Serialized `dotnet build` on new `.csproj`s (`0E/0W`); `ValidateAllBatch` (`0E/0W`); `-testPlatform EditMode` (`>= 26` + prior Stage 2 EditMode tests PASS) AND `-testPlatform PlayMode` (`>= 7` + prior Stage 2 PlayMode tests PASS).
- **Acceptance Criteria:** `-testPlatform PlayMode` discovers and passes all PlayMode tests; `BindingFlags.NonPublic` count reduced by `>= 80%`; `0` missing scripts; `100%` assertion parity.
- **Stop Conditions:** Any scene component loses script GUID binding or assertion coverage drops.
- **Rollback Procedures:** Restore from the verified isolated pre-block durable recovery point (and regenerate `.csproj`) or narrowly reverse ONLY authorized `B2-03` asset moves/edits via `AssetDatabase.MoveAsset` + file hash checks.
- **Required Documentation Updates:** `AGENTS.md` (new `dotnet build` & `-testPlatform PlayMode` commands), `ARCHITECTURE.md`, `Docs/QA/TESTING.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B2-04` — Atomic Versioned JSON `SaveStorageService`, 12-Day `ScriptableObject` Schemas & `CANAL420_DEMO` SKU Gate
- **Related Finding IDs:** `BUILD-002` (**P0**), `GAMEPLAY-006` (**P1**), `BUILD-006` (**P1** SKU part), `GAMEPLAY-003` (**P2** journal persistence part)
- **Objective & Justification:** Unblock Steam Auto-Cloud saves, cross-session `[J]` Journal persistence, Demo-vs-Full SKU separation, and data-driven 12-day campaign scaling (`ADR-008`) while keeping Days 1–4 100% identical in behavior.
- **Priority / Dependencies / Prerequisites:** **P0/P1** · Dependencies: **`B2-03`** (and `B0-03`, `B2-02`) · **Prereq: `PDR-P01` (JSON save), `PDR-P04` (SKU `CANAL420_DEMO` work), and `PDR-P12` (12-day SO schemas) approved.**
- **File Ownership Boundary:** New `Assets/Scripts/Core/Persistence/` (`SaveStorageService.cs`, `SaveSlotData.cs`) & `Assets/Scripts/Core/Campaign/` (`CampaignCatalogSO.cs`, `DayDefinitionSO.cs`, `DocumentDefinitionSO.cs`, `ItemDefinitionSO.cs`, `LightingMoodPresetSO.cs`), `MainMenuUI.cs`, `DocumentJournalUI.cs`, `DayManager.cs`, `InventoryState.cs`.
- **Affected Files / Symbols:** `MainMenuUI` checkpoint methods (removing `1..3` clamp & `ClearRecords()` on `Continue`), `DocumentJournalUI` hydration, `DayManager` `GameDay` transitions.
- **Specific Proposed Modifications:**
  1. Implement atomic JSON `SaveStorageService` (`Application.persistentDataPath/saves/slot_0.json` + `.bak` via `.tmp` write -> flush -> replace, `schemaVersion: 1`, one-time legacy `PlayerPrefs` `Canal420_SavedDay` importer, separated from machine-local `settings.json`).
  2. Persist discovered document IDs, clue IDs, completed flags, and current day index `1..12`; hydrate `DocumentJournalUI` on `Continue` (`QA-SYS-04`).
  3. Create the 5 `ScriptableObject` schemas (`CampaignCatalogSO`, `DayDefinitionSO`, `DocumentDefinitionSO`, `ItemDefinitionSO`, `LightingMoodPresetSO`) and migrate Days 1–4 into 4 data assets + `CANAL420_DEMO` compile define gating Demo end screen vs Full 12-day ceiling (gated on `PDR-P04`).
- **Execution Order:** **Strictly Sequential (Phase 2 Step 4 of 5: after `B2-03`, precedes `B2-05`).**
- **Risks & Protected Invariants:** Zero story canon invention (`ADR-007`); Days 1–4 gameplay must remain 100% indistinguishable; save tests must use isolated temp directories (never host user data).
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), new unit tests for atomic write, `.bak` corruption recovery, legacy `PlayerPrefs` migration, `CANAL420_DEMO` define parity, `QA-SYS-04`, plus cumulative EditMode + PlayMode suite (`33/33` + all prior Stage 2 tests).
- **Acceptance Criteria:** Corrupted primary JSON falls back cleanly to `.bak`; `Continue` preserves Day 1–2 Journal records across restart; Days 1–4 pass 100% via `DayDefinitionSO`.
- **Stop Conditions:** Any regression in Days 1–4 progression or save corruption under simulated partial write.
- **Rollback Procedures:** Narrowly reverse ONLY authorized `B2-04` edits/new files after verifying expected file hashes (legacy `PlayerPrefs` importer ensures no existing tester loses progress).
- **Required Documentation Updates:** `ARCHITECTURE.md`, `Docs/Production/DECISIONS.md`, `Docs/Production/PROJECT_STATUS.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B2-05` — Key-Based `LocalizationService` Scaffolding, Photosensitivity Guard, Bus Sliders & `InputActionAsset` Remapping
- **Related Finding IDs:** `BUILD-004` (**P1**), `BUILD-005` (**P1**), `HYGIENE-010` (**P3** input asset part)
- **Objective & Justification:** Deliver critical player safety (photosensitivity / reduced flashing), multi-bus audio accessibility sliders, full keybind remapping + Hold/Toggle options on `InputSystem_Actions.inputactions`, and key-based localization scaffolding (`pt-BR` + `en-US`) prior to Days 5–12 authoring.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: `B2-04` · Prereq: `PDR-P02`, `PDR-P03` approved.
- **File Ownership Boundary:** New `LocalizationService.cs` + `pt-BR.json` / `en-US.json` tables, `InputFacade.cs`, `Assets/InputSystem_Actions.inputactions`, `GameSettingsUI.cs`, `PlayerController.cs`, `InteractionSystem.cs`, `FlashlightController.cs`, `TVController.cs`, `HorrorScreenOverlay.cs`, `DayManager.cs`, `ProceduralCRTFeed.cs`.
- **Affected Files / Symbols:** `GameSettingsUI` `CONTROLES` / `ÁUDIO` / `JOGO` tabs, `HorrorScreenOverlay` flash intensity, `Canal420AudioManager.SetBusVolume`, `PlayerController` verb inputs.
- **Specific Proposed Modifications:**
  1. **Accessibility Phase A (Immediate Safety):** Add startup Photosensitivity Notice + `Reduced Flashing` toggle (softening subliminal strobes, CRT shock frames, Day 3 corridor/flashlight flicker); expose grouped bus sliders (`Master`, `Voice/TV`, `Ambience/SFX`, `Horror Stingers`) wired to existing 8 `AudioBus` channels (`ADR-005` default `1.0x` preserved); add Crouch/Sprint/Zoom Hold-vs-Toggle options.
  2. **Input Phase B:** Wire gameplay/UI controls through `InputSystem_Actions.inputactions` with interactive rebinding persisted via `SaveBindingOverridesAsJson()` + reset-to-defaults in `CONTROLES` tab.
  3. **Localization Phase C:** Create lightweight JSON `LocalizationService` keyed by stable IDs (`pt-BR` canonical synchronized with `roteiro_completo_canal_420.md`, `en-US` scaffold + language switcher in `GameSettingsUI`, keeping diegetic 3D Santos 1994 textures authentic PT-BR per `PDR-P02`). Add EditMode key-parity validator.
- **Execution Order:** Sequential after `B2-04`.
- **Risks & Protected Invariants:** Preserve 100% verbatim PT-BR text parity with `roteiro_completo_canal_420.md` (`ADR-007`), modal input isolation (`[TAB]` never closes modals), and default audio mix (`ADR-005`).
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), EditMode localization key-parity test (`100%` `pt-BR`/`en-US`), cumulative EditMode + PlayMode suite (`33/33` + all prior Stage 2 tests), manual/automated check with rebound keys, gamepad-only nav, `Reduced Flashing` ON, and `1.35x` subtitles.
- **Acceptance Criteria:** Zero missing keys, interactive keybind remapping persists across restart, `Reduced Flashing` clamps all strobe sources, 4 bus sliders work live, cumulative suite green.
- **Stop Conditions:** Modal input isolation breaks or PT-BR text diverges from `roteiro_completo_canal_420.md`.
- **Rollback Procedures:** Narrowly reverse ONLY authorized `B2-05` edits (phases A/B/C may be isolated for granular reversal) after verifying expected file hashes.
- **Required Documentation Updates:** `AGENTS.md`, `ARCHITECTURE.md`, `Docs/Production/PROJECT_STATUS.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

---

### Phase 3 — Performance & Project Settings Optimization (`B3-01`..`B3-05`)

> **Mandatory Pre-Change Runtime Baseline Rule (Item G):** Before modifying any rendering, CPU, or audio performance path in `B3-01`..`B3-05`, collect **pre-change PlayMode `PlayerLoop` measurements** (`PROF-CPU-01..04`, runtime `VIS-01..12` timings & `VIS-11`/`VIS-12` captures) on an isolated equivalent pre-optimization baseline and store them separately from the immutable Stage 1 EditMode baseline (`C420-AUDIT-20261216-5c74d55`). Retain `N/A` and make zero unsupported speedup claims for any counter that cannot be measured!

#### `B3-01` — Resolve 23-Slice Shadow Atlas Overflow, Decouple MSAA/SMAA, Tier SSAO & Add `PC_Renderer_NoSSAO`
- **Related Finding IDs:** `PERF-GPU-001` (**P1**), `PERF-GPU-003` (**P1**), `PERF-GPU-004` (**P1**), `PERF-GPU-010` (**P2**), `QA-010` (**P2**)
- **Objective & Justification:** Eliminate the live Metal 4 URP shadow atlas 2× downgrade warning, eliminate double-AA (`MSAA + SMAA High`) and unscaled Full-Res SSAO GPU bandwidth waste, remove SSAO/shadow-pass overhead from the Bathroom Mirror & Inventory preview cameras, and distance/room-cull `ZTest Always` volumetric cones.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: **`B2-05`** (and `B1-03`, `B2-01`) · Prereq: `PDR-P10` approved + pre-change isolated PlayMode baseline (`VIS-01..12` + GPU timings) + pre-`B4-01` authored-state preservation & isolated before/after rebuild diff (§1.1 #3).
- **File Ownership Boundary:** `Assets/Settings/PC_RPAsset.asset`, `Assets/Settings/PC_Renderer.asset`, new `Assets/Settings/PC_Renderer_NoSSAO.asset` (+ optional `PC_Renderer_HalfSSAO.asset`), `GameSettingsUI.cs`, `MirrorHauntController.cs`, `InventoryInspectorUI.cs`, `AtmosphericParticlesController.cs`, `Canal420GreyboxBuilder.cs`.
- **Affected Files / Symbols:** `ConfigureLightURPShadowTier` (L3948–4065), `GameSettingsUI.ApplyQualitySetting/ApplyAntiAliasingSetting` (L1100–1208), `MirrorHauntController.UpdatePlanarMirrorCamera` (L522 `Armed -> Showing`, `SetRenderer`), `InventoryInspectorUI.BuildPreviewRigIfNeeded` (`antiAliasing=1`, lazy alloc, `UniversalAdditionalCameraData`), `AtmosphericParticlesController.LateUpdate` (closed-room/distance cone culling).
- **Specific Proposed Modifications:**
  1. Lower `shadowTier` to `1` (`512px`) on small-range lamps (`Luz_Abajur_Margaret`, `Luz_Luminaria_Coluna_Sala`, `Luz_Arandela_Banheiro`, `Luz_Mesa_Escritorio_Circuito`, `Luz_Corredor_Oeste/Leste`), set `PC_RPAsset` tiers to `256/512/1024`, keeping `1024px` on wide rooms/TV/flashlight so active shadow maps fit cleanly inside `4096²` (and `2048²` on Low/Med) with **zero URP downgrade warnings**.
  2. Disable MSAA (`msaaSampleCount = 1`) whenever post-process `FXAA`/`SMAA` is selected (making `Desligado` truly AA-free); add `PC_Renderer_NoSSAO` (index `1`) for `Baixo` tier, `Camera_Reflexo_Espelho`, and `InventoryInspectorUI.previewCamera`, and Half-Res Gaussian SSAO for `Médio`.
  3. Fix `MirrorHauntController.cs:522` (`isMirrorDoorDiscrepancyArmed` -> `isMirrorDoorDiscrepancyShowing`) + stationary flashlight throttle; add closed-room & `>10m` culling for `VolumetricLightCone`s.
- **Execution Order:** **Strictly Sequential (Phase 3 Step 1 of 5: precedes `B3-02`; shares `GameSettingsUI.cs`/`Canal420GreyboxBuilder.cs`/shared docs & Unity ops).**
- **Risks & Protected Invariants:** Removing MSAA when SMAA is active may slightly affect thin doorframe edges; verify `VIS-01..VIS-12` A/B captures across all 4 tiers (`Baixo..Ultra`). Preserve `9/3/1/8` lighting counts, mirror haunt timing, and authored scene state (via isolated before/after diff).
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), isolated before/after rebuild diff, cumulative EditMode + PlayMode suite (`33/33` + all prior Stage 2 tests), Metal 4 capture check proving **`0` shadow-atlas downgrade warnings**, A/B visual & PlayMode runtime delta vs separate pre-change baseline on `VIS-01..12` (never overwriting Stage 1 captures).
- **Acceptance Criteria:** `0` shadow-atlas downgrade logs on Metal/DX11; `Baixo`/`Mirror`/`Inventory` run zero SSAO; `Desligado` AA disables MSAA; zero visual regressions on `VIS-01..12`.
- **Stop Conditions:** Unacceptable doorframe aliasing, broken mirror/apparition/volumetric shaft visibility, or unexplained scene edits/lost bindings/duplicates.
- **Rollback Procedures:** Restore from the verified isolated pre-block durable recovery point or narrowly reverse ONLY authorized `B3-01` edits after verifying file hashes — **never** run an unconditional `MenuBuildResidence()` as rollback.
- **Required Documentation Updates:** `Docs/Performance/PERFORMANCE_BASELINE.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B3-02` — Zero-Delta `LowPolyDirtyLit` Shadow Guard, Portal Bounds, Texture/Cookie VRAM & Variant Stripping
- **Related Finding IDs:** `PERF-GPU-002` (**P1**), `PERF-GPU-005` (**P2**), `PERF-GPU-006` (**P2**), `PERF-GPU-007` (**P2**), `PERF-GPU-008` (**P2**), `PERF-GPU-011` (**P3**), `PERF-GPU-012` (**P3** ALU check), `LIGHT-005` (**P2**)
- **Objective & Justification:** Eliminate wasted back-face 5×5 PCF shadow taps with zero visual change, save `~44–55 MB` VRAM (Details BC7 + `nPOTScale=None`, Cookie Atlas `1024² R8/R16`, `KENOMA` `1024²`), fix Medium anisotropic filtering (`aniso=4`), decouple HLSL portals, strip unused shader variants, and eliminate `125 ms` cold PSO compile hitches.
- **Priority / Dependencies / Prerequisites:** **P1/P2** · Dependencies: `B3-01` · Prereq: Pre-change isolated PlayMode baseline + pre-`B4-01` authored-state check if builder/scene touched.
- **File Ownership Boundary:** `LowPolyDirtyLit.shader`, `InteriorLightingController.cs` (portal array), `Canal420PrintDetailsGenerator.cs`, `Canal420RetroSurfaceGenerator.cs`, `Canal420GreyboxBuilder.cs` (`KenomaLogoTexturePostprocessor`, camera `farClipPlane`, `UploadMeshData`), `PC_RPAsset.asset`, `UniversalRenderPipelineGlobalSettings.asset`, `GraphicsSettings.asset`, `GameSettingsUI.cs` (`shadowDistance`).
- **Affected Files / Symbols:** `LowPolyDirtyLit.shader:247-290,674-714`, `PC_RPAsset` cookie & unused feature flags, `GraphicsSettings` fog/lightmap/video stripping & `m_GraphicsStateCollection`.
- **Specific Proposed Modifications:**
  1. `PERF-GPU-002`: Guard direct `GetAdditionalLight` at `LowPolyDirtyLit.shader:688` with `if (dot(inputData.normalWS, local.direction) > 0)` and derive `reflected` from `local.direction` (zero visual delta).
  2. `LIGHT-005`: Upload archway portal rects via global `_CanalPortalBounds[4]` + `_CanalPortalCount` from `UploadRoomBounds()`.
  3. `PERF-GPU-005` & `PERF-GPU-006`: Switch 42 Details PNGs to `CompressedHQ` (BC7) + `nPOTScale = None` + `aniso = 4` (keeping all 13 `RetroSurface` PNGs **Uncompressed** with `aniso = 4`!); set `KENOMA.png` `maxTextureSize = 1024` & `mipmapEnabled = false`; set `PC_RPAsset` Cookie Atlas to `1024` + `GrayscaleLow` (`R8`, `1 MB`) or `GrayscaleHigh` (`R16`, `2 MB`).
  4. `PERF-GPU-007`, `PERF-GPU-008`, `PERF-GPU-011`: Clamp `Main Camera.farClipPlane = 28f` & experiment with `shadowDistance` (`12/14/16/18m`); strip unused Terrain/LensFlare/MixedLighting/MainLightShadows/Video/non-Exp2 fog variants; trace & assign `GraphicsStateCollection`; call `UploadMeshData(true)` on build-time `Lote_*` (`#if !UNITY_EDITOR`); benchmark `DepthPriming = Auto` as controlled experiment.
- **Execution Order:** **Strictly Sequential (Phase 3 Step 2 of 5: after `B3-01`, before `B3-03`).**
- **Risks & Protected Invariants:** NEVER compress `RetroSurface` linear slope maps; verify close-up legibility of `Tex_Jornal_Baixada_1994.png` & `Tex_Calendario_Set1994.png` under BC7; verify `VIS-02`/`VIS-03` show zero shadow fade at `16–18m`.
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), cumulative EditMode + PlayMode suite (`33/33` + all prior Stage 2 tests + warmed GPU shader check), isolated telemetry rerun proving `Texture2D` memory `<= 35 MB`, pixel-diff `VIS-02..07` (`max delta <= 1/255` for `PERF-GPU-002`), cold first-frame PSO timing on `VIS-01` (stored separately from Stage 1 files).
- **Acceptance Criteria:** `Texture2D` `<= 35 MB`, Cookie Atlas `<= 2 MB`, zero visual delta on `PERF-GPU-002` & `LIGHT-005`, crisper NPOT printed documents, cumulative suite green.
- **Stop Conditions:** Visible BC7 artifacts on newspaper/calendar text, shadow pop-in on corridor sightline, or DepthPriming visual glitches (reject DepthPriming immediately if glitches appear).
- **Rollback Procedures:** Restore from the verified isolated pre-block durable recovery point or narrowly reverse ONLY authorized `B3-02` edits after verifying file hashes + reimport affected textures.
- **Required Documentation Updates:** `Docs/Performance/PERFORMANCE_BASELINE.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B3-03` — Controlled Visual & Photometric Experiments: Corridor Gradient (`LIGHT-003`) & 32-Bit vs 64-Bit HDR (`LIGHT-006`)
- **Related Finding IDs:** `LIGHT-003` (**P2**), `LIGHT-006` (**P2**)
- **Objective & Justification:** Evaluate two strictly optional visual refinements via A/B captures without brightening deliberate horror darkness (`ADR-006`).
- **Priority / Dependencies / Prerequisites:** **P2 (Optional / Experimental — MUST Record Measured Result OR Explicit Owner Deferral Before Final Review `B6-02`!)** · Dependencies: `B3-02` · Prereq: `PDR-P10` developer approval (or explicit deferral recorded in `DECISIONS.md` & `RESTRUCTURING_PROGRESS.md`).
- **File Ownership Boundary:** `Canal420GreyboxBuilder.cs:3950-3952,7081`, `PC_RPAsset.asset:27`, `GameSettingsUI.cs`.
- **Affected Files / Symbols:** Corridor `_HaloLight` `range` (`2.26m -> 2.75m`) & `innerSpotAngle` (`48° -> 56°`), `PC_RPAsset.m_HDRColorBufferPrecision` (`Ultra` 64-bit test).
- **Specific Proposed Modifications:** Capture side-by-side A/B screenshots of `VIS-03`, `VIS-04`, `VIS-08`, `VIS-09`, `VIS-12b` at 50% and 100% brightness into a separate Stage 2 evidence directory (never overwriting Stage 1 captures); keep ONLY changes explicitly approved by the developer, or record explicit deferral.
- **Execution Order:** **Strictly Sequential (Phase 3 Step 3 of 5: after `B3-02`, before `B3-04`). Final review (`B6-02`) CANNOT sign off until `B3-03` has either a recorded A/B outcome (`Done` / `Rejected`) or an explicit owner deferral (`Deferred`) in `RESTRUCTURING_PROGRESS.md` and `DECISIONS.md`.**
- **Risks & Protected Invariants:** Must NEVER lift `Trilight` ambient, flatten corridor gloom, violate `AssertBeamCoverage`, exceed `HSV sat <= 0.45f`, or regress GPU frame time >5% on `Ultra`.
- **Mandatory Tests & Measurements:** Cumulative EditMode + PlayMode suite (`33/33` + all prior Stage 2 tests) + side-by-side `VIS-03/04/08/09/12b` luminance histograms & PlayMode GPU frame time delta vs pre-change baseline (retain `N/A` if unmeasured).
- **Acceptance Criteria:** Either (a) developer A/B sign-off with all lighting invariants & cumulative tests green, OR (b) explicit owner deferral recorded in `RESTRUCTURING_PROGRESS.md` & `DECISIONS.md`.
- **Stop Conditions (Rejection Criteria):** Corridor reads noticeably brighter/flatter than intended chiaroscuro, or 64-bit HDR adds >5% GPU cost with imperceptible dark-gradient difference -> **REJECT & KEEP BASELINE**.
- **Rollback Procedures:** Narrowly restore `2.26m`/`48°` and `m_HDRColorBufferPrecision: 0` (or restore from isolated pre-block durable recovery point) after verifying file hashes.
- **Required Documentation Updates:** `Docs/Performance/PERFORMANCE_BASELINE.md`, `Docs/Production/DECISIONS.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B3-04` — Main-Thread CPU & Memory Optimizations (`InteractionSystem`, `ProceduralCRTFeed`, Static Textures, Day 3 Volume)
- **Related Finding IDs:** `PERF-CPU-001` (**P1**), `PERF-CPU-003` (**P1**), `PERF-CPU-004` (**P2**), `PERF-CPU-005` (**P2** crouch part), `PERF-CPU-006` (**P2** textures/mirror part), `PERF-CPU-007` (**P2**), `PERF-CPU-008` (**P3**)
- **Objective & Justification:** Eliminate continuous per-frame UGUI canvas rebuilds, idle managed string allocations, off-room 20 FPS CRT CPU synthesis & `Probe_Sala` renders, redundant CPU texture copies, and Day 3 Volume override churn.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: **`B3-03`** (and `B2-02`; serialized due to shared `GameSettingsUI.cs`, `MirrorHauntController.cs`, `AtmosphericParticlesController.cs`, shared docs & Unity ops) · Prereq: Pre-change isolated PlayMode `PROF-CPU-01`, `PROF-CPU-03`, `PROF-CPU-04` baseline capture.
- **File Ownership Boundary:** `InteractionSystem.cs`, `InspectableObject.cs`, `ProceduralCRTFeed.cs`, `HorrorScreenOverlay.cs`, `FaucetWaterController.cs`, `MainMenuUI.cs`, `AtmosphericParticlesController.cs`, `GameSettingsUI.cs`, `PlayerController.cs`, `SanityEffects.cs`, `DayManager.cs`, `FlashlightController.cs`, `TVController.cs`, `SafeBoxPuzzle.cs`, `WatcherHallucination.cs`.
- **Affected Files / Symbols:** `InteractionSystem.ApplyCrosshairVisual/ClearCurrentInteractableImmediate/UpdateSubtitleTypewriterAndFade/IsArchitecturalWallOrRoomDoor`, `InspectableObject.NormalizedTaskId`, `ProceduralCRTFeed.Update/RenderFrameNow/UpdateLivingRoomProbeBounce`, `SanityEffects.ApplyEffectsToVolume`, 19 `Apply(false,true)` calls, `PlayerController.HandleActionVerbInputs`.
- **Specific Proposed Modifications:**
  1. `PERF-CPU-001`: Add epsilon convergence guards on crosshair/prompt/subtitle UI setters; separate rapidly updating HUD elements onto nested `Canvas`; cache `normalizedTaskId` on `InspectableObject`; cache collider wall classification (`EntityId -> bool` or layer check).
  2. `PERF-CPU-003`: Gate `ProceduralCRTFeed.RenderFrameNow()` and `Probe_Sala.RenderProbe()` on `screenRenderer.isVisible || playerInLivingRoomOrArch || MainMenuUI.IsAnyOpen` (triggering immediate render on visibility re-entry); write directly via `GetRawTextureData<Color32>()` & merge Pass 1+3 when GPU phosphor active.
  3. `PERF-CPU-004` & `PERF-CPU-006`: Flip 19 write-once procedural textures to `Apply(false, true)` (confirming zero test `GetPixel` calls); lazy-generate `HorrorScreenOverlay` textures or spread across frames; serialize `MirrorHauntController` refs.
  4. `PERF-CPU-005`, `PERF-CPU-007`, `PERF-CPU-008`: Guard `CharacterController.height/center` with epsilon; split `SanityEffects.ApplyEffectsToVolume()` into static grading vs continuous `ChromaticAberration`/`LensDistortion` waves; cache `day3PowerActive`; replace uncached `WaitForSeconds` & per-frame `Camera.main` calls.
- **Execution Order:** **Strictly Sequential (Phase 3 Step 4 of 5: after `B3-03`, before `B3-05`).**
- **Risks & Protected Invariants:** CRT must refresh immediately on entering Living Room/Main Menu (never show stale frame); `ProceduralCRTFeedHoistedSamplersPreserveExactPixels` & `HorrorScreenOverlay` tests must pass identically.
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), cumulative EditMode + PlayMode suite (`33/33` + all prior Stage 2 tests), `PROF-CPU-01`, `PROF-CPU-03`, `PROF-CPU-04` vs separate pre-change PlayMode baseline (retain `N/A` without speedup claim if unavailable).
- **Acceptance Criteria:** `0` idle `Canvas.BuildBatch`, `0 B/frame` idle `GC.Alloc` in `InteractionSystem`, `0` off-room CRT renders/probe calls, cumulative suite green.
- **Stop Conditions:** Stale CRT frame on room re-entry, broken typewriter subtitles, or `GetPixel` exception in any test.
- **Rollback Procedures:** Narrowly reverse ONLY authorized `B3-04` edits after verifying expected file hashes (or restore from isolated pre-block durable recovery point).
- **Required Documentation Updates:** `Docs/Performance/PERFORMANCE_BASELINE.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B3-05` — Audio Engine Reliability & Efficiency (Strictly Preserving 100% Restored Audio Identity per `ADR-005`)
- **Related Finding IDs:** `AUDIO-002` (**P2**), `AUDIO-003` (**P2**), `AUDIO-004` (**P2**), `AUDIO-005` (**P2**), `AUDIO-006` (**P3**), `AUDIO-008` (**P3**), `PERF-CPU-005` (**P2** audio part)
- **Objective & Justification:** Eliminate FMOD reverb/LPF per-frame churn, normalize `Canal420MasterLimiter` across `44.1/48/96/192 kHz` DACs, isolate UI vs 2D foley pools, align `tvSpatialSource.dopplerLevel = 0`, remove eager dead `PhoneHalfRingAborted` synthesis, and add door-occlusion/reverb tests — **modifying ZERO `.wav`/`.mp3` files or `.meta` importers**.
- **Priority / Dependencies / Prerequisites:** **P2** · Dependencies: **`B3-04`** (and `B1-05`, `B2-05`) · Prereq: `PDR-P11` approved + pre-change `PROF-CPU-04` `Audio.DSPLoad` baseline (or explicit `N/A`).
- **File Ownership Boundary:** `Assets/Scripts/Audio/Canal420AudioManager.cs`, PlayMode audio tests. **ZERO edits under `Assets/Audio/`.**
- **Affected Files / Symbols:** `Canal420MasterLimiter.ProcessBuffer` (L102–182), `UpdateRoomAcoustics` (L2396–2431), `SmoothOcclusionSlots` (L2352–2370), `dreadProximitySource` (L526–530), `PlayFoley2D` (L1662–1688), `RefreshLiveBusVolumesImmediate` (L1837–1879), `AttachTVAudioSource` (L1946–1967), `SynthesizeMissingProceduralFallbacks` (L2655).
- **Specific Proposed Modifications:**
  1. Add convergence dirty-guards on `UpdateRoomAcoustics` & `SmoothOcclusionSlots`; stop `dreadProximitySource` when silent (`<= 0.0001f`).
  2. Anchor `Canal420MasterLimiter` `attackCoeff`/`releaseCoeff` to `48 kHz` via `AudioSettings.outputSampleRate` + `OnAudioConfigurationChanged` (`volatile float`, zero DSP-thread API calls).
  3. Separate `AudioBus.UI` into dedicated 2-source pool (`ignoreListenerPause = true`), expand `foley2DPool` to 6 sources using `clip + Play()`, include `foley3DPool` in `RefreshLiveBusVolumesImmediate()`, unify `CassetteTapeHauntD2` bus.
  4. Set `tvSpatialSource.dopplerLevel = 0f` (after quick A/B listening check); make `PhoneHalfRingAborted` lazy-only (keeping symbol for `LightingTests:1828`); add `TEST-AUD-01` & `TEST-AUD-02`.
- **Execution Order:** **Strictly Sequential (Phase 3 Step 5 of 5: after `B3-04`, precedes Phase 4).**
- **Risks & Protected Invariants:** **INVIOLABLE (`ADR-005`):** All `76/76` audio clips and `.meta` files (`preloadAudioData: 1`) MUST remain byte-identical to `PREFLIGHT_MANIFEST.json`; zero audible tonal/loudness drift at `48 kHz`.
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), SHA-256 check of all `76` audio files, `M2Audio...`, `AudioAssetsAllHavePreloadAudioDataEnabled`, `P2`, `TEST-AUD-01`, `TEST-AUD-02`, plus cumulative EditMode + PlayMode suite (`33/33` + all prior Stage 2 tests).
- **Acceptance Criteria:** `76/76` audio checksums unchanged; `TEST-AUD-01/02` pass; cumulative suite green; zero audio clicks/glitches.
- **Stop Conditions:** Any audible drift on `48 kHz` listening check or any `M2`/`P2` failure.
- **Rollback Procedures:** Narrowly reverse ONLY authorized `B3-05` edits after verifying expected file hashes (or restore from isolated pre-block durable recovery point).
- **Required Documentation Updates:** `Docs/QA/TESTING.md`, `Docs/Performance/PERFORMANCE_BASELINE.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

---

### Phase 4 — Graybox Maturation & Manual-Override Persistence (`B4-01`..`B4-03`)

#### `B4-01` — Semantic `stableId` Anchors, `Canal420SceneOverrides.asset` Ledger & Capture Tool
- **Related Finding IDs:** `GRAYBOX-001` (**P0**), `QA-005` (**P1**)
- **Objective & Justification:** Make manual Unity Scene View authoring (`ADR-003` — transforms, material swaps, deletions, custom prefabs) 100% persistent across repeated `MenuBuildResidence()` regenerations.
- **Priority / Dependencies / Prerequisites:** **P0/P1** · Dependencies: **`B3-05`** (and `B0-01`, `B1-02`, `B2-01`) · Prereq: `PDR-P09` approved.
- **File Ownership Boundary:** New `Assets/Scripts/Core/Canal420AnchorId.cs`, `Assets/Scripts/Editor/Canal420SceneOverrides.cs`, `Assets/Scripts/Editor/Canal420OverrideCaptureTool.cs`, `Canal420GreyboxBuilder.cs`.
- **Affected Files / Symbols:** `Canal420GreyboxBuilder.BuildAndFixCompleteResidence` (reapply overrides before `ConfigureStaticFlagsAndBatching` & `MarkPropSelectionRoots`), new MenuItem `Canal 420/Capturar Edições Manuais`.
- **Specific Proposed Modifications:**
  1. Attach lightweight `Canal420AnchorId` (`string stableId`, stripped at build time alongside `PropSelectionRoot`) to generated prop assemblies and key sub-parts (`corredor.cabideiro.guarda_chuva.cabo_j`).
  2. Create version-controlled `Canal420SceneOverrides.asset` (`ScriptableObject`) storing sparse deltas keyed by `stableId`: local transform overrides, material overrides, `deleted` tombstones, and optional `replacementPrefab` references.
  3. Build `Canal 420/Capturar Edições Manuais` diffing open `SampleScene.unity` against dry-run baseline preview, listing modifications, and writing approved deltas to `Canal420SceneOverrides.asset`; also detect orphaned reparented duplicates under `Casa_Base` (`QA-005`).
- **Execution Order:** **Strictly Sequential (Phase 4 Step 1 of 3: precedes `B4-02`).**
- **Risks & Protected Invariants:** Must run before static-flag & `PropSelectionRoot` assignment; zero changes to default v53 geometry when ledger is empty; zero runtime overhead (stripped in `PrepareGameGeometry`).
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), automated Check B3 replay (`Cabo_J_Curvo` move + material override + deletion -> Capture -> `2× MenuBuildResidence()` -> `PrepareGameGeometry`) asserting **`100%` override survival, `0` duplicates, `0` leaked markers**, `ValidateAllBatch` (`0E/0W`), cumulative EditMode + PlayMode suite (`33/33` + all prior Stage 2 tests).
- **Acceptance Criteria:** Manual edits survive infinite rebuilds deterministically; empty ledger produces byte-identical v53 geometry; cumulative suite green.
- **Stop Conditions:** Any override fails to survive 2nd rebuild or breaks `AuditSceneGeometry`.
- **Rollback Procedures:** Restore from the verified isolated pre-block durable recovery point or narrowly reverse ONLY authorized `B4-01` edits/new files after verifying file hashes — **never** run an unconditional `MenuBuildResidence()` as rollback.
- **Required Documentation Updates:** `Docs/Art/GRAYBOX.md`, `AGENTS.md`, `Docs/QA/TESTING.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B4-02` — Fix `PropSelectionRoot` Coverage, Re-Pivot `(0,0,0)` Hero Furniture, Group `Porta_Rua` & Fix Batch Shadow Drift
- **Related Finding IDs:** `GRAYBOX-003` (**P2**), `GRAYBOX-004` (**P2**), `GRAYBOX-005` (**P3**), `GRAYBOX-006` (**P2**), `GRAYBOX-007` (**P3**), `GRAYBOX-009` (**P2**)
- **Objective & Justification:** Make every multi-part hero/daily prop selectable cleanly in Scene View, fix Living-Room `(0,0,0)` pivots on Kitchen/Bathroom fixtures, group 60-part `Porta_Rua`, fix EditMode-vs-PlayMode shadow drift in `BatchRoomDetails`, and begin modularizing the 19.5k-LOC builder.
- **Priority / Dependencies / Prerequisites:** **P2** · Dependencies: `B4-01` · **Prereq: `PDR-P09` approved (inherited from `B4-01`)**.
- **File Ownership Boundary:** `Canal420GreyboxBuilder.cs`, `Canal420PropDetailBuilders.cs`, `Canal420SceneValidator.cs`, `Canal420LightingTests.cs` (`M1` selection count update).
- **Affected Files / Symbols:** `MarkPropSelectionRoots` (L675–676, L1135), `BatchRoomDetails` (L1203–1215), `BuildCorridorAndEntrance` (`Porta_Rua`, L3520–3659), `Balcao_Cozinha_Sul`, `Gabinete_Pia_Banheiro`, `Bancada_Porcelana`, `Cabideiro_Entrada/Gancho_0..3`.
- **Specific Proposed Modifications:**
  1. Run `MarkPropSelectionRoots` on `TV_Sala`, `Porta_Quarto_Pivot`, and `Props_Dia1..3` (using explicit opt-in/opt-out flag instead of `localPosition != Vector3.zero`, stopping `Gancho_0..3` from stealing coat-rack clicks).
  2. Re-pivot `Balcao_Cozinha_Sul`, `Gabinete_Pia_Banheiro`, and `Bancada_Porcelana` to grounded room centers (negating offset on direct children so world coordinates stay identical to `0.0001m`!).
  3. Parent ~60 `Porta_Rua_Folha` pieces under `Casa_Base/Greybox_Arquitetura_v53/Porta_Rua`.
  4. In `BatchRoomDetails`: compute `bool effectiveCast` locally instead of mutating `r.shadowCastingMode = Off` before `if (filters.Count < 3) continue;`.
  5. Document shared kit meshes and add `RebuildLightingAndProbesOnly` / `ReapplyOverridesOnly` fast Editor menu helpers.
- **Execution Order:** **Strictly Sequential (Phase 4 Step 2 of 3: after `B4-01`, precedes `B4-03`).**
- **Risks & Protected Invariants:** Re-pivoting `Balcao_Cozinha_Sul`/`Bancada_Porcelana` MUST keep world coordinates of `Gaveta_Utensilios`, `FaucetWaterController`, and `Fita_Cassete_D2` unchanged to `< 0.5 mm`! Increment `VersionMarkerName` (`v53 -> v54`) if hierarchy structure shifts and sync validator/tests.
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), isolated before/after rebuild diff + Umbra rebake, `ValidateAllBatch` (`0E/0W`), `AuditSceneGeometry` (`0E/0W`), cumulative EditMode + PlayMode suite (`33/33` + all prior Stage 2 tests), verify `0` `PropSelectionRoot` in Play Mode.
- **Acceptance Criteria:** `TV_Sala`/`Safe`/`Answering Machines` select cleanly on 1 click; Kitchen/Bath hero pivots grounded locally; `0` EditMode/PlayMode shadow drift on unbatched props.
- **Stop Conditions:** Any drawer/faucet offset drift or `AuditSceneGeometry` failure.
- **Rollback Procedures:** Restore from the verified isolated pre-block durable recovery point or narrowly reverse ONLY authorized `B4-02` edits after verifying file hashes — **never** run an unconditional `MenuBuildResidence()` as rollback.
- **Required Documentation Updates:** `Docs/Art/GRAYBOX.md`, `Docs/Art/ASSET_INVENTORY.md`, `AGENTS.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B4-03` — Prefab/FBX Graduation Workflow & Fix Character Animation Curve Bindings
- **Related Finding IDs:** `HYGIENE-007` (**P3**), `GRAYBOX-008` (**P1** pipeline enablement; actual Blender modeling in Milestone M05)
- **Objective & Justification:** Prove the hybrid modeling pipeline (`ADR-002`) end-to-end by fixing unbound character `.anim` curves (`Cabeca_Silhueta/Cabelo_Caido_Esq`) and implementing prefab replacement slots inside `Canal420SceneOverrides.asset` / builder for Priority 1 hero props (`Margaret_Jumpscare`, `TV_Sala`, `Sofa_Sala`, Doll/Music Box).
- **Priority / Dependencies / Prerequisites:** **P1 (Pipeline)** · Dependencies: `B4-02` · **Prereq: `PDR-P09` approved (inherited from `B4-01`)**.
- **File Ownership Boundary:** `Canal420CharacterModelBuilder.cs`, `Canal420GreyboxBuilder.cs`, `Canal420SceneOverrides.cs`, `AC_Canal420_Humanoid.controller` / `AnimatorOverrideController`.
- **Affected Files / Symbols:** `Canal420CharacterModelBuilder.cs:1468-1483`, `Assets/Models/Characters/Animations/*.anim`.
- **Specific Proposed Modifications:**
  1. Fix `HYGIENE-007` by separating archetype `AnimatorOverrideController` clips or aligning bone 16 bindings so all 5 scene `Animator` characters have **0 unbound animation curves**.
  2. Add clean `replacementPrefab` instantiation support in `Canal420SceneOverrides` preserving parent transform, collider/interactable bindings, `BatchingStatic` exclusions, and `AuditSceneGeometry` checks, validated with a non-shipping test prefab slot.
- **Execution Order:** **Strictly Sequential (Phase 4 Step 3 of 3: after `B4-02`, precedes Phase 5).**
- **Risks & Protected Invariants:** Preserve 17-bone `HumanoidSpasmAnimator` contract and `1,200–2,500` tri bounds on existing characters until M05 Blender models intentionally update them.
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), isolated before/after rebuild diff, `0` unbound animation curves across all 5 `Animator`s, `ValidateAllBatch` (`0E/0W`), cumulative EditMode + PlayMode suite (`33/33` + all prior Stage 2 tests).
- **Acceptance Criteria:** `0` unbound `.anim` curves; prefab replacement slot verified surviving `MenuBuildResidence()`; cumulative suite green.
- **Stop Conditions:** Any character spasm/lunge animation breaks in Day 2/3.
- **Rollback Procedures:** Restore from the verified isolated pre-block durable recovery point or narrowly reverse ONLY authorized `B4-03` edits after verifying file hashes — **never** run an unconditional `MenuBuildResidence()` as rollback.
- **Required Documentation Updates:** `Docs/Art/GRAYBOX.md`, `Docs/Art/ASSET_INVENTORY.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

---

### Phase 5 — Documentation Consolidation & Commercial Release Automation (`B5-01`..`B5-02`)

#### `B5-01` — Commercial Build Pipeline Refactor, Signing/Notarization Script, `IPlatformService` & `link.xml`
- **Related Finding IDs:** `BUILD-003` (**P1**), `BUILD-006` (**P1**), `BUILD-007` (**P2** log stack traces)
- **Objective & Justification:** Make Windows64 and macOS standalone exports scriptable, version-stamped, IL2CPP-safe, and ready for Apple signing/notarization and Steamworks integration (`PDR-P04`).
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: `B2-04`, `B2-05`, `B3-02`, `B4-03` · Prereq: `PDR-P04` approved.
- **File Ownership Boundary:** `Assets/Scripts/Editor/Canal420BuildHelper.cs`, new `Assets/Scripts/Core/Platform/IPlatformService.cs` (`NullPlatformService` + `#if STEAMWORKS` stub), `Assets/link.xml`, `Assets/Settings/Build Profiles/{Windows,macOS}.asset`, `ProjectSettings/ProjectSettings.asset`, `Tools/sign_notarize_macos.sh` (outside `Assets/`).
- **Affected Files / Symbols:** `Canal420BuildHelper.BuildWindowsStandaloneBatch()`, `BuildPlayerBatch()`, `ProjectSettings` (`resizableWindow: 1`, `forceSingleInstance: 1`, `m_StackTraceTypes` `Log`/`Warning` -> `None`, explicit `Direct3D11`/`Metal` graphics APIs).
- **Specific Proposed Modifications:**
  1. Refactor `Canal420BuildHelper.cs` into dialog-free core + thin menu wrappers; add `BuildWindowsStandaloneBatch()` and `-buildVersion` / `-demoBuild` CLI args; populate `Build Profiles/{Windows,macOS}.asset` `m_Scenes` with `SampleScene.unity`.
  2. Add `IPlatformService` (`NullPlatformService` default; Steam Overlay auto-pause hook via `OnApplicationFocus(false)` + Steam stub behind `#if STEAMWORKS`), curated `Assets/link.xml` protecting JSON/Localization/Steam types under IL2CPP `stripEngineCode: 1`, and external macOS `codesign`/`notarytool` shell script (credentials strictly from env vars, never committed!).
  3. Apply approved `ProjectSettings.asset` hardening (`resizableWindow: 1`, `forceSingleInstance: 1`, `Log`/`Warning` stack traces `None`, explicit `D3D11`/`Metal`).
- **Execution Order:** Sequential after Phase 2–4; precedes `B5-02`.
- **Risks & Protected Invariants:** Keep offline/CI builds 100% independent of Steam running; never commit certificates or Apple credentials.
- **Mandatory Tests & Measurements:** `dotnet build` (`0E/0W`), headless `BuildMacOSStandaloneBatch` & `BuildWindowsStandaloneBatch` smoke builds in disposable copy, verify `Application.version` stamp & `Player.log` clean boot.
- **Acceptance Criteria:** Both headless build entry points succeed with `0` errors; `Assets/link.xml` present; `NullPlatformService` clean offline.
- **Stop Conditions:** IL2CPP stripping runtime crash or broken `OnApplicationFocus` during PlayMode tests.
- **Rollback Procedures:** Restore from the verified isolated pre-block durable recovery point or narrowly reverse ONLY authorized `B5-01` edits after verifying file hashes.
- **Required Documentation Updates:** `AGENTS.md`, `Docs/Production/DECISIONS.md`, `Docs/Production/PROJECT_STATUS.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B5-02` — Full Canonical Documentation Synchronization (All 15 Docs) + Relative-Link Gate
- **Related Finding IDs:** `BUILD-009` (**P1**), `HYGIENE-008` (**P1**), `GAMEPLAY-007` (**P2**), `LIGHT-007` (**P3**)
- **Objective & Justification:** Synchronize all 15 canonical repository documents with actual Stage 2 post-implementation state (exact LOC, `.asmdef` build commands, new component graph, updated `PERFORMANCE_BASELINE.md`, `DECISIONS.md`, `PROJECT_STATUS.md`) and verify `0` broken relative links.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: `B5-01`.
- **File Ownership Boundary:** All 15 canonical `.md` files + `Docs/Art/ASSET_INVENTORY.csv` + new dated Stage 2 metrics companions (**never** overwrite immutable Stage 1 `Docs/Performance/Evidence/BASELINE_METRICS_SUMMARY.csv` or `RENDER_TELEMETRY_AND_CAPTURES.json`).
- **Specific Proposed Modifications:** Update every modified symbol, path, metric, and ADR/PDR status across all 15 docs; run automated markdown link validator (`0` broken links).
- **Execution Order:** Sequential after `B5-01`; precedes Phase 6.
- **Risks & Protected Invariants:** Preserve English canonical policy (`ADR-010`) and verbatim PT-BR `roteiro_completo_canal_420.md` (`ADR-007`).
- **Mandatory Tests & Measurements:** Automated Python/CLI markdown link checker across all `.md` files (`0` broken links); verify `roteiro_completo_canal_420.md` parity.
- **Acceptance Criteria:** `0` broken links across all 15 docs; zero contradictions between docs and C# source.
- **Stop Conditions:** Any broken relative link or stale claim remaining.
- **Rollback Procedures:** Narrowly reverse ONLY authorized `B5-02` documentation edits after verifying file hashes.
- **Required Documentation Updates:** Self-updating across all 15 docs + `Docs/Production/RESTRUCTURING_PROGRESS.md`.

---

### Phase 6 — Final Validation, Walkthrough Tests & Stage 3 Handoff (`B6-01`..`B6-02`)

#### `B6-01` — Genuine End-to-End PlayMode Walkthrough Suite (`REG-01..27`) & `Unity.PerformanceTesting` Benchmarks
- **Related Finding IDs:** `QA-002` (**P1**), `QA-010` (**P2**), `AUDIO-008` (**P3**)
- **Objective & Justification:** Close the `0/27` genuine-gameplay automation blind spot and collect post-optimization `PlayerLoop` performance/memory/GPU/audio telemetry (`VIS-01..12`, `PROF-CPU-01..04`) using `Unity.PerformanceTesting` compared against the separate pre-change PlayMode baselines.
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: `B5-02` (and `B2-03`, `B3-04`, `B3-05`).
- **File Ownership Boundary:** `Assets/Tests/PlayMode/` (new walkthrough & performance test fixtures only).
- **Affected Files / Symbols:** New `Day1WalkthroughTests.cs`, `Day2WalkthroughTests.cs`, `Day3ClimaxWalkthroughTests.cs`, `Day4EpilogueWalkthroughTests.cs`, `PerformanceBenchmarkTests.cs`.
- **Specific Proposed Modifications:**
  1. Author 4 genuine PlayMode walkthrough tests using real `InteractionSystem` raycasts + `InputTestFixture` covering the 6 critical `0%` flows (`REG-09` Day 1 TV tuning, `REG-13/15` Day 2 hallucinations/news/`[E]`, `REG-21` Day 3 climax attack, `REG-22` Day 4 3-beat gaze confession -> end screen, `REG-24` Pause during News/Safe/Day 4, `REG-03` Continue checkpoint load) with **zero** `InventoryState.AddItem` or private `HandleTaskCompleted` injections.
  2. Author `Unity.PerformanceTesting` benchmarks covering `VIS-01..12`, `PROF-CPU-01..04`, `TEST-PHYS-01..02`, `TEST-AUD-01..02`, and `LogAssert.NoUnexpectedReceived` flagging shadow-atlas downgrades.
- **Execution Order:** Sequential before `B6-02`.
- **Risks & Protected Invariants:** Zero host `PlayerPrefs` or user save pollution; deterministic runtime under `-batchmode`; never overwrite original Stage 1 EditMode baseline files.
- **Mandatory Tests & Measurements:** Run full `-testPlatform EditMode` AND `-testPlatform PlayMode` in cold `-batchmode` -> **`100%` PASS** (including warmed GPU shader verification), recording post-Stage-2 `ProfilerRecorder` telemetry in separate Stage 2 evidence files referenced by `Docs/Performance/PERFORMANCE_BASELINE.md` (retaining `N/A` for any unavailable counter).
- **Acceptance Criteria:** All 27 regression flows covered; `0` state-injection bypasses in walkthrough suite; live `PlayerLoop` telemetry compared cleanly against separate pre-change baselines.
- **Stop Conditions:** Any walkthrough softlock, shadow-atlas warning, or memory leak across 3-cycle soak.
- **Rollback Procedures:** Narrowly reverse ONLY authorized `B6-01` additions after verifying file hashes.
- **Required Documentation Updates:** `Docs/QA/TESTING.md`, `Docs/Performance/PERFORMANCE_BASELINE.md`, `Docs/Production/PROJECT_STATUS.md`, `Docs/Production/RESTRUCTURING_PROGRESS.md`.

#### `B6-02` — Cumulative Stage 2 Exit Gate, Standalone Smoke Builds & Stage 3 Verification Handoff
- **Related Finding IDs:** Governance (`ADR-009`, `ADR-011`, `ADR-012`)
- **Objective & Justification:** Execute the full Stage 2 release gate (compile, validators, cumulative EditMode & PlayMode walkthroughs, benchmarks, visual delta captures, standalone macOS & Windows smoke builds, `ADR-005` audio hash check, `main` intact check, explicit `B3-03` recorded result or deferral check) and package evidence for the fresh, independent, non-Swarm **Stage 3 Verification** reviewer (`ADR-009`).
- **Priority / Dependencies / Prerequisites:** **P1** · Dependencies: `B6-01` (all approved prior blocks `Done` AND **optional `B3-03` explicitly recorded as `Done`/`Rejected` with A/B evidence OR `Deferred` by owner**).
- **File Ownership Boundary:** Read-only verification + Stage 2 exit logs in `Docs/Production/RESTRUCTURING_PROGRESS.md` and `Docs/Performance/PERFORMANCE_BASELINE.md`.
- **Specific Proposed Modifications:** Run complete verification checklist; generate post-Stage-2 manifest diff vs `C420-AUDIT-20261216-5c74d55`; smoke-launch standalone macOS `.app` and Windows `.exe` checking `Player.log` (`0` errors).
- **Execution Order:** Final Stage 2 block.
- **Risks & Protected Invariants:** `main` MUST remain at `a585949`; `76/76` audio clips byte-identical (`ADR-005`); `0` `Lote_*` on disk in `SampleScene.unity`; original Stage 1 baseline evidence untouched.
- **Mandatory Tests & Measurements:** All 5 Replay Gates defined in `Docs/QA/TESTING.md` §9.
- **Acceptance Criteria:** `0` open P0 defects, `0` unwaived P1 regressions, `100%` cumulative test pass, `0` `Player.log` errors in standalone builds, `B3-03` disposition explicitly recorded, all 15 docs synced.
- **Stop Conditions:** Any P0/P1 regression, standalone launch failure, or unrecorded `B3-03` disposition.
- **Rollback Procedures:** Fix forward in a targeted owner-authorized hotfix or narrowly reverse the offending authorized block before handing off to Stage 3.
- **Required Documentation Updates:** `Docs/Production/RESTRUCTURING_PROGRESS.md`, `Docs/Production/PROJECT_STATUS.md`, `Docs/Production/BOOST_HANDOFF.md` (Stage 3 entry note).

---

## 3. §10.2 Directory Restructuring Summary, Reconciled Path Traceability & Draft Quarantine

> **QUARANTINE WARNING — IMMUTABLE HISTORICAL DRAFT ([MIGRATION_MANIFEST_DRAFT.json](../Audit/Evidence/MIGRATION_MANIFEST_DRAFT.json)):**
> `Docs/Audit/Evidence/MIGRATION_MANIFEST_DRAFT.json` is preserved **100% unchanged** as Stage 1 historical evidence. Two aspects of that draft are **quarantined / superseded** by this canonical plan:
> 1. **QUARANTINED ROLLBACK STRINGS (PROHIBITED):** Its `batch_execution_plan[].rollback` fields contain `git checkout -- Assets/ && reimport` and `git reset --hard pre-batch-<N> tag`. **NEVER EXECUTE THOSE COMMANDS.** Follow ONLY §1.1 #4 above (verified isolated durable recovery or narrow reversal of authorized agent-owned edits with explicit owner permission for any VCS operation).
> 2. **RECONCILED PATH COUNTS & CROSS-ASSEMBLY VISIBILITY (Stage 1.5 Read-Only Source Audit):** The immutable draft internally cited three different path counts (`153` in prose `verdict` / `batch_execution_plan[0]`, `146` in `total_hardcoded_path_sites_in_csharp`, and `141` unique `(file, line, literal)` per-asset triples across `11` scripts in `assets[].hardcoded_occurrences`). **All folder moves (Batches 1–7) and any path-dependent deletions remain DEFERRED** until `B1-02` Batch 0 reconciles every site against live C# source and verifies cross-assembly visibility.

### 3.1. Exact Stage 1.5 Reconciled Hardcoded Path Audit (`Assets/Scripts/**/*.cs` — All 42 Scripts)

Direct read-only scan of all `42` `.cs` files (`162` non-comment path-related sites across **`11` scripts**: `9` Editor + `2` Runtime):

| Script (`Assets/Scripts/...`) | Assembly (Current / Post-`B2-03`) | Draft Per-Asset Triples (`141`) | Additional Direct Non-Comment Sites (`+21`) | Total Direct (`162`) | `B1-02` Batch 0 Handling & Exclusions |
|---|---|---:|---:|---:|---|
| `Audio/Canal420AudioManager.cs` | **Runtime** (`Canal420.Runtime`) | `4` | `2` (`[Header]` L246, `[ContextMenu]` L1105 display strings) | `6` | **`#if UNITY_EDITOR` lines L1111,1120,1129,1213 REQUIRE Runtime-visible `Canal420AssetPaths` (or extraction to Editor helper)!** |
| `Core/DayManager.cs` | **Runtime** (`Canal420.Runtime`) | `1` | `0` | `1` | `Resources.Load<Texture2D>("UI/KENOMA")` (`L5775`) — `Resources`-relative (unaffected if under any `Resources/UI/`), **Runtime-visible** constant. |
| `Editor/Canal420BuildHelper.cs` | Editor (`Canal420.Editor`) | `2` | `2` (`Application.dataPath` L32, L144 -> `Builds/` root) | `4` | Centralize `2` scene paths; `L32/144` `projectRoot` joins excluded (unaffected by `Assets/_Project/`). |
| `Editor/Canal420CharacterModelBuilder.cs` | Editor (`Canal420.Editor`) | `9` | `2` (`CreateFolder("Assets", ...)` L101, L105) | `11` | Centralize `9` paths + `2` `"Assets"` root-folder creation args! |
| `Editor/Canal420GreyboxBuilder.cs` | Editor (`Canal420.Editor`) | `20` | `2` (`Debug.Log` L310 + `CreateFolder("Assets", ...)` L6009) | `22` | Centralize `20` paths + `L6009` root arg (incl. `L26` `Canal420ProcessGameScene` & `L7497` `KenomaAssetPath`); update `L310` log text. |
| `Editor/Canal420LightingTests.cs` | Editor (`Tests.EditMode`) | `62` *(incl. 2 rel strings on L3503)* | `8` (`7` `Assert.*` messages + `1` `Application.dataPath` L3506) | `68` *(direct count excl. 2 rel strings)* | Centralize all `62` paths + `L3506` `dataPath` join (`humLoops`); update `7` `Assert.*` diagnostic messages. |
| `Editor/Canal420PlayModeTests.cs` | Editor (`Tests.PlayMode`) | `1` | `0` | `1` | Centralize `SampleScene.unity` path (`L48`). |
| `Editor/Canal420PrintDetailsGenerator.cs` | Editor (`Canal420.Editor`) | `12` | `3` (`CreateFolder("Assets", ...)` L205, L211, L217) | `15` | Centralize `12` paths + `3` `"Assets"` root-folder creation args! |
| `Editor/Canal420PropDetailBuilders.cs` | Editor (`Canal420.Editor`) | `3` | `1` (`CreateFolder("Assets", ...)` L136) | `4` | Centralize `3` paths + `L136` root-folder creation arg! |
| `Editor/Canal420RetroSurfaceGenerator.cs` | Editor (`Canal420.Editor`) | `6` | `2` (`CreateFolder("Assets", ...)` L87, L602) | `8` | Centralize `6` paths + `2` `"Assets"` root-folder creation args! |
| `Editor/Canal420SceneValidator.cs` | Editor (`Canal420.Editor`) | `21` | `1` (generic prefix guard `"Assets/"` L2066) | `22` | Centralize `21` paths; `L2066` `"Assets/"` guard explicitly excluded (unaffected). |
| **TOTAL (`11` Scripts)** | **`2` Runtime + `9` Editor** | **`141` unique triples** | **`+21` (`9` `CreateFolder` + `1` guard + `3` `dataPath` + `10` UI/Log/Assert - `2` rel)** | **`162` non-comment sites** | **Registry MUST live in `Assets/Scripts/Core/Canal420AssetPaths.cs` (visible to Runtime, Editor & Test assemblies) OR extract `Canal420AudioManager` Editor helper first!** |

- **Verdict (`PDR-P08`):** **CONDITIONAL / DEFER MOVES.** Never drag-and-drop folders into `Assets/_Project/` while `TryAutoBuildOnceOnLoad()` (`B0-01`) is armed or before `Canal420AssetPaths.cs` (`B1-02` Batch 0) lands and closes all path discrepancies above.
- **Ordered Atomic Batches (`AssetDatabase.MoveAsset` only — Batches 1–7 DEFERRED unless `PDR-P08` explicitly approves):**
  - **Batch 0 (Mandatory):** Cross-assembly `Canal420AssetPaths.cs` reconciling all `11` scripts (`141` per-asset triples + `9` `CreateFolder` root args + `L3506` `dataPath` join + display strings) + Auto-Build Guard (`B0-01`) + verified safe orphan cleanup (`B1-01`).
  - **Batches 1–7 (DEFERRED — Conditional on explicit `PDR-P08` approval after Batch 0):** Batch 1 `Scripts/` (`42` files, keeping `Editor/`) -> Batch 2 `Settings/` + `InputSystem_Actions` (`11` files) -> Batch 3 `Shaders/` (`6` files) -> Batch 4 `Art/{Textures,Materials,Meshes,Models}` (`574` files) -> Batch 5 `Audio/` (`76` files, `76/76` `preloadAudioData: 1`) -> Batch 6 `Resources/UI/KENOMA.png` (`1` file) -> Batch 7 `Scenes/SampleScene.unity` + sibling `OcclusionCullingData.asset` (`2` files).

---

## 4. Consolidated §10.3 Project Settings Audit Matrix

Unified across Rendering/URP ([WAVE1_RENDER_D04_D06.md](../Audit/Evidence/WAVE1_RENDER_D04_D06.md)), Physics/Time/Audio/Layers ([WAVE1_RUNTIME_D03_D07_D08.md](../Audit/Evidence/WAVE1_RUNTIME_D03_D07_D08.md)), and Player/Build/Editor/Cloud ([WAVE1_CUSTODIAN_D11.md](../Audit/Evidence/WAVE1_CUSTODIAN_D11.md)):

| File | Property | Current Value | Recommended Value / Experiment | Justification & Expected Benefit | Risk | Visual / CPU / GPU / Memory Impact | Compatibility | Validation & Rejection / Rollback |
|---|---|---|---|---|---|---|---|---|
| `ProjectSettings.asset` | `m_ActiveColorSpace` | `1` (`Linear`) | **Keep (`1` Linear)** | Mandatory for URP HDR, cookies, `OpalReturn`, linear `SetVector` emission | Critical if changed | Baseline | DX11 / Metal / Vulkan | `Canal420LightingTests` / N/A |
| `ProjectSettings.asset` | `m_StaticBatching` / `m_DynamicBatching` | `1` (ON) / `0` (OFF) | **Keep (`1` / `0`)** *(after `B1-03` `LIGHT-001`!)* | Static batching + SRP Batcher outperforms dynamic batching on static interior | High without `B1-03` (`LIGHT-001`) | CPU `-` / RAM `+` (moderate) | All desktop | `P1` + `VIS-12c` / Toggle PlayerSettings |
| `ProjectSettings.asset` | `scriptingBackend.Standalone` | `1` (`IL2CPP`) *(Win helper forces `Mono2x`)* | **`IL2CPP` for all commercial releases** (`B5-01`) | Eliminates Mono/IL2CPP parity bugs, faster CPU, harder decompile | Med (needs Win CI/host for Win IL2CPP) | CPU `-` / Build time `+` | Win64 + macOS ARM64 | Full IL2CPP playthrough / Revert Mono2x dev |
| `ProjectSettings.asset` | `stripEngineCode` / `managedStrippingLevel` | `1` / default (`Minimal`) | **Keep `1` + `Minimal` + `Assets/link.xml`** (`B5-01`) | Smaller binary while protecting JSON/Steam/Localization reflection | Low–Med without `link.xml` | Disk `-` / RAM `-` | IL2CPP Standalone | IL2CPP smoke launch / Keep `Minimal` |
| `ProjectSettings.asset` | `bundleVersion` & `applicationIdentifier` | `0.1.0` / `com.KENOMA.Canal420` | **Automate SemVer + SHA**; keep bundle ID (`B5-01`) | Traceable crash logs, notarization, & Steam depots | None | Neutral | Win64 / macOS / Steam | Check `Application.version` / Revert YAML |
| `ProjectSettings.asset` | `defaultScreenWidth/Height` / `macRetinaSupport` | `1920×1080` / `1` *(macOS code hardcodes `2560×1664`)* | **Unify default preset to Native (`Preset 3`)**; keep `macRetinaSupport: 1` (`B1-04`) | Eliminates non-portable macOS hardcoded fallback resolution (`BUILD-007`) | Low | Visual neutral / GPU `-` on Retina | Win64 + macOS Retina | `ResolutionAndVSyncDefaults` + standalone check / Revert preset |
| `ProjectSettings.asset` | `resizableWindow` / `forceSingleInstance` | `0` / `0` | **`1` / `1`** (`B5-01`) | Resizable windowed mode + prevents dual-launch save corruption | Very Low | Neutral | Win64 / macOS | Window resize + dual launch / Set `0` |
| `ProjectSettings.asset` | `preloadedAssets` | `[InputSystem_Actions.inputactions]` (`0` consumers!) | **Wire consumers in `B2-05`** *(or remove if `PDR-P03` defers)* | Removes dead preloaded asset or activates keybind remapping (`BUILD-005`) | Low | Minor RAM `-` if removed; neutral wired | Input System `1.19` | Rebinding test / Restore YAML entry |
| `ProjectSettings.asset` | `m_BuildTargetGraphicsAPIs` | Mobile only; Standalone auto | **Explicit Win: `Direct3D11`, macOS: `Metal`** (`B5-01`) | Deterministic shader compilation targets & avoids DX12 surprises | Low | Build time `-` / Visual deterministic | Win64 DX11 / macOS Metal | Verify API in `Player.log` / Revert auto |
| `ProjectSettings.asset` | `m_StackTraceTypes` | `ScriptOnly` (`1`) all 6 types | **`None` (`0`) for `Log`/`Warning` in release**; keep `ScriptOnly` for errors (`B5-01`) | Cuts stack-walk CPU/GC overhead on stray info logs | None | CPU `-` / GC `-` on logs | All Standalone | Check `Player.log` on error / Restore `1` |
| `ProjectSettings.asset` | `gcIncremental` / `runInBackground` / `activeInputHandler` | `1` / `1` / `1` | **Keep ALL `1`** (+ auto-pause on focus loss / Overlay, `B5-01`) | Smooth GC pacing, streaming-safe, New Input System only | Low | Frame-time spikes `-` | Win64 / macOS / Steam | Frame trace + Alt-Tab test / Revert |
| `ProjectSettings.asset` | `m_BuildTargetGraphicsJobs` | `[]` (OFF) | **Keep OFF** *(controlled experiment only after profiling)* | Avoids unverified Forward+ / `RenderProbe` driver sync hazards | Med if enabled blindly | Potential CPU `-` vs sync risk | DX11 / Metal | Reject if any hitch/crash / Disable |
| `EditorBuildSettings.asset` & `Build Profiles/*.asset` | `m_Scenes` | `SampleScene.unity` in EditorBuildSettings; **`[]` empty** in `Windows.asset` & `macOS.asset` | **Populate `m_Scenes` with `SampleScene.unity`** in both Build Profiles (`B5-01`) | Prevents accidental empty-scene builds via Unity 6 Build Profiles (`BUILD-003`) | None | Neutral | Unity 6 Build Profiles | Headless `BuildPlayer` check / Revert YAML |
| `QualitySettings.asset` | Quality Levels (`Mobile` `0`, `PC` `1`) & `PC.anisotropicTextures` | `Mobile` unused on Standalone; `PC.aniso = 2` (`ForcedOn`) | **Prune `Mobile` if `PDR-P06` approves; switch `PC.aniso` to `1` (`Enable`)** with `aniso=4` on surface/detail textures (`B3-02`) | Stops unused Mobile shader variant builds and prevents forced 16× aniso on UI/cookies | Low | Build time `-` / GPU bandwidth `-` | Standalone PC/macOS | Verify `QualitySettings` index + `VIS-02..07` / Restore `2` |
| `GraphicsSettings.asset` | `m_LightsUseLinearIntensity` / `m_LightsUseColorTemperature` | `1` / `1` | **Keep (`1` / `1`)** | Consistent linear light intensity & temperature math | None | Baseline | URP `17.5` | `Canal420LightingTests` / N/A |
| `GraphicsSettings.asset` | `m_VideoShadersIncludeMode` / `m_FogStripping` / `m_LightmapStripping` | `2` / `0` / `0` | **`0` (Never) / `1` (Exp2 only) / `1` (Strip all lightmaps)** (`B3-02`) | Zero VideoPlayers, Exp2-only fog, 100% realtime lighting -> major variant strip | Low (re-enable if lightmaps/video added) | Build time `--` / Shader RAM `-` | Standalone | Standalone Day 1–4 check / Restore `2/0/0` |
| `GraphicsSettings.asset` | `m_GraphicsStateCollection` | `null` | **Populate traced `GraphicsStateCollection`** (`m_WarmupAsync: 1`, `B3-02`) | Eliminates `124.97 ms` cold PSO compile stall (`VIS-01`, `PERF-GPU-008`) | Low | First-frame spikes `--` / RAM `+` minimal | DX11 / Metal / Vulkan | First-run frame trace / Clear ref |
| `URPGlobalSettings.asset` | `m_IncludeTerrainShaders`, `StripUnused*`, `RenderGraph` | `1`, `1`, `1` | **`m_IncludeTerrainShaders = 0`** (`B3-02`); keep `StripUnused*` & Render Graph `1` | Zero Terrain objects -> strips dead Terrain variants | None | Build time `-` / Shader RAM `-` | URP `17.5` | Standalone check / Restore `1` |
| `PC_RPAsset.asset` | `m_MSAA` *(runtime override in `GameSettingsUI`)* | `1` *(runtime `1/2/2/4`)* | **Decouple: `1` whenever FXAA/SMAA active** (`B3-01`) | Eliminates double AA (`MSAA + SMAA High`) & `40–110 MB` Retina VRAM (`PERF-GPU-001`) | Low–Med (edge check) | GPU `--` / VRAM `--` (`40–110 MB`) | DX11 / Metal | `VIS-01..12`; reject if doorframe shimmer unacceptable |
| `PC_RPAsset.asset` | `m_HDRColorBufferPrecision` / `m_ColorGradingMode` | `0` (`32-bit R11G11B10f`) / `1` (`HDR` LUT `32`) | **Keep HDR LUT `32`; Controlled Experiment (`B3-03`):** test `64-bit` on `Ultra` once MSAA=1 | Evaluates dark gradient banding under `+1.29 EV` post-exposure (`LIGHT-006`) | Low | Visual `+`? / GPU bandwidth `+` / VRAM `+` | DX11 / Metal | Reject if GPU cost >5% or banding imperceptible |
| `PC_RPAsset.asset` | `m_AdditionalLightsShadowmapResolution` & Tiers | `4096`; `512/512/1024` | **Tiers `256/512/1024` + Tier `1` (`512px`) on small/Point lamps** (`B3-01`) | Stops live Metal 4 `23`-map 2× atlas downgrade (`PERF-GPU-003`) | Low | Visual `+` (crisper shadows) / GPU `-` | URP `17.5` Forward+ | `0` downgrade warnings + `VIS-01..12` / Restore tiers |
| `PC_RPAsset.asset` | `m_ShadowDepthBias` / `m_ShadowNormalBias` | `1.0` / `1.0` *(overrides `24/24` lights via `usePipelineSettings: 1`!)* | **Calibrate acne-free bias + selective `usePipelineSettings = false` on tight lamps** (`B1-03`, `PDR-P10`) | Resolves silently discarded per-light shadow bias (`LIGHT-002`) | Med (acne risk!) | Visual `+` (crisper contact) / GPU neutral | URP `17.5` | Close-up `VIS-03/05/07/12b` at `4096²` & `2048²` / Restore `1.0/1.0` |
| `PC_RPAsset.asset` | `m_SoftShadowQuality` & `m_ShadowDistance` | `3` (High) / `26m` (`16/20/22/26m`) | **Controlled Experiment (`B3-02`):** `Medium` PCF on `Médio`; `12/14/16/18m` distance | House diagonal is `18.18m`; cuts distant shadow casters & PCF taps (`PERF-GPU-007`) | Low (watch pop-in) | GPU `-` / Shadow caster count `-` | URP `17.5` | Reject if visible shadow pop-in on `VIS-02/03` |
| `PC_RPAsset.asset` | `m_AdditionalLightsCookieResolution` / `Format` | `2048` / `3` (`ColorHigh`, `16 MB`) | **`1024` / `0` (`GrayscaleLow`, `1 MB`) or `1` (`2 MB`)** (`B3-02`) | All 7 cookies are 100% grayscale (`0.377 Mpx`) -> saves `14–15 MB` VRAM (`PERF-GPU-006`) | Low | VRAM `--` (`14–15 MB`) / Visual identical | DX11 / Metal | Pixel-diff `VIS-01..12` / Restore `2048`/`3` |
| `PC_RPAsset.asset` | `m_MainLightShadows` / `MixedLighting` / `TerrainHoles` / `LensFlare` | All `1` | **All `0`** (`B3-02`) | Zero directional lights, lightmaps, terrain, or flares -> strips dead variants | Low | Build time `-` / Shader RAM `-` | URP `17.5` | Full Day 1–4 validation / Restore `1` |
| `PC_RPAsset.asset` | `m_UseSRPBatcher` / `m_SupportsLightLayers` / `m_SupportsLightCookies` / `m_ReflectionProbe*` | All `1` | **Keep ALL `1`** | Required by `LowPolyDirtyLit` (`OpalReturn` light layers), cookies, & 8 probes | Critical if disabled | Baseline | URP `17.5` | `M1VisualShaders` + `Canal420LightingTests` / N/A |
| `PC_RPAsset.asset` | `m_GPUResidentDrawerMode` | `0` (`Disabled`) | **Keep `0` (`Disabled`)** | `LowPolyDirtyLit` & custom procedural static batching (`Lote_*`) are incompatible/untested with GRD; interior draw count is already small | High if enabled | Avoids shader/batch break | URP `17.5` | N/A |
| `PC_Renderer.asset` | `m_RenderingMode` | `2` (`Forward+`) | **Keep `2` (`Forward+`)** | Required for >8 simultaneous interior lights per object without lighting pops | Critical if changed | Baseline | DX11 / Metal / Vulkan | `Canal420LightingTests` / N/A |
| `PC_Renderer.asset` | `m_DepthPrimingMode` | `0` (`Disabled`) | **Controlled Experiment (`B3-02`):** Test `1` (`Auto`) | Reuses mandatory `DepthOnly` prepass to cut opaque `LowPolyDirtyLit` overdraw | Med (precision edge check) | GPU `-` (overdraw) / Visual neutral | DX11 / Metal | Reject immediately if any Z-artifact or missing face |
| `PC_Renderer.asset` | `ScreenSpaceAmbientOcclusion` | Full-Res `8`-tap High Bilateral on all tiers & cameras | **Tiered SSAO + `PC_Renderer_NoSSAO` for `Baixo`, Mirror & Inventory** (`B3-01`) | Huge GPU speedup on Low/Med & Bathroom Mirror (`PERF-GPU-001`/`004`) | Low–Med | GPU `--` / VRAM `-` | DX11 / Metal | A/B `VIS-02..07` + `VIS-12a` / Revert renderer |
| `DynamicsManager.asset` | `m_Gravity` / `m_DefaultContactOffset` / `m_QueriesHitBackfaces` / `m_ReuseCollisionCallbacks` | `(0,-9.81,0)` / `0.01` / `0` / `1` | **Keep ALL** | Appropriate for `0.30m` capsule & `0.03m` `skinWidth`; zero-GC collision callbacks active | None | Baseline | PhysX / Unity 6 | `AuditSceneGeometry` / N/A |
| `DynamicsManager.asset` | `m_QueriesHitTriggers` / `m_AutoSyncTransforms` | `1` / `0` | **`0` / Keep `0`** (+ targeted `SyncTransforms`, `B1-05`) | Safer future raycasts; crisp door/drawer hitboxes without global sync overhead (`PHYSICS-006`/`007`) | Very Low | CPU neutral / Physics accuracy `+` | All desktop | `TEST-PHYS-01/02` + `P2`/`P3` / Restore `1` |
| `DynamicsManager.asset` | `m_LayerCollisionMatrix` | All `f` (32×32 enabled) | **Disable `Player <-> InteractableProxy` & Layers `30/31`** (`B1-05`) | Removes invisible proxy bump walls; isolates FX/preview layers (`PHYSICS-005`/`007`) | Low | Broadphase pairs `-` / Feel `+` | All desktop | `ValidateAllBatch` + `P1`–`P7` / Restore YAML |
| `TimeManager.asset` | `Fixed Timestep` / `Maximum Allowed Timestep` | `0.02` / `0.33333334` | **Keep `0.02` / Tighten to `0.10`** (`B1-05`) | Caps hitch recovery at 5 physics steps instead of 16.7 (`PHYSICS-008`) | Very Low | CPU spike `-` after hitches | All desktop | Hitch/transition test / Restore `0.33333334` |
| `AudioManager.asset` | `m_RealVoiceCount` / `m_SampleRate` / `m_DSPBufferSize` / `m_VirtualizeEffects` / `Default Speaker Mode` / `m_SpatializerPlugin` | `32` / `0` / `1024` / `1` / `2` (Stereo) / `""` | **Keep ALL** (`ADR-005`; fix limiter SR in `B3-05`) | Safe voice headroom, crackle-free buffer, zero OS resampling, 100% restored audio identity | None | Low DSP CPU / Zero tonal shift | Win64 / macOS | `M2` + `P2` + `TEST-AUD-02` / N/A |
| `AudioManager.asset` | `Doppler Factor` *(per-source `tvSpatialSource.dopplerLevel`)* | `1` *(TV source `1.0`, others `0.0`)* | **Keep global `1`; set `tvSpatialSource.dopplerLevel = 0f`** (`B3-05`) | Eliminates accidental pitch warp on indoor static CRT TV (`AUDIO-005`) | Very Low | Audio consistency `+` | Win64 / macOS | A/B listening check in Living Room / Restore `1.0f` |
| `TagManager.asset` | `layers[6..8, 30, 31]` | Blank (`""`) | **Name `Player`(6), `InteractableProxy`(7), `AcousticOccluder`(8), `VolumetricFX`(30), `InventoryPreview3D`(31)** (`B0-04`, `B1-05`) | Eliminates unnamed magic indices; enables `PHYSICS-005` & `AUDIO-001` | Zero (naming) / Low (masks) | Audio raycast CPU `-` / Maintainability `+` | All desktop | `ValidateAllBatch` + `TEST-AUD-01` / Clear names |
| `EditorSettings.asset` | `m_SerializationMode` / `m_EnterPlayModeOptions` | `2` (Force Text) / `0` (Full Reload) | **Keep Force Text; Full Reload until `B2-02` enables Fast Play Mode** | Clean Git diffs; prevents static leaks before `SubsystemRegistration` (`ARCH-006`) | High if disabled early | Editor iteration speed `+` post-`B2-02` | Editor only | `QA-SYS-06` / Restore `0` |
| `UnityConnectSettings.asset` | `CrashReportingSettings` | `0` (OFF) | **Enable Cloud Diagnostics or Sentry SDK** (`B5-01`) | Post-launch customer crash visibility (`BUILD-006`) | Low (privacy disclosure) | Negligible runtime cost | Win64 / macOS | Test exception capture / Set `0` |
| `MemorySettings.asset` | All allocator block sizes | `-1` (Unity defaults) | **Keep defaults** | No evidence of allocator thrashing; revisit only after standalone Memory Profiler | High if tuned blindly | Neutral | All desktop | Standalone Memory Profiler / Reset `-1` |
